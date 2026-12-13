using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

// Explicit Admin preview/confirmation; no writes on a Student GET or background backfill.
public sealed class RecruitmentAnnouncementService(DoAnDbContext db, InternshipPolicy policy, TimeProvider clock, IDataProtectionProvider protection)
{
    private sealed record Prepared(int Version, int Actor, int PositionId, string PositionVersion, int Count, string Recipients, DateTime ExpiresAt, string Key);
    private sealed record Audience(string Company, int[] Eligible, int[] Fresh, string? BlockReason);
    private IDataProtector Protector => protection.CreateProtector("Internship.RecruitmentAnnouncement.v1");
    private static string Url(int id) => "/Student/Internships/Position/"+id;
    private static async Task<Audience> ResolveAsync(DoAnDbContext db, InternshipPolicy policy, InternshipPosition position, DateTime now)
    {
        policy.Refresh();
        var company = await db.Companies.AsNoTracking().Where(c=>c.CompanyId==position.CompanyId).Select(c=>new {
            c.CompanyName,Valid=c.VerificationStatus=="Approved" && c.CompanyNavigation!=null && c.CompanyNavigation.IsActive &&
                c.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer),
            Suspended=db.Stage3Enabled && c.PartnershipStatus=="Suspended"
        }).SingleOrDefaultAsync();
        var reason = company?.Valid!=true ? "Doanh nghiệp cần được xác minh và có tài khoản Employer hoạt động." :
            company.Suspended ? "Doanh nghiệp đang tạm dừng tuyển dụng; không gửi thông báo." :
            position.ApprovalStatus!="Approved" ? "Tin chưa được duyệt hoặc đã đóng; không gửi cho sinh viên." :
            position.Deadline<now ? "Tin đã hết hạn ứng tuyển; không gửi thông báo." :
            now < position.InternshipRound.RegistrationStart ? $"Đợt chưa đến giờ đăng ký: mở từ {InternshipSupport.Local(position.InternshipRound.RegistrationStart):dd/MM/yyyy HH:mm} (UTC+7). Sau giờ mở, Admin có thể xem trước và gửi thông báo bổ sung." :
            !InternshipSupport.RegistrationOpen(position.InternshipRound,now) ? "Đợt không còn trong thời gian mở đăng ký; không gửi thông báo." :
            await InternshipCapacity.Seats(db).CountAsync(p=>p.PositionId==position.PositionId)>=position.Quota ? "Vị trí đã đủ chỉ tiêu; không gửi thông báo." : null;
        if(reason is not null)return new(company?.CompanyName??"",[],[],reason);
        var eligible = await new NotificationRecipientResolver(db,policy).EligibleInternshipStudentsForPositionAsync(position,now);
        var url=Url(position.PositionId);
        var sent = (await db.Notifications.AsNoTracking().Where(n=>n.TargetUrl==url).Select(n=>n.RecipientUserId).Distinct().ToArrayAsync())
            .Concat(db.Notifications.Local.Where(n=>n.TargetUrl==url).Select(n=>n.RecipientUserId)).ToHashSet();
        return new(company!.CompanyName,eligible,eligible.Where(id=>!sent.Contains(id)).ToArray(),null);
    }
    private static void Stage(DoAnDbContext db, InternshipPosition position, Audience audience, DateTime now)
        => NotificationWriter.Add(db,now,audience.Fresh,"Có tin tuyển thực tập mới phù hợp",
            $"{audience.Company} tuyển vị trí {position.Title}. Hạn ứng tuyển: {InternshipSupport.Local(position.Deadline):dd/MM/yyyy HH:mm} (giờ Việt Nam). Xem chi tiết và điều kiện trước khi nộp hồ sơ.",Url(position.PositionId));

    // The approval transaction already owns the existing application-wide write lock.
    internal static async Task StageApprovedAsync(DoAnDbContext db, InternshipPolicy policy, InternshipPosition position, DateTime now)
    {
        var audience=await ResolveAsync(db,policy,position,now);
        if(audience.BlockReason is null)Stage(db,position,audience,now);
    }
    public async Task<RecruitmentNoticePreview> PreviewAsync(int actor, int positionId)
    {
        await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);
        var position=await db.InternshipPositions.AsNoTracking().Include(p=>p.InternshipRound).SingleOrDefaultAsync(p=>p.PositionId==positionId);
        InternshipSupport.Require(position is not null,"Không tìm thấy tin tuyển.",404);
        var now=clock.GetUtcNow().UtcDateTime;var audience=await ResolveAsync(db,policy,position!,now);
        var expires=now.AddMinutes(15);
        var prepared=new Prepared(1,actor,positionId,InternshipSupport.Version(position!),audience.Fresh.Length,
            NotificationDispatchLedger.RecipientHash(audience.Fresh),expires,"recruitment:v1:"+Guid.NewGuid().ToString("N"));
        return new(positionId,position!.Title,audience.Company,position.Deadline,audience.Eligible.Length,
            audience.Eligible.Length-audience.Fresh.Length,audience.Fresh.Length,audience.BlockReason,
            audience.BlockReason is null && audience.Fresh.Length>0 ? Protector.Protect(JsonSerializer.Serialize(prepared)) : "",expires);
    }
    public async Task<RecruitmentNoticeResult> SendAsync(int actor,int positionId,string token,bool confirmed)
    {
        InternshipSupport.Require(confirmed,"Cần xác nhận gửi thông báo bổ sung.");
        Prepared? p;
        try{p=JsonSerializer.Deserialize<Prepared>(Protector.Unprotect(token));}
        catch(Exception e)when(e is CryptographicException or JsonException or ArgumentException){throw new InternshipRuleException("Bản xem trước không hợp lệ. Hãy tạo lại.");}
        InternshipSupport.Require(p is {Version:1} && p.Actor==actor && p.PositionId==positionId,"Bản xem trước không thuộc tài khoản hoặc tin tuyển này.",403);
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);
        if(await NotificationDispatchLedger.ExistsAsync(db,p!.Key)){await tx.CommitAsync();return new(p.Count,true);}
        var now=clock.GetUtcNow().UtcDateTime;
        InternshipSupport.Require(p.ExpiresAt>=now,"Bản xem trước đã hết hạn. Hãy tạo lại.",409);
        var position=await db.InternshipPositions.Include(p=>p.InternshipRound).SingleOrDefaultAsync(x=>x.PositionId==positionId);
        InternshipSupport.Require(position is not null && InternshipSupport.Version(position)==p.PositionVersion,"Tin tuyển đã thay đổi. Hãy xem trước lại.",409);
        var audience=await ResolveAsync(db,policy,position!,now);
        InternshipSupport.Require(audience.BlockReason is null,audience.BlockReason??"Tin chưa thể gửi thông báo.",409);
        InternshipSupport.Require(p.Count>0 && audience.Fresh.Length==p.Count && NotificationDispatchLedger.RecipientHash(audience.Fresh)==p.Recipients,
            "Điều kiện học vụ hoặc danh sách đã nhận thay đổi. Hãy xem trước lại.",409);
        Stage(db,position!,audience,now);
        NotificationDispatchLedger.Record(db,p.Key,"Notification.RecruitmentSupplementSent",actor,now,new {Version=1,PositionId=positionId,Count=p.Count,RecipientHash=p.Recipients});
        await db.SaveChangesAsync();await tx.CommitAsync();return new(p.Count,false);
    }
}

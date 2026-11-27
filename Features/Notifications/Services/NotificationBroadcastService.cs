using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class NotificationBroadcastService(DoAnDbContext db, NotificationRecipientResolver recipients, IDataProtectionProvider protection, TimeProvider clock)
{
    private sealed record Prepared(int Version, string Key, int Actor, string Title, string Message, string Audience, string? Url, int Count, string RecipientHash, DateTime ExpiresAt);
    private sealed record Receipt(int Version, string Key, string Title, string Audience, int Count, string RecipientHash);
    private IDataProtector Protector => protection.CreateProtector("DoAnTotNghiep.NotificationBroadcast.v1");
    private Task Authorize(int actor) => GradingRules.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);
    public static readonly string[] SharedUrls = ["/Notifications","/Home/Guide","/Home/About","/Account/Profile"];
    private static readonly string[] RoleUrls = ["/Student/Internships","/Student/ThesisGroups","/Student/Thesis","/Lecturer/Thesis","/Lecturer/Internships","/Lecturer/ThesisTopics","/Employer/Internships","/Admin/Reports","/Admin/Registrations","/Admin/ThesisWorkflow"];
    public static bool AllowedUrl(string? url, string audience) => url is null || SharedUrls.Contains(url) ||
        audience!="All" && RoleUrls.Contains(url) && url.StartsWith("/"+audience+"/",StringComparison.Ordinal);
    public async Task<NotificationBroadcastPreview> PreviewAsync(int actor, NotificationBroadcastForm form)
    {
        await Authorize(actor); GradingRules.Validate(form);
        form.Title=form.Title.Trim(); form.Message=form.Message.Trim(); form.Url=ManagementSupport.Clean(form.Url);
        GradingRules.Require(form.Title.Length>0 && form.Message.Length>0,"Nhập tiêu đề và nội dung.");
        GradingRules.Require(AllowedUrl(form.Url,form.Audience),"Chỉ dùng liên kết chung hoặc danh sách dành cho đúng đối tượng; không gửi liên kết hồ sơ riêng.");
        GradingRules.Require(!Regex.IsMatch(form.Title+"\n"+form.Message,@"(?i)(GPA|mật\s*khẩu|password|token|điểm\s*(?:cuối|tổng\s*kết|chưa\s*công\s*bố))\s*[:=]"),"Thông báo chung không được chứa thông tin tài khoản hoặc dữ liệu học tập riêng.");
        var ids=await recipients.RoleAsync(form.Audience);
        GradingRules.Require(ids.Length>0,"Không có tài khoản hoạt động phù hợp để nhận.");
        GradingRules.Require(ids.Length<=100000,"Phạm vi vượt 100.000 tài khoản; cần chia nhóm đối tượng.",413);
        var prepared=new Prepared(1,"broadcast:"+Guid.NewGuid().ToString("N"),actor,form.Title,form.Message,form.Audience,form.Url,ids.Length,
            NotificationDispatchLedger.RecipientHash(ids),clock.GetUtcNow().UtcDateTime.AddMinutes(30));
        return new(form,ids.Length,Protector.Protect(JsonSerializer.Serialize(prepared)),prepared.ExpiresAt);
    }
    public async Task<NotificationBroadcastResult> SendAsync(int actor, string token)
    {
        await Authorize(actor); Prepared? prepared;
        try { prepared=JsonSerializer.Deserialize<Prepared>(Protector.Unprotect(token)); }
        catch(Exception e) when(e is CryptographicException or JsonException or ArgumentException) { throw new GradingRuleException("Bản xem trước không hợp lệ. Hãy tạo lại.",422); }
        GradingRules.Require(prepared is {Version:1} && prepared.Actor==actor,"Bản xem trước không thuộc tài khoản hiện tại.",403);
        var p=prepared!;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db); await Authorize(actor);
        if(await NotificationDispatchLedger.ExistsAsync(db,p.Key)) { await tx.CommitAsync(); return new(p.Count,true); }
        GradingRules.Require(p.ExpiresAt>=clock.GetUtcNow().UtcDateTime,"Bản xem trước đã hết hạn. Hãy tạo lại.",409);
        var ids=await recipients.RoleAsync(p.Audience);
        GradingRules.Require(ids.Length==p.Count && NotificationDispatchLedger.RecipientHash(ids)==p.RecipientHash,"Danh sách tài khoản đã thay đổi. Hãy xem trước lại trước khi gửi.",409);
        var now=clock.GetUtcNow().UtcDateTime;
        foreach(var batch in ids.Chunk(500)) {
            NotificationWriter.Add(db,now,batch,p.Title,p.Message,p.Url??"");
            var owned=db.ChangeTracker.Entries<Notification>().Where(e=>e.State==EntityState.Added).ToArray();
            await db.SaveChangesAsync(); foreach(var entry in owned) entry.State=EntityState.Detached;
        }
        NotificationDispatchLedger.Record(db,p.Key,NotificationEventTypes.Broadcast,actor,now,new Receipt(1,p.Key,p.Title,p.Audience,ids.Length,p.RecipientHash));
        await db.SaveChangesAsync(); await tx.CommitAsync(); return new(ids.Length,false);
    }
    public async Task<NotificationBroadcastPage> HistoryAsync(int actor,int page)
    {
        await Authorize(actor);
        var query=db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==NotificationEventTypes.LedgerEntity && l.ActionType==NotificationEventTypes.Broadcast);
        var total=await query.CountAsync(); page=Math.Clamp(page,1,Math.Max(1,total==0?1:(total-1)/20+1));
        var logs=await query.OrderByDescending(l=>l.LogId).Skip((page-1)*20).Take(20).Select(l=>new {l.LogId,l.EntityId,l.DetailDescription,l.CreatedAt}).ToArrayAsync();
        var rows=logs.Select(log=> {
            Receipt? receipt=null;try { receipt=JsonSerializer.Deserialize<Receipt>(log.DetailDescription??""); } catch(JsonException) { }
            var verified=receipt is {Version:1,Count:>0} && receipt.Key.StartsWith("broadcast:",StringComparison.Ordinal) && NotificationDispatchLedger.Hash(receipt.Key)==log.EntityId;
            return new NotificationBroadcastHistory(log.LogId,verified?receipt!.Title:null,verified?receipt!.Audience:null,verified?receipt!.Count:null,log.CreatedAt,verified);
        }).ToArray();
        return new(rows,total,page);
    }
}

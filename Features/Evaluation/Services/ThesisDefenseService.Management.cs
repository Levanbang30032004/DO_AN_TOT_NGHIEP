using System.Data;
using System.Text.Json;
using System.Security.Cryptography;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class ThesisDefenseService
{
    public async Task<CouncilPage> CouncilsAsync(int admin,string? search,int round,int page)
    {
        await Admin(admin);search=ManagementSupport.Clean(search);if(search?.Length>150)search=search[..150];var q=db.DefenseCouncils.AsNoTracking();if(round>0)q=q.Where(c=>c.ThesisRoundId==round);if(search!=null)q=q.Where(c=>c.CouncilName.Contains(search));
        var count=await q.CountAsync();page=Math.Clamp(page,1,Math.Max(1,(count+19)/20));
        var rows=await q.OrderByDescending(c=>c.CouncilId).Skip((page-1)*20).Take(20).Select(c=>new CouncilRow(c.CouncilId,c.CouncilName,c.ThesisRoundId,c.Round.RoundName,c.Status,c.Members.Count(m=>m.IsActive),db.ThesisDefenseSchedules.Any(s=>s.CouncilId==c.CouncilId&&s.Status!="Cancelled"))).ToArrayAsync();return new(rows,search,round,page,count,await Rounds());
    }
    public async Task<CouncilEditor> CouncilFormAsync(int id,int admin)
    {
        await Admin(admin);var lecturers=await db.Lecturers.AsNoTracking().Where(l=>l.LecturerNavigation.IsActive&&l.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Lecturer)).OrderBy(l=>l.LecturerNavigation.FullName).Select(l=>new DefenseChoice(l.LecturerId,l.LecturerNavigation.FullName)).ToArrayAsync();
        var f=new CouncilForm();var frozen=false;if(id>0){var c=await db.DefenseCouncils.AsNoTracking().Include(c=>c.Members).SingleOrDefaultAsync(c=>c.CouncilId==id);GradingRules.Require(c!=null,"Không tìm thấy hội đồng.",404);f=new(){Id=id,RoundId=c!.ThesisRoundId,Name=c.CouncilName,Status=c.Status,ConflictRule=c.ConflictRule,Reference=c.SourceReference,Version=Version(c),Members=c.Members.Where(m=>m.IsActive).Select(m=>new CouncilMemberForm{LecturerId=m.LecturerId,RoleLabel=m.RoleLabel,IsActive=true,RequiredToScore=m.RequiredToScore,CanConfirm=m.CanConfirm}).ToList()};frozen=await CouncilFrozen(id);}
        f.Members=lecturers.Select(l=>f.Members.SingleOrDefault(m=>m.LecturerId==l.Id)??new(){LecturerId=l.Id}).ToList();var key=id.ToString();var history=id==0?[]:await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="DefenseCouncil"&&l.EntityId==key).OrderByDescending(l=>l.LogId).Take(50).Select(l=>new DefenseHistory(l.CreatedAt,l.ActorUser==null?"":l.ActorUser.FullName,l.ActionType,l.DetailDescription??""){LogId=l.LogId}).ToArrayAsync();return new(f,await Rounds(),lecturers,frozen){History=history};
    }
    public async Task<int> SaveCouncilAsync(CouncilForm form,int admin)
    {
        GradingRules.Validate(form);GradingRules.Require(form.Confirm,"Cần xác nhận thành phần, thẩm quyền và quy tắc xung đột hội đồng.");
        var members=form.Members.Where(m=>m.IsActive).ToArray();GradingRules.Require(members.Length==members.Select(m=>m.LecturerId).Distinct().Count()&&members.All(m=>!string.IsNullOrWhiteSpace(m.RoleLabel)&&m.RoleLabel.Trim().Length<=80),"Thành viên trùng hoặc thiếu tên vai trò.");
        GradingRules.Require(form.Status!="Active"||members.Any(m=>m.CanConfirm)&&members.Any(m=>m.RequiredToScore),"Hội đồng hoạt động cần chỉ định người xác nhận và ít nhất một người phải có phiếu. Đây là điều kiện vận hành, không phải định mức thành viên của trường.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);await Admin(admin);
        GradingRules.Require(await db.ThesisRounds.AnyAsync(r=>r.ThesisRoundId==form.RoundId&&r.Status!="Closed"),"Đợt không tồn tại hoặc đã đóng.");
        foreach(var m in members)await GradingRules.AuthorizeAsync(db,new(m.LecturerId,AppRoles.Lecturer),AppRoles.Lecturer);
        DefenseCouncil c;if(form.Id==0){GradingRules.Current(form.Version,"new");c=new(){CreatedByUserId=admin,CreatedAt=Now};db.Add(c);}else{c=await db.DefenseCouncils.Include(c=>c.Members).SingleAsync(c=>c.CouncilId==form.Id);GradingRules.Current(form.Version,Version(c));GradingRules.Require(!await CouncilFrozen(c.CouncilId),"Hội đồng đã có lịch hiệu lực. Hủy lịch chưa chấm trước khi sửa; lịch sử giữ nguyên.",409);foreach(var old in c.Members)old.IsActive=false;}
        c.ThesisRoundId=form.RoundId;c.CouncilName=form.Name.Trim();c.Status=form.Status;c.ConflictRule=form.ConflictRule;c.SourceReference=form.Reference.Trim();
        // Save inactive predecessors before adding active replacements to respect
        // the filtered unique key, preserving the complete assignment history.
        await db.SaveChangesAsync();foreach(var m in members)c.Members.Add(new(){LecturerId=m.LecturerId,RoleLabel=m.RoleLabel.Trim(),IsActive=true,CanConfirm=m.CanConfirm,RequiredToScore=m.RequiredToScore});
        await db.SaveChangesAsync();Log(new(admin,AppRoles.Admin),"CouncilSaved","DefenseCouncil",c.CouncilId,new{form.Name,form.RoundId,form.Status,form.ConflictRule,form.Reference,Members=members});await db.SaveChangesAsync();await tx.CommitAsync();return c.CouncilId;
    }
    public async Task<DefenseScheduleEditor> ScheduleFormAsync(int id,int group,int admin)
    {
        await Admin(admin);var f=new DefenseScheduleForm{GroupId=group};if(id>0){var s=await db.ThesisDefenseSchedules.AsNoTracking().SingleOrDefaultAsync(s=>s.ScheduleId==id);GradingRules.Require(s!=null,"Không tìm thấy lịch.",404);f=new(){Id=id,GroupId=s!.GroupId,CouncilId=s.CouncilId,Start=s.StartUtc.AddHours(7),End=s.EndUtc.AddHours(7),RoomCode=s.RoomCode,Location=s.Location,Version=Version(s)};}
        return new(f,await db.DefenseCouncils.Where(c=>c.Status=="Active").OrderBy(c=>c.CouncilName).Select(c=>new DefenseChoice(c.CouncilId,c.CouncilName+" · "+c.Round.RoundName)).ToArrayAsync(),await db.ThesisGroups.Where(g=>g.Status!="Forming").OrderBy(g=>g.GroupName).Select(g=>new DefenseChoice(g.GroupId,g.GroupName+" · "+g.ThesisRound.RoundName)).ToArrayAsync());
    }
    private async Task<(DefenseState State,DefenseCouncil Council,string Stamp)> CheckSchedule(DefenseScheduleForm f)
    {
        GradingRules.Validate(f);GradingRules.Require(f.Start.HasValue&&f.End.HasValue&&f.End>f.Start,"Thời gian kết thúc phải sau bắt đầu; nhập theo UTC+7.");
        var start=InternshipSupport.Utc(f.Start!.Value);var end=InternshipSupport.Utc(f.End!.Value);
        var s=await StateAsync(f.GroupId);GradingRules.Require(s.Eligible,s.Reason??"Chưa đủ điều kiện bảo vệ.",409);
        var c=await db.DefenseCouncils.AsNoTracking().Include(c=>c.Members).SingleOrDefaultAsync(c=>c.CouncilId==f.CouncilId);
        GradingRules.Require(c is {Status:"Active"}&&c.ThesisRoundId==s.Group.ThesisRoundId,"Hội đồng chưa hoạt động hoặc khác đợt.");
        var ids=c!.Members.Where(m=>m.IsActive).Select(m=>m.LecturerId).ToArray();GradingRules.Require(c.Members.Any(m=>m.IsActive&&m.CanConfirm)&&c.Members.Any(m=>m.IsActive&&m.RequiredToScore),"Cần cấu hình người chấm và người xác nhận.");
        foreach(var id in ids)await GradingRules.AuthorizeAsync(db,new(id,AppRoles.Lecturer),AppRoles.Lecturer);
        GradingRules.Require(!s.Group.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active"&&ids.Contains(m.StudentId))&&(c.ConflictRule!="ExcludeSupervisor"||!ids.Contains(s.Group.SupervisorLecturerId??0)),"Thành viên hội đồng xung đột với sinh viên/GVHD theo quy tắc đã chọn.");
        var old=f.Id==0?null:await db.ThesisDefenseSchedules.AsNoTracking().SingleOrDefaultAsync(x=>x.ScheduleId==f.Id);
        GradingRules.Require(f.Id==0||old!=null&&old.GroupId==f.GroupId,"Không đổi nhóm bằng sửa lịch; hủy lịch cũ và lập lịch đúng nhóm.");GradingRules.Current(f.Version,old==null?"new":Version(old));
        GradingRules.Require(old==null||old.Status!="Cancelled","Lịch đã hủy phải giữ lịch sử.",409);
        GradingRules.Require(!await db.Evaluations.AnyAsync(e=>e.DefenseScheduleId==f.Id),"Lịch đã có phiếu chấm, không sửa/hủy thiếu quy trình đối chiếu.",409);
        var room=f.RoomCode.Trim().ToUpperInvariant();
        var conflict=await db.ThesisDefenseSchedules.AsNoTracking().Where(x=>x.ScheduleId!=f.Id&&x.Status!="Cancelled"&&(x.GroupId==f.GroupId||x.StartUtc<end&&start<x.EndUtc&&(x.RoomCode==room||x.CouncilId==c.CouncilId||x.Council.Members.Any(m=>m.IsActive&&ids.Contains(m.LecturerId))))).AnyAsync();
        GradingRules.Require(!conflict,"Trùng lịch của nhóm, phòng, hội đồng hoặc thành viên hội đồng.",409);
        return(s,c,ManagementSupport.Version(new{s.Version,Council=Version(c),Old=old==null?null:Version(old)}));
    }
    private sealed record ScheduleToken(int Actor,DefenseScheduleForm Form,string Stamp,DateTime Expires,string Key);
    public async Task<DefenseSchedulePreview> PreviewScheduleAsync(DefenseScheduleForm form,int admin,IDataProtectionProvider protection)
    {
        await Admin(admin);try{var check=await CheckSchedule(form);var expires=Now.AddMinutes(20);var token=protection.CreateProtector("GV07.Schedule.v1").Protect(JsonSerializer.Serialize(new ScheduleToken(admin,form,check.Stamp,expires,Guid.NewGuid().ToString("N"))));return new(form,check.State.Group.GroupName,check.Council.CouncilName,null,token,expires);}
        catch(GradingRuleException e)when(e.Status==409||e.Status==422){return new(form,"","",e.Message,"",Now);}
    }
    public async Task<int> ConfirmScheduleAsync(string token,bool confirm,int admin,IDataProtectionProvider protection)
    {
        await Admin(admin);GradingRules.Require(confirm,"Cần xác nhận lịch đã xem trước.");ScheduleToken? p=null;try{p=JsonSerializer.Deserialize<ScheduleToken>(protection.CreateProtector("GV07.Schedule.v1").Unprotect(token));}catch(Exception e)when(e is CryptographicException or JsonException or ArgumentException){}
        GradingRules.Require(p!=null&&p.Actor==admin&&p.Expires>=Now&&Guid.TryParseExact(p.Key,"N",out _),"Bản xem trước không hợp lệ/đã hết hạn.",409);
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);var usedKey="\"Key\":\""+p!.Key+"\"";GradingRules.Require(!await db.AuditLogs.AnyAsync(l=>l.EntityName=="ThesisDefenseSchedule"&&l.ActionType=="GV07.ScheduleConfirmed"&&l.DetailDescription!.Contains(usedKey)),"Bản xác nhận lịch đã được xử lý; lập bản xem trước mới.",409);var f=p.Form;var check=await CheckSchedule(f);GradingRules.Current(p.Stamp,check.Stamp);
        var s=f.Id==0?new ThesisDefenseSchedule():await db.ThesisDefenseSchedules.SingleAsync(x=>x.ScheduleId==f.Id);if(f.Id==0)db.Add(s);
        s.GroupId=f.GroupId;s.ThesisRoundId=check.State.Group.ThesisRoundId;s.CouncilId=f.CouncilId;s.StartUtc=InternshipSupport.Utc(f.Start!.Value);s.EndUtc=InternshipSupport.Utc(f.End!.Value);s.RoomCode=f.RoomCode.Trim().ToUpperInvariant();s.Location=f.Location.Trim();s.Status="Confirmed";s.PublishedAt=null;s.ConfirmedByUserId=admin;s.ConfirmedAt=Now;
        await db.SaveChangesAsync();Log(new(admin,AppRoles.Admin),"ScheduleConfirmed","ThesisDefenseSchedule",s.ScheduleId,new{Key=p.Key,Form=f,Policy="Individual scorecards; explicit manual council confirmation"});await Notify(check.State,"Lịch bảo vệ đã được xác nhận/điều chỉnh","Lịch đang chờ công bố. Vui lòng theo dõi thông báo và lịch đúng phạm vi.");await db.SaveChangesAsync();await tx.CommitAsync();return s.GroupId;
    }
    public async Task ChangeScheduleAsync(int id,DefenseChangeForm f,int admin,bool cancel)
    {
        GradingRules.Validate(f);GradingRules.Require(f.Confirm,"Cần xác nhận thao tác.");await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);await Admin(admin);
        var s=await db.ThesisDefenseSchedules.SingleOrDefaultAsync(s=>s.ScheduleId==id);GradingRules.Require(s!=null,"Không tìm thấy lịch.",404);GradingRules.Current(f.Version,Version(s!));GradingRules.Require(s!.Status!="Cancelled"&&!await db.Evaluations.AnyAsync(e=>e.DefenseScheduleId==id),"Lịch đã hủy hoặc đã chấm; không thay đổi.",409);
        var state=await StateAsync(s.GroupId);if(!cancel)GradingRules.Require(state.Eligible&&s.Status=="Confirmed",state.Reason??"Lịch phải được xác nhận và chưa công bố.",409);
        s.Status=cancel?"Cancelled":"Published";s.PublishedAt=cancel?null:Now;Log(new(admin,AppRoles.Admin),cancel?"ScheduleCancelled":"SchedulePublished","ThesisDefenseSchedule",id,new{f.Reason});await Notify(state,cancel?"Lịch bảo vệ đã hủy":"Lịch bảo vệ được công bố",f.Reason.Trim());await db.SaveChangesAsync();await tx.CommitAsync();
    }
    private async Task Notify(DefenseState s,string title,string text)
    {
        var recipients=s.Group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).Concat(s.Enterprises.Select(a=>a.EmployerUserId)).Concat(s.Schedule?.Council.Members.Where(m=>m.IsActive).Select(m=>m.LecturerId)??[]).Concat(s.Group.SupervisorLecturerId.HasValue?[s.Group.SupervisorLecturerId.Value]:[]).Distinct();
        foreach(var id in recipients){var role=s.Group.ThesisGroupMembers.Any(m=>m.StudentId==id)?AppRoles.Student:s.Enterprises.Any(a=>a.EmployerUserId==id)?AppRoles.Employer:AppRoles.Lecturer;NotificationWriter.Add(db,Now,[id],title,text,"/"+role+"/Defense/Group/"+s.Group.GroupId);}
    }
    public async Task<EnterpriseEditor> EnterpriseFormAsync(int member,int admin)
    {
        await Admin(admin);var m=await db.ThesisGroupMembers.AsNoTracking().Include(m=>m.Student).ThenInclude(s=>s.StudentNavigation).SingleOrDefaultAsync(m=>m.GroupMemberId==member&&m.MemberStatus=="Active");GradingRules.Require(m!=null,"Không tìm thấy sinh viên đang tham gia.",404);var s=await StateAsync(m!.GroupId);
        return new(new(){GroupMemberId=member,Version=s.Version},m.Student.StudentCode+" · "+m.Student.StudentNavigation.FullName,
            await db.Companies.Where(c=>c.VerificationStatus=="Approved"&&c.EmployerUserId!=null).Select(c=>new DefenseChoice(c.CompanyId,c.CompanyName)).ToArrayAsync(),
            await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer)&&db.Companies.Any(c=>c.EmployerUserId==u.UserId&&c.VerificationStatus=="Approved")).Select(u=>new DefenseChoice(u.UserId,u.FullName)).ToArrayAsync());
    }
    public async Task<int> AssignEnterpriseAsync(EnterpriseAssignmentForm f,int admin)
    {
        GradingRules.Validate(f);GradingRules.Require(f.Confirm,"Cần xác nhận riêng phạm vi đánh giá đồ án.");await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);await Admin(admin);
        var m=await db.ThesisGroupMembers.SingleOrDefaultAsync(m=>m.GroupMemberId==f.GroupMemberId&&m.MemberStatus=="Active");GradingRules.Require(m!=null,"Không tìm thấy sinh viên đang tham gia.",404);var s=await StateAsync(m!.GroupId);GradingRules.Current(f.Version,s.Version);GradingRules.Require(s.Eligible,s.Reason??"Cần học vụ/phân công/thẩm định hợp lệ.",409);await RequireUnpublished(m.GroupId,m.StudentId);
        GradingRules.Require(await db.Companies.AnyAsync(c=>c.CompanyId==f.CompanyId&&c.EmployerUserId==f.EmployerUserId&&c.VerificationStatus=="Approved")&&m.StudentId!=f.EmployerUserId,"Doanh nghiệp/tài khoản không khớp hồ sơ liên kết hoặc tự đánh giá.");await GradingRules.AuthorizeAsync(db,new(f.EmployerUserId,AppRoles.Employer),AppRoles.Employer);
        var old=await db.ThesisEnterpriseAssignments.Where(a=>a.GroupMemberId==m.GroupMemberId&&a.Status=="Active").ToArrayAsync();foreach(var a in old)a.Status="Revoked";await db.SaveChangesAsync();
        var assignment=new ThesisEnterpriseAssignment{GroupMemberId=m.GroupMemberId,CompanyId=f.CompanyId,EmployerUserId=f.EmployerUserId,SourceReference=f.Reference.Trim(),Status="Active",ConfirmedByUserId=admin,ConfirmedAt=Now};db.Add(assignment);await db.SaveChangesAsync();Log(new(admin,AppRoles.Admin),"EnterpriseAssigned","ThesisEnterpriseAssignment",assignment.AssignmentId,new{f.GroupMemberId,f.CompanyId,f.EmployerUserId,f.Reference,Previous=old.Select(a=>a.AssignmentId).ToArray()});await Notify(s,"Phân công doanh nghiệp đánh giá đồ án","Nhà trường đã xác nhận phân công riêng cho học phần đồ án; không dùng phiếu thực tập.");NotificationWriter.Add(db,Now,[f.EmployerUserId],"Có phân công đánh giá đồ án","Nhà trường xác nhận riêng quyền đánh giá đồ án cho sinh viên trong phạm vi được giao.","/Employer/Defense/Group/"+m.GroupId);await db.SaveChangesAsync();await tx.CommitAsync();return m.GroupId;
    }
}

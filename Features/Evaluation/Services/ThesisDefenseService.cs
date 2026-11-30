using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using EvaluationEntity=DoAnTotNghiep.Models.Entities.Evaluation;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed record CouncilResultReceipt(int ScheduleId,int StudentId,int Confirmer,decimal Score,string Snapshot,string Reference,string Reason,string Minutes,IReadOnlyList<int> Cards);
public sealed record ConfirmedCouncilResult(long LogId,DateTime At,CouncilResultReceipt Receipt);
internal sealed record DefenseState(ThesisGroup Group,ThesisDefenseSchedule? Schedule,ThesisEnterpriseAssignment[] Enterprises,ExecutionRow? Progress,string? Reason,string Version)
{public bool Eligible=>Reason==null;public string CoreVersion {get;init;}="";}

public sealed partial class ThesisDefenseService(DoAnDbContext db,TimeProvider clock,ExecutionProgressService progress,RoundGradingPolicyService policies,PrivateInternshipFiles files)
{
    internal const string CouncilEntity="GV07.CouncilResult";
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private void Enabled()=>GradingRules.Require(db.Stage3Enabled,"Cần schema GV-07 đã kiểm chứng.",409);
    private async Task Authorize(GradingActor a,params string[] roles){Enabled();await GradingRules.AuthorizeAsync(db,a,roles);}
    private Task Admin(int id)=>Authorize(new(id,AppRoles.Admin),AppRoles.Admin);
    private void Log(GradingActor a,string action,string entity,int id,object detail)=>GradingRules.Log(db,clock,a,"GV07."+action,entity,id,JsonSerializer.Serialize(detail));
    private static string Version(DefenseCouncil c)=>ManagementSupport.Version(new{c.CouncilId,c.ThesisRoundId,c.CouncilName,c.Status,c.ConflictRule,c.SourceReference,Row=Convert.ToHexString(c.RowVersion),Members=c.Members.OrderBy(m=>m.MemberId).Select(m=>new{m.MemberId,m.LecturerId,m.RoleLabel,m.IsActive,m.RequiredToScore,m.CanConfirm,Row=Convert.ToHexString(m.RowVersion)})});
    private static string Version(ThesisDefenseSchedule s)=>ManagementSupport.Version(new{s.ScheduleId,s.CouncilId,s.ThesisRoundId,s.GroupId,s.StartUtc,s.EndUtc,s.RoomCode,s.Location,s.Status,s.PublishedAt,Row=Convert.ToHexString(s.RowVersion)});
    private async Task<bool> CouncilFrozen(int id)=>await db.ThesisDefenseSchedules.AnyAsync(s=>s.CouncilId==id&&s.Status!="Cancelled");
    private Task<DefenseChoice[]> Rounds()=>db.ThesisRounds.AsNoTracking().OrderByDescending(r=>r.ThesisRoundId).Select(r=>new DefenseChoice(r.ThesisRoundId,r.RoundName)).ToArrayAsync();
    internal async Task<DefenseState> StateAsync(int group)
    {
        Enabled();
        var g=await db.ThesisGroups.AsNoTracking().Include(g=>g.ThesisRound).Include(g=>g.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation)
            .Include(g=>g.ThesisGroupMembers).ThenInclude(m=>m.Student).ThenInclude(s=>s.StudentNavigation)
            .Include(g=>g.ThesisGroupMembers).ThenInclude(m=>m.Student).ThenInclude(s=>s.Class)
            .Include(g=>g.ThesisRegistrations).ThenInclude(r=>r.ThesisTopic).SingleOrDefaultAsync(g=>g.GroupId==group);
        GradingRules.Require(g!=null,"Không tìm thấy nhóm đồ án.",404);
        var schedule=await db.ThesisDefenseSchedules.AsNoTracking().Include(s=>s.Council).ThenInclude(c=>c.Members).ThenInclude(m=>m.Lecturer).ThenInclude(l=>l.LecturerNavigation)
            .SingleOrDefaultAsync(s=>s.GroupId==group&&s.Status!="Cancelled");
        var enterprises=await db.ThesisEnterpriseAssignments.AsNoTracking().Include(a=>a.StudentMember).Include(a=>a.Company).Include(a=>a.Employer).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role)
            .Where(a=>a.StudentMember.GroupId==group&&a.Status=="Active").OrderBy(a=>a.AssignmentId).ToArrayAsync();
        ExecutionRow? execution=null;string? reason=null;
        var member=g!.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").OrderBy(m=>m.StudentId).FirstOrDefault();
        if(member==null)reason="Nhóm chưa có thành viên hoạt động.";
        else try{execution=await progress.DetailsAsync("Thesis",group,member.StudentId,AppRoles.Student);if(!execution.Appraised)reason=execution.Ready?"Cần thẩm định GV-05 hiện hành.":execution.Reason;}
        catch(InternshipRuleException e){reason=e.Message;}
        if(g.ThesisRound.Status is not ("InProgress" or "Defense"))reason??="Đợt chưa thực hiện/bảo vệ hoặc đã đóng.";
        if(g.SupervisorLecturerId==null||g.SupervisorLecturer?.LecturerNavigation.IsActive!=true)reason??="Thiếu GVHD chính thức đang hoạt động.";
        if(g.ThesisRegistrations.Count(r=>r.Status=="Approved"&&r.ThesisRoundId==g.ThesisRoundId)!=1)reason??="Cần một đề tài được duyệt đúng đợt.";
        var core=ManagementSupport.Version(new{g.GroupId,g.ThesisRoundId,g.Status,g.SupervisorLecturerId,Members=g.ThesisGroupMembers.OrderBy(m=>m.StudentId).Select(m=>new{m.GroupMemberId,m.StudentId,m.MemberStatus,m.MemberRole}),Appraisal=execution?.Version,
            Schedule=schedule==null?null:Version(schedule),Council=schedule==null?null:Version(schedule.Council)});
        var version=ManagementSupport.Version(new{Core=core,Assignments=enterprises.Select(AssignmentVersion)});
        return new(g,schedule,enterprises,execution,reason,version){CoreVersion=core};
    }
    internal static bool Assigned(DefenseState s,ThesisEnterpriseAssignment a)=>a.Status=="Active"&&a.StudentMember.MemberStatus=="Active"&&a.Company.EmployerUserId==a.EmployerUserId&&a.Company.VerificationStatus=="Approved"&&a.Employer.IsActive&&a.Employer.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer);
    internal static bool MemberOf(DefenseState s,int student)=>s.Group.ThesisGroupMembers.Any(m=>m.StudentId==student&&m.MemberStatus=="Active");
    private static string AssignmentVersion(ThesisEnterpriseAssignment a)=>ManagementSupport.Version(new{a.AssignmentId,a.GroupMemberId,a.CompanyId,a.EmployerUserId,a.Status,a.SourceReference,Row=Convert.ToHexString(a.RowVersion),CompanyEmployer=a.Company.EmployerUserId,a.Company.VerificationStatus,Active=a.Employer.IsActive});
    internal static string StudentVersion(DefenseState s,int student)=>ManagementSupport.Version(new{s.CoreVersion,Assignments=s.Enterprises.Where(a=>a.StudentMember.StudentId==student).Select(AssignmentVersion)});
    private static bool CouncilMember(DefenseState s,int lecturer)=>s.Schedule?.Council.Members.Any(m=>m.LecturerId==lecturer&&m.IsActive&&m.Lecturer.LecturerNavigation.IsActive)==true;
    internal async Task<DefenseState> ScopedAsync(int group,GradingActor actor)
    {
        await Authorize(actor,AppRoles.All);var s=await StateAsync(group);
        var allowed=actor.Role==AppRoles.Admin||actor.Role==AppRoles.Student&&MemberOf(s,actor.UserId)||actor.Role==AppRoles.Lecturer&&(s.Group.SupervisorLecturerId==actor.UserId||CouncilMember(s,actor.UserId))||actor.Role==AppRoles.Employer&&s.Enterprises.Any(a=>a.EmployerUserId==actor.UserId&&Assigned(s,a));
        GradingRules.Require(allowed,"Không tìm thấy đồ án trong phạm vi phân công.",404);return s;
    }
    internal static void RequireSchedule(DefenseState s,DateTime now,bool scoring)
    {
        GradingRules.Require(s.Eligible,s.Reason??"Chưa đủ điều kiện bảo vệ.",409);
        GradingRules.Require(s.Schedule is {Status:"Published"}&&s.Schedule.Council.Status=="Active","Cần lịch bảo vệ được công bố và hội đồng hoạt động.",409);
        if(scoring)GradingRules.Require(now>=s.Schedule!.StartUtc,"Chưa đến thời gian bảo vệ; chưa nhận phiếu chấm.",409);
    }
    internal async Task<EvaluationSubject> SubjectAsync(int group,int? student,GradingActor actor,string type)
    {
        var s=await ScopedAsync(group,actor);RequireSchedule(s,Now,true);
        GradingRules.Require(student.HasValue&&MemberOf(s,student.Value)&&student!=actor.UserId,"Phiếu GV-07 phải cho đúng từng sinh viên, không tự dùng điểm nhóm.",409);
        var p=await policies.ReadAsync("Thesis",s.Group.ThesisRoundId);GradingRules.Require(p!=null,"Admin cần xác nhận chính sách ba thành phần cho đợt mới.",409);
        var assignment=s.Enterprises.SingleOrDefault(a=>a.StudentMember.StudentId==student&&Assigned(s,a));
        var permitted=type=="ThesisSupervisor"&&actor.Role==AppRoles.Lecturer&&s.Group.SupervisorLecturerId==actor.UserId||type=="ThesisEnterprise"&&actor.Role==AppRoles.Employer&&assignment?.EmployerUserId==actor.UserId||type=="DefenseCouncil"&&actor.Role==AppRoles.Lecturer&&CouncilMember(s,actor.UserId);
        GradingRules.Require(permitted,"Bạn chưa được phân công chấm thành phần này.",403);
        var member=s.Group.ThesisGroupMembers.Single(m=>m.StudentId==student);
        return new("ThesisIndividual",group,student,member.Student.StudentNavigation.FullName+" · "+s.Group.GroupName,member.Student.StudentCode,s.Group.ThesisRound.RoundName,"Thesis",type,[],
            ManagementSupport.Version(new{Version=StudentVersion(s,student!.Value),Student=student,Type=type,Assignment=type=="ThesisEnterprise"?assignment?.AssignmentId:null}))
            {DefenseScheduleId=s.Schedule!.ScheduleId,ThesisEnterpriseAssignmentId=type=="ThesisEnterprise"?assignment!.AssignmentId:null};
    }
    internal async Task RequireUnpublished(int group,int student)
    {
        var m=await db.ThesisGroupMembers.SingleOrDefaultAsync(m=>m.GroupId==group&&m.StudentId==student);GradingRules.Require(m!=null,"Không tìm thấy sinh viên trong nhóm.",404);
        var key="Thesis:"+m!.GroupMemberId;var last=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="FinalResultPublication"&&l.EntityId==key).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
        GradingRules.Require(m.FinalIndividualScore==null&&(last==null||last.ActionType=="Result.Withdrawn.v1"),"Admin phải thu hồi công bố trước khi điều chỉnh phiếu/phân công/kết quả hội đồng.",409);
    }
    internal async Task<EvaluationEntity[]> CardsAsync(DefenseState s,int? student=null)
    {
        if(s.Schedule==null)return [];
        return await db.Evaluations.AsNoTracking().Include(e=>e.Template).ThenInclude(t=>t.RubricCriteria).Include(e=>e.EvaluatorUser).Include(e=>e.EvaluationScores)
            .Where(e=>e.DefenseScheduleId==s.Schedule.ScheduleId&&e.EvaluationTarget=="ThesisIndividual"&&(!student.HasValue||e.StudentId==student)&&!db.Evaluations.Any(n=>n.SupersedesEvaluationId==e.EvaluationId)).OrderBy(e=>e.EvaluationId).ToArrayAsync();
    }
    internal static bool ValidCard(EvaluationEntity e)
    {
        try{var rows=GradingRules.Rows(e.Template);GradingRules.ValidateCriteria(rows);return e.TotalScore is >=0 and <=10&&e.EvaluationScores.Count==rows.Count&&e.EvaluationScores.All(s=>rows.Any(c=>c.Id==s.CriteriaId&&s.Score>=0&&s.Score<=c.MaxScore&&GradingRules.Precision(s.Score)))&&GradingRules.Total(rows,e.EvaluationScores.Select(s=>new EvaluationScoreForm{CriteriaId=s.CriteriaId,Score=s.Score}).ToArray())==e.TotalScore;}catch(Exception ex)when(ex is GradingRuleException or ArgumentException){return false;}
    }
}

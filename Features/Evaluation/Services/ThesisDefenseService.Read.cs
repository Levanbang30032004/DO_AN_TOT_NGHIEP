using ClosedXML.Excel;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class ThesisDefenseService
{
    public async Task<DefensePage> ListAsync(GradingActor actor,int round,string? search,int page,bool all=false)
    {
        await Authorize(actor,AppRoles.All);search=ManagementSupport.Clean(search);if(search?.Length>150)search=search[..150];var q=db.ThesisGroups.AsNoTracking();
        if(actor.Role==AppRoles.Student)q=q.Where(g=>g.ThesisGroupMembers.Any(m=>m.StudentId==actor.UserId&&m.MemberStatus=="Active"));
        if(actor.Role==AppRoles.Lecturer)q=q.Where(g=>g.SupervisorLecturerId==actor.UserId||db.ThesisDefenseSchedules.Any(s=>s.GroupId==g.GroupId&&s.Status!="Cancelled"&&s.Council.Members.Any(m=>m.IsActive&&m.LecturerId==actor.UserId)));
        if(actor.Role==AppRoles.Employer)q=q.Where(g=>db.ThesisEnterpriseAssignments.Any(a=>a.StudentMember.GroupId==g.GroupId&&a.StudentMember.MemberStatus=="Active"&&a.Status=="Active"&&a.EmployerUserId==actor.UserId&&a.Company.EmployerUserId==actor.UserId&&a.Company.VerificationStatus=="Approved"));
        if(round>0)q=q.Where(g=>g.ThesisRoundId==round);if(search!=null)q=q.Where(g=>g.GroupName.Contains(search)||g.ThesisGroupMembers.Any(m=>m.Student.StudentCode.Contains(search)||m.Student.StudentNavigation.FullName.Contains(search)));
        var count=await q.CountAsync();GradingRules.Require(!all||count<=5000,"Chọn đợt/bộ lọc hẹp hơn để xuất tối đa 5.000 nhóm.");page=Math.Clamp(page,1,Math.Max(1,(count+19)/20));
        var selected=q.OrderByDescending(g=>g.GroupId);var groups=await (all?selected:selected.Skip((page-1)*20).Take(20)).Select(g=>new{g.GroupId,g.ThesisRoundId,g.GroupName,Round=g.ThesisRound.RoundName,Supervisor=g.SupervisorLecturer==null?null:g.SupervisorLecturer.LecturerNavigation.FullName}).ToArrayAsync();
        var ids=groups.Select(g=>g.GroupId).ToArray();var schedules=await db.ThesisDefenseSchedules.AsNoTracking().Where(s=>ids.Contains(s.GroupId)&&s.Status!="Cancelled"&&(actor.Role==AppRoles.Admin||s.Status=="Published")).Select(s=>new{s.GroupId,s.Council.CouncilName,s.StartUtc,s.EndUtc,s.RoomCode,s.Status}).ToDictionaryAsync(s=>s.GroupId);
        return new(actor.Role,search,round,page,count,groups.Select(g=>{schedules.TryGetValue(g.GroupId,out var s);return new DefenseRow(g.GroupId,g.ThesisRoundId,g.GroupName,g.Round,g.Supervisor,s?.CouncilName,s?.StartUtc,s?.EndUtc,s?.RoomCode,s?.Status);}).ToArray(),await Rounds());
    }
    public async Task<DefenseDetails> DetailsAsync(int group,GradingActor actor)
    {
        var s=await ScopedAsync(group,actor);var canConfirm=actor.Role==AppRoles.Lecturer&&s.Schedule?.Council.Members.Any(m=>m.IsActive&&m.LecturerId==actor.UserId&&m.CanConfirm)==true;
        var members=s.Group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active"&&(actor.Role!=AppRoles.Student||m.StudentId==actor.UserId)&&(actor.Role!=AppRoles.Employer||s.Enterprises.Any(a=>a.StudentMember.StudentId==m.StudentId&&a.EmployerUserId==actor.UserId&&Assigned(s,a)))).ToArray();
        var students=members.Select(m=>{
            var a=s.Enterprises.SingleOrDefault(a=>a.GroupMemberId==m.GroupMemberId&&Assigned(s,a));var types=new List<string>();
            if(actor.Role==AppRoles.Lecturer&&s.Group.SupervisorLecturerId==actor.UserId)types.Add("ThesisSupervisor");if(actor.Role==AppRoles.Lecturer&&CouncilMember(s,actor.UserId))types.Add("DefenseCouncil");if(actor.Role==AppRoles.Employer&&a?.EmployerUserId==actor.UserId)types.Add("ThesisEnterprise");
            return new DefenseStudent(m.GroupMemberId,m.StudentId,m.Student.StudentCode,m.Student.StudentNavigation.FullName,m.Student.Class.ClassName,a?.Company.CompanyName,a?.AssignmentId,types);
        }).ToArray();
        for(var i=0;i<students.Length;i++)students[i]=students[i] with{CouncilConfirmed=await CouncilResultAsync(s,students[i].StudentId)!=null};
        var visibleIds=members.Select(m=>m.StudentId).ToArray();var cards=await CardsAsync(s);var cardRows=cards.Where(e=>visibleIds.Contains(e.StudentId!.Value)).Select(e=>new DefenseCard(e.EvaluationId,e.StudentId!.Value,e.Template.EvaluatorType,e.EvaluatorUserId,e.EvaluatorUser.FullName,
            actor.Role==AppRoles.Admin||e.EvaluatorUserId==actor.UserId||canConfirm&&e.Template.EvaluatorType=="DefenseCouncil"?(decimal?)e.TotalScore:null,
            actor.Role==AppRoles.Admin||e.EvaluatorUserId==actor.UserId?e.GeneralComment:null,e.EvaluatorUserId==actor.UserId)).ToArray();
        var reports=await db.ThesisSubmissions.AsNoTracking().Where(r=>r.GroupId==group&&r.Status=="Approved"&&!db.ThesisSubmissions.Any(n=>n.GroupId==group&&n.MilestoneId==r.MilestoneId&&n.VersionNumber>r.VersionNumber)).OrderBy(r=>r.ThesisMilestone.OrderIndex).Select(r=>new DefenseReport(r.SubmissionId,r.ThesisMilestone.MilestoneName,r.VersionNumber,r.Status,r.SourceCodeUrl!=null)).ToArrayAsync();
        var templates=await db.RubricTemplates.AsNoTracking().Where(t=>t.ModuleType=="Thesis"&&t.IsActive&&(t.EvaluatorType=="ThesisSupervisor"||t.EvaluatorType=="ThesisEnterprise"||t.EvaluatorType=="DefenseCouncil")).OrderBy(t=>t.EvaluatorType).ThenBy(t=>t.TemplateName).Select(t=>new DefenseChoice(t.TemplateId,t.EvaluatorType+" · "+t.TemplateName)).ToArrayAsync();
        var history=Array.Empty<DefenseHistory>();if(actor.Role==AppRoles.Admin){var scheduleIds=await db.ThesisDefenseSchedules.Where(x=>x.GroupId==group).Select(x=>x.ScheduleId.ToString()).ToArrayAsync();var assignmentIds=await db.ThesisEnterpriseAssignments.Where(a=>a.StudentMember.GroupId==group).Select(a=>a.AssignmentId.ToString()).ToArrayAsync();var councilId=s.Schedule?.CouncilId.ToString();
            history=await db.AuditLogs.AsNoTracking().Where(l=>l.ActionType.StartsWith("GV07.")&&(l.EntityName=="ThesisDefenseSchedule"&&scheduleIds.Contains(l.EntityId!)||l.EntityName=="ThesisEnterpriseAssignment"&&assignmentIds.Contains(l.EntityId!)||l.EntityName=="DefenseCouncil"&&l.EntityId==councilId||l.EntityName==CouncilEntity&&l.EntityId!.StartsWith((s.Schedule==null?"none":s.Schedule.ScheduleId.ToString())+":"))).OrderByDescending(l=>l.LogId).Take(50).Select(l=>new DefenseHistory(l.CreatedAt,l.ActorUser==null?"":l.ActorUser.FullName,l.ActionType,l.DetailDescription??""){LogId=l.LogId}).ToArrayAsync();}
        var showSchedule=actor.Role==AppRoles.Admin||s.Schedule?.Status=="Published";var p=s.Schedule;
        return new(group,s.Group.ThesisRoundId,s.Group.GroupName,s.Group.ThesisRound.RoundName,s.Group.ThesisRegistrations.SingleOrDefault(r=>r.Status=="Approved")?.ThesisTopic.Title??"Chưa có đề tài chính thức",s.Group.SupervisorLecturer?.LecturerNavigation.FullName,s.Eligible,s.Reason??"Có học phần, GVHD, đề tài, báo cáo và thẩm định hiện hành.",s.Version,
            showSchedule?p?.ScheduleId:null,showSchedule?p?.CouncilId:null,showSchedule?p?.Council.CouncilName:null,showSchedule?p?.Status:null,showSchedule?p?.StartUtc:null,showSchedule?p?.EndUtc:null,showSchedule?p?.RoomCode:null,showSchedule?p?.Location:null,students,cardRows,reports,history,canConfirm,templates){ScheduleVersion=showSchedule&&p!=null?Version(p):null};
    }
    public async Task<byte[]> ScheduleExportAsync(GradingActor actor,int round,string? search)
    {
        var page=await ListAsync(actor,round,search,1,true);using var book=new XLWorkbook();var sh=book.AddWorksheet("LichBaoVe");var heads=new[]{"Nhóm","Đợt","GVHD","Hội đồng","Bắt đầu UTC+7","Kết thúc UTC+7","Phòng","Trạng thái"};for(var col=0;col<heads.Length;col++)sh.Cell(1,col+1).Value=heads[col];
        for(var i=0;i<page.Rows.Count;i++){var r=page.Rows[i];var vals=new[]{r.Group,r.Round,r.Supervisor??"",r.Council??"",r.StartUtc?.AddHours(7).ToString("dd/MM/yyyy HH:mm")??"",r.EndUtc?.AddHours(7).ToString("dd/MM/yyyy HH:mm")??"",r.Room??"",r.Status??"Chưa công bố"};for(var j=0;j<vals.Length;j++){sh.Cell(i+2,j+1).Value=vals[j];sh.Cell(i+2,j+1).Style.IncludeQuotePrefix=true;}}
        sh.Columns().Width=28;using var bytes=new MemoryStream();book.SaveAs(bytes);return bytes.ToArray();
    }
}

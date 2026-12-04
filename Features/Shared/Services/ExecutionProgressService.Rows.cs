using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed partial class ExecutionProgressService
{
    private async Task InternshipRows(CourseEnrollment[] es,int actor,string role,ExecutionFilter f,List<ExecutionRow> rows)
    {
        if(es.Length==0)return;
        var rounds=await db.InternshipRounds.AsNoTracking().Where(r=>es.Select(e=>e.InternshipRoundId).Contains(r.InternshipRoundId)).ToDictionaryAsync(r=>r.InternshipRoundId);
        var students=es.Select(e=>e.StudentId).ToArray();var roundIds=rounds.Keys.ToArray();
        var ps=await db.InternshipPlacements.AsNoTracking().Where(p=>students.Contains(p.StudentId)&&roundIds.Contains(p.InternshipRoundId)&&p.Status!="Dropped")
            .Include(p=>p.Company).Include(p=>p.AllocationPosition).Include(p=>p.Application).ThenInclude(a=>a!.Position).ToArrayAsync();
        var ids=ps.Select(p=>p.PlacementId).ToArray();
        var receipts=await AppraisalReceipts("Internship",ids);
        var diaries=await db.InternshipDiaries.AsNoTracking().Where(d=>ids.Contains(d.PlacementId)).ToArrayAsync();
        var reports=await db.InternshipReports.AsNoTracking().Where(r=>ids.Contains(r.PlacementId)).Include(r=>r.SubmissionFeedbacks).ToArrayAsync();
        var today=DateOnly.FromDateTime(InternshipSupport.Local(Now));
        foreach(var e in es){
            var r=rounds[e.InternshipRoundId!.Value];var p=ps.SingleOrDefault(p=>p.StudentId==e.StudentId&&p.InternshipRoundId==r.InternshipRoundId);
            if(f.CompanyId.HasValue&&p?.CompanyId!=f.CompanyId)continue;
            var d=diaries.Where(d=>d.PlacementId==p?.PlacementId).OrderBy(d=>d.WeekNumber).ToArray();
            var latest=reports.Where(x=>x.PlacementId==p?.PlacementId).GroupBy(x=>x.ReportType).Select(g=>g.MaxBy(x=>x.VersionNumber)!).ToArray();
            var weeks=(r.InternshipEnd.DayNumber-r.InternshipStart.DayNumber)/7+1;var tasks=new List<ExecutionTask>();var missing=0;var overdue=0;
            for(var week=1;week<=weeks;week++){
                var start=r.InternshipStart.AddDays((week-1)*7);var end=DateOnly.FromDayNumber(Math.Min(start.DayNumber+6,r.InternshipEnd.DayNumber));var entry=d.SingleOrDefault(x=>x.WeekNumber==week);
                if(entry==null)missing++;if(entry==null&&end<today)overdue++;
                tasks.Add(new("Nhật ký tuần "+week,end.ToDateTime(TimeOnly.MaxValue).AddHours(-7),entry==null?(end<today?"Overdue":"NotStarted"):entry.EnterpriseRevisionRequired||entry.LecturerRevisionRequired?"NeedsRevision":entry.IsConfirmedByEnterprise?"Appraised":"Waiting",entry==null?"Chưa nộp":entry.IsConfirmedByEnterprise?"Doanh nghiệp đã xác nhận":"Chờ doanh nghiệp xác nhận"));
            }
            foreach(var type in new[]{"Outline","Midterm","Final"}){
                var report=latest.SingleOrDefault(x=>x.ReportType==type);if(report==null&&today>r.InternshipEnd)overdue++;
                tasks.Add(new(InternshipText.Status(type),r.InternshipEnd.ToDateTime(TimeOnly.MaxValue).AddHours(-7),report?.Status=="Approved"?"Approved":report?.Status=="RevisionRequired"?"NeedsRevision":report!=null?"Waiting":today>r.InternshipEnd?"Overdue":"NotStarted",report==null?"Chưa nộp":$"Phiên bản {report.VersionNumber}"));
            }
            var assessment=CourseEnrollmentEligibility.Assess(e.Student,"Internship",r.InternshipRoundId,r.DepartmentId,enrollmentSource,clock);
            var formal=assessment.CanRegister&&e.SupervisorLecturerId!=null&&p?.SupervisorLecturerId==e.SupervisorLecturerId;
            var accepted=p is {Status:"Active" or "Completed"}&&(p.PlacementSource!="School"||p.EmployerDecision=="Accepted");
            var ready=formal&&accepted&&d.Length==weeks&&d.All(x=>x.IsConfirmedByEnterprise&&!x.EnterpriseRevisionRequired&&!x.LecturerRevisionRequired)&&latest.Count(x=>x.Status=="Approved")==3;
            var revisions=d.Count(x=>x.EnterpriseRevisionRequired||x.LecturerRevisionRequired)+latest.Count(x=>x.Status=="RevisionRequired");
            var waiting=latest.Count(x=>x.Status=="Submitted")+d.Count(x=>!x.IsConfirmedByEnterprise&&!x.EnterpriseRevisionRequired&&!x.LecturerRevisionRequired);
            var reason=!assessment.CanRegister?assessment.Reason:!formal?"Chờ GVHD chính thức khớp GV-03.":!accepted?"Chờ phân bổ và doanh nghiệp tiếp nhận hợp lệ.":ready?"Đủ nhật ký được xác nhận và ba loại báo cáo hiện hành đã duyệt; GVHD đối chiếu trước thẩm định.":"Cần hoàn thành nhật ký và các báo cáo theo kế hoạch của đợt.";
            var state=p==null||!accepted||today<r.InternshipStart||d.Length+latest.Length==0?"NotStarted":"InProgress";
            var row=new ExecutionRow("Internship",p?.PlacementId??0,r.InternshipRoundId,r.RoundName,[e.StudentId],e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.SupervisorLecturer?.LecturerNavigation.FullName,p?.Company?.CompanyName??p?.ExternalCompanyName,p?.AllocationPosition?.Title??p?.Application?.Position.Title,r.InternshipStart,r.InternshipEnd,state,missing,waiting,revisions,overdue,ready,false,reason,"",p==null?null:$"/{role}/Internships/Placement/{p.PlacementId}",tasks);
            // Appraisal binds execution content. Publishing/withdrawing FinalScore
            // changes SQL rowversion, but does not change that content. Keep the
            // optimistic rowversion checks on placement edit forms separately.
            var placementContent=p==null?null:ManagementSupport.Version(new{
                p.PlacementId,p.InternshipRoundId,p.StudentId,p.CompanyId,p.ApplicationId,
                p.Status,p.SupervisorLecturerId,p.PositionId,p.CourseEnrollmentId,
                p.PlacementSource,p.AllocatedByUserId,p.AllocatedAt,p.AllocationReason,
                p.EmployerDecision,p.EmployerDecisionByUserId,p.EmployerDecisionAt,p.EmployerDecisionReason,
                p.ExternalCompanyName,p.ExternalCompanyAddress,p.EnterpriseSupervisorName,
                p.EnterpriseSupervisorEmail,p.EnterpriseSupervisorPhone,p.AcceptanceLetterUrl,p.InternshipPlanUrl});
            rows.Add(await Finish(row,new{e.EnrollmentId,e.SupervisorLecturerId,Enrollment=Convert.ToHexString(e.RowVersion),assessment.CanRegister,Active=e.Student.StudentNavigation.IsActive,Placement=placementContent,r.InternshipStart,r.InternshipEnd,r.Status,Diaries=d.Select(x=>InternshipSupport.Version(x)),Reports=latest.OrderBy(x=>x.ReportType).Select(x=>new{x.ReportId,x.VersionNumber,x.Status,x.FileUrl,Feedback=x.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>f.FeedbackId)})},receipts));
        }
    }
    private async Task ThesisRows(CourseEnrollment[] es,int actor,string role,List<ExecutionRow> rows)
    {
        if(es.Length==0)return;
        var students=es.Select(e=>e.StudentId).ToArray();var roundIds=es.Select(e=>e.ThesisRoundId!.Value).Distinct().ToArray();
        var roundLookup=await db.ThesisRounds.AsNoTracking().Where(r=>roundIds.Contains(r.ThesisRoundId)).ToDictionaryAsync(r=>r.ThesisRoundId);
        var q=ThesisGroupRules.Query(db).AsNoTracking().Where(g=>roundIds.Contains(g.ThesisRoundId)&&g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active"&&students.Contains(m.StudentId)));
        if(role==AppRoles.Lecturer)q=q.Where(g=>g.SupervisorLecturerId==actor);
        if(role==AppRoles.Student)q=q.Where(g=>g.ThesisGroupMembers.Any(m=>m.StudentId==actor&&m.MemberStatus=="Active"));
        var groups=await q.Include(g=>g.ThesisRegistrations).Include(g=>g.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).ToArrayAsync();
        var ids=groups.Select(g=>g.GroupId).ToArray();
        var receipts=await AppraisalReceipts("Thesis",ids);
        var allEnrollments=await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId!=null&&roundIds.Contains(e.ThesisRoundId.Value)&&e.RegistrationStatus=="Enrolled").ToArrayAsync();
        var milestones=await db.ThesisMilestones.AsNoTracking().Where(m=>roundIds.Contains(m.ThesisRoundId)).OrderBy(m=>m.OrderIndex).ToArrayAsync();
        var reports=await db.ThesisSubmissions.AsNoTracking().Where(s=>ids.Contains(s.GroupId)).Include(s=>s.SubmissionFeedbacks).ToArrayAsync();
        var seen=new HashSet<int>();
        foreach(var e in es){
            var g=groups.SingleOrDefault(g=>g.ThesisRoundId==e.ThesisRoundId&&g.ThesisGroupMembers.Any(m=>m.StudentId==e.StudentId&&m.MemberStatus=="Active"));
            if(g==null){var round=roundLookup[e.ThesisRoundId!.Value];
                rows.Add(new("Thesis",0,round.ThesisRoundId,round.RoundName,[e.StudentId],e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.SupervisorLecturer?.LecturerNavigation.FullName,null,null,null,null,"NotStarted",0,0,0,0,false,false,"Chưa có nhóm đề tài được phân công chính thức; cùng GVHD không có nghĩa là cùng nhóm.","",null,[]));continue;}
            if(!seen.Add(g.GroupId))continue;
            var members=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").ToArray();var latest=reports.Where(s=>s.GroupId==g.GroupId).GroupBy(s=>s.MilestoneId).Select(x=>x.MaxBy(s=>s.VersionNumber)!).ToArray();
            var plan=milestones.Where(m=>m.ThesisRoundId==g.ThesisRoundId).ToArray();var tasks=new List<ExecutionTask>();var overdue=0;
            foreach(var m in plan){var s=latest.SingleOrDefault(s=>s.MilestoneId==m.MilestoneId);if(s==null&&Now>m.DueDate)overdue++;
                tasks.Add(new(m.MilestoneName,m.DueDate,s?.Status=="Approved"?"Appraised":s?.Status=="NeedsRevision"?"NeedsRevision":s!=null?"Waiting":Now>m.DueDate?"Overdue":"NotStarted",s==null?m.Description??"Chưa nộp":$"Phiên bản {s.VersionNumber}"));}
            var formal=members.Length>0&&members.Count(m=>m.MemberRole=="Leader")==1&&g.SupervisorLecturerId!=null&&g.SupervisorLecturer?.LecturerNavigation.IsActive==true&&members.All(m=>
                allEnrollments.Any(x=>x.StudentId==m.StudentId&&x.ThesisRoundId==g.ThesisRoundId&&x.SupervisorLecturerId==g.SupervisorLecturerId)&&CourseEnrollmentEligibility.Assess(m.Student,"Thesis",g.ThesisRoundId,g.ThesisRound.DepartmentId,enrollmentSource,clock).CanRegister);
            var assigned=g.Status is "Registered" or "InProgress" or "DefenseAllowed" or "Completed"&&g.ThesisRegistrations.Count(x=>x.Status=="Approved")==1;
            var ready=formal&&assigned&&plan.Length>0&&plan.All(m=>latest.Any(s=>s.MilestoneId==m.MilestoneId&&s.Status=="Approved"));
            var row=new ExecutionRow("Thesis",g.GroupId,g.ThesisRoundId,g.ThesisRound.RoundName,members.Select(m=>m.StudentId).ToArray(),string.Join(", ",members.Select(m=>m.Student.StudentCode)),g.GroupName+" · "+string.Join(", ",members.Select(m=>m.Student.StudentNavigation.FullName)),string.Join(", ",members.Select(m=>m.Student.Class.ClassName).Distinct()),g.SupervisorLecturer?.LecturerNavigation.FullName,null,null,null,null,latest.Length==0?"NotStarted":"InProgress",0,latest.Count(s=>s.Status=="Submitted"),latest.Count(s=>s.Status=="NeedsRevision"),overdue,ready,false,!formal?"Cần enrollment và GVHD chính thức cho toàn bộ thành viên hoạt động.":!assigned?"Chưa có đề tài/phân công hợp lệ.":plan.Length==0?"Admin chưa cấu hình mốc tiến độ; không tự coi hoàn thành.":ready?"Các mốc hiện hành đã được GVHD duyệt; chờ thẩm định nội dung.":"Đại diện nộp báo cáo chung, các thành viên cùng theo dõi.","",$"/{role}/Thesis/Reports/{g.GroupId}",tasks);
            if(role==AppRoles.Admin)row=row with{WorkUrl=$"/Admin/ThesisWorkflow/Reports/{g.GroupId}"};
            rows.Add(await Finish(row,new{g.GroupId,g.Status,g.SupervisorLecturerId,RoundStatus=g.ThesisRound.Status,formal,assigned,Members=members.OrderBy(m=>m.StudentId).Select(m=>new{m.StudentId,m.MemberRole,m.MemberStatus,m.Student.Gpa,Active=m.Student.StudentNavigation.IsActive}),Enrollments=allEnrollments.Where(x=>x.ThesisRoundId==g.ThesisRoundId&&members.Any(m=>m.StudentId==x.StudentId)).OrderBy(x=>x.EnrollmentId).Select(x=>Convert.ToHexString(x.RowVersion)),Plan=plan.Select(m=>new{m.MilestoneId,m.DueDate,m.OrderIndex,m.Description,m.MilestoneName}),Reports=latest.OrderBy(s=>s.MilestoneId).Select(s=>new{s.SubmissionId,s.VersionNumber,s.Status,s.ReportFileUrl,s.SourceCodeUrl,Feedback=s.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>f.FeedbackId)})},receipts));
        }
    }
}

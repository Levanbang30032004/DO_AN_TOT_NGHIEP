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
        var external = db.SelfFoundTrialEnabled
            ? await db.SelfFoundInternshipRequests.AsNoTracking().Where(r => r.Status == "Approved" && r.PlacementId != null && ids.Contains(r.PlacementId.Value))
                .Select(r => new { r.PlacementId, r.Position }).ToDictionaryAsync(r => r.PlacementId!.Value, r => r.Position)
            : [];
        var offline = db.SelfFoundTrialEnabled
            ? await (from request in db.SelfFoundInternshipRequests.AsNoTracking()
                     join entry in db.SelfFoundInternshipEvents.AsNoTracking() on request.Id equals entry.RequestId
                     where request.Status == "Approved" && request.PlacementId != null &&
                         ids.Contains(request.PlacementId.Value) && entry.Kind == "DiaryVerified" && entry.Snapshot != null
                     select new { Placement = request.PlacementId, entry.Id, entry.Snapshot }).ToArrayAsync()
            : [];
        var receipts=await AppraisalReceipts("Internship",ids);
        var diaries=await db.InternshipDiaries.AsNoTracking().Where(d=>ids.Contains(d.PlacementId)).ToArrayAsync();
        var reports=await db.InternshipReports.AsNoTracking().Where(r=>ids.Contains(r.PlacementId)).Include(r=>r.SubmissionFeedbacks).ThenInclude(f=>f.AuthorUser).ToArrayAsync();
        var today=DateOnly.FromDateTime(InternshipSupport.Local(Now));
        foreach(var e in es){
            var r=rounds[e.InternshipRoundId!.Value];var p=ps.SingleOrDefault(p=>p.StudentId==e.StudentId&&p.InternshipRoundId==r.InternshipRoundId);
            if(f.CompanyId.HasValue&&p?.CompanyId!=f.CompanyId)continue;
            var d=diaries.Where(d=>d.PlacementId==p?.PlacementId).OrderBy(d=>d.WeekNumber).ToArray();
            var verified = offline.Where(v => v.Placement == p?.PlacementId).Select(v => (v.Id, Data:
                System.Text.Json.JsonSerializer.Deserialize<SelfFoundInternshipService.DiaryVerification>(v.Snapshot!))).ToArray();
            bool Confirmed(InternshipDiary diary) => diary.IsConfirmedByEnterprise ||
                verified.Any(v => v.Data?.DiaryId == diary.DiaryId && v.Data.DiaryVersion == InternshipSupport.Version(diary));
            var latest=reports.Where(x=>x.PlacementId==p?.PlacementId).GroupBy(x=>x.ReportType).Select(g=>g.MaxBy(x=>x.VersionNumber)!).ToArray();
            var calendar=InternshipCalendar.Weeks(r.InternshipStart,r.InternshipEnd);var weeks=calendar.Count;var tasks=new List<ExecutionTask>();var missing=0;var overdue=0;
            var accepted=p!=null&&InternshipCalendar.Accepted(p.Status,p.PlacementSource,p.EmployerDecision);
            var working=p?.Status=="Active"&&r.Status is "Open" or "InProgress"&&today>=r.InternshipStart;
            var canSubmit=working&&today<=r.InternshipEnd;
            var workRoot=role==AppRoles.Admin?"/Admin/InternshipRounds":$"/{role}/Internships";
            var workUrl=p==null?null:$"{workRoot}/Placement/{p.PlacementId}";
            foreach(var period in calendar){
                var entry=d.SingleOrDefault(x=>x.WeekNumber==period.Number);
                if(entry==null)missing++;
                var revision=entry?.EnterpriseRevisionRequired==true||entry?.LecturerRevisionRequired==true;
                tasks.Add(new("Nhật ký tuần "+period.Number,null,entry==null?(period.Start>today?"Future":period.Contains(today)?"Current":"NotSubmitted"):revision?"NeedsRevision":Confirmed(entry)?"Confirmed":"Waiting",entry==null?"Kỳ ghi nhật ký; chưa có hạn nộp riêng từng tuần.":Confirmed(entry)&&!revision?(entry.IsConfirmedByEnterprise?"Doanh nghiệp đã xác nhận nội dung.":"GVHD đã đối chiếu minh chứng doanh nghiệp xác nhận."):"Đã nộp; theo dõi phản hồi và minh chứng xác nhận."){
                    Kind="Diary",Start=period.Start,End=period.End,Current=period.Contains(today),
                    Url=role==AppRoles.Student&&accepted&&working&&(entry==null?canSubmit&&period.Start<=today:revision||canSubmit&&!entry.IsConfirmedByEnterprise)?entry==null?$"/Student/Internships/Diary/{p!.PlacementId}?week={period.Number}":$"/Student/Internships/EditDiary/{entry.DiaryId}":entry!=null?workUrl+"#diary-"+entry.DiaryId:null,
                    Action=role==AppRoles.Student&&entry==null?"Ghi nhật ký tuần này":role==AppRoles.Student&&(revision||entry?.IsConfirmedByEnterprise==false)?"Xem / bổ sung nhật ký":"Xem nhật ký và phản hồi",
                    HistoryUrl=entry==null?null:$"/{role}/Progress/Diary/{entry.DiaryId}/History",EvidenceUrl=entry?.EvidenceFileUrl==null?null:$"/InternshipFiles/DiaryEvidence/{entry.DiaryId}",
                    Feedback=entry==null?null:string.Join("\n",new[]{entry.EnterpriseComment==null?null:"Doanh nghiệp: "+entry.EnterpriseComment,entry.LecturerFeedback==null?null:"GVHD: "+entry.LecturerFeedback}.Where(x=>x!=null))});
            }
            foreach(var type in new[]{"Outline","Midterm","Final"}){
                var report=latest.SingleOrDefault(x=>x.ReportType==type);if(report==null&&today>r.InternshipEnd)overdue++;
                tasks.Add(new(InternshipText.Status(type),r.InternshipEnd.ToDateTime(TimeOnly.MaxValue).AddHours(-7),report?.Status=="Approved"?"Approved":report?.Status=="RevisionRequired"?"NeedsRevision":report!=null?"Waiting":today>r.InternshipEnd?"Overdue":today<r.InternshipStart?"Future":"NotSubmitted",report==null?"Nộp mới trong thời gian thực tập; chưa cấu hình hạn riêng cho loại báo cáo này.":$"Phiên bản hiện hành v{report.VersionNumber}; giữ toàn bộ phiên bản trước."){
                    Kind="Report",Url=role==AppRoles.Student&&accepted&&working&&(report?.Status=="RevisionRequired"||canSubmit&&report?.Status!="Approved")?$"/Student/Internships/Report/{p!.PlacementId}?type={type}":report!=null?workUrl+"#report-"+report.ReportId:null,
                    Action=role==AppRoles.Student&&report?.Status!="Approved"?report==null?"Nộp báo cáo PDF":"Xem / nộp phiên bản mới":"Xem báo cáo và phản hồi",
                    Versions=reports.Where(x=>x.PlacementId==p?.PlacementId&&x.ReportType==type).OrderByDescending(x=>x.VersionNumber).Select(x=>new ExecutionVersion(x.VersionNumber,x.Status,x.SubmittedAt,$"/InternshipFiles/report/{x.ReportId}",null,x.StudentNote,x.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>new ExecutionFeedback(f.AuthorUser.FullName,f.FeedbackContent,f.RequireRevision,f.CreatedAt)).ToArray())).ToArray()});
            }
            var assessment=CourseEnrollmentEligibility.Assess(e.Student,"Internship",r.InternshipRoundId,r.DepartmentId,enrollmentSource,clock);
            var formal=assessment.CanRegister&&e.SupervisorLecturerId!=null&&p?.SupervisorLecturerId==e.SupervisorLecturerId;
            var ready=formal&&accepted&&d.Length==weeks&&d.All(x=>Confirmed(x)&&!x.EnterpriseRevisionRequired&&!x.LecturerRevisionRequired)&&latest.Count(x=>x.Status=="Approved")==3;
            var revisions=d.Count(x=>x.EnterpriseRevisionRequired||x.LecturerRevisionRequired)+latest.Count(x=>x.Status=="RevisionRequired");
            var waiting=latest.Count(x=>x.Status=="Submitted")+d.Count(x=>!Confirmed(x)&&!x.EnterpriseRevisionRequired&&!x.LecturerRevisionRequired);
            var reason=!assessment.CanRegister?assessment.Reason:!formal?"Chờ GVHD chính thức khớp GV-03.":!accepted?"Chờ phân bổ và doanh nghiệp tiếp nhận hợp lệ.":ready?"Đủ nhật ký được xác nhận và ba loại báo cáo hiện hành đã duyệt; GVHD đối chiếu trước thẩm định.":"Cần hoàn thành nhật ký và các báo cáo theo kế hoạch của đợt.";
            var state=p==null||!accepted||today<r.InternshipStart||d.Length+latest.Length==0?"NotStarted":"InProgress";
            var title = external.TryGetValue(p?.PlacementId ?? 0, out var position) ? "Tự tìm · " + position : p?.AllocationPosition?.Title ?? p?.Application?.Position.Title;
            var row=new ExecutionRow("Internship",p?.PlacementId??0,r.InternshipRoundId,r.RoundName,[e.StudentId],e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.SupervisorLecturer?.LecturerNavigation.FullName,p?.Company?.CompanyName??p?.ExternalCompanyName,title,r.InternshipStart,r.InternshipEnd,state,missing,waiting,revisions,overdue,ready,false,reason,"",accepted&&formal?workUrl:null,accepted&&formal?tasks:[]){
                TotalUnits=weeks,SubmittedUnits=d.Length,ConfirmedUnits=d.Count(x=>Confirmed(x)&&!x.EnterpriseRevisionRequired&&!x.LecturerRevisionRequired),ReportTotal=3,ReportsSubmitted=latest.Length,ReportsApproved=latest.Count(x=>x.Status=="Approved"),
                CurrentWeek=calendar.SingleOrDefault(x=>x.Contains(today))?.Number,DaysRemaining=Math.Max(0,r.InternshipEnd.DayNumber-today.DayNumber),CanExecute=formal&&accepted,
                EnterpriseGuide=string.Join(" · ",new[]{p?.EnterpriseSupervisorName,p?.EnterpriseSupervisorEmail,p?.EnterpriseSupervisorPhone}.Where(x=>!string.IsNullOrWhiteSpace(x))),
                Contact=e.SupervisorLecturer?.LecturerNavigation.Email,CalendarNote="Tuần tính từ ngày bắt đầu thực tập, mỗi kỳ tối đa 7 ngày. Tuần đã qua chưa có nhật ký được ghi là chưa nộp; hệ thống chưa quy định hạn riêng từng tuần."};
            // No execution obligation is opened before formal supervision and
            // valid reception. A passed round end must not manufacture arrears.
            if(!formal||!accepted)row=row with{Overdue=0,Waiting=0,Revisions=0,MissingDiaries=0};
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
            var snapshot = new{e.EnrollmentId,e.SupervisorLecturerId,Enrollment=Convert.ToHexString(e.RowVersion),assessment.CanRegister,Active=e.Student.StudentNavigation.IsActive,Placement=placementContent,r.InternshipStart,r.InternshipEnd,r.Status,Diaries=d.Select(x=>InternshipSupport.Version(x)),Reports=latest.OrderBy(x=>x.ReportType).Select(x=>new{x.ReportId,x.VersionNumber,x.Status,x.FileUrl,Feedback=x.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>f.FeedbackId)})};
            rows.Add(await Finish(row, verified.Length == 0 ? snapshot : new { Content = snapshot, OfflineConfirmation = verified.Select(v => v.Id).Order() }, receipts));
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
        var groups=await q.Include(g=>g.ThesisRegistrations).ThenInclude(r=>r.ThesisTopic).Include(g=>g.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).ToArrayAsync();
        var ids=groups.Select(g=>g.GroupId).ToArray();
        var receipts=await AppraisalReceipts("Thesis",ids);
        var allEnrollments=await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId!=null&&roundIds.Contains(e.ThesisRoundId.Value)&&e.RegistrationStatus=="Enrolled").ToArrayAsync();
        var milestones=await db.ThesisMilestones.AsNoTracking().Where(m=>roundIds.Contains(m.ThesisRoundId)).OrderBy(m=>m.OrderIndex).ToArrayAsync();
        var reports=await db.ThesisSubmissions.AsNoTracking().Where(s=>ids.Contains(s.GroupId)).Include(s=>s.SubmissionFeedbacks).ThenInclude(f=>f.AuthorUser).ToArrayAsync();
        var defenses=await db.ThesisDefenseSchedules.AsNoTracking().Where(s=>ids.Contains(s.GroupId)&&s.Status=="Published").Include(s=>s.Council).ToDictionaryAsync(s=>s.GroupId);
        var seen=new HashSet<int>();
        foreach(var e in es){
            var g=groups.SingleOrDefault(g=>g.ThesisRoundId==e.ThesisRoundId&&g.ThesisGroupMembers.Any(m=>m.StudentId==e.StudentId&&m.MemberStatus=="Active"));
            if(g==null){var round=roundLookup[e.ThesisRoundId!.Value];
                rows.Add(new("Thesis",0,round.ThesisRoundId,round.RoundName,[e.StudentId],e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.SupervisorLecturer?.LecturerNavigation.FullName,null,null,null,null,"NotStarted",0,0,0,0,false,false,"Chưa có nhóm đề tài được phân công chính thức; cùng GVHD không có nghĩa là cùng nhóm.","",null,[]));continue;}
            if(!seen.Add(g.GroupId))continue;
            var members=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").ToArray();var latest=reports.Where(s=>s.GroupId==g.GroupId).GroupBy(s=>s.MilestoneId).Select(x=>x.MaxBy(s=>s.VersionNumber)!).ToArray();
            var plan=milestones.Where(m=>m.ThesisRoundId==g.ThesisRoundId).ToArray();var tasks=new List<ExecutionTask>();var overdue=0;
            foreach(var m in plan){var s=latest.SingleOrDefault(s=>s.MilestoneId==m.MilestoneId);if(s==null&&Now>m.DueDate)overdue++;
                var root=role==AppRoles.Admin?"/Admin/ThesisWorkflow":"/"+role+"/Thesis";
                tasks.Add(new(m.MilestoneName,m.DueDate,s?.Status=="Approved"?"Approved":s?.Status=="NeedsRevision"?"NeedsRevision":s!=null?"Waiting":Now>m.DueDate?"Overdue":"NotSubmitted",s==null?m.Description??"Chưa nộp":$"Phiên bản hiện hành v{s.VersionNumber}"){
                    Kind="Milestone",Timing=Now<=m.DueDate?"Chưa đến hạn nộp của mốc":"Đã qua hạn mốc; bài nộp trễ vẫn được lưu khi đợt còn thực hiện/bảo vệ",IsLate=s?.SubmittedAt>m.DueDate,Url=$"{root}/Reports/{g.GroupId}?milestoneId={m.MilestoneId}",Action=role==AppRoles.Student&&(g.ThesisRound.Status is "InProgress" or "Defense")&&(g.Status is "Registered" or "InProgress" or "DefenseAllowed")&&members.Any(x=>x.StudentId==actor&&x.MemberRole=="Leader")&&s?.Status!="Approved"?"Mở mốc / nộp báo cáo chung":"Xem báo cáo và phản hồi",
                    Versions=reports.Where(x=>x.GroupId==g.GroupId&&x.MilestoneId==m.MilestoneId).OrderByDescending(x=>x.VersionNumber).Select(x=>new ExecutionVersion(x.VersionNumber,x.Status,x.SubmittedAt,$"{root}/Files/report/{x.SubmissionId}",x.SourceCodeUrl==null?null:$"{root}/Files/source/{x.SubmissionId}",x.ChangeLogNote,x.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>new ExecutionFeedback(f.AuthorUser.FullName,f.FeedbackContent,f.RequireRevision,f.CreatedAt)).ToArray())).ToArray()});}
            var formal=members.Length>0&&members.Count(m=>m.MemberRole=="Leader")==1&&g.SupervisorLecturerId!=null&&g.SupervisorLecturer?.LecturerNavigation.IsActive==true&&members.All(m=>
                allEnrollments.Any(x=>x.StudentId==m.StudentId&&x.ThesisRoundId==g.ThesisRoundId&&x.SupervisorLecturerId==g.SupervisorLecturerId)&&CourseEnrollmentEligibility.Assess(m.Student,"Thesis",g.ThesisRoundId,g.ThesisRound.DepartmentId,enrollmentSource,clock).CanRegister);
            var assigned=g.Status is "Registered" or "InProgress" or "DefenseAllowed" or "Completed"&&g.ThesisRegistrations.Count(x=>x.Status=="Approved")==1;
            var ready=formal&&assigned&&plan.Length>0&&plan.All(m=>latest.Any(s=>s.MilestoneId==m.MilestoneId&&s.Status=="Approved"));
            var row=new ExecutionRow("Thesis",g.GroupId,g.ThesisRoundId,g.ThesisRound.RoundName,members.Select(m=>m.StudentId).ToArray(),string.Join(", ",members.Select(m=>m.Student.StudentCode)),g.GroupName+" · "+string.Join(", ",members.Select(m=>m.Student.StudentNavigation.FullName)),string.Join(", ",members.Select(m=>m.Student.Class.ClassName).Distinct()),g.SupervisorLecturer?.LecturerNavigation.FullName,null,null,null,null,latest.Length==0?"NotStarted":"InProgress",0,latest.Count(s=>s.Status=="Submitted"),latest.Count(s=>s.Status=="NeedsRevision"),overdue,ready,false,!formal?"Cần enrollment và GVHD chính thức cho toàn bộ thành viên hoạt động.":!assigned?"Chưa có đề tài/phân công hợp lệ.":plan.Length==0?"Admin chưa cấu hình mốc tiến độ; không tự coi hoàn thành.":ready?"Các mốc hiện hành đã được GVHD duyệt; chờ thẩm định nội dung.":"Đại diện nộp báo cáo chung, các thành viên cùng theo dõi.","",$"/{role}/Thesis/Reports/{g.GroupId}",tasks);
            if(role==AppRoles.Admin)row=row with{WorkUrl=$"/Admin/ThesisWorkflow/Reports/{g.GroupId}"};
            defenses.TryGetValue(g.GroupId,out var defense);
            row=row with{TotalUnits=plan.Length,SubmittedUnits=latest.Length,ConfirmedUnits=latest.Count(s=>s.Status=="Approved"),CanExecute=formal&&assigned,Topic=g.ThesisRegistrations.SingleOrDefault(x=>x.Status=="Approved")?.ThesisTopic.Title,GroupType=g.GroupType=="Individual"?"Cá nhân":"Nhóm",
                Members=members.Select(m=>m.Student.StudentCode+" · "+m.Student.StudentNavigation.FullName+(m.MemberRole=="Leader"?" · Đại diện nộp bài":" · Thành viên theo dõi")).ToArray(),
                Contact=g.SupervisorLecturer?.LecturerNavigation.Email,
                CalendarNote=$"Hết đăng ký: {InternshipSupport.Local(g.ThesisRound.RegistrationEnd):dd/MM/yyyy HH:mm} (UTC+7). Ngày bảo vệ dự kiến của đợt: {g.ThesisRound.DefenseDate:dd/MM/yyyy}. Mốc tiến độ lấy từ kế hoạch đợt; các mốc hiện hành đều là nội dung cần hoàn thành. Đợt chưa có trường ngày bắt đầu/kết thúc thực hiện riêng, nên không suy diễn từ lịch đăng ký hoặc ngày bảo vệ.",
                Defense=defense==null?null:$"{defense.Council.CouncilName} · {InternshipSupport.Local(defense.StartUtc):dd/MM/yyyy HH:mm}–{InternshipSupport.Local(defense.EndUtc):HH:mm} · {defense.RoomCode} · {defense.Location}",DefenseUrl=defense==null?null:$"/{role}/Defense/Group/{g.GroupId}"};
            if(!formal||!assigned)row=row with{WorkUrl=null,Tasks=[],Overdue=0,Waiting=0,Revisions=0};
            rows.Add(await Finish(row,new{g.GroupId,g.Status,g.SupervisorLecturerId,RoundStatus=g.ThesisRound.Status,formal,assigned,Members=members.OrderBy(m=>m.StudentId).Select(m=>new{m.StudentId,m.MemberRole,m.MemberStatus,m.Student.Gpa,Active=m.Student.StudentNavigation.IsActive}),Enrollments=allEnrollments.Where(x=>x.ThesisRoundId==g.ThesisRoundId&&members.Any(m=>m.StudentId==x.StudentId)).OrderBy(x=>x.EnrollmentId).Select(x=>Convert.ToHexString(x.RowVersion)),Plan=plan.Select(m=>new{m.MilestoneId,m.DueDate,m.OrderIndex,m.Description,m.MilestoneName}),Reports=latest.OrderBy(s=>s.MilestoneId).Select(s=>new{s.SubmissionId,s.VersionNumber,s.Status,s.ReportFileUrl,s.SourceCodeUrl,Feedback=s.SubmissionFeedbacks.OrderBy(f=>f.FeedbackId).Select(f=>f.FeedbackId)})},receipts));
        }
    }
}

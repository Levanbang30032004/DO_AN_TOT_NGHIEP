using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

public sealed partial class DeadlineReminderService
{
    private async Task<int> ExecutionReminders(DateTime from,DateTime now,CancellationToken ct)
    {
        if(!db.Stage3Enabled)return 0;
        var lower=from.AddDays(1);var upper=now.AddDays(1);var count=0;
        var placements=await db.InternshipPlacements.AsNoTracking().Where(p=>p.Status=="Active"&&(p.InternshipRound.Status=="Open"||p.InternshipRound.Status=="InProgress")&&
            (p.PlacementSource!="School"||p.EmployerDecision=="Accepted")&&db.CourseEnrollments.Any(e=>e.StudentId==p.StudentId&&e.InternshipRoundId==p.InternshipRoundId&&e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId!=null&&e.SupervisorLecturerId==p.SupervisorLecturerId))
            .Include(p=>p.InternshipRound).ToArrayAsync(ct);
        var ids=placements.Select(p=>p.PlacementId).ToArray();var diaries=await db.InternshipDiaries.AsNoTracking().Where(d=>ids.Contains(d.PlacementId)).ToArrayAsync(ct);
        var reports=await db.InternshipReports.AsNoTracking().Where(r=>ids.Contains(r.PlacementId)).ToArrayAsync(ct);
        foreach(var p in placements){
            var round=p.InternshipRound;var weeks=(round.InternshipEnd.DayNumber-round.InternshipStart.DayNumber)/7+1;
            for(var week=1;week<=weeks;week++){
                var end=DateOnly.FromDayNumber(Math.Min(round.InternshipStart.DayNumber+7*week-1,round.InternshipEnd.DayNumber));var due=end.ToDateTime(TimeOnly.MaxValue).AddHours(-7);
                if(due<=lower||due>upper)continue;var d=diaries.SingleOrDefault(d=>d.PlacementId==p.PlacementId&&d.WeekNumber==week);
                if(d==null||d.EnterpriseRevisionRequired||d.LecturerRevisionRequired)count+=await Deliver("diary-week-"+week,p.PlacementId,due,1,await recipients.ForRoleAsync([p.StudentId],AppRoles.Student),"Sắp đến hạn nhật ký tuần","Kiểm tra nhật ký tuần theo lịch thực tập và bổ sung nội dung được yêu cầu.","/Student/Internships/Placement/"+p.PlacementId,now,ct);
                if(d is {IsConfirmedByEnterprise:false}){
                    var owners=p.CompanyId.HasValue?await InternshipCapacity.OwnersAsync(db,p.CompanyId.Value):[];
                    count+=await Deliver("diary-review-"+week,p.PlacementId,due,1,await recipients.ForRoleAsync(owners,AppRoles.Employer),"Nhật ký tuần chờ xác nhận","Sinh viên đã nộp nhật ký cần doanh nghiệp xác nhận hoặc yêu cầu bổ sung.","/Employer/Internships/Placement/"+p.PlacementId,now,ct);
                }
            }
            var reportDue=round.InternshipEnd.ToDateTime(TimeOnly.MaxValue).AddHours(-7);if(reportDue<=lower||reportDue>upper)continue;
            foreach(var type in new[]{"Outline","Midterm","Final"}){
                var report=reports.Where(r=>r.PlacementId==p.PlacementId&&r.ReportType==type).MaxBy(r=>r.VersionNumber);
                if(report==null||report.Status=="RevisionRequired")count+=await Deliver("internship-report-"+type,p.PlacementId,reportDue,1,await recipients.ForRoleAsync([p.StudentId],AppRoles.Student),"Kiểm tra báo cáo trước khi kết thúc đợt","Báo cáo thực tập còn thiếu hoặc cần chỉnh sửa. Kiểm tra kế hoạch và phản hồi trên website.","/Student/Internships/Placement/"+p.PlacementId,now,ct);
                else if(report.Status=="Submitted"&&p.SupervisorLecturerId is int lecturer)count+=await Deliver("internship-report-review-"+type,p.PlacementId,reportDue,1,await recipients.ForRoleAsync([lecturer],AppRoles.Lecturer),"Báo cáo thực tập đang chờ duyệt","Sinh viên được hướng dẫn còn báo cáo cần xem trước khi kết thúc đợt.","/Lecturer/Internships/Placement/"+p.PlacementId,now,ct);
            }
        }
        return count;
    }
}

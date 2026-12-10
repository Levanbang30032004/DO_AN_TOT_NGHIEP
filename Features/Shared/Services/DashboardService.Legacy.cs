using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Shared.Services;
public sealed partial class DashboardService
{
    private async Task<DashboardViewModel> LegacyOverviewAsync(string role, int userId)
    {
        // userId được lấy từ claim đã xác minh ở controller, không nhận từ URL/form.
        if (role == AppRoles.Admin)
        {
            var metrics = new List<DashboardMetric>
            {
                new("Sinh viên", await db.Students.CountAsync(), "users"),
                new("Giảng viên", await db.Lecturers.CountAsync(), "graduation-cap", "blue"),
                new("Doanh nghiệp", await db.Companies.CountAsync(), "building-o", "purple"),
                new("Đề tài chờ duyệt", await db.ThesisTopics.CountAsync(t => t.ApprovalStatus == "Pending"), "clock-o", "amber")
            };
            var topics = await db.ThesisTopics.AsNoTracking().OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TopicId)
                .Take(5).Select(t => new { t.Title, Round = t.ThesisRound.RoundName, t.ApprovalStatus }).ToListAsync();
            return new(role, "Thông tin tổng hợp phục vụ quản lý thực tập và khóa luận.", metrics,
                "Đề tài được tạo gần đây", topics.Select(t => new DashboardEntry(t.Title, t.Round, StatusLabel(t.ApprovalStatus))).ToArray());
        }
        if (role == AppRoles.Student)
        {
            var myGroups = db.ThesisGroupMembers.Where(m => m.StudentId == userId && m.MemberStatus == "Active").Select(m => m.GroupId);
            var metrics = new List<DashboardMetric>
            {
                new("Đơn ứng tuyển của tôi", await db.InternshipApplications.CountAsync(a => a.StudentId == userId), "send-o"),
                new("Hồ sơ thực tập của tôi", await db.InternshipPlacements.CountAsync(p => p.StudentId == userId), "briefcase", "blue"),
                new("Nhóm khóa luận đang tham gia", await db.ThesisGroups.CountAsync(g => myGroups.Contains(g.GroupId)), "users", "purple"),
                new("Báo cáo đã nộp", await db.InternshipReports.CountAsync(r => r.Placement.StudentId == userId) +
                    await db.ThesisSubmissions.CountAsync(s => myGroups.Contains(s.GroupId)), "file-text-o", "amber")
            };
            var applications = await db.InternshipApplications.AsNoTracking().Where(a => a.StudentId == userId)
                .OrderByDescending(a => a.AppliedAt).ThenByDescending(a => a.ApplicationId).Take(5)
                .Select(a => new { a.Position.Title, a.Position.Company.CompanyName, a.Status }).ToListAsync();
            return new(role, "Theo dõi thông tin học tập và các hồ sơ của chính bạn.", metrics,
                "Ứng tuyển gần đây của tôi", applications.Select(a => new DashboardEntry(a.Title, a.CompanyName, StatusLabel(a.Status))).ToArray());
        }
        if (role == AppRoles.Lecturer)
        {
            var metrics = new List<DashboardMetric>
            {
                new("Hồ sơ thực tập phụ trách", await db.InternshipPlacements.CountAsync(p => p.SupervisorLecturerId == userId), "briefcase"),
                new("Nhóm được hướng dẫn", await db.ThesisGroups.CountAsync(g => g.SupervisorLecturerId == userId), "users", "blue"),
                new("Nhóm được phản biện", await db.ThesisGroups.CountAsync(g => g.ReviewerLecturerId == userId), "book", "purple"),
                new("Báo cáo chờ phản hồi", await db.ThesisSubmissions.CountAsync(s => s.Status == "Submitted" &&
                    (s.ThesisGroup.SupervisorLecturerId == userId || s.ThesisGroup.ReviewerLecturerId == userId)) +
                    await db.InternshipReports.CountAsync(r => r.Status == "Submitted" && r.Placement.SupervisorLecturerId == userId), "file-text-o", "amber")
            };
            var groups = await db.ThesisGroups.AsNoTracking()
                .Where(g => g.SupervisorLecturerId == userId || g.ReviewerLecturerId == userId)
                .OrderByDescending(g => g.CreatedAt).ThenByDescending(g => g.GroupId).Take(5)
                .Select(g => new { g.GroupName, Round = g.ThesisRound.RoundName, g.Status }).ToListAsync();
            return new(role, "Chỉ hiển thị sinh viên và nhóm được phân công cho bạn.", metrics,
                "Nhóm được phân công", groups.Select(g => new DashboardEntry(g.GroupName, g.Round, StatusLabel(g.Status))).ToArray());
        }
        if (role == AppRoles.Employer)
        {
            var metrics = new List<DashboardMetric>
            {
                new("Tin thực tập của đơn vị", await db.InternshipPositions.CountAsync(p => p.Company!.CompanyNavigation.UserId == userId), "newspaper-o"),
                new("Hồ sơ ứng tuyển nhận được", await db.InternshipApplications.CountAsync(a => a.Position.Company.CompanyNavigation.UserId == userId), "inbox", "blue"),
                new("Thực tập sinh đang tiếp nhận", await db.InternshipPlacements.CountAsync(p => p.Company!.CompanyNavigation.UserId == userId && p.Status == "Active"), "users", "purple"),
                new("Nhật ký chưa xác nhận", await db.InternshipDiaries.CountAsync(d => d.Placement.Company!.CompanyNavigation.UserId == userId && !d.IsConfirmedByEnterprise), "calendar-check-o", "amber")
            };
            var applications = await db.InternshipApplications.AsNoTracking().Where(a => a.Position.Company.CompanyNavigation.UserId == userId)
                .OrderByDescending(a => a.AppliedAt).ThenByDescending(a => a.ApplicationId).Take(5)
                .Select(a => new { Name = a.Student.StudentNavigation.FullName, a.Position.Title, a.Status }).ToListAsync();
            return new(role, "Theo dõi tuyển dụng và thực tập sinh thuộc doanh nghiệp của bạn.", metrics,
                "Ứng viên gần đây của đơn vị", applications.Select(a => new DashboardEntry(a.Name, a.Title, StatusLabel(a.Status))).ToArray());
        }
        throw new ArgumentOutOfRangeException(nameof(role));
    }

}

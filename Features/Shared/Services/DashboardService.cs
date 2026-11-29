using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed class DashboardService(DoAnDbContext db)
{
    public static string StatusLabel(string status) => status switch
    {
        "Pending" => "Chờ xử lý", "Approved" => "Đã duyệt", "Rejected" => "Từ chối",
        "RevisionRequired" or "NeedsRevision" => "Cần chỉnh sửa", "Draft" => "Bản nháp",
        "Open" => "Mở đăng ký", "InProgress" or "Active" => "Đang thực hiện", "Closed" => "Đã đóng",
        "Completed" => "Hoàn thành", "Submitted" => "Đã nộp", "Interview" => "Phỏng vấn",
        "Offered" => "Được đề nghị tiếp nhận", "Confirmed" => "Đã xác nhận", "Withdrawn" => "Đã rút",
        "Registered" => "Đã đăng ký", "Forming" => "Đang lập nhóm", "DefenseAllowed" => "Được bảo vệ",
        _ => "Đang xử lý"
    };

    public async Task<DashboardViewModel> GetAsync(string role, int userId)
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

    public async Task<AdminTableViewModel> StudentsAsync()
    {
        var rows = await db.Students.AsNoTracking().OrderBy(s => s.StudentCode).Take(200)
            .Select(s => new { s.StudentCode, Name = s.StudentNavigation.FullName, s.Class.ClassName,
                Major = s.Class.Major.MajorName, s.StudentNavigation.Email, s.StudentNavigation.IsActive }).ToListAsync();
        return new("Sinh viên", "Danh sách hồ sơ sinh viên từ hệ thống; hiển thị tối đa 200 bản ghi.",
            ["Mã sinh viên", "Họ và tên", "Lớp", "Ngành học", "Email"],
            rows.Select(s => new AdminTableRow([s.StudentCode, s.Name, s.ClassName, s.Major, s.Email],
                s.IsActive ? "Active" : "Inactive", s.IsActive ? "Hoạt động" : "Tạm khóa", s.IsActive ? "success" : "default")).ToArray(),
            [new("Active", "Hoạt động"), new("Inactive", "Tạm khóa")]);
    }

    public async Task<AdminTableViewModel> InternshipsAsync()
    {
        var rows = await db.InternshipRounds.AsNoTracking().OrderByDescending(r => r.InternshipRoundId).Take(200)
            .Select(r => new { r.InternshipRoundId, r.RoundName, Term = r.Term.TermName, r.InternshipStart, r.InternshipEnd, r.Status }).ToListAsync();
        return new("Đợt thực tập", "Thông tin các đợt thực tập từ hệ thống; hiển thị tối đa 200 bản ghi.",
            ["Mã đợt", "Tên đợt", "Học kỳ", "Bắt đầu", "Kết thúc"],
            rows.Select(r => new AdminTableRow([r.InternshipRoundId.ToString(), r.RoundName, r.Term,
                r.InternshipStart.ToString("dd/MM/yyyy"), r.InternshipEnd.ToString("dd/MM/yyyy")], r.Status, StatusLabel(r.Status),
                r.Status == "Open" ? "info" : r.Status == "InProgress" ? "success" : "default")).ToArray(),
            [new("Draft", "Bản nháp"), new("Open", "Mở đăng ký"), new("InProgress", "Đang thực hiện"), new("Closed", "Đã đóng")]);
    }

    public async Task<AdminTableViewModel> ThesesAsync()
    {
        var rows = await db.ThesisTopics.AsNoTracking().OrderByDescending(t => t.TopicId).Take(200)
            .Select(t => new { t.TopicId, t.Title, Lecturer = t.Lecturer == null ? "Chưa phân công" : t.Lecturer.LecturerNavigation.FullName,
                Round = t.ThesisRound.RoundName, t.MaxGroupCount, t.ApprovalStatus }).ToListAsync();
        return new("Đề tài khóa luận", "Danh sách đề tài từ hệ thống; hiển thị tối đa 200 bản ghi.",
            ["Mã đề tài", "Tên đề tài", "Giảng viên đề xuất", "Đợt khóa luận", "Số nhóm tối đa"],
            rows.Select(t => new AdminTableRow([t.TopicId.ToString(), t.Title, t.Lecturer, t.Round, t.MaxGroupCount.ToString()],
                t.ApprovalStatus, StatusLabel(t.ApprovalStatus), t.ApprovalStatus == "Approved" ? "success" : "warning")).ToArray(),
            [new("Pending", "Chờ xử lý"), new("RevisionRequired", "Cần chỉnh sửa"), new("Approved", "Đã duyệt"), new("Rejected", "Từ chối")]);
    }
}

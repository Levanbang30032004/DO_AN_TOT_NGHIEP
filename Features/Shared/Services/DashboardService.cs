using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed partial class DashboardService(DoAnDbContext db,TimeProvider clock,
    DoAnTotNghiep.Areas.Admin.Services.SupervisionService supervision,
    DoAnTotNghiep.Features.Internship.Services.InternshipPreferenceService preferences)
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

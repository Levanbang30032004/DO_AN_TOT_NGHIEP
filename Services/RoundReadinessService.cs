using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Services;

public sealed class RoundReadinessService(DoAnDbContext db, InternshipPolicy internships, ThesisEligibilityPolicy theses,
    IConfiguration configuration, TimeProvider clock)
{
    public async Task<RoundReadinessViewModel> PreviewAsync(string module, int id, InternshipActor actor)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin);
        InternshipSupport.Require(module is "Internship" or "Thesis", "Không tìm thấy học phần.", 404);
        var blockers = new List<string>(); var warnings = new List<string>(); var impact = new List<string>();
        string name, status, label; int department; bool configured; decimal? gpa; int? credits;
        var now = clock.GetUtcNow().UtcDateTime;
        if (module == "Internship")
        {
            var round = await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r => r.InternshipRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            name = round!.RoundName; status = round.Status; department = round.DepartmentId;
            var rule = internships.ForRound(id); configured = rule.Configured; label = rule.Label; gpa = rule.MinimumGpa; credits = rule.MinimumCredits;
            if (round.RegistrationEnd < now) blockers.Add("Đã hết hạn đăng ký. Chỉ sửa lịch khi còn bản nháp.");
            if (round.RegistrationEnd < round.RegistrationStart || round.InternshipEnd < round.InternshipStart || DateOnly.FromDateTime(round.RegistrationEnd.AddHours(7)) > round.InternshipEnd)
                blockers.Add("Lịch đăng ký và thực tập không hợp lệ.");
            if (round.RegistrationStart > now) warnings.Add("Mở sớm sẽ gửi lịch dự kiến ngay; sinh viên chỉ ứng tuyển được từ giờ bắt đầu.");
            impact.Add($"Đơn ứng tuyển hiện có: {await db.InternshipApplications.CountAsync(a => a.Position.InternshipRoundId == id)}.");
            impact.Add($"Phân công hiện có: {await db.InternshipPlacements.CountAsync(p => p.InternshipRoundId == id)}.");
            warnings.Add("Tin tuyển do doanh nghiệp gửi sau khi mở đợt, vẫn cần Admin duyệt trước khi sinh viên ứng tuyển.");
        }
        else
        {
            var round = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            name = round!.RoundName; status = round.Status; department = round.DepartmentId;
            var rule = theses.ForRound(id); configured = rule.Configured; label = rule.Label; gpa = rule.MinimumGpa; credits = rule.MinimumCredits;
            if (now < round.RegistrationStart) blockers.Add("Chưa đến thời điểm bắt đầu đăng ký khóa luận.");
            if (now >= round.RegistrationEnd) blockers.Add("Đã hết hạn đăng ký khóa luận.");
            if (round.DefenseDate is null) blockers.Add("Chưa có ngày bảo vệ; cần bổ sung trong bản nháp.");
            if (!await ApprovedTopicAsync(db, id)) blockers.Add("Chưa có đề tài được duyệt với giảng viên hoạt động cùng khoa và có chỉ tiêu hướng dẫn.");
            if (round.TopicProposalEnd < now) warnings.Add("Đã hết hạn đề xuất đề tài. Nếu thiếu đề tài, quy trình phục hồi/gia hạn cần được phê duyệt riêng.");
            impact.Add($"Nhóm hiện có: {await db.ThesisGroups.CountAsync(g => g.ThesisRoundId == id)}.");
            impact.Add($"Nguyện vọng hiện có: {await db.ThesisRegistrations.CountAsync(r => r.ThesisRoundId == id)}.");
            impact.Add($"Mốc báo cáo hiện có: {await db.ThesisMilestones.CountAsync(m => m.ThesisRoundId == id)}.");
        }
        if (status != "Draft") blockers.Add("Đợt không còn là bản nháp; không mở lại hoặc quay ngược trạng thái.");
        if (!configured) blockers.Add("Thiếu ngưỡng GPA/tín chỉ hợp lệ đã được nhà trường phê duyệt.");
        var prefix = module == "Internship" ? "Internship" : "Thesis";
        var specific = $"{prefix}:Eligibility:Rounds:{id}";
        var path = configuration.GetSection(specific).Exists() ? specific : $"{prefix}:Eligibility:Default";
        var students = db.Students.AsNoTracking().Where(s => s.Class.Major.DepartmentId == department && s.StudentNavigation.IsActive &&
            s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student));
        var total = await students.CountAsync();
        var missing = await students.CountAsync(s => s.Gpa == null || s.Gpa < 0 || s.Gpa > 4);
        var zero = await students.CountAsync(s => s.AccumulatedCredits == 0);
        var eligible = configured ? await students.CountAsync(s => s.Gpa >= 0 && s.Gpa <= 4 && s.Gpa >= gpa && s.AccumulatedCredits >= credits) : 0;
        if (missing > 0 || zero > 0) warnings.Add("Có hồ sơ cần đối chiếu học vụ. Tín chỉ bằng 0 cần xác minh từ nguồn chính thức; số đếm đạt ngưỡng không chứng minh dữ liệu đã được xác minh.");
        return new(module, id, name, status, path, label, configured, total, missing, zero, eligible, blockers, warnings, impact);
    }
    internal static Task<bool> ApprovedTopicAsync(DoAnDbContext db, int id) => ApprovedTopics(db).AnyAsync(t => t.ThesisRoundId == id);
    internal static IQueryable<Models.Entities.ThesisTopic> ApprovedTopics(DoAnDbContext db) => db.ThesisTopics.Where(t =>
        t.ApprovalStatus == "Approved" && t.ProposedByStudentId == null && t.MaxGroupCount > 0 && t.MaxStudentsPerGroup > 0 &&
        t.Lecturer != null && t.Lecturer.DepartmentId == t.ThesisRound.DepartmentId && t.Lecturer.MaxThesisQuota > 0 && t.Lecturer.LecturerNavigation.IsActive &&
        t.Lecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer));
}

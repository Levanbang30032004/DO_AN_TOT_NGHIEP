using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class RoundReadinessService(DoAnDbContext db, InternshipPolicy internships, ThesisEligibilityPolicy theses,
    IConfiguration configuration, TimeProvider clock)
{
    public async Task<RoundReadinessViewModel> PreviewAsync(string module, int id, InternshipActor actor, string? academic = null, int page = 1, string? search = null)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin);
        InternshipSupport.Require(module is "Internship" or "Thesis", "Không tìm thấy học phần.", 404);
        InternshipSupport.Require(academic is null or "" or "Below" or "GpaPassed" or "Invalid" or "Pending" or "Eligible" ||
            module == "Internship" && academic is "Ineligible" or "Debt" or "Verified", "Bộ lọc học vụ không hợp lệ.", 400);
        var blockers = new List<string>(); var warnings = new List<string>(); var impact = new List<string>();
        string name, status, label; int department; bool configured;
        var now = clock.GetUtcNow().UtcDateTime;
        if (module == "Internship")
        {
            var round = await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r => r.InternshipRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            return await InternshipPreviewAsync(round!, academic, page, search);
        }
        else
        {
            var round = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            name = round!.RoundName; status = round.Status; department = round.DepartmentId;
            var rule = theses.ForRound(id); configured = true; label = rule.Label;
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
        var path = module == "Thesis" ? "Quy định chủ dự án: GPA ≥ 2.0/4 và không nợ môn, xác minh riêng từng sinh viên/đợt" : configuration.GetSection(specific).Exists() ? specific : $"{prefix}:Eligibility:Default";
        var students = db.Students.AsNoTracking().Where(s => s.Class.Major.DepartmentId == department && s.StudentNavigation.IsActive &&
            s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student));
        var total = await students.CountAsync();
        var missing = await students.CountAsync(s => s.Gpa == null || s.Gpa < 0 || s.Gpa > 4);
        if (module == "Thesis")
        {
            var profiles = await students.Include(s => s.Class).ThenInclude(c => c.Major)
                .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
                .OrderBy(s => s.StudentCode).ToListAsync();
            var rows = profiles.Select(s => new ThesisAcademicStudentRow(s.StudentCode, s.StudentNavigation.FullName, theses.ForRound(id).Assess(s, department))).ToArray();
            var filtered = rows.Where(r => academic switch {
                "Below" => r.Assessment.Gpa is >= 0 and < 2m, "GpaPassed" => r.Assessment.GpaPassed,
                "Invalid" => r.Assessment.Gpa is null or < 0 or > 4, "Pending" => r.Assessment.DebtStatus == "Chưa xác minh",
                "Eligible" => r.Assessment.CanRegister, _ => true }).ToArray();
            page = InternshipSupport.Page(page, filtered.Length);
            warnings.Add("Mở đợt không xác nhận đủ điều kiện học vụ cho sinh viên. GPA đạt chưa đủ: vẫn cần xác minh không nợ môn. Hiện chưa có nguồn xác minh đã được phê duyệt/tích hợp.");
            return new(module, id, name, status, path, label, configured, total, missing, 0, rows.Count(r => r.Assessment.GpaPassed), blockers, warnings, impact) {
                BelowGpa = rows.Count(r => r.Assessment.Gpa is >= 0 and < 2m), GpaPassed = rows.Count(r => r.Assessment.GpaPassed),
                PendingVerification = rows.Count(r => r.Assessment.DebtStatus == "Chưa xác minh"), OfficiallyEligible = rows.Count(r => r.Assessment.CanRegister),
                AcademicFilter = academic, AcademicPage = page, AcademicTotal = filtered.Length, AcademicRows = filtered.Skip((page - 1) * 20).Take(20).ToArray()
            };
        }
        throw new InternshipRuleException("Không tìm thấy học phần.", 404);
    }
    private async Task<RoundReadinessViewModel> InternshipPreviewAsync(Models.Entities.InternshipRound round, string? academic, int page, string? search)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var blockers = new List<string>(); var warnings = new List<string>();
        if (round.Status != "Draft") blockers.Add("Đợt không còn là bản nháp; không mở lại hoặc quay ngược trạng thái.");
        if (!InternshipSupport.ValidSchedule(round)) blockers.Add("Lịch đăng ký và thực tập không hợp lệ; cần sửa bản nháp.");
        if (round.RegistrationEnd < now) blockers.Add("Đã hết hạn đăng ký. Chỉ sửa lịch khi còn bản nháp.");
        if (!await db.AcademicTerms.AnyAsync(t => t.TermId == round.TermId) || !await db.Departments.AnyAsync(d => d.DepartmentId == round.DepartmentId))
            blockers.Add("Khoa hoặc học kỳ không tồn tại.");
        if (round.RegistrationStart > now) warnings.Add("Mở sớm sẽ gửi lịch dự kiến; sinh viên chỉ ứng tuyển được từ giờ bắt đầu.");
        warnings.Add("Mở đợt không xác nhận học vụ của sinh viên. GPA đạt vẫn cần xác minh không nợ môn đúng phạm vi thực tập và đợt; nguồn học vụ thật đang chờ phê duyệt/tích hợp.");
        warnings.Add("Tin tuyển do doanh nghiệp gửi sau khi mở đợt, vẫn cần Admin duyệt trước khi sinh viên ứng tuyển.");
        var profiles = await db.Students.AsNoTracking().Where(s => s.Class.Major.DepartmentId == round.DepartmentId)
            .Include(s => s.Class).ThenInclude(c => c.Major)
            .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .OrderBy(s => s.StudentCode).ThenBy(s => s.StudentId).ToListAsync();
        var rule = internships.ForRound(round.InternshipRoundId);
        var rows = profiles.Select(s => new InternshipAcademicStudentRow(s.StudentCode, s.StudentNavigation.FullName,
            rule.Assess(s, round.DepartmentId))).ToArray();
        search = InternshipSupport.Search(search);
        var filtered = rows.Where(r => (search is null || r.StudentCode.Contains(search, StringComparison.OrdinalIgnoreCase) || r.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) && (academic switch {
            "Below" => r.Assessment.Gpa is >= 0 and < 2m, "GpaPassed" => r.Assessment.GpaPassed,
            "Invalid" => r.Assessment.Gpa is null or < 0 or > 4, "Pending" => r.Assessment.DebtStatus == "Chưa xác minh",
            "Eligible" => r.Assessment.CanRegister, "Ineligible" => !r.Assessment.CanRegister,
            "Debt" => r.Assessment.DebtStatus == "Có nợ môn", "Verified" => r.Assessment.DebtStatus == "Đã xác minh không nợ môn", _ => true })).ToArray();
        page = InternshipSupport.Page(page, filtered.Length);
        var impact = new[] {
            $"Đơn ứng tuyển hiện có: {await db.InternshipApplications.CountAsync(a => a.Position.InternshipRoundId == round.InternshipRoundId)}.",
            $"Phân công hiện có: {await db.InternshipPlacements.CountAsync(p => p.InternshipRoundId == round.InternshipRoundId)}."
        };
        return new("Internship", round.InternshipRoundId, round.RoundName, round.Status,
            "Quy định chủ dự án ngày 28/11/2026; xác minh riêng theo học phần thực tập, sinh viên và đợt", rule.Label, true,
            rows.Length, rows.Count(r => r.Assessment.Gpa is null or < 0 or > 4), 0, rows.Count(r => r.Assessment.GpaPassed), blockers, warnings, impact) {
                BelowGpa = rows.Count(r => r.Assessment.Gpa is >= 0 and < 2m), GpaPassed = rows.Count(r => r.Assessment.GpaPassed),
                PendingVerification = rows.Count(r => r.Assessment.DebtStatus == "Chưa xác minh"), OfficiallyEligible = rows.Count(r => r.Assessment.CanRegister),
                Ineligible = rows.Count(r => !r.Assessment.CanRegister), OutstandingDebt = rows.Count(r => r.Assessment.DebtStatus == "Có nợ môn"),
                AcademicFilter = academic, AcademicSearch = search, AcademicPage = page, AcademicTotal = filtered.Length,
                InternshipAcademicRows = filtered.Skip((page - 1) * 20).Take(20).ToArray()
            };
    }
    internal static Task<bool> ApprovedTopicAsync(DoAnDbContext db, int id) => ApprovedTopics(db).AnyAsync(t => t.ThesisRoundId == id);
    internal static IQueryable<Models.Entities.ThesisTopic> ApprovedTopics(DoAnDbContext db) => db.ThesisTopics.Where(t =>
        t.ApprovalStatus == "Approved" && t.ProposedByStudentId == null && t.MaxGroupCount > 0 && t.MaxStudentsPerGroup > 0 &&
        t.Lecturer != null && t.Lecturer.DepartmentId == t.ThesisRound.DepartmentId && t.Lecturer.MaxThesisQuota > 0 && t.Lecturer.LecturerNavigation.IsActive &&
        t.Lecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer));
}

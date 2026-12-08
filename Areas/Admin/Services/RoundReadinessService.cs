using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class RoundReadinessService(DoAnDbContext db, InternshipPolicy internships, ThesisEligibilityPolicy theses, TimeProvider clock)
{
    public async Task<RoundReadinessViewModel> PreviewAsync(string module, int id, InternshipActor actor,
        string? academic = null, int page = 1, string? search = null)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin);
        InternshipSupport.Require(module is "Internship" or "Thesis", "Không tìm thấy học phần.", 404);
        InternshipSupport.Require(academic is null or "" or "Below" or "GpaPassed" or "Invalid" or "Enrolled" or
            "NotEnrolled" or "Unavailable" or "InvalidEnrollment" or "Withdrawn" or "Eligible" or "Ineligible",
            "Bộ lọc học vụ không hợp lệ.", 400);
        var blockers = new List<string>(); var warnings = new List<string>(); var impact = new List<string>();
        var now = clock.GetUtcNow().UtcDateTime;
        string name, status; int department;
        DateTime registrationStart, registrationEnd; DateOnly? defenseDate = null;
        if (module == "Internship")
        {
            var round = await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r => r.InternshipRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            name = round!.RoundName; status = round.Status; department = round.DepartmentId;
            registrationStart = round.RegistrationStart; registrationEnd = round.RegistrationEnd;
            if (!InternshipSupport.ValidSchedule(round)) blockers.Add("Lịch đăng ký và thực tập không hợp lệ; cần sửa bản nháp.");
            if (round.RegistrationEnd < now) blockers.Add("Đã hết hạn đăng ký. Chỉ sửa lịch khi còn bản nháp.");
            if (!await db.AcademicTerms.AnyAsync(t => t.TermId == round.TermId) || !await db.Departments.AnyAsync(d => d.DepartmentId == department))
                blockers.Add("Khoa hoặc học kỳ không tồn tại.");
            if (round.RegistrationStart > now) warnings.Add("Mở sớm sẽ gửi lịch dự kiến; sinh viên chỉ ứng tuyển được từ giờ bắt đầu.");
            warnings.Add("Tin tuyển do doanh nghiệp gửi sau khi mở đợt, vẫn cần Admin duyệt trước khi sinh viên ứng tuyển.");
            impact.Add($"Đơn ứng tuyển hiện có: {await db.InternshipApplications.CountAsync(a => a.Position.InternshipRoundId == id)}.");
            impact.Add($"Phân công hiện có: {await db.InternshipPlacements.CountAsync(p => p.InternshipRoundId == id)}.");
        }
        else
        {
            var round = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == id);
            InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
            name = round!.RoundName; status = round.Status; department = round.DepartmentId;
            registrationStart = round.RegistrationStart; registrationEnd = round.RegistrationEnd; defenseDate = round.DefenseDate;
            if (now < round.RegistrationStart) blockers.Add("Chưa đến thời điểm bắt đầu đăng ký khóa luận.");
            if (now >= round.RegistrationEnd) blockers.Add("Đã hết hạn đăng ký khóa luận.");
            if (round.DefenseDate is null) blockers.Add("Chưa có ngày bảo vệ; cần bổ sung trong bản nháp.");
            var accepted=await AcceptedThesisCourseAsync(db,id);
            if (!accepted&&!await ApprovedTopicAsync(db, id)) blockers.Add("Cần tiếp nhận danh sách học phần chính thức để phân công GVHD trước đề tài, hoặc có đề tài đã duyệt theo luồng hiện có.");
            if(accepted)warnings.Add("Danh sách học phần đã tiếp nhận: mở đợt để phân công GVHD, sau đó GVHD ghi nhận đề tài và Admin duyệt nội dung trong thời gian đăng ký. Chốt đề tài sau hạn đăng ký.");
            else if (round.TopicProposalEnd < now) warnings.Add("Đã hết hạn đề xuất trước đăng ký. Không tự mở lại lịch hoặc trạng thái.");
            impact.Add($"Nhóm hiện có: {await db.ThesisGroups.CountAsync(g => g.ThesisRoundId == id)}.");
            impact.Add($"Nguyện vọng hiện có: {await db.ThesisRegistrations.CountAsync(r => r.ThesisRoundId == id)}.");
            impact.Add($"Mốc báo cáo hiện có: {await db.ThesisMilestones.CountAsync(m => m.ThesisRoundId == id)}.");
        }
        if (status != "Draft") blockers.Add("Đợt không còn là bản nháp; không mở lại hoặc quay ngược trạng thái.");
        warnings.Add("Mở đợt độc lập với điều kiện của từng sinh viên. Sinh viên cần đạt GPA và có tên trong danh sách học phần chính thức đã tiếp nhận đúng phạm vi để đáp ứng điều kiện học vụ. Có tài khoản sinh viên không đồng nghĩa đã đăng ký học phần.");
        var profiles = await db.Students.AsNoTracking().Where(s => s.Class.Major.DepartmentId == department)
            .Include(s => s.Class).ThenInclude(c => c.Major)
            .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .OrderBy(s => s.StudentCode).ThenBy(s => s.StudentId).ToListAsync();
        var rows = profiles.Select(s => new AcademicStudentRow(s.StudentCode, s.StudentNavigation.FullName, s.Class.ClassName,
            module == "Internship" ? internships.ForRound(id).Assess(s, department) : theses.ForRound(id).Assess(s, department))).ToArray();
        search = InternshipSupport.Search(search);
        var filtered = rows.Where(r => (search is null || r.StudentCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            r.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || r.ClassName.Contains(search, StringComparison.OrdinalIgnoreCase)) && (academic switch {
            "Below" => r.Assessment.Gpa is >= 0 and < 2m, "GpaPassed" => r.Assessment.GpaPassed,
            "Invalid" => r.Assessment.Gpa is null or < 0 or > 4, "Enrolled" => r.Assessment.EnrollmentState == CourseEnrollmentState.Enrolled,
            "NotEnrolled" => r.Assessment.EnrollmentState == CourseEnrollmentState.Missing,
            "Unavailable" => r.Assessment.EnrollmentState == CourseEnrollmentState.Unavailable,
            "InvalidEnrollment" => r.Assessment.EnrollmentState == CourseEnrollmentState.Invalid,
            "Withdrawn" => r.Assessment.EnrollmentState == CourseEnrollmentState.Withdrawn,
            "Eligible" => r.Assessment.CanRegister, "Ineligible" => !r.Assessment.CanRegister, _ => true })).ToArray();
        page = InternshipSupport.Page(page, filtered.Length);
        var selected = filtered.Skip((page - 1) * 20).Take(20).ToArray();
        return new(module, id, name, status, "Quyết định thay thế ngày 28/11/2026: GPA và danh sách học phần chính thức", CourseEnrollmentEligibility.Label,
            true, rows.Length, rows.Count(r => r.Assessment.Gpa is null or < 0 or > 4), 0, rows.Count(r => r.Assessment.GpaPassed), blockers, warnings, impact) {
            RegistrationStartUtc = registrationStart, RegistrationEndUtc = registrationEnd, DefenseDate = defenseDate,
            Transition = module == "Thesis" ? DoAnTotNghiep.Features.Thesis.ViewModels.ThesisRoundTransition.Preview(status, blockers.Count == 0, registrationEnd, defenseDate, now) : null,
            BelowGpa = rows.Count(r => r.Assessment.Gpa is >= 0 and < 2m), GpaPassed = rows.Count(r => r.Assessment.GpaPassed),
            EnrolledStudents = rows.Count(r => r.Assessment.EnrollmentState == CourseEnrollmentState.Enrolled),
            MissingEnrollment = rows.Count(r => r.Assessment.EnrollmentState == CourseEnrollmentState.Missing),
            EnrollmentUnavailable = rows.Count(r => r.Assessment.EnrollmentState == CourseEnrollmentState.Unavailable),
            OfficiallyEligible = rows.Count(r => r.Assessment.CanRegister), Ineligible = rows.Count(r => !r.Assessment.CanRegister),
            AcademicFilter = academic, AcademicSearch = search, AcademicPage = page, AcademicTotal = filtered.Length,
            AcademicRows = module == "Thesis" ? selected : [], InternshipAcademicRows = module == "Internship" ? selected : []
        };
    }
    internal static Task<bool> ApprovedTopicAsync(DoAnDbContext db, int id) => ApprovedTopics(db).AnyAsync(t => t.ThesisRoundId == id);
    internal static async Task<bool> AcceptedThesisCourseAsync(DoAnDbContext db,int id)=>db.Stage3Enabled&&await db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==id&&e.RegistrationStatus=="Enrolled"&&e.Scope.ThesisRoundId==id);
    internal static IQueryable<Models.Entities.ThesisTopic> ApprovedTopics(DoAnDbContext db) => db.ThesisTopics.Where(t =>
        t.ApprovalStatus == "Approved" && t.ProposedByStudentId == null && t.MaxGroupCount > 0 && t.MaxStudentsPerGroup > 0 &&
        t.Lecturer != null && t.Lecturer.DepartmentId == t.ThesisRound.DepartmentId && t.Lecturer.MaxThesisQuota > 0 && t.Lecturer.LecturerNavigation.IsActive &&
        t.Lecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer));
}

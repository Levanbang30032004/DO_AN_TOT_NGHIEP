using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;

namespace DoAnTotNghiep.Features.Shared.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

// Read contracts only, not EF entities. A production reader may be installed only
// after CourseEnrollments, accepted batches and authoritative cohort scopes exist.
public sealed record OfficialCourseEnrollment(long EnrollmentId, int StudentId, string Module, int RoundId,
    int DepartmentId, string StudentCohortCode, IReadOnlyList<string> ScopeCohortCodes, bool ScopeApproved,
    long BatchId, string SourceReference, int AcceptedByUserId, DateTimeOffset AcceptedAt, string Version,
    string RegistrationStatus = "Enrolled")
{
    public CourseProgramSnapshot? Program { get; init; }
}
public sealed record CourseProgramSnapshot(int StudentProgramVersionId, int ScopeProgramVersionId, int MajorId,
    string ProgramCode, int VersionNumber, decimal InternshipCredits, decimal ThesisCredits)
{
    public bool Matches(int majorId) => StudentProgramVersionId > 0 && StudentProgramVersionId == ScopeProgramVersionId &&
        MajorId == majorId && MajorId > 0 && VersionNumber > 0 && !string.IsNullOrWhiteSpace(ProgramCode) &&
        Credit(InternshipCredits) && Credit(ThesisCredits);
    private static bool Credit(decimal value) => value is > 0 and <= 999.99m && decimal.Round(value, 2) == value;
}
public sealed record CourseEnrollmentLookup(bool Available, IReadOnlyList<OfficialCourseEnrollment> Enrollments);
public interface ICourseEnrollmentSource
{
    CourseEnrollmentLookup Read(int studentId, string module, int roundId);
}
public sealed class UnavailableCourseEnrollmentSource : ICourseEnrollmentSource
{
    // The current 30-table schema cannot prove membership in an accepted course list.
    public CourseEnrollmentLookup Read(int studentId, string module, int roundId) => new(false, []);
}
public enum CourseEnrollmentState { Unavailable, Missing, Enrolled, Withdrawn, Invalid }
public sealed record CourseEligibilityAssessment(int StudentId, decimal? Gpa, bool GpaPassed,
    CourseEnrollmentState EnrollmentState, string EnrollmentStatus, string Cohort, string OfficialStatus,
    string Reason, bool CanRegister)
{
    public string? ProgramLabel { get; init; }
    public decimal? InternshipCredits { get; init; }
    public decimal? ThesisCredits { get; init; }
    public decimal? TotalCredits => InternshipCredits + ThesisCredits;
}

public static class CourseEnrollmentEligibility
{
    public const decimal RequiredGpa = 2m;
    public const string Label = "GPA từ 2.0/4 trên thang điểm hợp lệ; có tên trong danh sách đăng ký học phần chính thức được nhà trường xét duyệt và Admin tiếp nhận, đúng khoa, khóa đào tạo, chương trình và phạm vi đợt; tài khoản Student hoạt động. Không yêu cầu tín chỉ tối thiểu. Mở đợt và lập nhóm không xác nhận điều kiện của từng sinh viên.";
    public static bool PassesGpa(decimal? gpa) => gpa is >= RequiredGpa and <= 4m;
    public static CourseEligibilityAssessment Assess(Student student, string module, int roundId, int departmentId,
        ICourseEnrollmentSource source, TimeProvider clock)
    {
        var result = source.Read(student.StudentId, module, roundId);
        var reasons = new List<string>();
        var passed = PassesGpa(student.Gpa);
        if (student.Gpa is null or < 0 or > 4) reasons.Add("Chưa có GPA hợp lệ trên thang 0–4.");
        else if (!passed) reasons.Add("GPA dưới 2.0/4.");
        var active = student.StudentNavigation?.IsActive == true &&
            student.StudentNavigation.UserRoles.Any(r => r.Role?.RoleCode == AppRoles.Student);
        var department = departmentId > 0 && student.Class?.Major?.DepartmentId == departmentId;
        if (!active) reasons.Add("Cần tài khoản Student đang hoạt động.");
        if (!department) reasons.Add("Sinh viên phải thuộc khoa của đợt.");
        var state = CourseEnrollmentState.Unavailable;
        var status = "Chưa tích hợp danh sách học phần";
        var cohort = string.IsNullOrWhiteSpace(student.Class?.CohortYear) ? "Chưa có khóa đào tạo đã đối chiếu" : student.Class.CohortYear + " (chưa đối chiếu)";
        CourseProgramSnapshot? program = null;
        if (roundId <= 0 || module is not ("Internship" or "Thesis"))
        { state = CourseEnrollmentState.Invalid; status = "Chưa chọn đúng học phần và đợt"; reasons.Add("Cần chọn học phần và đợt cụ thể để kiểm tra danh sách chính thức."); }
        else if (!result.Available)
            reasons.Add("Chưa có nguồn danh sách học phần chính thức được tích hợp; chưa thể xác nhận sinh viên có tên trong danh sách. Tài khoản sinh viên không thay thế đăng ký học phần.");
        else if (result.Enrollments.Count == 0)
        { state = CourseEnrollmentState.Missing; status = "Không có tên trong danh sách học phần"; reasons.Add("Sinh viên chưa có tên trong danh sách đăng ký học phần chính thức đã tiếp nhận cho đợt này."); }
        else if (result.Enrollments.Count != 1)
        { state = CourseEnrollmentState.Invalid; status = "Danh sách có bản ghi trùng"; reasons.Add("Bản ghi học phần chưa duy nhất; cần Admin đối chiếu nguồn, không tự chọn một dòng."); }
        else
        {
            var enrollment = result.Enrollments[0];
            var identity = student.StudentId > 0 && enrollment.StudentId == student.StudentId && enrollment.Module == module && enrollment.RoundId == roundId;
            var scope = identity && enrollment.DepartmentId == departmentId && enrollment.ScopeApproved &&
                !string.IsNullOrWhiteSpace(enrollment.StudentCohortCode) &&
                enrollment.ScopeCohortCodes.Any(c => string.Equals(c, enrollment.StudentCohortCode, StringComparison.OrdinalIgnoreCase)) &&
                enrollment.Program?.Matches(student.Class?.MajorId ?? 0) == true;
            var accepted = enrollment.EnrollmentId > 0 && enrollment.BatchId > 0 && enrollment.AcceptedByUserId > 0 &&
                !string.IsNullOrWhiteSpace(enrollment.SourceReference) && !string.IsNullOrWhiteSpace(enrollment.Version) &&
                enrollment.AcceptedAt != default && enrollment.AcceptedAt <= clock.GetUtcNow();
            if (!scope || !accepted || enrollment.RegistrationStatus is not ("Enrolled" or "Withdrawn"))
            { state = CourseEnrollmentState.Invalid; status = "Danh sách chưa hợp lệ trong phạm vi đợt"; reasons.Add("Cần bản ghi đã tiếp nhận đúng sinh viên, học phần, đợt, khoa, khóa đào tạo và phiên bản chương trình có tín chỉ cấu hình hợp lệ thuộc phạm vi đã duyệt, có nguồn và lịch sử tiếp nhận."); }
            else
            {
                cohort = enrollment.StudentCohortCode;
                program = enrollment.Program;
                if (enrollment.RegistrationStatus == "Withdrawn")
                { state = CourseEnrollmentState.Withdrawn; status = "Đã rút khỏi danh sách học phần"; reasons.Add("Bản đăng ký học phần đã rút; không tự kích hoạt lại hoặc dùng bản ghi cũ."); }
                else { state = CourseEnrollmentState.Enrolled; status = "Có tên trong danh sách học phần đã tiếp nhận"; }
            }
        }
        var allowed = passed && active && department && state == CourseEnrollmentState.Enrolled;
        return new(student.StudentId, student.Gpa, passed, state, status, cohort,
            allowed ? "Đủ điều kiện học vụ" : state == CourseEnrollmentState.Unavailable && passed && active && department ? "Chưa đủ căn cứ danh sách học phần" : "Chưa đủ điều kiện",
            allowed ? "Đạt GPA và có đăng ký học phần chính thức đúng phạm vi. Thao tác đăng ký, tiếp nhận hoặc phân công vẫn phải đúng lịch, đề tài, sĩ số và chỉ tiêu." : string.Join(" ", reasons), allowed) {
                ProgramLabel = program is null ? null : $"{program.ProgramCode} · phiên bản {program.VersionNumber}",
                InternshipCredits = program?.InternshipCredits, ThesisCredits = program?.ThesisCredits
            };
    }
}

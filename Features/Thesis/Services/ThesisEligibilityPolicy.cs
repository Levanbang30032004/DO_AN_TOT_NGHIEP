using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

// An evidence snapshot, not a new EF entity. No table or write API is installed.
public sealed record ThesisAcademicVerification(int StudentId, int RoundId, bool HasOutstandingCourses,
    string EvidenceReference, int VerifiedByUserId, DateTimeOffset VerifiedAt, DateTimeOffset ValidUntil,
    long HistoryId, string Version)
{
    public bool ValidFor(int studentId, int roundId, DateTimeOffset now) => StudentId == studentId && RoundId == roundId &&
        !string.IsNullOrWhiteSpace(EvidenceReference) && VerifiedByUserId > 0 && HistoryId > 0 &&
        !string.IsNullOrWhiteSpace(Version) && VerifiedAt <= now && ValidUntil > now && ValidUntil > VerifiedAt;
}
public interface IThesisAcademicVerificationSource
{
    ThesisAcademicVerification? Read(int studentId, int roundId);
}
// Current schema has no course-result/debt verification source. Always fail closed.
// A real adapter requires separately approved schema, authority and history workflow.
public sealed class UnverifiedThesisAcademicSource : IThesisAcademicVerificationSource
{
    public ThesisAcademicVerification? Read(int studentId, int roundId) => null;
}
public sealed record ThesisAcademicAssessment(int StudentId, decimal? Gpa, bool GpaPassed,
    string DebtStatus, string OfficialStatus, string Reason, bool CanRegister);

public sealed class ThesisEligibility(int roundId, IThesisAcademicVerificationSource source, TimeProvider clock)
{
    public const decimal RequiredGpa = 2.0m;
    public decimal MinimumGpa => RequiredGpa;
    public bool Configured => true; // The owner has approved this fixed rule, independently of opening a round.
    public string Label => "GPA từ 2.0/4 và không nợ bất kỳ môn học nào, có xác minh học vụ hợp lệ. Không yêu cầu tín chỉ tối thiểu. Lập nhóm chưa phải xác nhận đủ điều kiện đăng ký.";
    public static bool PassesGpa(decimal? gpa) => gpa is >= RequiredGpa and <= 4m;
    internal string VerificationVersion(int studentId) => ManagementSupport.Version(new { Evidence = source.Read(studentId, roundId) });
    public ThesisAcademicAssessment Assess(Student student, int departmentId)
    {
        var gpaPassed = PassesGpa(student.Gpa);
        var verification = source.Read(student.StudentId, roundId);
        var valid = verification?.ValidFor(student.StudentId, roundId, clock.GetUtcNow()) == true;
        var debt = !valid ? "Chưa xác minh" : verification!.HasOutstandingCourses ? "Có nợ môn" : "Đã xác minh không nợ môn";
        var account = student.Class.Major.DepartmentId == departmentId && student.StudentNavigation.IsActive &&
            student.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student);
        string reason;
        if (student.Gpa is null or < 0 or > 4) reason = "Chưa có GPA hợp lệ trên thang 0–4; chưa thể xác nhận đăng ký đồ án.";
        else if (!gpaPassed) reason = "GPA dưới 2.0/4, chưa đạt điều kiện GPA đăng ký đồ án.";
        else if (!valid) reason = "Đã đạt điều kiện GPA; đang chờ xác minh không nợ môn có căn cứ, người xác nhận và lịch sử xử lý. Chưa được xác nhận đăng ký đồ án.";
        else if (verification!.HasOutstandingCourses) reason = "Kết quả xác minh học vụ cho biết còn nợ môn; không đủ điều kiện đăng ký đồ án.";
        else if (!account) reason = "Cần tài khoản Student đang hoạt động và thuộc khoa của đợt.";
        else reason = "Đủ điều kiện học vụ: GPA từ 2.0/4 và đã xác minh không nợ môn. Đăng ký còn phải đúng lịch, đề tài, sĩ số và quota.";
        var allowed = gpaPassed && valid && !verification!.HasOutstandingCourses && account;
        var official = allowed ? "Đủ điều kiện" : student.Gpa is >= 0 and < RequiredGpa || valid && verification!.HasOutstandingCourses
            ? "Không đủ điều kiện" : "Chưa xác minh";
        return new(student.StudentId, student.Gpa, gpaPassed, debt, official, reason, allowed);
    }
    public bool Allows(Student student, int departmentId) => Assess(student, departmentId).CanRegister;
}
public sealed class ThesisEligibilityPolicy
{
    private readonly IThesisAcademicVerificationSource source;
    private readonly TimeProvider clock;
    // Legacy configuration is intentionally ignored: it cannot override the approved
    // GPA rule or substitute credits for verified absence of outstanding courses.
    public ThesisEligibilityPolicy(IConfiguration configuration, IThesisAcademicVerificationSource? source = null, TimeProvider? clock = null)
    { this.source = source ?? new UnverifiedThesisAcademicSource(); this.clock = clock ?? TimeProvider.System; }
    public ThesisEligibility ForRound(int roundId) => new(roundId, source, clock);
}

using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class InternshipRuleException(string message, int status = 422) : Exception(message)
{
    public int Status { get; } = status;
}
public record InternshipActor(int UserId, string Role);
// Read-only evidence contract; no EF entity, table or verification write endpoint.
// Separate from Thesis evidence even when student/round numeric IDs happen to match.
public sealed record InternshipAcademicVerification(int StudentId, int RoundId, bool HasOutstandingCourses,
    string EvidenceReference, int VerifiedByUserId, DateTimeOffset VerifiedAt, DateTimeOffset ValidUntil,
    long HistoryId, string Version, string Module = "Internship")
{
    public bool ValidFor(int studentId, int roundId, DateTimeOffset now) => studentId > 0 && roundId > 0 && Module == "Internship" &&
        StudentId == studentId && RoundId == roundId && !string.IsNullOrWhiteSpace(EvidenceReference) &&
        VerifiedByUserId > 0 && HistoryId > 0 && !string.IsNullOrWhiteSpace(Version) &&
        VerifiedAt <= now && ValidUntil > now && ValidUntil > VerifiedAt;
}
public interface IInternshipAcademicVerificationSource
{
    InternshipAcademicVerification? Read(int studentId, int roundId);
}
public sealed class UnverifiedInternshipAcademicSource : IInternshipAcademicVerificationSource
{
    public InternshipAcademicVerification? Read(int studentId, int roundId) => null;
}
public sealed record InternshipAcademicAssessment(int StudentId, decimal? Gpa, bool GpaPassed,
    string DebtStatus, string OfficialStatus, string Reason, bool CanRegister);

public sealed class InternshipEligibility(int roundId, IInternshipAcademicVerificationSource source, TimeProvider clock)
{
    public const decimal RequiredGpa = 2m;
    public decimal MinimumGpa => RequiredGpa;
    public bool Configured => true; // Approved policy; independent of the evidence available for each student.
    public string Label => "GPA từ 2.0/4 và không nợ bất kỳ môn học nào, có xác minh học vụ hợp lệ riêng cho thực tập và đợt đăng ký. Không yêu cầu tín chỉ tối thiểu. GPA đạt nhưng chưa xác minh nợ môn thì chưa được xác nhận đủ điều kiện.";
    public static bool PassesGpa(decimal? gpa) => gpa is >= RequiredGpa and <= 4m;
    public InternshipAcademicAssessment Assess(Student student, int departmentId)
    {
        var passed = PassesGpa(student.Gpa);
        var evidence = source.Read(student.StudentId, roundId);
        var verified = evidence?.ValidFor(student.StudentId, roundId, clock.GetUtcNow()) == true;
        var active = student.StudentNavigation?.IsActive == true &&
            student.StudentNavigation.UserRoles.Any(r => r.Role?.RoleCode == AppRoles.Student);
        var sameDepartment = student.Class?.Major?.DepartmentId == departmentId;
        var reasons = new List<string>();
        if (student.Gpa is null or < 0 or > 4) reasons.Add("Chưa có GPA hợp lệ trên thang 0–4.");
        else if (!passed) reasons.Add("GPA dưới 2.0/4.");
        if (!active) reasons.Add("Cần tài khoản Student đang hoạt động.");
        if (!sameDepartment) reasons.Add("Sinh viên phải thuộc khoa của đợt thực tập.");
        if (!verified) reasons.Add("Chưa có xác minh nợ môn hợp lệ cho đúng sinh viên và đợt thực tập; chưa được xác nhận đủ điều kiện.");
        else if (evidence!.HasOutstandingCourses) reasons.Add("Kết quả xác minh cho biết còn nợ môn; không đủ điều kiện đăng ký thực tập.");
        var allowed = passed && active && sameDepartment && verified && !evidence!.HasOutstandingCourses;
        var debt = !verified ? "Chưa xác minh" : evidence!.HasOutstandingCourses ? "Có nợ môn" : "Đã xác minh không nợ môn";
        var official = allowed ? "Đủ điều kiện" : !active || !sameDepartment || student.Gpa is >= 0 and < RequiredGpa || verified && evidence!.HasOutstandingCourses
            ? "Không đủ điều kiện" : "Chưa xác minh";
        return new(student.StudentId, student.Gpa, passed, debt, official,
            allowed ? "Đủ điều kiện học vụ thực tập; vẫn phải đúng lịch đăng ký, tin tuyển được duyệt và còn chỉ tiêu." : string.Join(" ", reasons), allowed);
    }
    public bool Allows(Student student, int departmentId) => Assess(student, departmentId).CanRegister;
}
public sealed class InternshipPolicy
{
    private readonly IInternshipAcademicVerificationSource source;
    private readonly TimeProvider clock;
    // Legacy GPA/credit settings cannot override the rule approved on 28/11/2026.
    public InternshipPolicy(IConfiguration configuration, IInternshipAcademicVerificationSource? source = null, TimeProvider? clock = null)
    { this.source = source ?? new UnverifiedInternshipAcademicSource(); this.clock = clock ?? TimeProvider.System; }
    public InternshipEligibility ForRound(int roundId) => new(roundId, source, clock);
}
internal static class InternshipSupport
{
    public static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(7);
    public static DateTime Utc(DateTime local)
    {
        Require(local >= DateTime.MinValue.AddHours(7), "Cần nhập ngày giờ hợp lệ theo giờ Việt Nam.");
        return DateTime.SpecifyKind(local, DateTimeKind.Unspecified).AddHours(-7);
    }
    public static void Require(bool condition, string message, int status = 422)
    {
        if (!condition) throw new InternshipRuleException(message, status);
    }
    public static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        Require(Validator.TryValidateObject(form, new ValidationContext(form), errors, true),
            errors.FirstOrDefault()?.ErrorMessage ?? "Thông tin chưa hợp lệ.");
    }
    public static async Task AuthorizeAsync(DoAnDbContext db, InternshipActor actor, params string[] roles)
    {
        Require(roles.Contains(actor.Role) && await db.Users.AnyAsync(u => u.UserId == actor.UserId && u.IsActive &&
            u.UserRoles.Any(r => r.Role.RoleCode == actor.Role) &&
            (actor.Role != AppRoles.Student || u.Student != null) && (actor.Role != AppRoles.Lecturer || u.Lecturer != null) &&
            (actor.Role != AppRoles.Employer || (u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved"))),
            "Bạn không có quyền thực hiện thao tác này.", 403);
    }
    public static async Task<int> WriteAsync(DoAnDbContext db, InternshipActor actor, string[] roles, Func<Task<int>> operation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await AuthorizeAsync(db, actor, roles);
        var result = await operation();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }
    public static string Version(InternshipRound r) => ManagementSupport.Version(new { r.InternshipRoundId, r.RoundName, r.TermId, r.DepartmentId, r.RegistrationStart, r.RegistrationEnd, r.InternshipStart, r.InternshipEnd, r.Status });
    public static string Version(InternshipPosition p) => ManagementSupport.Version(new { p.PositionId, p.CompanyId, p.InternshipRoundId, p.Title, p.Description, p.Requirements, p.Benefits, p.WorkLocation, p.Quota, p.Deadline, p.ApprovalStatus });
    public static string Version(InternshipApplication a) => ManagementSupport.Version(new { a.ApplicationId, a.Status, a.EmployerNote });
    public static string Version(InternshipPlacement p) => ManagementSupport.Version(new { p.PlacementId, p.Status, p.SupervisorLecturerId });
    public static string Version(InternshipDiary d) => ManagementSupport.Version(new { d.DiaryId, d.IsConfirmedByEnterprise, d.EnterpriseComment, d.LecturerFeedback });
    public static string Version(InternshipReport r) => ManagementSupport.Version(new { r.ReportId, r.Status, r.VersionNumber,
        Feedback = r.SubmissionFeedbacks.OrderBy(f => f.FeedbackId).Select(f => f.FeedbackId).ToArray() });
    public static void Current(string actual, string? submitted) => Require(actual == submitted, "Dữ liệu đã thay đổi. Hãy tải lại trang trước khi lưu.", 409);
    public static int Page(int requested, int total) => Math.Clamp(requested, 1, Math.Max(1, (total + 19) / 20));
    public static string? Search(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim()[..Math.Min(text.Trim().Length, 150)];
    public static bool RegistrationOpen(InternshipRound r, DateTime now) => r.Status == "Open" && now >= r.RegistrationStart && now <= r.RegistrationEnd;
    internal static bool ValidSchedule(InternshipRound r) => r.RegistrationStart > DateTime.MinValue &&
        r.RegistrationEnd >= r.RegistrationStart && r.RegistrationEnd <= DateTime.MaxValue.AddHours(-7) &&
        r.InternshipStart > DateOnly.MinValue && r.InternshipEnd >= r.InternshipStart &&
        DateOnly.FromDateTime(Local(r.RegistrationEnd)) <= r.InternshipEnd;
    public static bool Working(InternshipRound r, DateTime now) => r.Status is "Open" or "InProgress" && DateOnly.FromDateTime(Local(now)) <= r.InternshipEnd;
    public static bool CanRead(InternshipPlacement p, InternshipActor a) => a.Role == AppRoles.Admin ||
        (a.Role == AppRoles.Student && p.StudentId == a.UserId) || (a.Role == AppRoles.Employer && p.CompanyId == a.UserId) ||
        (a.Role == AppRoles.Lecturer && p.SupervisorLecturerId == a.UserId);
}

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
public sealed class InternshipEligibility(int roundId, ICourseEnrollmentSource source, TimeProvider clock)
{
    public const decimal RequiredGpa = CourseEnrollmentEligibility.RequiredGpa;
    public decimal MinimumGpa => RequiredGpa;
    public bool Configured => true;
    public string Label => CourseEnrollmentEligibility.Label;
    public static bool PassesGpa(decimal? gpa) => CourseEnrollmentEligibility.PassesGpa(gpa);
    public CourseEligibilityAssessment Assess(Student student, int departmentId) =>
        CourseEnrollmentEligibility.Assess(student, "Internship", roundId, departmentId, source, clock);
    public bool Allows(Student student, int departmentId) => Assess(student, departmentId).CanRegister;
}
public sealed class InternshipPolicy
{
    private readonly ICourseEnrollmentSource source;
    private readonly TimeProvider clock;
    // Legacy GPA/credit settings cannot override the rule approved on 28/11/2026.
    public InternshipPolicy(IConfiguration configuration, ICourseEnrollmentSource? source = null, TimeProvider? clock = null)
    { this.source = source ?? new UnavailableCourseEnrollmentSource(); this.clock = clock ?? TimeProvider.System; }
    public InternshipEligibility ForRound(int roundId) => new(roundId, source, clock);
    internal void Refresh(){if(source is SqlCourseEnrollmentSource sql)sql.Invalidate();}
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
    public static string Version(InternshipPosition p) => ManagementSupport.Version(new { p.PositionId, p.CompanyId, p.InternshipRoundId, p.Title, p.Description, p.Requirements, p.Benefits, p.WorkLocation, p.Quota, p.Deadline, p.ApprovalStatus, p.AllocationEnabled, p.TargetMajorId, RowVersion=Convert.ToHexString(p.RowVersion) });
    public static string Version(InternshipApplication a) => ManagementSupport.Version(new { a.ApplicationId, a.Status, a.EmployerNote });
    public static string Version(InternshipPlacement p) => ManagementSupport.Version(new { p.PlacementId, p.Status, p.SupervisorLecturerId, p.PositionId, p.PlacementSource, p.EmployerDecision, RowVersion=Convert.ToHexString(p.RowVersion) });
    public static string Version(InternshipDiary d) => ManagementSupport.Version(new { d.DiaryId, d.WeekNumber,d.StartDate,d.EndDate,d.TasksPerformed,d.ResultsAchieved,d.Difficulties,d.EvidenceFileUrl,d.EnterpriseRevisionRequired,d.LecturerRevisionRequired,d.IsConfirmedByEnterprise, d.EnterpriseComment, d.LecturerFeedback,RowVersion=Convert.ToHexString(d.RowVersion) });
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
        (a.Role == AppRoles.Student && p.StudentId == a.UserId) || (a.Role == AppRoles.Employer && p.Company?.CompanyNavigation?.UserId == a.UserId && InternshipCalendar.Accepted(p.Status,p.PlacementSource,p.EmployerDecision)) ||
        (a.Role == AppRoles.Lecturer && p.SupervisorLecturerId == a.UserId);
}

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
public record InternshipEligibility(decimal? MinimumGpa, int? MinimumCredits)
{
    public bool Configured => MinimumGpa is >= 0 and <= 4 && MinimumCredits is >= 0 and <= 1000;
    public string Label => Configured ? $"GPA tối thiểu {MinimumGpa:0.00}/4; tín chỉ tích lũy tối thiểu {MinimumCredits}." : "Chưa có điều kiện GPA/tín chỉ hợp lệ; chưa thể mở đăng ký.";
    public bool Allows(Student student) => Configured && student.Gpa is >= 0 and <= 4 && student.Gpa >= MinimumGpa && student.AccumulatedCredits >= MinimumCredits;
}
public sealed class InternshipPolicy(IConfiguration configuration)
{
    // Schema hiện hành chưa có cột ngưỡng theo đợt. Đọc cấu hình rõ ràng, không tự đoán điều kiện nhà trường.
    public InternshipEligibility ForRound(int roundId)
    {
        var round = configuration.GetSection($"Internship:Eligibility:Rounds:{roundId}");
        var section = round.Exists() ? round : configuration.GetSection("Internship:Eligibility:Default");
        return new(decimal.TryParse(section["MinimumGpa"], System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var gpa) ? gpa : null,
            int.TryParse(section["MinimumCredits"], out var credits) ? credits : null);
    }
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
    public static bool Working(InternshipRound r, DateTime now) => r.Status is "Open" or "InProgress" && DateOnly.FromDateTime(Local(now)) <= r.InternshipEnd;
    public static bool CanRead(InternshipPlacement p, InternshipActor a) => a.Role == AppRoles.Admin ||
        (a.Role == AppRoles.Student && p.StudentId == a.UserId) || (a.Role == AppRoles.Employer && p.CompanyId == a.UserId) ||
        (a.Role == AppRoles.Lecturer && p.SupervisorLecturerId == a.UserId);
}

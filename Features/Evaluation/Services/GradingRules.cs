using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Numerics;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class GradingRuleException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}
public sealed record GradingActor(int UserId, string Role);
internal static class GradingRules
{
    public static void Require(bool valid, string message, int status = 422, string? field = null)
    { if (!valid) throw new GradingRuleException(message, status, field); }
    public static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new GradingRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.", field: errors[0].MemberNames.FirstOrDefault());
    }
    public static async Task AuthorizeAsync(DoAnDbContext db, GradingActor actor, params string[] roles) => Require(roles.Contains(actor.Role) &&
        await db.Users.AnyAsync(u => u.UserId == actor.UserId && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == actor.Role) &&
            (actor.Role != AppRoles.Lecturer || u.Lecturer != null) && (actor.Role != AppRoles.Employer || u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved")),
        "Bạn không có quyền truy cập chức năng đánh giá này.", 403);
    public static bool Pair(string module, string evaluator) => module == "Internship" && evaluator is "Enterprise" or "InternshipLecturer" || module == "Thesis" && evaluator is "ThesisSupervisor" or "ThesisReviewer" or "ThesisEnterprise" or "DefenseCouncil";
    public static bool Precision(decimal value) => decimal.Round(value, 2) == value;
    public static decimal Total(IReadOnlyList<RubricCriterionRow> criteria, IReadOnlyList<EvaluationScoreForm> scores)
    {
        // Exact fractions avoid 1/3 decimal truncation rounding 1.665 down to 1.66.
        var values = scores.ToDictionary(s => s.CriteriaId, s => s.Score!.Value);
        BigInteger numerator = 0, denominator = 1;
        foreach (var c in criteria)
        {
            var n = new BigInteger(values[c.Id] * 100m) * new BigInteger(c.Weight * 100m);
            var d = new BigInteger(c.MaxScore * 100m) * 10;
            numerator = numerator * d + n * denominator; denominator *= d;
            var gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
            numerator /= gcd; denominator /= gcd;
        }
        var cents = BigInteger.DivRem(numerator, denominator, out var remainder);
        if (remainder * 2 >= denominator) cents++;
        return (decimal)cents / 100m;
    }
    public static void ValidateCriteria(IEnumerable<RubricCriterionRow> source)
    {
        var rows = source.ToArray();
        Require(rows.Length is > 0 and <= 50, "Mẫu đánh giá cần từ 1 đến 50 tiêu chí.");
        Require(rows.All(c => !string.IsNullOrWhiteSpace(c.Name) && c.Name.Trim().Length <= 250 && c.MaxScore is > 0 and <= 10 && c.Weight is > 0 and <= 100 &&
            Precision(c.MaxScore) && Precision(c.Weight) && c.Order >= 1), "Tiêu chí, điểm tối đa hoặc trọng số không hợp lệ (tối đa 2 chữ số thập phân).");
        Require(rows.Select(c => c.Order).Distinct().Count() == rows.Length, "Thứ tự tiêu chí không được trùng nhau.");
        Require(rows.Sum(c => c.Weight) == 100m, "Tổng trọng số các tiêu chí phải đúng 100%.");
    }
    public static async Task<long> RevisionAsync(DoAnDbContext db, string entity, int id)
    {
        var key = id.ToString(CultureInfo.InvariantCulture);
        return await db.AuditLogs.Where(l => l.EntityName == entity && l.EntityId == key).MaxAsync(l => (long?)l.LogId) ?? 0;
    }
    public static async Task LockTemplateAsync(DoAnDbContext db, int id)
    {
        if (db.Database.IsSqlServer()) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT TemplateId FROM dbo.RubricTemplates WITH (UPDLOCK, HOLDLOCK) WHERE TemplateId={id}");
    }
    public static async Task<RubricTemplate> TemplateAsync(DoAnDbContext db, int id, bool tracking = false)
    {
        var query = db.RubricTemplates.Include(t => t.RubricCriteria);
        var template = await (tracking ? query : query.AsNoTracking()).SingleOrDefaultAsync(t => t.TemplateId == id);
        Require(template is not null, "Không tìm thấy mẫu đánh giá.", 404);
        return template!;
    }
    public static IReadOnlyList<RubricCriterionRow> Rows(RubricTemplate template) => template.RubricCriteria.OrderBy(c => c.OrderIndex).ThenBy(c => c.CriteriaId)
        .Select(c => new RubricCriterionRow(c.CriteriaId, c.CriteriaName, c.MaxScore, c.WeightPercent, c.OrderIndex)).ToArray();
    public static async Task<string> VersionAsync(DoAnDbContext db, RubricTemplate template) => ManagementSupport.Version(new {
        template.TemplateId, template.TemplateName, template.ModuleType, template.EvaluatorType, template.IsActive,
        Criteria = Rows(template), Revision = await RevisionAsync(db, "RubricTemplate", template.TemplateId) });
    public static void Current(string? posted, string current) => Require(!string.IsNullOrEmpty(posted) && posted == current,
        "Dữ liệu hoặc phân công đã thay đổi. Vui lòng tải lại biểu mẫu trước khi lưu.", 409);
    public static void Log(DoAnDbContext db, TimeProvider clock, GradingActor actor, string action, string entity, int id, string detail) =>
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor.UserId, ActionType = action, EntityName = entity,
            EntityId = id.ToString(CultureInfo.InvariantCulture), DetailDescription = detail, CreatedAt = clock.GetUtcNow().UtcDateTime });
}

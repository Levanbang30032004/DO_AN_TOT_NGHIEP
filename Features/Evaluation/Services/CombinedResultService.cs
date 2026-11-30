using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed partial class CombinedResultService(DoAnDbContext db, FinalResultService courses,
    TimeProvider clock, IDataProtectionProvider protection, IMemoryCache cache)
{
    public const string Entity = "GV08.CombinedResult";
    private const string Published = "GV08.Published.v1", Withdrawn = "GV08.Withdrawn.v1";
    public const string Formula = "(Điểm thực tập × tín chỉ thực tập + điểm đồ án × tín chỉ đồ án) / tổng tín chỉ";
    private sealed record Receipt(int Format, int StudentId, string Key, string Reference, string Version, string Formula, CombinedSource Source);
    private sealed record Confirmation(int Actor, int StudentId, CombinedSelection Selection, string Reference, string Version, string Key, DateTime Expires);
    private sealed record Withdrawal(string Reason, long Publication, CombinedSelection? Selection);
    private IDataProtector Protector => protection.CreateProtector("DoAnTotNghiep.GV08.Confirmation.v1");
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task Authorize(int actor, string role)
    {
        GradingRules.Require(db.Stage3Enabled, "Chức năng cần schema GV-01 đến GV-07 đã kiểm chứng.", 409);
        await GradingRules.AuthorizeAsync(db, new(actor, role), AppRoles.Admin, AppRoles.Student);
    }
    public static decimal Calculate(decimal internship, decimal thesis, decimal? internshipCredits, decimal? thesisCredits)
    {
        GradingRules.Require(internship is >= 0 and <= 10 && thesis is >= 0 and <= 10, "Điểm học phần phải từ 0 đến 10.");
        GradingRules.Require(ValidCredits(internshipCredits) && ValidCredits(thesisCredits), "Thiếu hoặc sai số tín chỉ đã xác nhận.");
        return decimal.Round((internship * internshipCredits!.Value + thesis * thesisCredits!.Value) /
            (internshipCredits.Value + thesisCredits.Value), 2, MidpointRounding.AwayFromZero);
    }
    private static bool ValidCredits(decimal? value) => value is > 0 and <= 999.99m && decimal.Round(value.Value, 2) == value;
    private static Receipt? Read(AuditLog? log)
    {
        if (log?.ActionType != Published) return null;
        try {
            var r = JsonSerializer.Deserialize<Receipt>(log.DetailDescription ?? "");
            return r is { Format: 1, Source: not null } && r.Formula == Formula && Guid.TryParseExact(r.Key, "N", out _) &&
                log.ActorUserId > 0 && log.EntityId == r.StudentId.ToString() && !string.IsNullOrWhiteSpace(r.Reference) &&
                Calculate(r.Source.Internship.Score, r.Source.Thesis.Score, r.Source.Program.InternshipCredits, r.Source.Program.ThesisCredits) == r.Source.Final ? r : null;
        } catch (Exception e) when (e is JsonException or GradingRuleException or NullReferenceException or ArgumentException) { return null; }
    }
    private Task<AuditLog?> Last(int student) => db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.EntityId == student.ToString()).OrderByDescending(l => l.LogId).FirstOrDefaultAsync();
    private static string Snapshot(CombinedSource source) => ManagementSupport.Version(source);

    public async Task<CombinedPreview> PreviewAsync(int actor, CombinedPreviewForm form)
    {
        await Authorize(actor, AppRoles.Admin);
        var reference = ManagementSupport.Clean(form.Reference);
        GradingRules.Require(reference is { Length: <= 300 }, "Cần căn cứ lựa chọn hai đăng ký và kết quả (tối đa 300 ký tự).");
        var row = await Build(actor, AppRoles.Admin, form.StudentId, form.Selection);
        GradingRules.Require(row.Ready && !row.RequiresWithdrawal && row.PublishedScore == null, row.Reason ?? "Cần thu hồi công bố hiện tại trước khi lập bản mới.", 409);
        var expiry = Now.AddMinutes(20);
        var token = Protector.Protect(JsonSerializer.Serialize(new Confirmation(actor, form.StudentId, form.Selection, reference!, row.Version, Guid.NewGuid().ToString("N"), expiry)));
        return new(row, reference!, token, expiry);
    }
    private Confirmation Decode(int actor, string token)
    {
        Confirmation? c = null;
        try { c = JsonSerializer.Deserialize<Confirmation>(Protector.Unprotect(token)); }
        catch (Exception e) when (e is CryptographicException or JsonException or ArgumentException) { }
        GradingRules.Require(c != null && c.Actor == actor && c.Expires > Now && !string.IsNullOrWhiteSpace(c.Reference), "Xem trước đã hết hạn hoặc không thuộc tài khoản hiện tại.", 409);
        return c!;
    }
    private async Task Append(int actor, Confirmation c)
    {
        GradingRules.Require(c.Expires > Now, "Bản xem trước đã hết hạn. Hãy xem trước lại.", 409);
        var current = await Build(actor, AppRoles.Admin, c.StudentId, c.Selection);
        GradingRules.Require(current.Ready && !current.RequiresWithdrawal && current.PublishedScore == null && current.Version == c.Version,
            "Nguồn đã thay đổi hoặc yêu cầu đã xử lý. Hãy xem trước lại.", 409);
        ManagementSupport.Log(db, actor, Published, Entity, c.StudentId,
            JsonSerializer.Serialize(new Receipt(1, c.StudentId, c.Key, c.Reference, Snapshot(current.Source!), Formula, current.Source!)));
    }
    public async Task PublishAsync(int actor, int student, string token)
    {
        await Authorize(actor, AppRoles.Admin);
        var c = Decode(actor, token);
        GradingRules.Require(c.StudentId == student, "Bản xem trước không thuộc sinh viên này.", 409);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await Authorize(actor, AppRoles.Admin);
        await Append(actor, c);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    private static string BatchKey(Guid id) => "GV08.Batch:" + id.ToString("N");
    public async Task<CombinedBatch> PreviewBatchAsync(int actor, int[] ids, string reference)
    {
        await Authorize(actor, AppRoles.Admin);
        GradingRules.Require(ids.Length is > 0 and <= 100 && ids.Distinct().Count() == ids.Length, "Chọn từ 1 đến 100 sinh viên khác nhau.");
        GradingRules.Require(ManagementSupport.Clean(reference) is { Length: <= 300 }, "Cần căn cứ xác nhận danh sách (tối đa 300 ký tự).");
        var rows = new List<CombinedPreview>();
        foreach (var id in ids) {
            var row = await Build(actor, AppRoles.Admin, id, null);
            GradingRules.Require(row.Ready && row.Selection != null && !row.RequiresWithdrawal && row.PublishedScore == null,
                $"{row.Code}: {row.Reason ?? "Cần thu hồi kết quả hiện tại."}", 409);
            var s = row.Selection!;
            rows.Add(await PreviewAsync(actor, new() { StudentId = id, InternshipEnrollmentId = s.InternshipEnrollmentId, PlacementId = s.PlacementId,
                ThesisEnrollmentId = s.ThesisEnrollmentId, GroupMemberId = s.GroupMemberId, Reference = reference }));
        }
        var batch = new CombinedBatch(Guid.NewGuid(), actor, clock.GetUtcNow().AddMinutes(20), rows);
        cache.Set(BatchKey(batch.Id), batch, batch.Expires);
        return batch;
    }
    public async Task<CombinedBatch> BatchAsync(int actor, Guid id)
    {
        await Authorize(actor, AppRoles.Admin);
        GradingRules.Require(cache.TryGetValue<CombinedBatch>(BatchKey(id), out var b) && b != null && b.Owner == actor && b.Expires > clock.GetUtcNow(), "Danh sách hết hạn hoặc không thuộc tài khoản hiện tại.", 404);
        return b!;
    }
    public async Task PublishBatchAsync(int actor, Guid id)
    {
        var batch = await BatchAsync(actor, id);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await Authorize(actor, AppRoles.Admin);
        foreach (var row in batch.Rows) await Append(actor, Decode(actor, row.Token));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        cache.Remove(BatchKey(id));
    }
    public async Task WithdrawAsync(int actor, int student, CombinedWithdrawal form)
    {
        await Authorize(actor, AppRoles.Admin);
        var reason = ManagementSupport.Clean(form.Reason);
        GradingRules.Require(form.Confirm && reason is { Length: <= 500 }, "Cần lý do và xác nhận thu hồi.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await Authorize(actor, AppRoles.Admin);
        var current = await Build(actor, AppRoles.Admin, student, null);
        GradingRules.Require(current.Version == form.Version && current.RequiresWithdrawal, "Công bố đã thay đổi. Hãy tải lại trang.", 409);
        ManagementSupport.Log(db, actor, Withdrawn, Entity, student, JsonSerializer.Serialize(new Withdrawal(reason!, current.Revision, current.Selection)));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    public static string StatusText(string status) => status switch { "Ready" => "Đủ điều kiện", "Published" => "Đã công bố", "Review" => "Cần đối chiếu", _ => "Chưa đủ điều kiện" };
}

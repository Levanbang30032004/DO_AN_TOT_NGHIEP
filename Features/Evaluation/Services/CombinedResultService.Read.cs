using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class CombinedResultService
{
    public async Task<CombinedArchive> ArchiveAsync(int actor, long id)
    {
        await Authorize(actor, AppRoles.Admin);
        var log = await db.AuditLogs.AsNoTracking().Include(l => l.ActorUser).SingleOrDefaultAsync(l => l.EntityName == Entity && l.LogId == id);
        var receipt = Read(log);
        GradingRules.Require(receipt != null, "Không tìm thấy biên nhận công bố tổng hợp.", 404);
        return new(id, receipt!.StudentId, receipt.Reference, log!.ActorUser?.FullName ?? "Tài khoản lịch sử", log.CreatedAt, receipt.Source);
    }
    public async Task<CombinedDetails> DetailsAsync(int actor, int student)
    {
        await Authorize(actor, AppRoles.Admin);
        var result = await Build(actor, AppRoles.Admin, student, null);
        var enrollments = await Enrollments(student).OrderBy(e => e.EnrollmentId).ToArrayAsync();
        CombinedChoice Choice(Models.Entities.CourseEnrollment e, string module) => new(e.EnrollmentId,
            $"#{e.EnrollmentId} · {(module == "Internship" ? e.Scope.InternshipRound?.RoundName : e.Scope.ThesisRound?.RoundName)} · {e.Scope.ProgramVersion.ProgramCode} v{e.Scope.ProgramVersion.VersionNumber} · {e.RegistrationStatus}");
        var placements = await db.InternshipPlacements.AsNoTracking().Where(p => p.StudentId == student).OrderBy(p => p.PlacementId)
            .Select(p => new CombinedChoice(p.PlacementId, "#" + p.PlacementId + " · " + p.InternshipRound.RoundName)).ToArrayAsync();
        var members = await db.ThesisGroupMembers.AsNoTracking().Where(m => m.StudentId == student).OrderBy(m => m.GroupMemberId)
            .Select(m => new CombinedChoice(m.GroupMemberId, "#" + m.GroupMemberId + " · " + m.ThesisGroup.ThesisRound.RoundName + " · " + m.ThesisGroup.GroupName)).ToArrayAsync();
        var logs = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.EntityId == student.ToString()).OrderByDescending(l => l.LogId)
            .Select(l => new { Log = l, Actor = l.ActorUser == null ? "Tài khoản lịch sử" : l.ActorUser.FullName }).ToArrayAsync();
        var history = logs.Select(l => {
            var receipt = Read(l.Log); string? reason = receipt?.Reference;
            if (l.Log.ActionType == Withdrawn) try { reason = JsonSerializer.Deserialize<Withdrawal>(l.Log.DetailDescription ?? "")?.Reason; } catch (JsonException) { }
            return new CombinedHistory(l.Log.LogId, l.Log.CreatedAt, l.Actor, l.Log.ActionType == Published ? "Công bố" : "Thu hồi", receipt?.Source.Final, reason);
        }).ToArray();
        return new(result, enrollments.Where(e => e.InternshipRoundId != null).Select(e => Choice(e, "Internship")).ToArray(), placements,
            enrollments.Where(e => e.ThesisRoundId != null).Select(e => Choice(e, "Thesis")).ToArray(), members, history);
    }
    private async Task<List<CombinedCalculation>> Filtered(int actor, CombinedFilter filter)
    {
        var q = db.Students.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Search)) { var search = filter.Search.Trim(); q = q.Where(s => s.StudentCode.Contains(search) || s.StudentNavigation.FullName.Contains(search)); }
        if (filter.ClassId != null) q = q.Where(s => s.ClassId == filter.ClassId);
        // Use one enrollment scope for the combined program filters. Never the
        // student's newest mapping, and never different scopes per condition.
        if (filter.CohortId != null || filter.MajorId != null || filter.ProgramId != null || filter.InternshipRoundId != null || filter.ThesisRoundId != null)
            q = q.Where(s => db.CourseEnrollments.Any(e => e.StudentId == s.StudentId &&
                (filter.CohortId == null || e.Scope.ProgramVersion.CohortId == filter.CohortId) &&
                (filter.MajorId == null || e.Scope.ProgramVersion.MajorId == filter.MajorId) &&
                (filter.ProgramId == null || e.Scope.ProgramVersionId == filter.ProgramId) &&
                (filter.InternshipRoundId == null || db.CourseEnrollments.Any(i => i.StudentId == s.StudentId && i.InternshipRoundId == filter.InternshipRoundId && i.Scope.ProgramVersionId == e.Scope.ProgramVersionId)) &&
                (filter.ThesisRoundId == null || db.CourseEnrollments.Any(t => t.StudentId == s.StudentId && t.ThesisRoundId == filter.ThesisRoundId && t.Scope.ProgramVersionId == e.Scope.ProgramVersionId))));
        var profiles = await q.OrderBy(s => s.StudentCode).Select(s => new Profile(s.StudentId, s.StudentCode, s.StudentNavigation.FullName, s.Class.ClassName,
            s.TrainingProgramVersion == null ? "Chưa ánh xạ" : s.TrainingProgramVersion.ProgramCode + " v" + s.TrainingProgramVersion.VersionNumber)).Take(5001).ToArrayAsync();
        GradingRules.Require(profiles.Length <= 5000, "Danh sách quá lớn. Hãy lọc lớp hoặc khóa trước khi tổng hợp.");
        var keys = profiles.Select(p => p.StudentId.ToString()).ToArray();
        var logs = (await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && keys.Contains(l.EntityId!)).ToArrayAsync())
            .GroupBy(l => l.EntityId ?? "").ToDictionary(g => g.Key, g => g.MaxBy(l => l.LogId)!);
        var enrolled = (await db.CourseEnrollments.Select(e => e.StudentId).Distinct().ToArrayAsync()).ToHashSet();
        var rows = new List<CombinedCalculation>();
        foreach (var profile in profiles) {
            var id = profile.StudentId;
            logs.TryGetValue(id.ToString(), out var log);
            var row = await Build(actor, AppRoles.Admin, id, null, log, true, !enrolled.Contains(id), profile);
            if (row.Context is { } context &&
                (filter.CohortId != null && context.Program.CohortId != filter.CohortId || filter.MajorId != null && context.Program.MajorId != filter.MajorId ||
                 filter.ProgramId != null && context.Program.Id != filter.ProgramId || filter.InternshipRoundId != null && context.InternshipEnrollment.RoundId != filter.InternshipRoundId ||
                 filter.ThesisRoundId != null && context.ThesisEnrollment.RoundId != filter.ThesisRoundId)) continue;
            rows.Add(row);
        }
        return rows;
    }
    private static void Validate(CombinedFilter f) => GradingRules.Require(f.Status is null or "" or "Ready" or "Incomplete" or "Published" or "Review", "Trạng thái lọc không hợp lệ.", 400);
    public async Task<CombinedPage> PageAsync(int actor, CombinedFilter filter)
    {
        await Authorize(actor, AppRoles.Admin); Validate(filter);
        var all = await Filtered(actor, filter);
        var rows = all.Where(r => string.IsNullOrEmpty(filter.Status) || r.Status == filter.Status).ToArray();
        filter.Page = Math.Clamp(filter.Page, 1, Math.Max(1, (rows.Length + 19) / 20));
        return new(filter, rows.Skip((filter.Page - 1) * 20).Take(20).ToArray(), rows.Length, all.Count(r => r.Status == "Ready"), all.Count(r => r.Status == "Incomplete"),
            all.Count(r => r.Status == "Published"), all.Count(r => r.Status == "Review"),
            await db.Classes.OrderBy(c => c.ClassName).Select(c => new CombinedChoice(c.ClassId, c.ClassName)).ToArrayAsync(),
            await db.TrainingCohorts.OrderBy(c => c.CohortCode).Select(c => new CombinedChoice(c.CohortId, c.CohortCode)).ToArrayAsync(),
            await db.Majors.OrderBy(m => m.MajorName).Select(m => new CombinedChoice(m.MajorId, m.MajorName)).ToArrayAsync(),
            await db.TrainingProgramVersions.OrderBy(p => p.ProgramCode).ThenBy(p => p.VersionNumber).Select(p => new CombinedChoice(p.ProgramVersionId, p.ProgramCode + " v" + p.VersionNumber)).ToArrayAsync(),
            await db.InternshipRounds.OrderBy(r => r.RoundName).Select(r => new CombinedChoice(r.InternshipRoundId, r.RoundName)).ToArrayAsync(),
            await db.ThesisRounds.OrderBy(r => r.RoundName).Select(r => new CombinedChoice(r.ThesisRoundId, r.RoundName)).ToArrayAsync());
    }
    public async Task<byte[]> ExportAsync(int actor, CombinedFilter filter)
    {
        await Authorize(actor, AppRoles.Admin); Validate(filter);
        var rows = (await Filtered(actor, filter)).Where(r => string.IsNullOrEmpty(filter.Status) || r.Status == filter.Status).ToArray();
        return Workbook(rows);
    }
    public async Task<byte[]> StudentExportAsync(int student, int requestedStudent)
    {
        var row = await StudentAsync(student, requestedStudent);
        GradingRules.Require(row.PublishedScore != null, "Chưa có kết quả tổng hợp hiện hành được công bố.", 404);
        return Workbook([row]);
    }
    private static byte[] Workbook(IReadOnlyList<CombinedCalculation> rows)
    {
        using var book = new XLWorkbook(); var sheet = book.Worksheets.Add("Tong hop tin chi");
        string[] headers = ["Mã sinh viên", "Họ tên", "Lớp", "Khóa", "Ngành", "Chương trình", "Phiên bản", "Đợt thực tập", "Điểm thực tập đã công bố", "Tín chỉ thực tập", "Đợt đồ án", "Điểm đồ án đã công bố", "Tín chỉ đồ án", "Tổng tín chỉ", "Điểm tổng hợp dự kiến", "Điểm tổng hợp đã công bố", "Trạng thái", "Lý do", "Nguồn chương trình", "Biên nhận thực tập", "Biên nhận đồ án", "Công bố lúc (UTC)", "Công thức"];
        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];
        var index = 2;
        foreach (var row in rows) {
            var s = row.Source;
            var context = row.Context; var p = s?.Program ?? context?.Program;
            object?[] values = [row.Code, row.Name, row.Class, p?.Cohort, p?.Major, p?.Code, p?.Version,
                s?.InternshipEnrollment.Round ?? context?.InternshipEnrollment.Round, s?.Internship.Score ?? context?.Internship?.Score, p?.InternshipCredits,
                s?.ThesisEnrollment.Round ?? context?.ThesisEnrollment.Round, s?.Thesis.Score ?? context?.Thesis?.Score, p?.ThesisCredits,
                p == null ? null : p.InternshipCredits + p.ThesisCredits, s?.Final, row.PublishedScore, StatusText(row.Status), row.Reason,
                p?.Reference, s?.Internship.ReceiptId ?? context?.Internship?.ReceiptId, s?.Thesis.ReceiptId ?? context?.Thesis?.ReceiptId, row.PublishedAt?.ToString("O"), Formula];
            for (var c = 0; c < values.Length; c++) {
                var value = values[c]; var cell = sheet.Cell(index, c + 1);
                if (value is decimal number) { cell.Value = (double)number; cell.Style.NumberFormat.Format = "0.00"; }
                else if (value is int integer) cell.Value = integer;
                else if (value is long identity) cell.Value = identity;
                else cell.Value = value?.ToString() ?? ""; // Explicit string value; no formula interpretation.
            }
            index++;
        }
        sheet.Row(1).Style.Font.Bold = true; sheet.SheetView.FreezeRows(1); sheet.Columns(1, headers.Length).Width = 24;
        using var stream = new MemoryStream(); book.SaveAs(stream); return stream.ToArray();
    }
}

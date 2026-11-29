using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

public sealed class ThesisMilestoneService(DoAnDbContext db, TimeProvider clock)
{
    private static bool Editable(ThesisRound round) => round.Status is "Draft" or "Open" or "InProgress";
    private async Task<ThesisRound> RoundAsync(int id)
    {
        var round = await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(round is not null, "Không tìm thấy đợt khóa luận.", 404); return round!;
    }
    internal static async Task<string> VersionAsync(DoAnDbContext db, ThesisRound round) => ManagementSupport.Version(new {
        round.ThesisRoundId, round.Status, round.RegistrationEnd, round.DefenseDate,
        Milestones = await db.ThesisMilestones.AsNoTracking().Where(m => m.ThesisRoundId == round.ThesisRoundId).OrderBy(m => m.MilestoneId)
            .Select(m => new { m.MilestoneId, m.MilestoneName, m.Description, m.DueDate, m.OrderIndex }).ToArrayAsync(),
        Revision = await RevisionAsync(db, "ThesisMilestoneRound", round.ThesisRoundId)
    });
    internal static async Task<IReadOnlyList<ThesisMilestoneRow>> RowsAsync(DoAnDbContext db, ThesisRound round)
    {
        var rows = await db.ThesisMilestones.AsNoTracking().Where(m => m.ThesisRoundId == round.ThesisRoundId).OrderBy(m => m.OrderIndex).ThenBy(m => m.MilestoneId)
            .Select(m => new { Milestone = m, Submitted = m.ThesisSubmissions.Any() }).ToListAsync();
        var version = await VersionAsync(db, round); var last = rows.LastOrDefault()?.Milestone.MilestoneId;
        return rows.Select(x => new ThesisMilestoneRow(x.Milestone.MilestoneId, x.Milestone.MilestoneName, x.Milestone.Description,
            x.Milestone.DueDate, x.Milestone.OrderIndex, x.Milestone.MilestoneId == last, version, x.Submitted)).ToArray();
    }
    public async Task<ThesisMilestonePage> ListAsync(int roundId, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin); var round = await RoundAsync(roundId);
        return new(roundId, round.RoundName, await VersionAsync(db, round), await RowsAsync(db, round), Editable(round));
    }
    public Task<int> SaveAsync(int roundId, int id, ThesisMilestoneForm form, ThesisActor actor) => WriteAsync(db, roundId, actor, [AppRoles.Admin], async () => {
        Validate(form); var round = await RoundAsync(roundId); Current(await VersionAsync(db, round), form.Version);
        Require(Editable(round), "Không sửa mốc khi đợt đã sang bảo vệ hoặc đã đóng.", 409);
        var due = Utc(form.DueDate!.Value);
        Require(due > round.RegistrationEnd, "Hạn mốc phải sau thời gian đăng ký.", field: nameof(form.DueDate));
        Require(round.DefenseDate is null || DateOnly.FromDateTime(Local(due)) <= round.DefenseDate, "Hạn mốc không được sau ngày bảo vệ.", field: nameof(form.DueDate));
        var rows = await db.ThesisMilestones.Where(m => m.ThesisRoundId == roundId).ToListAsync();
        var milestone = id == 0 ? new ThesisMilestone { ThesisRoundId = roundId } : rows.SingleOrDefault(m => m.MilestoneId == id);
        Require(milestone is not null, "Không tìm thấy mốc trong đợt này.", 404);
        var hasSubmissions = await db.ThesisSubmissions.AnyAsync(s => s.ThesisRoundId == roundId);
        Require(!hasSubmissions || id != 0 && milestone!.OrderIndex == form.Order,
            "Đợt đã có bài nộp; không thêm hoặc đổi thứ tự mốc để giữ nguyên ý nghĩa mốc cuối.", 409);
        Require(rows.All(m => m.MilestoneId == id || m.OrderIndex != form.Order), "Thứ tự mốc đã được sử dụng.", field: nameof(form.Order));
        Require(rows.All(m => m.MilestoneId == id || (m.OrderIndex < form.Order ? m.DueDate < due : m.DueDate > due)),
            "Hạn nộp phải tăng theo thứ tự mốc.", field: nameof(form.DueDate));
        if (id != 0 && hasSubmissions && due != milestone!.DueDate)
            Require(due >= milestone.DueDate, "Khi đã có bài nộp chỉ được gia hạn, không rút ngắn hạn cũ.", field: nameof(form.DueDate));
        var changed = id==0 || milestone!.MilestoneName!=form.Name.Trim() || milestone.DueDate!=due || milestone.OrderIndex!=form.Order || milestone.Description!=ManagementSupport.Clean(form.Description);
        if(id!=0&&changed)Log(db,clock,actor,"GV05.MilestoneBeforeEdit","ThesisMilestoneRound",roundId,System.Text.Json.JsonSerializer.Serialize(new{milestone!.MilestoneId,milestone.MilestoneName,milestone.Description,milestone.OrderIndex,milestone.DueDate}));
        milestone!.MilestoneName = form.Name.Trim(); milestone.Description = ManagementSupport.Clean(form.Description); milestone.OrderIndex = form.Order; milestone.DueDate = due;
        if (id == 0) db.ThesisMilestones.Add(milestone);
        if(changed) await NotificationEvents.MilestoneAsync(db,roundId,clock.GetUtcNow().UtcDateTime,id==0);
        Log(db, clock, actor, id == 0 ? "Thesis.MilestoneCreated" : "Thesis.MilestoneUpdated", "ThesisMilestoneRound", roundId); return roundId;
    });
    public Task<int> DeleteAsync(int roundId, int id, ThesisVersionForm form, ThesisActor actor) => WriteAsync(db, roundId, actor, [AppRoles.Admin], async () => {
        Validate(form); var round = await RoundAsync(roundId); Current(await VersionAsync(db, round), form.Version);
        Require(Editable(round) && !await db.ThesisSubmissions.AnyAsync(s => s.ThesisRoundId == roundId), "Không xóa mốc khi đợt đã có bài nộp hoặc đã sang bảo vệ/đóng.", 409);
        var milestone = await db.ThesisMilestones.SingleOrDefaultAsync(m => m.MilestoneId == id && m.ThesisRoundId == roundId);
        Require(milestone is not null, "Không tìm thấy mốc trong đợt này.", 404); db.ThesisMilestones.Remove(milestone!);
        Log(db, clock, actor, "Thesis.MilestoneDeleted", "ThesisMilestoneRound", roundId); return roundId;
    });
    public async Task<ThesisProgressPage> ProgressAsync(int roundId, int page, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin); var round = await RoundAsync(roundId);
        var groups = db.ThesisGroups.AsNoTracking().Where(g => g.ThesisRoundId == roundId && g.ThesisRegistrations.Any(r => r.Status == "Approved"));
        var count = await groups.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (count + 19) / 20));
        var names = await groups.OrderBy(g => g.GroupId).Skip((page - 1) * 20).Take(20).Select(g => new { g.GroupId, g.GroupName }).ToArrayAsync();
        var milestones = await db.ThesisMilestones.AsNoTracking().Where(m => m.ThesisRoundId == roundId).OrderBy(m => m.OrderIndex).ToArrayAsync();
        var latest = await db.ThesisSubmissions.AsNoTracking().Where(s => s.ThesisRoundId == roundId && groups.Any(g => g.GroupId == s.GroupId) &&
            !db.ThesisSubmissions.Any(newer => newer.GroupId == s.GroupId && newer.MilestoneId == s.MilestoneId && newer.VersionNumber > s.VersionNumber))
            .Select(s => new { s.GroupId, s.MilestoneId, s.VersionNumber, s.SubmittedAt, s.Status }).ToArrayAsync();
        var lookup = latest.ToDictionary(s => (s.GroupId, s.MilestoneId)); var due = milestones.ToDictionary(m => m.MilestoneId, m => m.DueDate);
        var cells = names.SelectMany(g => milestones.Select(m => {
            lookup.TryGetValue((g.GroupId, m.MilestoneId), out var submission);
            return new ThesisProgressCell(g.GroupId, g.GroupName, m.MilestoneId, m.MilestoneName, m.DueDate, submission?.SubmittedAt, submission?.VersionNumber, submission?.Status);
        })).ToArray();
        var onTime = latest.Count(s => s.SubmittedAt <= due[s.MilestoneId]);
        var missing = count * milestones.Length - latest.Length;
        var overdueMissing = count * milestones.Count(m => clock.GetUtcNow().UtcDateTime > m.DueDate) - latest.Count(s => clock.GetUtcNow().UtcDateTime > due[s.MilestoneId]);
        return new(roundId, round.RoundName, cells, page, count, onTime, latest.Length - onTime, missing, overdueMissing);
    }
}

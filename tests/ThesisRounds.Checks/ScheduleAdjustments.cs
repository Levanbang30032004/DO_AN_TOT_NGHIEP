using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ThesisRoundsChecks;

internal static partial class Entry
{
    private static async Task ScheduleAdjustments(TestApp app, Checks c)
    {
        // Remove only the deliberate failure hook left by Run, in this isolated SQLite RAM app.
        await app.ReadAsync(db => db.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS refuse_thesis_audit"));
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var end = now.AddDays(2).AddHours(7);
        var refs = await app.ReadAsync(async db => (Term: await db.AcademicTerms.Select(t => t.TermId).FirstAsync(), Department: await db.Departments.Select(d => d.DepartmentId).FirstAsync()));
        using var admin = await c.Login("admin");
        var create = new Dictionary<string, string> {
            ["Name"] = "Schedule adjustment checks", ["TermId"] = refs.Term.ToString(), ["DepartmentId"] = refs.Department.ToString(), ["MaxGroupSize"] = "3",
            ["TopicProposalEnd"] = now.AddHours(4).ToString("yyyy-MM-ddTHH:mm"), ["RegistrationStart"] = now.AddHours(5).ToString("yyyy-MM-ddTHH:mm"),
            ["RegistrationEnd"] = end.ToString("yyyy-MM-ddTHH:mm"), ["DefenseDate"] = now.AddDays(6).ToString("yyyy-MM-dd")
        };
        c.That(Checks.Redirect(await Checks.Post(admin, Root + "/Create", Root + "/Create", create)), "Schedule fixture created only in SQLite RAM");
        var id = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == create["Name"]).Select(r => r.ThesisRoundId).SingleAsync());
        // Set up an already-open round without changing or resetting any shared SQL fixture.
        await app.ReadAsync(async db => { var r = await db.ThesisRounds.SingleAsync(r => r.ThesisRoundId == id); r.Status = "Open"; await db.SaveChangesAsync(); return 0; });
        var url = Root + "/AdjustSchedule/" + id;
        using var anonymous = app.Client();
        c.That(Checks.Denied(await anonymous.GetAsync(url)), "Anonymous cannot view schedule adjustment");
        foreach (var role in new[] { "student", "lecturer", "employer" }) {
            using var client = await c.Login(role);
            c.That(Checks.Denied(await client.GetAsync(url)), role + " cannot view schedule adjustment");
            c.That(Checks.Denied(await client.PostAsync(url, Checks.Form())), role + " cannot submit schedule adjustment");
        }
        c.That((await admin.PostAsync(url, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Schedule adjustment requires CSRF token");
        var html = await admin.GetStringAsync(url);
        c.That(html.Contains("datetime-local") && Checks.Decode(html).Contains("Hiện tại:") && html.Contains("name=\"Reason\"") && html.Contains("name=\"Confirm\""), "Adjustment form shows old dates, new inputs, reason and confirmation");
        var oldStatusVersion = StatusVersion(await admin.GetStringAsync(Root), id);
        Dictionary<string, string> Values(string source) => new(create) { ["Version"] = Checks.Field(source, "Version"), ["Reason"] = "Thông báo điều chỉnh kế hoạch kiểm thử", ["Confirm"] = "true" };
        async Task<string> State() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Round = await db.ThesisRounds.AsNoTracking().SingleAsync(r => r.ThesisRoundId == id),
            AuditCount = await db.AuditLogs.CountAsync(l => l.EntityName == "ThesisRound" && l.EntityId == id.ToString())
        }));
        var baseline = await State();
        foreach (var change in new[] { ("Reason", " "), ("Confirm", "false"), ("Version", ""), ("RegistrationEnd", create["RegistrationStart"]), ("DefenseDate", ""), ("DefenseDate", now.ToString("yyyy-MM-dd")) }) {
            var invalid = Values(html); invalid[change.Item1] = change.Item2;
            c.That((int)(await admin.PostAsync(url, WithToken(invalid, html))).StatusCode == 422, "Invalid schedule adjustment rejected: " + change.Item1);
        }
        c.That((int)(await admin.PostAsync(url, WithToken(Values(html), html))).StatusCode == 422, "Unchanged schedule is rejected");
        c.That(await State() == baseline, "Invalid adjustments preserve dates, state and audit");
        var extended = Values(html); extended["RegistrationEnd"] = end.AddDays(1).ToString("yyyy-MM-ddTHH:mm"); extended["Name"] = "Forged rename"; extended["Status"] = "Closed";
        c.That(Checks.Redirect(await admin.PostAsync(url, WithToken(extended, html))), "Admin can extend an Open round with reason and confirmation");
        var saved = await app.ReadAsync(db => db.ThesisRounds.AsNoTracking().SingleAsync(r => r.ThesisRoundId == id));
        c.That(saved.RegistrationEnd == DateTime.Parse(extended["RegistrationEnd"]).AddHours(-7) && saved.Status == "Open" && saved.RoundName == create["Name"] && saved.DepartmentId == refs.Department && saved.MaxGroupSize == 3,
            "Adjustment stores UTC, preserves state and ignores forged identity fields");
        var audit = await app.ReadAsync(db => db.AuditLogs.SingleAsync(l => l.ActionType == "Thesis.RoundScheduleAdjusted" && l.EntityId == id.ToString()));
        using (var detail = JsonDocument.Parse(audit.DetailDescription!)) {
            c.That(audit.ActorUserId == await c.Id("admin") && audit.CreatedAt != default && detail.RootElement.GetProperty("Reason").GetString() == extended["Reason"] &&
                detail.RootElement.GetProperty("Before").GetProperty("RegistrationEnd").GetDateTime() == DateTime.Parse(create["RegistrationEnd"]) &&
                detail.RootElement.GetProperty("After").GetProperty("RegistrationEnd").GetDateTime() == DateTime.Parse(extended["RegistrationEnd"]), "Audit preserves actor, time, reason and complete old/new schedule");
        }
        var afterExtension = await State();
        c.That((int)(await admin.PostAsync(url, WithToken(extended, html))).StatusCode == 409, "Replayed adjustment form cannot overwrite newer schedule");
        var list = await admin.GetStringAsync(Root);
        c.That((int)(await admin.PostAsync(Root + "/SetStatus/" + id, WithToken(new() { ["Version"] = oldStatusVersion, ["Decision"] = "InProgress" }, list))).StatusCode == 409, "Schedule change invalidates old status confirmation token");
        c.That(await State() == afterExtension, "Stale forms preserve adjusted dates and audit history");
        await app.ReadAsync(async db => {
            var service = new ThesisRoundService(db, app.Clock, new(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()));
            var student = await db.Users.Where(u => u.Email == "student@example.invalid").Select(u => u.UserId).SingleAsync();
            try { await service.ScheduleFormAsync(id, new(student, "Admin")); c.That(false, "Forged service actor must fail"); }
            catch (ThesisRoundRuleException e) { c.That(e.Status == 403, "Schedule service rechecks the real Admin role"); }
            return 0;
        });
        html = await admin.GetStringAsync(url);
        var shortened = Values(html); shortened["RegistrationEnd"] = now.AddHours(7).AddMinutes(-1).ToString("yyyy-MM-ddTHH:mm");
        c.That(Checks.Redirect(await admin.PostAsync(url, WithToken(shortened, html))), "Admin can shorten a valid registration window with a recorded reason");
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == id).Select(r => r.Status).SingleAsync()) == "Open", "Shortening a schedule does not automatically advance status");
        html = await admin.GetStringAsync(url); var unchanged = await State(); var failure = Values(html); failure["RegistrationEnd"] = end.ToString("yyyy-MM-ddTHH:mm");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_schedule_audit BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Thesis.RoundScheduleAdjusted' BEGIN SELECT RAISE(ABORT,'fixture audit failure'); END;"); return 0; });
        c.That((int)(await admin.PostAsync(url, WithToken(failure, html))).StatusCode == 409, "Audit failure returns a recoverable schedule response");
        c.That(await State() == unchanged, "Failed audit rolls back all schedule fields atomically");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_schedule_audit"); var r = await db.ThesisRounds.SingleAsync(r => r.ThesisRoundId == id); r.Status = "Closed"; await db.SaveChangesAsync(); return 0; });
        var closedState = await State();
        c.That((int)(await admin.GetAsync(url)).StatusCode == 409 && (int)(await admin.PostAsync(url, WithToken(failure, html))).StatusCode == 409, "Closed round cannot be rescheduled or reopened");
        c.That(await State() == closedState, "Rejected closed-round adjustment leaves data intact");
        var boundary = now.AddHours(2);
        c.That(!ThesisRoundTransition.Preview("Open", false, boundary, null, boundary).CanAttempt &&
            ThesisRoundTransition.Preview("Open", false, boundary, null, boundary.AddTicks(1)).CanAttempt, "UI timing matches strict registration-end boundary");
        c.That(!ThesisRoundTransition.Preview("InProgress", false, now, DateOnly.FromDateTime(now.AddHours(7)).AddDays(1), now).CanAttempt,
            "UI blocks next stage before Vietnamese defense date");
    }
}

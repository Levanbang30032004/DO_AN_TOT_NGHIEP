using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ThesisWorkflowChecks;

internal static partial class Entry
{
    private static async Task AutomaticMatching(Checks parent)
    {
        using var app = new TestApp(); app.UseAcceptedThesisEnrollments = true;
        app.AdditionalConfiguration["Stage3:Enabled"] = "false"; // This nested factory is SQLite RAM, independent of local main configuration.
        app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"] = "2.5";
        app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"] = "90";
        await app.SeedAsync();
        var c = new Checks(app, parent); var f = await Fixture(app, c);
        async Task<T> Auto<T>(Func<ThesisMatchingService, Task<T>> action)
        { using var scope = app.Services.CreateScope(); return await action(scope.ServiceProvider.GetRequiredService<ThesisMatchingService>()); }
        Task<ThesisMatchingPage> Preview() => Auto(s => s.PreviewAsync(f.Round, f.AdminActor));
        Task<int> Confirm(string version) => Auto(s => s.ConfirmAsync(f.Round, new() { Version = version }, f.AdminActor));
        Task Edit(Func<DoAnDbContext, Task> change) => app.ReadAsync(async db => { await change(db); await db.SaveChangesAsync(); return 0; });
        Task<string> Snapshot() => app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Wishes = await db.ThesisRegistrations.AsNoTracking().OrderBy(r => r.RegistrationId)
                .Select(r => new { r.RegistrationId, r.TopicId, r.Status, r.ApprovedAt }).ToArrayAsync(),
            Groups = await db.ThesisGroups.AsNoTracking().OrderBy(g => g.GroupId)
                .Select(g => new { g.GroupId, g.Status, g.SupervisorLecturerId, g.ReviewerLecturerId }).ToArrayAsync(),
            Audit = await db.AuditLogs.CountAsync()
        }));
        foreach (var (group, actor) in new[] { (f.Group, f.Student), (f.GroupB, new ThesisActor(f.B, AppRoles.Student)), (f.GroupC, new ThesisActor(f.C, AppRoles.Student)) })
            await Use(app, async s => await s.Reg.SaveAsync(group, await Wish(app, f, group, actor), actor));
        var before = await Snapshot();
        var early = await Preview();
        c.That(!early.CanConfirm && early.BlockReason is not null, "Automatic preview explains why registration must end first");
        await Reject(c, () => Confirm(early.Version), 409, "Automatic confirmation cannot run before registration closes");
        var end = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == f.Round).Select(r => r.RegistrationEnd).SingleAsync());
        app.Clock.Advance(end - app.Clock.GetUtcNow().UtcDateTime);
        c.That(!(await Preview()).CanConfirm, "Automatic matching is blocked exactly at RegistrationEnd");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        var baseline = await Preview();
        c.That(baseline.Matched == 2 && baseline.Unmatched == 1 && baseline.Preserved == 0, "Preview allocates only available topic capacities");
        c.That(baseline.Rows.Select(r => r.GroupId).SequenceEqual(new[] { f.Group, f.GroupB, f.GroupC }), "Equal group GPA uses ascending GroupId deterministically");
        c.That(baseline.Rows[0].Priority == 1 && baseline.Rows[1].Priority == 2 && baseline.Rows[1].MemberCount == 1, "Single-person group falls back to its second wish when first is full");
        c.That((await Preview()).Version == baseline.Version && before == await Snapshot(), "Repeated previews are deterministic and write no groups, wishes or audit");
        await Reject(c, () => Confirm(new string('0', 64)), 409, "Forged preview version is rejected");
        await Reject(c, () => Confirm(""), 422, "Automatic confirmation requires a valid version form");
        await Reject(c, () => Auto(s => s.PreviewAsync(f.Round, f.Student)), 403, "Student cannot inspect automatic allocation");
        await Reject(c, () => Auto(s => s.ConfirmAsync(f.Round, new() { Version = baseline.Version }, f.Teacher)), 403, "Lecturer cannot confirm automatic allocation");
        await Reject(c, () => Auto(s => s.PreviewAsync(int.MaxValue, f.AdminActor)), 404, "Unknown automatic allocation round returns 404");

        await Edit(async db => { (await db.Students.FindAsync(f.Owner))!.Gpa = 4m; (await db.Students.FindAsync(f.Member))!.Gpa = 2m; (await db.Students.FindAsync(f.B))!.Gpa = 3.1m; });
        var averaged = await Preview();
        c.That(averaged.Rows[0].GroupId == f.GroupB && averaged.Rows.Single(r => r.GroupId == f.Group).Gpa == 3m, "Ranking averages every active member rather than only the representative");
        await Reject(c, () => Confirm(baseline.Version), 409, "GPA changes invalidate an earlier preview before writing");
        await Edit(async db => { foreach (var id in new[] { f.Owner, f.Member, f.B }) (await db.Students.FindAsync(id))!.Gpa = 3m; });
        await Edit(async db => (await db.Students.FindAsync(f.Member))!.Gpa = null);
        var missing = await Preview();
        c.That(missing.Rows.Single(r => r.GroupId == f.Group).Outcome == "Unmatched" && missing.Matched == 2, "Missing one active member GPA excludes the whole group while other groups continue");
        await Edit(async db => (await db.Students.FindAsync(f.Member))!.Gpa = 3m);
        await Edit(async db => (await db.Users.FindAsync(f.Member))!.IsActive = false);
        c.That((await Preview()).Rows.Single(r => r.GroupId == f.Group).Reason.Contains("tài khoản"), "Inactive Student membership blocks automatic matching");
        await Edit(async db => (await db.Users.FindAsync(f.Member))!.IsActive = true);

        // Real representative transfer invalidates the snapshot, even though its mean GPA is unchanged.
        var priorTransfer = await Preview();
        await Use(app, async s => { await s.Group.TransferAsync(f.Group, new() { Version = (await s.Group.DetailsAsync(f.Group, f.Owner)).Version, SuccessorStudentId = f.Member }, f.Owner); return 0; });
        await Reject(c, () => Confirm(priorTransfer.Version), 409, "Representative transfer invalidates the complete round preview");
        c.That((await Preview()).Rows.Single(r => r.GroupId == f.Group).Gpa == 3m, "Representative transfer preserves the group mean GPA");

        foreach (var (label, mutate, restore) in new (string, Func<DoAnDbContext, Task>, Func<DoAnDbContext, Task>)[] {
            ("topic capacity", async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.MaxGroupCount = 2, async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.MaxGroupCount = 1),
            ("supervisor quota", async db => (await db.Lecturers.FindAsync(f.Supervisor))!.MaxThesisQuota = 0, async db => (await db.Lecturers.FindAsync(f.Supervisor))!.MaxThesisQuota = 1),
            ("supervisor activity", async db => (await db.Users.FindAsync(f.Supervisor))!.IsActive = false, async db => (await db.Users.FindAsync(f.Supervisor))!.IsActive = true),
            ("topic approval", async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.ApprovalStatus = "Rejected", async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.ApprovalStatus = "Approved"),
            ("topic size", async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.MaxStudentsPerGroup = 1, async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.MaxStudentsPerGroup = 3),
            ("topic lecturer department", async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.LecturerId = f.OtherLecturer, async db => (await db.ThesisTopics.FindAsync(f.Topic1))!.LecturerId = f.Supervisor)
        })
        {
            var old = await Preview(); await Edit(mutate);
            await Reject(c, () => Confirm(old.Version), 409, "Changed " + label + " invalidates the preview");
            var recomputed = await Preview();
            c.That(label == "topic capacity" ? recomputed.Rows.Count(r => r.TopicId == f.Topic1) == 1 :
                recomputed.Rows.Single(r => r.GroupId == f.Group).TopicId != f.Topic1, "Recomputed preview respects changed " + label);
            await Edit(restore);
        }
        // Distinct topic capacities share one lecturer quota.
        await Edit(async db => (await db.ThesisTopics.FindAsync(f.Topic2))!.LecturerId = f.Supervisor);
        c.That((await Preview()).Matched == 1, "Different topics share the same per-round supervisor quota");
        await Edit(async db => (await db.ThesisTopics.FindAsync(f.Topic2))!.LecturerId = f.Supervisor2);
        // A third preference can be selected after both earlier choices are unavailable.
        await Edit(async db => {
            var t = await db.ThesisTopics.FindAsync(f.SmallTopic); t!.MaxStudentsPerGroup = 3; t.LecturerId = f.Supervisor2;
            db.ThesisRegistrations.Add(new() { GroupId = f.GroupC, ThesisRoundId = f.Round, TopicId = f.SmallTopic, PriorityOrder = 3, Status = "Pending", RegisteredAt = app.Clock.GetUtcNow().UtcDateTime });
        });
        c.That((await Preview()).Rows.Single(r => r.GroupId == f.GroupC).Priority == 3, "Matching tries third preference after first and second exhaust capacity");
        await Edit(async db => db.ThesisRegistrations.Remove(await db.ThesisRegistrations.SingleAsync(r => r.GroupId == f.GroupC && r.PriorityOrder == 3)));

        var url = AdminRoot + "/Matching/" + f.Round;
        using var anonymous = app.Client(); c.That(Checks.Denied(await anonymous.GetAsync(url)), "Anonymous cannot open automatic preview");
        foreach (var name in new[] { "student", "lecturer", "employer" })
        {
            using var other = await c.Login(name);
            c.That(Checks.Denied(await other.GetAsync(url)) && Checks.Denied(await other.PostAsync(url + "/Confirm", Checks.Form())), "Only Admin can GET/POST automatic matching: " + name);
        }
        using var admin = await c.Login("admin");
        var html = await admin.GetStringAsync(url);
        c.That(Checks.Decode(html).Contains("Xem trước ghép tự động") && html.Contains("data-matching-group"), "Admin preview renders proposed results through MVC");
        c.That((await admin.PostAsync(url + "/Confirm", Checks.Form(("Version", Checks.Field(html, "Version"))))).StatusCode == HttpStatusCode.BadRequest, "Automatic confirmation enforces CSRF");
        c.That((await Checks.Post(admin, url, url + "/Confirm", new() { ["Version"] = "bad" })).StatusCode == HttpStatusCode.UnprocessableEntity, "Invalid HTTP matching form is redisplayed with 422");
        var oldVersion = (await Preview()).Version;
        await Edit(async db => (await db.Lecturers.FindAsync(f.Supervisor2))!.MaxThesisQuota = 1);
        var staleResponse = await Checks.Post(admin, url, url + "/Confirm", new() { ["Version"] = oldVersion });
        c.That(staleResponse.StatusCode == HttpStatusCode.Conflict && Checks.Decode(await staleResponse.Content.ReadAsStringAsync()).Contains("Dữ liệu đã thay đổi"), "Stale HTTP confirmation shows 409 and a fresh preview");
        await Edit(async db => (await db.Lecturers.FindAsync(f.Supervisor2))!.MaxThesisQuota = 2);

        var atomic = await Preview(); var beforeRollback = await Snapshot();
        using (var scope = app.Services.CreateScope())
        {
            var source = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            using var db = new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlite(source.Database.GetDbConnection(), contextOwnsConnection: false).AddInterceptors(new FailAudit()).Options);
            try { await new ThesisMatchingService(db, app.Clock, scope.ServiceProvider.GetRequiredService<ThesisEligibilityPolicy>()).ConfirmAsync(f.Round, new() { Version = atomic.Version }, f.AdminActor); throw new InvalidOperationException("Expected injected audit failure."); }
            catch (DbUpdateException) { c.That(true, "Audit failure rejects automatic allocation transaction"); }
        }
        c.That(beforeRollback == await Snapshot(), "Failed batch rolls back every assignment, preference status and audit row");

        using var secondAdmin = await c.Login("admin");
        var tokenA = Checks.Token(await admin.GetStringAsync(url)); var tokenB = Checks.Token(await secondAdmin.GetStringAsync(url));
        var concurrentVersion = (await Preview()).Version;
        async Task<HttpResponseMessage> PostBatch(HttpClient client, string token) => await client.PostAsync(url + "/Confirm", Checks.Form(
            ("__RequestVerificationToken", token), ("Version", concurrentVersion), ("roundId", f.OtherRound.ToString()),
            ("TopicId", f.PendingTopic.ToString()), ("SupervisorId", f.OtherLecturer.ToString())));
        var concurrent = await Task.WhenAll(PostBatch(admin, tokenA), PostBatch(secondAdmin, tokenB));
        c.That(concurrent.Count(Checks.Redirect) == 1 && concurrent.Count(r => r.StatusCode == HttpStatusCode.Conflict) == 1, "Two concurrent Admin confirmations commit once and reject the competing form");
        var after = await Preview();
        c.That(after.Preserved == 2 && after.Matched == 0 && after.Unmatched == 1, "Confirmed groups are preserved and unmatched group remains pending");
        c.That(await app.ReadAsync(db => db.ThesisRegistrations.CountAsync(r => r.Status == "Approved" && r.ThesisRoundId == f.Round)) == 2 &&
            await app.ReadAsync(db => db.ThesisRegistrations.CountAsync(r => r.Status == "Approved" && r.ThesisRoundId == f.OtherRound)) == 0, "Batch uses route round and ignores forged topic/supervisor fields");
        await Reject(c, () => Confirm(concurrentVersion), 409, "Replaying a confirmed preview cannot allocate or overwrite again");
        await Reject(c, () => Confirm(after.Version), 409, "Confirming a preview with no new matches is rejected");
        var official = await app.ReadAsync(db => db.ThesisGroups.Where(g => g.ThesisRoundId == f.Round && g.SupervisorLecturerId != null).OrderBy(g => g.GroupId)
            .Select(g => new { g.GroupId, g.SupervisorLecturerId, g.ReviewerLecturerId, g.Status }).ToArrayAsync());
        c.That(official.All(g => g.ReviewerLecturerId == null && g.Status == "Registered"), "Automatic assignment sets supervisor and leaves reviewer for explicit Admin assignment");
        c.That(await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.ActionType == "Thesis.AutoTopicAssigned")) == 2 &&
            await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.ActionType == "Thesis.AutoMatchingConfirmed")) == 1, "Each assignment and its batch have transactional audit records");

        // A later run may fill newly available places without replacing settled results.
        await Edit(async db => { (await db.ThesisTopics.FindAsync(f.Topic2))!.MaxGroupCount = 2; (await db.ThesisRounds.FindAsync(f.Round))!.Status = "InProgress"; });
        var later = await Preview(); c.That(later.Matched == 1 && later.Preserved == 2, "A later preview only fills remaining unassigned groups");
        await Confirm(later.Version);
        c.That(await app.ReadAsync(db => db.ThesisGroups.Where(g => g.GroupId == f.GroupC).Select(g => g.Status).SingleAsync()) == "InProgress", "Automatic allocation during InProgress starts only its newly matched group");
        c.That(JsonSerializer.Serialize(official) == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.ThesisGroups.Where(g => g.GroupId == f.Group || g.GroupId == f.GroupB).OrderBy(g => g.GroupId)
            .Select(g => new { g.GroupId, g.SupervisorLecturerId, g.ReviewerLecturerId, g.Status }).ToArrayAsync())), "Later run preserves every previously settled group assignment");
        foreach (var state in new[] { "Draft", "Defense", "Closed" })
        {
            await Edit(async db => (await db.ThesisRounds.FindAsync(f.Round))!.Status = state);
            var locked = await Preview();
            c.That(!locked.CanConfirm && locked.BlockReason is not null, state + " round blocks automatic allocation");
            await Reject(c, () => Confirm(locked.Version), 409, state + " state also blocks confirmation at the service");
        }
    }
}

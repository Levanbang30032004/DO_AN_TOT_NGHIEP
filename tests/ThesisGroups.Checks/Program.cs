using System.Data.Common;
using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Models.ViewModels;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ThesisGroupsChecks;

internal static class Entry
{
    private const string Root = "/Student/ThesisGroups";
    public static async Task Main(string[] args)
    {
        Checks? checks = null;
        try
        {
            if (args.Length != 0) throw new InvalidOperationException("Only SQLite RAM/TestServer is supported; no SQL arguments are accepted.");
            using var app = new TestApp();
            await app.ReadAsync(db => {
                if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new InvalidOperationException("SQLite RAM required before creating fixtures.");
                return Task.FromResult(0);
            });
            await app.SeedAsync(); checks = new Checks(app);
            Policy(checks);
            await Run(app, checks);
            Console.WriteLine($"Passed: {checks.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. Illustrative academic thresholds are test fixtures, not official school rules. No main SQL Server accessed.");
        }
        catch (Exception error) { Console.Error.WriteLine($"Passed: {checks?.Passed ?? 0}, Failed: 1, Skipped: 0\n{error}"); Environment.ExitCode = 1; }
    }
    private static void Policy(Checks c)
    {
        ThesisEligibility Get(Dictionary<string, string?> data, int id = 1) => new ThesisEligibilityPolicy(new ConfigurationBuilder().AddInMemoryCollection(data).Build()).ForRound(id);
        const string d = "Thesis:Eligibility:Default:";
        c.That(!Get([]).Configured, "Missing academic configuration fails closed for future wish registration");
        c.That(!Get(new() { [d + "MinimumGpa"] = "2.5" }).Configured, "Partial academic configuration is invalid");
        foreach (var (gpa, credits) in new[] { ("4.1", "1"), ("-1", "1"), ("2,5", "1"), ("2.5", "-1"), ("2.5", "x") })
            c.That(!Get(new() { [d + "MinimumGpa"] = gpa, [d + "MinimumCredits"] = credits }).Configured, "Reject malformed/out-of-range academic configuration " + gpa + "/" + credits);
        var values = new Dictionary<string, string?> { [d + "MinimumGpa"] = "2.5", [d + "MinimumCredits"] = "90" };
        c.That(Get(values).Configured, "Illustrative thresholds can be configured in memory");
        values["Thesis:Eligibility:Rounds:7:MinimumGpa"] = "3";
        c.That(!Get(values, 7).Configured && Get(values, 8).Configured, "Partial per-round override never falls back to Default");
        values["Thesis:Eligibility:Rounds:7:MinimumCredits"] = "100";
        c.That(Get(values, 7).MinimumCredits == 100, "Complete per-round override is selected");
        var role = new Role { RoleCode = AppRoles.Student, RoleName = "Student" };
        var student = new Student { Gpa = 2.5m, AccumulatedCredits = 90, Class = new Class { Major = new Major { DepartmentId = 42 } },
            StudentNavigation = new User { IsActive = true, UserRoles = [new UserRole { Role = role }] } };
        var rule = Get(values);
        c.That(rule.Allows(student, 42), "Academic minimums are inclusive");
        student.Gpa = null; c.That(!rule.Allows(student, 42), "Missing GPA cannot pass future wish eligibility");
        student.Gpa = 2.49m; c.That(!rule.Allows(student, 42), "Low GPA cannot pass future wish eligibility");
        student.Gpa = 2.5m; student.AccumulatedCredits = 89; c.That(!rule.Allows(student, 42), "Low credits cannot pass future wish eligibility");
        student.AccumulatedCredits = 90;
        c.That(!rule.Allows(student, 43), "Academic eligibility never permits another department");
        student.StudentNavigation.IsActive = false; c.That(!rule.Allows(student, 42), "Academic eligibility rejects inactive accounts");
        student.StudentNavigation.IsActive = true; student.StudentNavigation.UserRoles.Clear();
        c.That(!rule.Allows(student, 42), "Academic eligibility requires a current Student role");
    }
    private static async Task<T> Service<T>(TestApp app, Func<ThesisGroupService, Task<T>> operation)
    {
        using var scope = app.Services.CreateScope();
        return await operation(scope.ServiceProvider.GetRequiredService<ThesisGroupService>());
    }
    private static async Task Reject(Checks c, Func<Task> operation, int status, string message)
    {
        try { await operation(); }
        catch (ThesisGroupRuleException error) { c.That(error.Status == status, message); return; }
        throw new InvalidOperationException("Expected rule failure: " + message);
    }
    private static async Task<ThesisGroupDetails> Detail(TestApp app, int group, int user) => await Service(app, s => s.DetailsAsync(group, user));
    private static async Task<ThesisGroupActionForm> Action(TestApp app, int group, int user, int? successor = null) => new() {
        Version = (await Detail(app, group, user)).Version, SuccessorStudentId = successor
    };
    private static async Task Invite(TestApp app, int group, int leader, string code) => await Service(app, async s => {
        await s.InviteAsync(group, new() { Version = (await s.DetailsAsync(group, leader)).Version, StudentCode = code }, leader); return 0;
    });
    private static async Task<ThesisGroupActionForm> Invitation(TestApp app, int group, int round, int user) => new() {
        Version = (await Service(app, s => s.ListAsync(user, round, 1))).Invitations.Single(i => i.GroupId == group).Version
    };
    private static async Task Run(TestApp app, Checks c)
    {
        var owner = await c.Id("student"); var outsider = await c.Id("student2"); var now = app.Clock.GetUtcNow().UtcDateTime;
        var refs = await app.ReadAsync(async db => {
            var classA = await db.Students.Where(s => s.StudentId == owner).Select(s => s.Class).SingleAsync();
            var majorA = await db.Majors.FindAsync(classA.MajorId);
            var otherMajor = new Major { MajorCode = "GROUPOTHER", MajorName = "Other fixture major", DepartmentId = majorA!.DepartmentId };
            var otherClass = new Class { ClassName = "Other fixture class", CohortYear = "2099", Major = otherMajor };
            var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Student);
            using var fixtureScope = app.Services.CreateScope();
            var hasher = fixtureScope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var people = new List<User>();
            foreach (var name in new[] { "group3", "group4", "group5", "group6" })
            {
                var user = new User { Email = name + "@example.invalid", FullName = "Fixture " + name, IsActive = true, CreatedAt = now,
                    Student = new Student { StudentCode = name.ToUpperInvariant(), Class = name == "group3" ? otherClass : classA, Gpa = null, AccumulatedCredits = 0 } };
                user.PasswordHash = hasher.HashPassword(user, TestApp.Password); user.UserRoles.Add(new() { Role = role }); people.Add(user); db.Users.Add(user);
            }
            var term = new AcademicTerm { TermName = "Group RAM term", AcademicYear = "2026-2027", Semester = 1,
                StartDate = DateOnly.FromDateTime(now.AddDays(-20)), EndDate = DateOnly.FromDateTime(now.AddDays(100)) };
            var round = new ThesisRound { Term = term, DepartmentId = majorA.DepartmentId, RoundName = "Group RAM round", MaxGroupSize = 3,
                TopicProposalEnd = now.AddDays(-2), RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddDays(1), DefenseDate = DateOnly.FromDateTime(now.AddDays(30)), Status = "Open" };
            db.ThesisRounds.Add(round); await db.SaveChangesAsync();
            return (Round: round.ThesisRoundId, A: people[0].UserId, B: people[1].UserId, C: people[2].UserId, D: people[3].UserId);
        });
        var protectedStudents = await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToArrayAsync()));
        var protectedRoles = await app.ReadAsync(async db => JsonSerializer.Serialize(await db.UserRoles.AsNoTracking().OrderBy(r => r.UserId).ThenBy(r => r.RoleId).ToArrayAsync()));
        using var anon = app.Client(); c.That(Checks.Denied(await anon.GetAsync(Root)), "Anonymous cannot open group workspace");
        foreach (var role in new[] { "admin", "lecturer", "employer" })
        {
            using var denied = await c.Login(role);
            c.That(Checks.Denied(await denied.GetAsync(Root)), role + " cannot open Student groups");
            foreach (var action in new[] { "Create", "Invite/1", "Accept/1", "Decline/1", "Leave/1", "Transfer/1" })
                c.That(Checks.Denied(await denied.PostAsync(Root + "/" + action, Checks.Form())), role + " cannot POST " + action);
        }
        using var student = await c.Login("student"); using var a = await c.Login("group3");
        var list = await student.GetStringAsync(Root);
        c.That(Checks.Decode(list).Contains("Việc tạo nhóm và xử lý thành viên không xét GPA/tín chỉ.") && Checks.Decode(list).Contains("Chưa có cấu hình GPA/tín chỉ"), "Missing academic configuration explains wishes restriction and still offers group creation");
        c.That(list.Contains("current-page") && list.Contains("thesis-groups.css") && list.Contains("custom.min.css"), "Group workspace uses the existing menu and Gentelella assets");
        c.That((await student.PostAsync(Root + "/Create", Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Create requires CSRF");
        foreach (var (name, type) in new[] { ("   ", "Group"), (new string('x', 151), "Group"), ("Bad type", "Admin") })
            c.That((int)(await Checks.Post(student, Root, Root + "/Create", new() { ["RoundId"] = refs.Round.ToString(), ["Name"] = name, ["GroupType"] = type })).StatusCode == 422, "Create validates name and type at server");
        var created = await Checks.Post(student, Root, Root + "/Create", new() { ["RoundId"] = refs.Round.ToString(), ["Name"] = "<script>fixture</script>", ["GroupType"] = "Group", ["StudentId"] = refs.A.ToString(), ["MemberRole"] = "Member", ["Status"] = "Completed" });
        c.That(Checks.Redirect(created), "Student with missing GPA/zero credits creates group via HTTP");
        var group = await app.ReadAsync(db => db.ThesisGroups.Select(g => g.GroupId).SingleAsync());
        var initial = await Detail(app, group, owner);
        c.That(initial.IsLeader && initial.Status == "Forming" && initial.Members.Single().StudentId == owner, "Server fixes creator, active membership, representative and initial status");
        c.That((await student.GetStringAsync(Root + "/Details/" + group)).Contains("&lt;script&gt;fixture&lt;/script&gt;"), "Razor encodes group names");
        await Reject(c, () => Service(app, s => s.CreateAsync(new() { RoundId = refs.Round, Name = "duplicate membership" }, owner)), 409, "One active group per student per round");
        await Reject(c, () => Service(app, s => s.CreateAsync(new() { RoundId = refs.Round, Name = "other faculty" }, outsider)), 404, "Other faculty cannot create in this round");
        await Reject(c, () => Detail(app, group, refs.A), 404, "Nonmember cannot read group roster");
        await Reject(c, () => Detail(app, group, outsider), 404, "Other faculty cannot read group roster");
        var detailPage = await student.GetStringAsync(Root + "/Details/" + group);
        c.That((await student.PostAsync(Root + "/Invite/" + group, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Invite requires CSRF");
        c.That((int)(await Checks.Post(student, Root + "/Details/" + group, Root + "/Invite/" + group, new() { ["Version"] = initial.Version, ["StudentCode"] = "STUDENT2" })).StatusCode == 422, "Invite rejects another department without disclosing its profile");
        c.That(Checks.Redirect(await Checks.Post(student, Root + "/Details/" + group, Root + "/Invite/" + group,
            new() { ["Version"] = initial.Version, ["StudentCode"] = "GROUP3", ["StudentId"] = outsider.ToString(), ["MemberStatus"] = "Active" })), "Representative invites by code; forged identity/status are ignored");
        c.That(await app.ReadAsync(db => db.ThesisGroupMembers.CountAsync(m => m.GroupId == group && m.MemberStatus == "Active")) == 1, "Invitation does not create active membership or consume a seat");
        await Reject(c, () => Detail(app, group, refs.A), 404, "Invitation recipient cannot read private roster before accepting");
        var invite = await Invitation(app, group, refs.Round, refs.A);
        await Reject(c, () => Service(app, s => s.RespondAsync(group, invite, refs.B, true)), 404, "Another student cannot accept someone else's invitation");
        c.That((await a.PostAsync(Root + "/Accept/" + group, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Accept requires CSRF");
        c.That(Checks.Redirect(await Checks.Post(a, Root, Root + "/Accept/" + group, new() { ["Version"] = invite.Version, ["roundId"] = refs.Round.ToString(), ["StudentId"] = outsider.ToString(), ["MemberRole"] = "Leader" })), "Invited student from another major/class/cohort accepts without academic checks");
        var joined = await Detail(app, group, refs.A);
        c.That(joined.Members.Count == 2 && !joined.IsLeader && joined.Members.Count(m => m.IsLeader) == 1, "Accept preserves exactly one representative");
        await Reject(c, () => Service(app, s => s.RespondAsync(group, invite, refs.A, true)), 404, "Replayed acceptance is rejected");
        await Reject(c, () => Service(app, s => s.InviteAsync(group, new() { Version = joined.Version, StudentCode = "GROUP4" }, refs.A)), 403, "Ordinary member cannot invite");
        await Invite(app, group, owner, "GROUP4");
        var decline = await Invitation(app, group, refs.Round, refs.B);
        await Service(app, s => s.RespondAsync(group, decline, refs.B, false));
        c.That(!(await Service(app, s => s.ListAsync(refs.B, refs.Round, 1))).Invitations.Any(), "Declining removes only the recipient's pending invitation");
        await Invite(app, group, owner, "GROUP4");
        c.That(await app.ReadAsync(db => db.ThesisGroupMembers.CountAsync(m => m.GroupId == group && m.StudentId == refs.B)) == 1, "Reinvite reuses the existing unique membership row");
        await Invite(app, group, owner, "GROUP5");
        var stale = await Invitation(app, group, refs.Round, refs.B);
        await Invite(app, group, owner, "GROUP6");
        await Reject(c, () => Service(app, s => s.RespondAsync(group, stale, refs.B, true)), 409, "Stale invitation form is rejected after a roster change");
        await Service(app, async s => { await s.RespondAsync(group, await Invitation(app, group, refs.Round, refs.B), refs.B, true); return 0; });
        await Reject(c, () => Service(app, async s => await s.RespondAsync(group, await Invitation(app, group, refs.Round, refs.C), refs.C, true)), 409, "Accept checks current group capacity, including competing pending invitations");
        var beforeTransfer = await Action(app, group, owner, refs.A);
        await Reject(c, () => Service(app, s => s.TransferAsync(group, new() { Version = beforeTransfer.Version, SuccessorStudentId = outsider }, owner)), 422, "Representative cannot transfer to a student outside the group");
        await Reject(c, () => Service(app, s => s.TransferAsync(group, new() { Version = beforeTransfer.Version, SuccessorStudentId = owner }, owner)), 422, "Self transfer is rejected");
        await Reject(c, () => Service(app, async s => await s.TransferAsync(group, await Action(app, group, refs.A, refs.B), refs.A)), 403, "Ordinary member cannot transfer representative");
        await Service(app, s => s.TransferAsync(group, beforeTransfer, owner));
        c.That((await Detail(app, group, refs.A)).IsLeader && !(await Detail(app, group, owner)).IsLeader, "Transfer atomically changes the representative");
        await Reject(c, () => Service(app, s => s.TransferAsync(group, beforeTransfer, owner)), 403, "Former representative cannot replay a transfer");
        await Service(app, async s => { await s.RequireRepresentativeAsync(group, refs.A); return 0; });
        await Reject(c, () => Service(app, async s => { await s.RequireRepresentativeAsync(group, owner); return 0; }), 403, "Reusable future submission guard rejects an ordinary member");
        await Rollback(app, c, group, refs.A, owner);
        await Reject(c, () => Service(app, async s => await s.LeaveAsync(group, await Action(app, group, refs.A), refs.A)), 422, "Representative leaving a nonempty group must choose a successor");
        await Service(app, async s => await s.LeaveAsync(group, await Action(app, group, refs.A, owner), refs.A));
        c.That((await Detail(app, group, owner)).IsLeader && (await Detail(app, group, owner)).Members.Count == 2, "Representative departure transfers leadership in the same transaction");
        await Service(app, async s => await s.LeaveAsync(group, await Action(app, group, refs.B), refs.B));
        c.That((await Detail(app, group, owner)).Members.Count == 1, "Ordinary member can leave without changing representative");
        await Invite(app, group, owner, "GROUP3");
        await Service(app, async s => await s.RespondAsync(group, await Invitation(app, group, refs.Round, refs.A), refs.A, true));
        c.That(await app.ReadAsync(db => db.ThesisGroupMembers.CountAsync(m => m.GroupId == group && m.StudentId == refs.A)) == 1, "Former member rejoins by accepting a new invitation without duplicate rows");
        await Service(app, async s => await s.LeaveAsync(group, await Action(app, group, refs.A), refs.A));
        await Service(app, async s => await s.LeaveAsync(group, await Action(app, group, owner), owner));
        c.That(await app.ReadAsync(db => db.ThesisGroupMembers.CountAsync(m => m.GroupId == group && m.MemberStatus != "Left")) == 0, "Last departure preserves history and cancels pending invitations");
        c.That(await app.ReadAsync(db => db.ThesisGroups.AnyAsync(g => g.GroupId == group)), "Empty group history is retained without deleting data or inventing a SQL status");
        var individual = await Service(app, s => s.CreateAsync(new() { RoundId = refs.Round, Name = "Individual fixture", GroupType = "Individual" }, owner));
        await Reject(c, () => Service(app, async s => await s.InviteAsync(individual, new() { Version = (await Detail(app, individual, owner)).Version, StudentCode = "GROUP3" }, owner)), 409, "Individual group cannot invite a second member");
        await ConcurrentMembership(app, c, refs.Round, refs.A);
        await Boundaries(app, c, refs.Round, individual, owner);
        c.That(protectedStudents == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToArrayAsync())), "All student academic/profile fields remain unchanged across group operations");
        c.That(protectedRoles == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.UserRoles.AsNoTracking().OrderBy(r => r.UserId).ThenBy(r => r.RoleId).ToArrayAsync())), "Group operations do not change account roles");
    }
    private static async Task Rollback(TestApp app, Checks c, int group, int leader, int next)
    {
        var form = await Action(app, group, leader, next);
        using (var scope = app.Services.CreateScope())
        {
            var source = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            using var db = new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>()
                .UseSqlite(source.Database.GetDbConnection(), contextOwnsConnection: false).AddInterceptors(new FailAudit()).Options);
            var service = new ThesisGroupService(db, app.Clock, scope.ServiceProvider.GetRequiredService<ThesisEligibilityPolicy>());
            try { await service.TransferAsync(group, form, leader); throw new InvalidOperationException("Expected audit write failure."); }
            catch (DbUpdateException) { c.That(true, "Injected audit failure interrupts representative transfer after demotion"); }
        }
        c.That((await Detail(app, group, leader)).IsLeader && !(await Detail(app, group, next)).IsLeader,
            "Transaction rolls back both demotion and promotion when audit cannot save");
    }
    private sealed class FailAudit : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"AuditLogs\"", StringComparison.Ordinal)) throw new InvalidOperationException("Synthetic audit failure.");
            return ValueTask.FromResult(result);
        }
    }
    private static async Task ConcurrentMembership(TestApp app, Checks c, int round, int user)
    {
        using var one = await c.Login("group3"); using var two = await c.Login("group3");
        var first = Checks.Token(await one.GetStringAsync(Root)); var second = Checks.Token(await two.GetStringAsync(Root));
        Task<HttpResponseMessage> Create(HttpClient client, string token, string name) => client.PostAsync(Root + "/Create", Checks.Form(
            ("__RequestVerificationToken", token), ("RoundId", round.ToString()), ("Name", name), ("GroupType", "Group")));
        var results = await Task.WhenAll(Create(one, first, "Concurrent one"), Create(two, second, "Concurrent two"));
        c.That(results.Count(Checks.Redirect) == 1 && results.Count(r => (int)r.StatusCode == 409) == 1,
            "Competing creates produce one success and one conflict in SQLite RAM");
        c.That(await app.ReadAsync(db => db.ThesisGroupMembers.CountAsync(m => m.ThesisRoundId == round && m.StudentId == user && m.MemberStatus == "Active")) == 1,
            "Competing creates leave exactly one active membership");
        foreach (var result in results) result.Dispose();
    }
    private static async Task Boundaries(TestApp app, Checks c, int round, int group, int user)
    {
        var end = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == round).Select(r => r.RegistrationEnd).SingleAsync());
        app.Clock.Advance(end - app.Clock.GetUtcNow().UtcDateTime);
        await Reject(c, () => Service(app, async s => await s.LeaveAsync(group, await Action(app, group, user), user)), 409, "Roster changes stop at the exact registration deadline");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        using var scope = app.Services.CreateScope(); var rounds = scope.ServiceProvider.GetRequiredService<ThesisRoundService>();
        var admin = await c.Id("admin"); var actor = new ThesisRoundActor(admin, AppRoles.Admin);
        async Task<ThesisRoundStatusForm> Status() => new() { Version = (await rounds.ListAsync(actor, null, null, 1)).Rows.Single(r => r.Id == round).Version, Decision = "InProgress" };
        await app.ReadAsync(async db => { var leader = await db.ThesisGroupMembers.SingleAsync(m => m.GroupId == group && m.MemberStatus == "Active"); leader.MemberRole = "Member"; await db.SaveChangesAsync(); return 0; });
        try { await rounds.SetStatusAsync(round, await Status(), actor); throw new InvalidOperationException("Expected representative failure."); }
        catch (ThesisRoundRuleException error) { c.That(error.Status == 422, "Starting execution rejects an active group without a representative"); }
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == round).Select(r => r.Status).SingleAsync()) == "Open", "Failed readiness check preserves round status");
        await app.ReadAsync(async db => { var leader = await db.ThesisGroupMembers.SingleAsync(m => m.GroupId == group && m.MemberStatus == "Active"); leader.MemberRole = "Leader"; await db.SaveChangesAsync(); return 0; });
        // Fresh service scope after a failed transaction: DbContext tracking is not reused.
        using var fresh = app.Services.CreateScope(); var service = fresh.ServiceProvider.GetRequiredService<ThesisRoundService>();
        var form = new ThesisRoundStatusForm { Version = (await service.ListAsync(actor, null, null, 1)).Rows.Single(r => r.Id == round).Version, Decision = "InProgress" };
        await service.SetStatusAsync(round, form, actor);
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == round).Select(r => r.Status).SingleAsync()) == "InProgress",
            "Groups with exactly one active representative can start without GPA/credits checks");
    }
}

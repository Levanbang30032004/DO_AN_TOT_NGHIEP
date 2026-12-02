using DoAnTotNghiep.Features.Thesis.Services;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ThesisRoundsChecks;

internal static partial class Entry
{
    const string Root = "/Admin/ThesisRounds";
    public static async Task Main(string[] args)
    {
        Checks? c = null;
        try
        {
            if (args.Length != 0) throw new InvalidOperationException("Only the SQLite RAM/TestServer runner is supported; no SQL connection argument is accepted.");
            using var app = new TestApp();
            app.AdditionalConfiguration["Stage3:Enabled"] = "false"; // This runner uses SQLite RAM, never a SQL Server schema.
            app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"]="2.5";
            app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"]="90";
            await app.ReadAsync(db => { if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new InvalidOperationException("SQLite RAM is required before fixture creation."); return Task.FromResult(0); });
            await app.SeedAsync(); c = new Checks(app);
            await Run(app, c);
            await ScheduleAdjustments(app, c);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM and TestServer only; no main SQL Server, K63 accounts, migrations, SMTP or TCP website host accessed.");
        }
        catch (Exception e) { Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{e}"); Environment.ExitCode = 1; }
    }

    static async Task Run(TestApp app, Checks c)
    {
        var now = app.Clock.GetUtcNow().UtcDateTime; var local = now.AddHours(7).Date;
        var refs = await app.ReadAsync(async db => {
            var term = new AcademicTerm { AcademicYear = "2026-2027", Semester = 1, TermName = "Memory thesis term", StartDate = DateOnly.FromDateTime(local.AddDays(-30)), EndDate = DateOnly.FromDateTime(local.AddDays(120)) };
            db.AcademicTerms.Add(term); await db.SaveChangesAsync();
            return (Term: term.TermId, Department: await db.Departments.Select(d => d.DepartmentId).FirstAsync());
        });
        var protectedStudents = await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToListAsync()));
        using var anonymous = app.Client();
        c.That(Checks.Denied(await anonymous.GetAsync(Root)), "Anonymous cannot list thesis rounds");
        foreach (var role in new[] { "student", "lecturer", "employer" })
        {
            using var client = await c.Login(role);
            foreach (var url in new[] { Root, Root + "/Create", Root + "/Edit/1" }) c.That(Checks.Denied(await client.GetAsync(url)), role + " cannot access " + url);
            foreach (var url in new[] { Root + "/Create", Root + "/Edit/1", Root + "/SetStatus/1" }) c.That(Checks.Denied(await client.PostAsync(url, Checks.Form())), role + " cannot post " + url);
        }
        using var admin = await c.Login("admin");
        var html = await admin.GetStringAsync(Root);
        c.That(Checks.Decode(html).Contains("Chưa tìm thấy đợt phù hợp"), "Empty-state list renders");
        c.That(html.Contains("/Admin/ThesisRounds") && html.Contains("current-page") && html.Contains("custom.min.css"), "Existing Admin menu and Gentelella layout are used");
        c.That((await admin.PostAsync(Root + "/Create", Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Missing CSRF rejects create");
        var createPage = await admin.GetStringAsync(Root + "/Create");
        c.That(createPage.Contains("datetime-local") && createPage.Contains("DefenseDate-error") && createPage.Contains("aria-describedby"), "Form has schedule fields, labels and inline error associations");

        Dictionary<string, string> Form(string name) => new()
        {
            ["Name"] = name, ["TermId"] = refs.Term.ToString(), ["DepartmentId"] = refs.Department.ToString(), ["MaxGroupSize"] = "3",
            ["TopicProposalEnd"] = local.AddDays(1).AddHours(17).ToString("yyyy-MM-ddTHH:mm"),
            ["RegistrationStart"] = local.AddDays(2).AddHours(8).ToString("yyyy-MM-ddTHH:mm"),
            ["RegistrationEnd"] = local.AddDays(3).AddHours(17).ToString("yyyy-MM-ddTHH:mm"),
            ["DefenseDate"] = local.AddDays(5).ToString("yyyy-MM-dd")
        };
        async Task<HttpResponseMessage> PostCreate(Dictionary<string, string> values) => await Checks.Post(admin, Root + "/Create", Root + "/Create", values);
        foreach (var (field, value, name) in new[] {
            ("Name", "   ", "blank name"), ("Name", new string('x', 151), "long name"),
            ("MaxGroupSize", "0", "zero group size"), ("MaxGroupSize", "-1", "negative group size"), ("MaxGroupSize", "1.5", "fractional group size"),
            ("TermId", "99999", "unknown term"), ("DepartmentId", "99999", "unknown department"),
            ("TopicProposalEnd", local.AddDays(4).ToString("yyyy-MM-ddTHH:mm"), "proposal after registration"),
            ("RegistrationEnd", local.AddDays(2).AddHours(8).ToString("yyyy-MM-ddTHH:mm"), "equal registration endpoints"),
            ("DefenseDate", local.AddDays(3).ToString("yyyy-MM-dd"), "defense on registration end day"),
            ("RegistrationStart", "", "missing required time"), ("TopicProposalEnd", "0001-01-01T00:00", "UTC conversion underflow") })
        {
            var bad = Form("invalid"); bad[field] = value; var response = await PostCreate(bad);
            c.That((int)response.StatusCode == 422, "Reject " + name);
            c.That(await app.ReadAsync(db => db.ThesisRounds.CountAsync()) == 0, "Invalid " + name + " leaves no round");
        }
        var submitted = Form("First round"); submitted["Status"] = "Closed"; submitted["Id"] = "99999";
        c.That(Checks.Redirect(await PostCreate(submitted)), "Create uses PRG");
        var first = await app.ReadAsync(db => db.ThesisRounds.AsNoTracking().SingleAsync()); var id = first.ThesisRoundId;
        c.That(first.Status == "Draft" && first.MaxGroupSize == 3, "Posted status/id cannot override Draft creation");
        c.That(first.RegistrationStart == DateTime.Parse(submitted["RegistrationStart"]).AddHours(-7), "Vietnamese input time is stored as UTC");
        c.That(await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.ActionType == "Thesis.RoundCreated")) == 1, "Creation and audit are both saved");
        c.That((int)(await PostCreate(Form("First round"))).StatusCode == 409, "Duplicate create/replayed POST is rejected");
        c.That(await app.ReadAsync(db => db.ThesisRounds.CountAsync()) == 1, "Duplicate create does not add another row");
        var editPage = await admin.GetStringAsync(Root + "/Edit/" + id); var original = Checks.Field(editPage, "Version");
        var same = Form("First round"); same["Version"] = original;
        c.That(Checks.Redirect(await admin.PostAsync(Root + "/Edit/" + id, WithToken(same, editPage))), "Draft edit succeeds");
        var stale = Form("Stale overwrite"); stale["Version"] = original;
        c.That((int)(await admin.PostAsync(Root + "/Edit/" + id, WithToken(stale, editPage))).StatusCode == 409, "Audit revision rejects stale form even after same-value edit");
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == id).Select(r => r.RoundName).SingleAsync()) == "First round", "Stale edit does not overwrite saved fields");
        c.That((int)(await admin.PostAsync(Root + "/Edit", WithToken(Form("No route id"), createPage))).StatusCode == 404, "Missing Edit route ID cannot become a create");
        var noDate = Form("No defense yet"); noDate["DefenseDate"] = "";
        c.That(Checks.Redirect(await PostCreate(noDate)), "Draft permits missing defense date");
        var noDateId = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == "No defense yet").Select(r => r.ThesisRoundId).SingleAsync());
        c.That((int)(await Status(admin, noDateId, "Open")).StatusCode == 422, "Opening requires defense date");
        c.That((int)(await Status(admin, id, "Defense")).StatusCode == 409, "Cannot skip from Draft to Defense");
        c.That((int)(await Status(admin, id, "Unknown")).StatusCode == 409, "Unknown transition is rejected");
        c.That(Checks.Redirect(await PostCreate(Form("Opening deadline boundary"))), "Create a Draft for opening deadline checks");
        var deadlineId = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == "Opening deadline boundary").Select(r => r.ThesisRoundId).SingleAsync());
        // Synthetic readiness prerequisites; no real policy or academic data is changed.
        await app.ReadAsync(async db=>{
            var teacher=await db.Lecturers.SingleAsync();teacher.MaxThesisQuota=10;
            foreach(var readyId in new[]{id,noDateId,deadlineId})db.ThesisTopics.Add(new(){ThesisRoundId=readyId,LecturerId=teacher.LecturerId,Title="Readiness fixture "+readyId,Description="Synthetic",MaxGroupCount=3,MaxStudentsPerGroup=3,ApprovalStatus="Approved",CreatedAt=now});
            await db.SaveChangesAsync();return 0;
        });
        var auditsBeforeEarlyOpen = await app.ReadAsync(db => db.AuditLogs.CountAsync());
        c.That((int)(await Status(admin, id, "Open")).StatusCode == 422, "Cannot open before registration start");
        app.Clock.Advance(first.RegistrationStart.AddSeconds(-1) - app.Clock.GetUtcNow().UtcDateTime);
        c.That(Checks.Redirect(await Checks.LoginInto(admin, "admin")), "Admin signs in again before registration start");
        c.That((int)(await Status(admin, id, "Open")).StatusCode == 422, "Opening is blocked one second before registration start in UTC");
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == id).Select(r => r.Status).SingleAsync()) == "Draft" &&
            await app.ReadAsync(db => db.AuditLogs.CountAsync()) == auditsBeforeEarlyOpen, "Early opening changes neither Draft status nor audit records");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        c.That((int)(await Status(admin, noDateId, "Open")).StatusCode == 422, "Opening still requires a defense date during registration");
        var beforeOpenList = await admin.GetStringAsync(Root); var beforeOpenToken = StatusVersion(beforeOpenList, id);
        c.That(Checks.Redirect(await Status(admin, id, "Open")), "Opening succeeds exactly at Vietnamese registration start stored in UTC");
        c.That((int)(await admin.PostAsync(Root + "/SetStatus/" + id, WithToken(new() { ["Version"] = beforeOpenToken, ["Decision"] = "Open" }, beforeOpenList))).StatusCode == 409, "Repeated status POST is stale and rejected");
        c.That((int)(await admin.GetAsync(Root + "/Edit/" + id)).StatusCode == 409, "Open rounds cannot be edited by GET");
        var openVersion = StatusVersion(await admin.GetStringAsync(Root), id); var attempt = Form("Cannot edit Open"); attempt["Version"] = openVersion;
        c.That((int)(await admin.PostAsync(Root + "/Edit/" + id, WithToken(attempt, createPage))).StatusCode == 409, "Direct POST cannot edit Open fields");
        c.That((int)(await Status(admin, id, "InProgress")).StatusCode == 422, "Cannot start execution while registration is open");
        c.That((int)(await Status(admin, id, "Closed")).StatusCode == 409, "Cannot close Open while skipping required stages");
        app.Clock.Advance(local.AddDays(3).AddHours(17).AddHours(-7) - app.Clock.GetUtcNow().UtcDateTime);
        c.That(Checks.Redirect(await Checks.LoginInto(admin, "admin")), "Admin signs in again after advancing to registration end");
        var auditsBeforeLateOpen = await app.ReadAsync(db => db.AuditLogs.CountAsync());
        c.That((int)(await Status(admin, deadlineId, "Open")).StatusCode == 422, "Opening is blocked at exact registration end");
        c.That((int)(await Status(admin, id, "InProgress")).StatusCode == 422, "At exact registration end, execution is still blocked");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        c.That((int)(await Status(admin, deadlineId, "Open")).StatusCode == 422, "Opening is blocked after registration end");
        c.That(await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == deadlineId).Select(r => r.Status).SingleAsync()) == "Draft" &&
            await app.ReadAsync(db => db.AuditLogs.CountAsync()) == auditsBeforeLateOpen, "Late opening changes neither Draft status nor audit records");
        c.That(Checks.Redirect(await Status(admin, id, "InProgress")), "Execution starts strictly after registration end");
        c.That((int)(await Status(admin, id, "Defense")).StatusCode == 422, "Cannot enter defense before defense date");
        app.Clock.Advance(local.AddDays(5).AddHours(-7) - app.Clock.GetUtcNow().UtcDateTime);
        c.That(Checks.Redirect(await Checks.LoginInto(admin, "admin")), "Admin signs in again after advancing to defense date");
        c.That(Checks.Redirect(await Status(admin, id, "Defense")), "Defense starts at Vietnamese midnight of defense date");
        c.That(Checks.Redirect(await Status(admin, id, "Closed")), "Defense can be closed by Admin");
        c.That((int)(await Status(admin, id, "Open", original)).StatusCode == 409, "Closed round cannot reopen");

        await app.ReadAsync(async db => {
            for (int i = 0; i < 25; i++) db.ThesisRounds.Add(new ThesisRound { TermId = refs.Term, DepartmentId = refs.Department, RoundName = "Paging " + i.ToString("D2"), MaxGroupSize = 1,
                TopicProposalEnd = now, RegistrationStart = now.AddDays(1), RegistrationEnd = now.AddDays(2), Status = "Draft" });
            await db.SaveChangesAsync(); return 0;
        });
        var paging = await admin.GetStringAsync(Root + "?search=Paging&status=Draft");
        c.That(Regex.Matches(paging, "name=\"Decision\"").Count == 20 && paging.Contains("search=Paging") && paging.Contains("status=Draft"), "First page has 20 rounds and preserves filters");
        var lastPage = await admin.GetStringAsync(Root + "?search=Paging&status=Draft&page=99999");
        c.That(Regex.Matches(lastPage, "name=\"Decision\"").Count == 5, "Oversized page clamps to the last five results");
        c.That((int)(await admin.GetAsync(Root + "?status=Bad")).StatusCode == 400, "Invalid status filter is rejected");
        c.That((await admin.GetAsync(Root + "?page=-8")).StatusCode == HttpStatusCode.OK, "Negative page clamps safely");
        var adminId = await c.Id("admin"); var studentId = await c.Id("student");
        await app.ReadAsync(async db => {
            var service = new ThesisRoundService(db, app.Clock, new(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()));
            try { await service.SaveAsync(0, new(), new(studentId, "Admin")); c.That(false, "Service must reject forged Admin actor"); }
            catch (ThesisRoundRuleException e) { c.That(e.Status == 403, "Service rechecks Admin role from the database"); }
            return 0;
        });
        var countsBeforeFailure = await app.ReadAsync(async db => (Rounds: await db.ThesisRounds.CountAsync(), Audits: await db.AuditLogs.CountAsync()));
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_thesis_audit BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Thesis.RoundCreated' BEGIN SELECT RAISE(ABORT,'fixture audit failure'); END;"); return 0; });
        var failing = Form("Rollback fixture");
        c.That((int)(await PostCreate(failing)).StatusCode == 409, "Audit failure returns a recoverable response");
        var countsAfterFailure = await app.ReadAsync(async db => (Rounds: await db.ThesisRounds.CountAsync(), Audits: await db.AuditLogs.CountAsync()));
        c.That(countsBeforeFailure == countsAfterFailure, "Audit failure rolls back new round and audit atomically");
        c.That(protectedStudents == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToListAsync())), "Thesis round workflow preserves student profiles and academic data");
        c.That(await app.ReadAsync(async db => await db.ThesisGroups.CountAsync() + await db.ThesisRegistrations.CountAsync() + await db.ThesisMilestones.CountAsync()) == 0 && await app.ReadAsync(db=>db.ThesisTopics.CountAsync())==3,
            "Round operations preserve three prerequisite fixture topics and create no groups, wishes or milestones");

        async Task<HttpResponseMessage> Status(HttpClient client, int roundId, string decision, string? version = null)
        {
            var list = await client.GetStringAsync(Root);
            return await client.PostAsync(Root + "/SetStatus/" + roundId, WithToken(new() { ["Version"] = version ?? StatusVersion(list, roundId), ["Decision"] = decision }, list));
        }
    }
    static FormUrlEncodedContent WithToken(Dictionary<string, string> values, string html) { values["__RequestVerificationToken"] = Checks.Token(html); return new(values); }
    static string StatusVersion(string html, int id) => Checks.Field(Regex.Match(html,
        "<form[^>]*action=\"/Admin/ThesisRounds/SetStatus/" + id + "\"[^>]*>([\\s\\S]*?)</form>", RegexOptions.IgnoreCase).Groups[1].Value, "Version");
}

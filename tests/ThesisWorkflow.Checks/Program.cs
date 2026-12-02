using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Data.Common;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ThesisWorkflowChecks;

internal static partial class Entry
{
    const string StudentRoot = "/Student/Thesis", AdminRoot = "/Admin/ThesisWorkflow", LecturerRoot = "/Lecturer/Thesis";
    public static async Task Main(string[] args)
    {
        Checks? c = null;
        try
        {
            if (args.Length != 0 && !args.SequenceEqual(new[] { "--browser-host" }) && !args.SequenceEqual(new[] { "--automatic-only" }) && !args.SequenceEqual(new[] { "--round-scope-only" })) throw new InvalidOperationException("Only SQLite RAM/TestServer is supported; SQL arguments are forbidden.");
            using var app = new TestApp(); app.UseAcceptedThesisEnrollments = true;
            app.AdditionalConfiguration["Stage3:Enabled"] = "false"; // This runner is explicitly SQLite RAM only.
            app.AdditionalConfiguration["Thesis:FileDirectory"] = Path.Combine(app.TempRoot, "thesis");
            // Illustrative thresholds only, never school policy or main application configuration.
            app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"] = "2.5";
            app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"] = "90";
            await app.ReadAsync(db => { if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new InvalidOperationException("SQLite RAM required."); return Task.FromResult(0); });
            await app.SeedAsync(); c = new Checks(app); var f = await Fixture(app, c);
            if (args.Contains("--round-scope-only")) {
                await RoundScope(app, c, f);
                Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
                Console.WriteLine("Round selection only; SQLite RAM/TestServer. No SQL database accessed."); return;
            }
            if (args.Contains("--browser-host")) { await BrowserHost.Run(app); return; }
            if (!args.Contains("--automatic-only")) { await Preferences(app, c, f); await Matching(app, c, f); await Reporting(app, c, f); }
            await AutomaticMatching(c);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer and owned TEMP files only. Academic thresholds are illustrative. " +
                (args.Contains("--automatic-only") ? "Automatic allocation checked" : "Manual and automatic allocation checked") +
                "; no main SQL Server, migrations or SMTP accessed.");
        }
        catch (Exception e) { Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{e}"); Environment.ExitCode = 1; }
    }
    private sealed class Services(IServiceProvider provider)
    {
        public ThesisRegistrationService Reg => provider.GetRequiredService<ThesisRegistrationService>();
        public ThesisAssignmentService Assign => provider.GetRequiredService<ThesisAssignmentService>();
        public ThesisMilestoneService Mile => provider.GetRequiredService<ThesisMilestoneService>();
        public ThesisReportService Report => provider.GetRequiredService<ThesisReportService>();
        public ThesisGroupService Group => provider.GetRequiredService<ThesisGroupService>();
        public ThesisRoundService Round => provider.GetRequiredService<ThesisRoundService>();
        public PrivateThesisFiles Files => provider.GetRequiredService<PrivateThesisFiles>();
    }
    private static async Task<T> Use<T>(TestApp app, Func<Services, Task<T>> action)
    { using var scope = app.Services.CreateScope(); return await action(new(scope.ServiceProvider)); }
    private static async Task Reject(Checks c, Func<Task> action, int status, string message)
    {
        try { await action(); }
        catch (ThesisWorkflowException e) { c.That(e.Status == status, message); return; }
        throw new InvalidOperationException("Expected rule rejection: " + message);
    }
    private sealed record Data(int Round, int OtherRound, int Owner, int Member, int B, int C, int Supervisor, int Supervisor2, int Reviewer, int OtherLecturer,
        int Admin, int Group, int GroupB, int GroupC, int Topic1, int Topic2, int PendingTopic, int SmallTopic, int OtherTopic)
    {
        public int FirstMilestone { get; set; }
        public int FinalMilestone { get; set; }
        public string StudentSnapshot { get; set; } = "";
        public ThesisActor Student => new(Owner, AppRoles.Student);
        public ThesisActor AdminActor => new(Admin, AppRoles.Admin);
        public ThesisActor Teacher => new(Supervisor, AppRoles.Lecturer);
        public ThesisActor Reader => new(Reviewer, AppRoles.Lecturer);
    }
    private static async Task<Data> Fixture(TestApp app, Checks c)
    {
        var owner = await c.Id("student"); var admin = await c.Id("admin"); var teacher = await c.Id("lecturer");
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var refs = await app.ReadAsync(async db => {
            var classA = await db.Students.Where(s => s.StudentId == owner).Select(s => s.Class).SingleAsync();
            var department = await db.Majors.Where(m => m.MajorId == classA.MajorId).Select(m => m.DepartmentId).SingleAsync();
            var departmentB = await db.Departments.Where(d => d.DepartmentId != department).Select(d => d.DepartmentId).SingleAsync();
            var roles = await db.Roles.ToDictionaryAsync(r => r.RoleCode);
            using var scope = app.Services.CreateScope(); var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var people = new List<User>();
            foreach (var (name, role, dep) in new[] { ("wmember", AppRoles.Student, department), ("wstudentb", AppRoles.Student, department), ("wstudentc", AppRoles.Student, department),
                ("wteacher2", AppRoles.Lecturer, department), ("wreviewer", AppRoles.Lecturer, department), ("wotherteacher", AppRoles.Lecturer, departmentB) })
            {
                var user = new User { FullName = "Fixture " + name, Email = name + "@example.invalid", IsActive = true, CreatedAt = now };
                user.PasswordHash = hasher.HashPassword(user, TestApp.Password); user.UserRoles.Add(new() { Role = roles[role] });
                if (role == AppRoles.Student) user.Student = new Student { StudentCode = name.ToUpperInvariant(), Class = classA, Gpa = 3m, AccumulatedCredits = 100 };
                else user.Lecturer = new Lecturer { LecturerCode = name.ToUpperInvariant(), DepartmentId = dep, MaxThesisQuota = name == "wteacher2" ? 2 : 0 };
                db.Users.Add(user); people.Add(user);
            }
            var student = await db.Students.FindAsync(owner); student!.Gpa = 3m; student.AccumulatedCredits = 100;
            (await db.Lecturers.FindAsync(teacher))!.MaxThesisQuota = 1;
            var term = new AcademicTerm { TermName = "Workflow memory term", AcademicYear = "2026-2027", Semester = 1, StartDate = DateOnly.FromDateTime(now.AddDays(-10)), EndDate = DateOnly.FromDateTime(now.AddDays(30)) };
            ThesisRound Round(string name) => new() { RoundName = name, Term = term, DepartmentId = department, MaxGroupSize = 3,
                TopicProposalEnd = now.AddDays(-2), RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddHours(1), DefenseDate = DateOnly.FromDateTime(now.AddDays(5)), Status = "Open" };
            var round = Round("Workflow fixture"); var other = Round("Other workflow fixture"); db.ThesisRounds.AddRange(round, other); await db.SaveChangesAsync();
            ThesisTopic Topic(string title, ThesisRound r, string status, int size, int lecturer) => new() { ThesisRound = r, Title = title, Description = "Fixture topic", LecturerId = lecturer,
                MaxGroupCount = 1, MaxStudentsPerGroup = size, ApprovalStatus = status, CreatedAt = now };
            var t1 = Topic("Topic one", round, "Approved", 3, teacher); var t2 = Topic("Topic two", round, "Approved", 3, people[3].UserId);
            var pending = Topic("Pending topic", round, "Pending", 3, teacher); var small = Topic("Small topic", round, "Approved", 1, teacher); var otherTopic = Topic("Other round topic", other, "Approved", 3, teacher);
            db.ThesisTopics.AddRange(t1, t2, pending, small, otherTopic); await db.SaveChangesAsync();
            return (Round: round.ThesisRoundId, Other: other.ThesisRoundId, People: people.Select(u => u.UserId).ToArray(), T1: t1.TopicId, T2: t2.TopicId, Pending: pending.TopicId, Small: small.TopicId, OtherTopic: otherTopic.TopicId);
        });
        var group = await Use(app, s => s.Group.CreateAsync(new() { RoundId = refs.Round, Name = "Workflow group" }, owner));
        await Use(app, async s => await s.Group.InviteAsync(group, new() { Version = (await s.Group.DetailsAsync(group, owner)).Version, StudentCode = "WMEMBER" }, owner));
        await Use(app, async s => await s.Group.RespondAsync(group, new() { Version = (await s.Group.ListAsync(refs.People[0], refs.Round, 1)).Invitations.Single().Version }, refs.People[0], true));
        var b = await Use(app, s => s.Group.CreateAsync(new() { RoundId = refs.Round, Name = "Workflow B", GroupType = "Individual" }, refs.People[1]));
        var cc = await Use(app, s => s.Group.CreateAsync(new() { RoundId = refs.Round, Name = "Workflow C", GroupType = "Individual" }, refs.People[2]));
        return new(refs.Round, refs.Other, owner, refs.People[0], refs.People[1], refs.People[2], teacher, refs.People[3], refs.People[4], refs.People[5], admin,
            group, b, cc, refs.T1, refs.T2, refs.Pending, refs.Small, refs.OtherTopic);
    }
    private static async Task<ThesisPreferenceForm> Wish(TestApp app, Data f, int? group = null, ThesisActor? actor = null) => new() {
        Version = (await Use(app, s => s.Reg.DetailsAsync(group ?? f.Group, actor ?? f.Student))).Version, FirstTopicId = f.Topic1, SecondTopicId = f.Topic2
    };
    private static async Task Preferences(TestApp app, Checks c, Data f)
    {
        using var anonymous = app.Client(); c.That(Checks.Denied(await anonymous.GetAsync(StudentRoot)), "Anonymous cannot access thesis workflow");
        using var employer = await c.Login("employer");
        foreach (var root in new[] { StudentRoot, LecturerRoot, AdminRoot }) c.That(Checks.Denied(await employer.GetAsync(root)), "Employer cannot access " + root);
        using var student = await c.Login("student"); using var member = await c.Login("wmember"); using var admin = await c.Login("admin");
        c.That((await student.GetStringAsync(StudentRoot)).Contains("thesis-workflow.css"), "Student workflow uses existing dashboard and scoped group list");
        c.That((await admin.GetStringAsync(AdminRoot + "?roundId=" + f.Round)).Contains("/Milestones/" + f.Round), "Admin can navigate to milestones even before matching");
        var initial = await Wish(app, f);
        c.That((await student.PostAsync(StudentRoot + "/Preferences/" + f.Group, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Preference submission requires CSRF");
        await Reject(c, () => Use(app, s => s.Reg.SaveAsync(f.Group, initial, new(f.Member, AppRoles.Student))), 403, "Ordinary member cannot submit group wishes");
        await Reject(c, () => Use(app, s => s.Reg.DetailsAsync(f.GroupB, f.Student)), 404, "Student cannot read another group's wishes");
        app.UseAcceptedThesisEnrollments = false;
        await Reject(c, () => Use(app, s => s.Reg.SaveAsync(f.Group, initial, f.Student)), 422, "Actual wish endpoint rejects missing official course enrollment");
        c.That(Checks.Decode(await student.GetStringAsync(StudentRoot + "/Preferences/" + f.Group)).Contains("danh sách học phần"), "Missing official course enrollment is explained to the representative");
        app.UseAcceptedThesisEnrollments = true;
        foreach (var (gpa, credits, label) in new (decimal?, int, string)[] { (null, 100, "missing member GPA"), (1.99m, 100, "low member GPA"), (4.01m, 0, "out-of-scale member GPA") })
        {
            await app.ReadAsync(async db => { var x = await db.Students.FindAsync(f.Member); x!.Gpa = gpa; x.AccumulatedCredits = credits; await db.SaveChangesAsync(); return 0; });
            await Reject(c, () => Use(app, async s => await s.Reg.SaveAsync(f.Group, await Wish(app, f), f.Student)), 422, "Wish eligibility checks every member: " + label);
        }
        await app.ReadAsync(async db => { var x = await db.Students.FindAsync(f.Member); x!.Gpa = 3m; x.AccumulatedCredits = 100; await db.SaveChangesAsync(); return 0; });
        foreach (var (first, second, third, label) in new (int, int?, int?, string)[] {
            (f.Topic1, f.Topic1, null, "duplicate topic"), (f.PendingTopic, null, null, "unapproved topic"), (f.OtherTopic, null, null, "wrong-round topic"),
            (f.SmallTopic, null, null, "topic too small for group"), (f.Topic1, null, f.Topic2, "gap in wish order") })
        {
            var form = await Wish(app, f); form.FirstTopicId = first; form.SecondTopicId = second; form.ThirdTopicId = third;
            await Reject(c, () => Use(app, s => s.Reg.SaveAsync(f.Group, form, f.Student)), 422, "Reject " + label);
        }
        var page = await student.GetStringAsync(StudentRoot + "/Preferences/" + f.Group); var old = Checks.Field(page, "Version");
        c.That(Checks.Redirect(await Checks.Post(student, StudentRoot + "/Preferences/" + f.Group, StudentRoot + "/Preferences/" + f.Group, new() {
            ["Version"] = old, ["FirstTopicId"] = f.Topic1.ToString(), ["SecondTopicId"] = f.Topic2.ToString(), ["StudentId"] = f.B.ToString(), ["Status"] = "Approved" })), "Representative submits wishes over HTTP; forged owner/status are ignored");
        var saved = await Use(app, s => s.Reg.DetailsAsync(f.Group, f.Student));
        c.That(saved.Wishes.Count == 2 && saved.Wishes.All(w => w.Status == "Pending") && saved.Group.Status == "Registered", "Wish submission creates only pending preferences and freezes group roster");
        var reorder = await Wish(app, f); reorder.FirstTopicId = f.Topic2; reorder.SecondTopicId = f.Topic1;
        await Use(app, s => s.Reg.SaveAsync(f.Group, reorder, f.Student));
        c.That((await Use(app, s => s.Reg.DetailsAsync(f.Group, f.Student))).Wishes.Select(w => w.TopicId).SequenceEqual(new[] { f.Topic2, f.Topic1 }), "Reordering respects unique topic/priority constraints transactionally");
        initial.Version = old;
        await Reject(c, () => Use(app, s => s.Reg.SaveAsync(f.Group, initial, f.Student)), 409, "Old preference form cannot overwrite reordered choices");
        foreach (var (group, user) in new[] { (f.GroupB, f.B), (f.GroupC, f.C) })
            await Use(app, async s => await s.Reg.SaveAsync(group, await Wish(app, f, group, new(user, AppRoles.Student)), new(user, AppRoles.Student)));
        f.StudentSnapshot = await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToArrayAsync()));
    }
    private static async Task<ThesisAssignmentForm> Allocation(TestApp app, Data f, int group, int topic, int supervisor)
    {
        var details = await Use(app, s => s.Assign.DetailsAsync(group, f.AdminActor));
        return new() { Version = details.Preferences.Version, RegistrationId = details.Preferences.Wishes.Single(w => w.TopicId == topic).Id, SupervisorId = supervisor, ReviewerId = f.Reviewer };
    }
    private static async Task Matching(TestApp app, Checks c, Data f)
    {
        var beforeEnd = await Allocation(app, f, f.Group, f.Topic1, f.Supervisor);
        await Reject(c, () => Use(app, s => s.Assign.ApproveAsync(f.Group, beforeEnd, f.AdminActor)), 409, "Admin cannot settle wishes before registration closes");
        var end = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == f.Round).Select(r => r.RegistrationEnd).SingleAsync());
        async Task<ThesisMilestoneForm> Milestone(string name, int order, DateTime due) => new() {
            Version = (await Use(app, s => s.Mile.ListAsync(f.Round, f.AdminActor))).Version, Name = name, Order = order, DueDate = due.AddHours(7)
        };
        await Reject(c, () => Use(app, async s => await s.Mile.SaveAsync(f.Round, 0, await Milestone("Too early", 1, end), f.AdminActor)), 422, "Milestone deadline must follow registration end");
        await Use(app, async s => await s.Mile.SaveAsync(f.Round, 0, await Milestone("Progress fixture", 1, end.AddHours(2)), f.AdminActor));
        var stale = await Milestone("Final fixture", 2, end.AddDays(1));
        await Use(app, s => s.Mile.SaveAsync(f.Round, 0, stale, f.AdminActor));
        await Reject(c, () => Use(app, s => s.Mile.SaveAsync(f.Round, 0, stale, f.AdminActor)), 409, "Milestone revision rejects stale create form");
        await Reject(c, () => Use(app, async s => await s.Mile.SaveAsync(f.Round, 0, await Milestone("Duplicate order", 1, end.AddHours(1)), f.AdminActor)), 422, "Milestone order must be unique within round");
        await Reject(c, () => Use(app, async s => await s.Mile.SaveAsync(f.Round, 0, await Milestone("Bad chronology", 3, end.AddHours(1)), f.AdminActor)), 422, "Milestone deadlines increase with order");
        await Use(app, async s => await s.Mile.SaveAsync(f.Round, 0, await Milestone("Disposable fixture", 3, end.AddDays(2)), f.AdminActor));
        var m = await Use(app, s => s.Mile.ListAsync(f.Round, f.AdminActor)); var removed = m.Rows.Last().Id;
        await Use(app, s => s.Mile.DeleteAsync(f.Round, removed, new() { Version = m.Version }, f.AdminActor));
        m = await Use(app, s => s.Mile.ListAsync(f.Round, f.AdminActor)); f.FirstMilestone = m.Rows[0].Id; f.FinalMilestone = m.Rows[1].Id;
        c.That(m.Rows.Count == 2 && m.Rows.Last().IsFinal, "Admin CRUD leaves the highest-order milestone as final submission");
        await Reject(c, () => Use(app, s => s.Mile.ListAsync(f.Round, f.Student)), 403, "Student cannot manage milestones");
        app.Clock.Advance(end.AddSeconds(1) - app.Clock.GetUtcNow().UtcDateTime);
        await Reject(c, () => Use(app, async s => await s.Reg.SaveAsync(f.Group, await Wish(app, f), f.Student)), 409, "Wish submission stops after registration deadline");
        using var admin = await c.Login("admin");
        var milestonePage = await Use(app, s => s.Mile.ListAsync(f.Round, f.AdminActor)); var firstMilestone = milestonePage.Rows.First();
        c.That((await admin.PostAsync(AdminRoot + "/Milestones/" + f.Round + "/Save/" + f.FirstMilestone, Checks.Form())).StatusCode == HttpStatusCode.BadRequest,
            "Milestone updates require CSRF");
        c.That(Checks.Redirect(await Checks.Post(admin, AdminRoot + "/Milestones/" + f.Round, AdminRoot + "/Milestones/" + f.Round + "/Save/" + f.FirstMilestone, new() {
            ["Version"] = milestonePage.Version, ["Name"] = firstMilestone.Name, ["Description"] = "Updated through HTTP", ["Order"] = firstMilestone.Order.ToString(),
            ["DueDate"] = firstMilestone.Due.AddHours(7).ToString("yyyy-MM-ddTHH:mm:ss.fffffff"), ["RoundId"] = f.OtherRound.ToString() })), "Admin edits milestone over HTTP; forged round ID cannot move it");
        var approve = await Allocation(app, f, f.Group, f.Topic1, f.Supervisor);
        c.That((await admin.PostAsync(AdminRoot + "/Approve/" + f.Group, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Manual allocation requires CSRF");
        c.That(Checks.Redirect(await Checks.Post(admin, AdminRoot + "/Assignment/" + f.Group, AdminRoot + "/Approve/" + f.Group, new() {
            ["Version"] = approve.Version, ["RegistrationId"] = approve.RegistrationId.ToString()!, ["SupervisorId"] = f.Supervisor.ToString(), ["ReviewerId"] = f.Reviewer.ToString(), ["TopicId"] = f.Topic2.ToString() })),
            "Admin settles a saved wish and assigns distinct lecturers over HTTP");
        var assigned = await Use(app, s => s.Assign.DetailsAsync(f.Group, f.AdminActor));
        c.That(assigned.AlreadyApproved && assigned.Preferences.Wishes.Count(w => w.Status == "Approved") == 1 && assigned.Preferences.Wishes.Count(w => w.Status == "Cancelled") == 1,
            "Only one official topic is stored and other wishes are cancelled");
        await Reject(c, () => Use(app, async s => await s.Assign.ApproveAsync(f.GroupB, await Allocation(app, f, f.GroupB, f.Topic1, f.Supervisor2), f.AdminActor)), 409, "Allocation cannot exceed topic capacity");
        await Reject(c, () => Use(app, async s => await s.Assign.ApproveAsync(f.GroupB, await Allocation(app, f, f.GroupB, f.Topic2, f.Supervisor), f.AdminActor)), 409, "Allocation cannot exceed supervisor quota within round");
        await Reject(c, () => Use(app, s => s.Assign.ApproveAsync(f.Group, approve, f.AdminActor)), 409, "Replay cannot overwrite an already settled group");
        var same = new ThesisAssignmentForm { Version = assigned.Preferences.Version, SupervisorId = f.Supervisor, ReviewerId = f.Supervisor };
        await Reject(c, () => Use(app, s => s.Assign.AssignAsync(f.Group, same, f.AdminActor)), 422, "Supervisor and reviewer must differ");
        same.ReviewerId = f.OtherLecturer;
        await Reject(c, () => Use(app, s => s.Assign.AssignAsync(f.Group, same, f.AdminActor)), 422, "Assigned lecturers must belong to round department");
        same.ReviewerId = f.Reviewer; same.SupervisorId = f.Reviewer;
        await Reject(c, () => Use(app, s => s.Assign.AssignAsync(f.Group, same, f.AdminActor)), 422, "Invalid same-role assignment is rejected");
        var quotaZero = new ThesisAssignmentForm { Version = assigned.Preferences.Version, SupervisorId = f.Reviewer };
        await Reject(c, () => Use(app, s => s.Assign.AssignAsync(f.Group, quotaZero, f.AdminActor)), 409, "Supervisor quota zero is a real limit");
        using var admin2 = await c.Login("admin2");
        var b = await Allocation(app, f, f.GroupB, f.Topic2, f.Supervisor2); var cc = await Allocation(app, f, f.GroupC, f.Topic2, f.Supervisor2);
        var token1 = Checks.Token(await admin.GetStringAsync(AdminRoot)); var token2 = Checks.Token(await admin2.GetStringAsync(AdminRoot));
        Task<HttpResponseMessage> Match(HttpClient client, int group, ThesisAssignmentForm form, string token) => client.PostAsync(AdminRoot + "/Approve/" + group, Checks.Form(
            ("__RequestVerificationToken", token), ("Version", form.Version), ("RegistrationId", form.RegistrationId.ToString()!), ("SupervisorId", f.Supervisor2.ToString()), ("ReviewerId", f.Reviewer.ToString())));
        var responses = await Task.WhenAll(Match(admin, f.GroupB, b, token1), Match(admin2, f.GroupC, cc, token2));
        c.That(responses.Count(Checks.Redirect) == 1 && responses.Count(r => (int)r.StatusCode == 409) == 1, "Competing Admin allocations leave one success and one conflict in SQLite RAM");
        c.That(await app.ReadAsync(db => db.ThesisRegistrations.CountAsync(r => r.TopicId == f.Topic2 && r.Status == "Approved")) == 1,
            "Concurrent allocation never overfills the final topic slot");
        foreach (var response in responses) response.Dispose();
        await Use(app, async s => { var row = (await s.Round.ListAsync(new(f.Admin, AppRoles.Admin), null, null, 1)).Rows.Single(r => r.Id == f.Round);
            return await s.Round.SetStatusAsync(f.Round, new() { Version = row.Version, Decision = "InProgress" }, new(f.Admin, AppRoles.Admin)); });
        c.That(await app.ReadAsync(db => db.ThesisGroups.CountAsync(g => g.ThesisRoundId == f.Round && g.Status == "InProgress")) == 2, "Starting the round advances only groups with approved topics and supervisors");
    }
    private static byte[] Pdf(string text) => Encoding.ASCII.GetBytes("%PDF-1.4\n% Fixture " + text + "\n%%EOF\n");
    private static byte[] Zip(string name = "src/app.cs")
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        { using var writer = new StreamWriter(archive.CreateEntry(name).Open()); writer.Write("// RAM fixture source"); }
        return stream.ToArray();
    }
    private static IFormFile File(byte[] bytes, string name, long? length = null) => new FormFile(new MemoryStream(bytes), 0, length ?? bytes.Length, "file", name);
    private static async Task<ThesisReportForm> ReportForm(TestApp app, Data f, int milestone, string text = "initial") => new() {
        Version = (await Use(app, s => s.Report.DetailsAsync(f.Group, f.Student))).Version, MilestoneId = milestone,
        WorkCompleted = "Completed <script>fixture</script> " + text, Difficulties = "No fixture difficulties", NextPlan = "Next fixture plan", Report = File(Pdf(text), "report.pdf")
    };
    private static async Task<HttpResponseMessage> Upload(HttpClient client, int group, ThesisReportForm form)
    {
        var page = await client.GetStringAsync(StudentRoot + "/Reports/" + group);
        using var body = new MultipartFormDataContent();
        foreach (var (key, value) in new[] { ("__RequestVerificationToken", Checks.Token(page)), ("Version", form.Version), ("MilestoneId", form.MilestoneId.ToString()),
            ("WorkCompleted", form.WorkCompleted), ("Difficulties", form.Difficulties), ("NextPlan", form.NextPlan), ("SubmittedByStudentId", "999999"), ("Status", "Approved") })
            body.Add(new StringContent(value), key);
        if (form.Report is not null) body.Add(new StreamContent(form.Report.OpenReadStream()), "Report", form.Report.FileName);
        if (form.Source is not null) body.Add(new StreamContent(form.Source.OpenReadStream()), "Source", form.Source.FileName);
        return await client.PostAsync(StudentRoot + "/Reports/" + group, body);
    }
    private static async Task Reporting(TestApp app, Checks c, Data f)
    {
        using var student = await c.Login("student"); using var member = await c.Login("wmember"); using var teacher = await c.Login("lecturer");
        using var outsider = await c.Login("student2"); using var otherTeacher = await c.Login("wotherteacher"); using var admin = await c.Login("admin");
        c.That((await member.GetStringAsync(StudentRoot + "/Reports/" + f.Group)).Contains("Lịch sử phiên bản"), "Ordinary group member can read shared milestone/report page");
        c.That((int)(await outsider.GetAsync(StudentRoot + "/Reports/" + f.Group)).StatusCode == 404, "Another faculty cannot read shared reports");
        c.That((int)(await otherTeacher.GetAsync(LecturerRoot + "/Reports/" + f.Group)).StatusCode == 404, "Unassigned lecturer cannot read group reports");
        c.That((await teacher.GetStringAsync(LecturerRoot)).Contains("Workflow group"), "Lecturer list contains assigned group");
        c.That(Checks.Denied(await admin.PostAsync(StudentRoot + "/Reports/" + f.Group, Checks.Form())), "Admin cannot impersonate the Student report submission endpoint");
        c.That((await student.PostAsync(StudentRoot + "/Reports/" + f.Group, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Report upload requires CSRF");
        var ordinary = await ReportForm(app, f, f.FirstMilestone);
        await Reject(c, () => Use(app, s => s.Report.SubmitAsync(f.Group, ordinary, new(f.Member, AppRoles.Student))), 403, "Only current representative can submit group report");
        var wrongMilestone = await app.ReadAsync(async db => { var m = new ThesisMilestone { ThesisRoundId = f.OtherRound, MilestoneName = "Other round milestone", DueDate = app.Clock.GetUtcNow().UtcDateTime.AddDays(1), OrderIndex = 1 }; db.ThesisMilestones.Add(m); await db.SaveChangesAsync(); return m.MilestoneId; });
        await Reject(c, () => Use(app, async s => await s.Report.SubmitAsync(f.Group, await ReportForm(app, f, wrongMilestone), f.Student)), 422, "Cross-round milestone is rejected at server");
        var missingSource = await ReportForm(app, f, f.FinalMilestone);
        await Reject(c, () => Use(app, s => s.Report.SubmitAsync(f.Group, missingSource, f.Student)), 422, "Final milestone requires source ZIP as well as PDF");
        var filesRoot = Path.Combine(app.TempRoot, "thesis");
        int FileCount() => Directory.Exists(filesRoot) ? Directory.GetFiles(filesRoot, "*", SearchOption.AllDirectories).Length : 0;
        foreach (var (file, label) in new[] {
            (File(Encoding.ASCII.GetBytes("not a real PDF"), "fake.pdf"), "false PDF header"),
            (File(Pdf("extension"), "report.exe"), "wrong extension"),
            (File(Pdf("oversize"), "report.pdf", PrivateThesisFiles.MaximumReportBytes + 1L), "oversize declared PDF") })
        {
            var form = await ReportForm(app, f, f.FirstMilestone); form.Report = file;
            await Reject(c, () => Use(app, s => s.Report.SubmitAsync(f.Group, form, f.Student)), 422, "Reject " + label);
        }
        var unsafeZip = await ReportForm(app, f, f.FirstMilestone); unsafeZip.Source = File(Zip("../outside.cs"), "source.zip");
        await Reject(c, () => Use(app, s => s.Report.SubmitAsync(f.Group, unsafeZip, f.Student)), 422, "ZIP traversal names are rejected without extraction");
        c.That(FileCount() == 0 && await app.ReadAsync(db => db.ThesisSubmissions.CountAsync()) == 0, "Rejected uploads leave no submission rows or bundle files");
        var firstForm = await ReportForm(app, f, f.FirstMilestone);
        var competingForm = await ReportForm(app, f, f.FirstMilestone); using var competingStudent = await c.Login("student");
        var uploads = await Task.WhenAll(Upload(student, f.Group, firstForm), Upload(competingStudent, f.Group, competingForm));
        c.That(uploads.Count(Checks.Redirect) == 1 && uploads.Count(r => (int)r.StatusCode == 409) == 1,
            "Concurrent multipart submissions from the same form yield one success and one stale conflict");
        foreach (var response in uploads) response.Dispose();
        c.That(await app.ReadAsync(db => db.ThesisSubmissions.CountAsync()) == 1 && FileCount() == 2,
            "Competing uploads allocate one unique v1 and leave exactly one PDF/JSON bundle");
        var first = await app.ReadAsync(db => db.ThesisSubmissions.AsNoTracking().SingleAsync());
        c.That(first.VersionNumber == 1 && first.SubmittedByStudentId == f.Owner && first.Status == "Submitted", "Server fixes author/version/status despite forged form fields");
        var content = await Use(app, s => s.Files.ReadContentAsync(first.ReportFileUrl, first.GroupId, first.MilestoneId, first.VersionNumber, f.Owner));
        c.That(content?.WorkCompleted == firstForm.WorkCompleted && content.Difficulties == firstForm.Difficulties && content.NextPlan == firstForm.NextPlan, "All three progress fields are stored in the immutable JSON version bundle");
        var html = await student.GetStringAsync(StudentRoot + "/Reports/" + f.Group);
        c.That(html.Contains("&lt;script&gt;fixture&lt;/script&gt;") && !html.Contains("<script>fixture</script>"), "Progress text is HTML-encoded");
        using var pdf = await member.GetAsync(StudentRoot + "/Files/report/" + first.SubmissionId);
        c.That(pdf.StatusCode == HttpStatusCode.OK && pdf.Content.Headers.ContentType?.MediaType == "application/pdf" && pdf.Content.Headers.ContentDisposition?.DispositionType == "attachment",
            "Group member downloads authorized PDF as attachment");
        var originalPdf = await pdf.Content.ReadAsByteArrayAsync();
        c.That((await outsider.GetAsync(StudentRoot + "/Files/report/" + first.SubmissionId)).StatusCode == HttpStatusCode.NotFound, "Other student cannot download a known submission ID");
        c.That((await otherTeacher.GetAsync(LecturerRoot + "/Files/report/" + first.SubmissionId)).StatusCode == HttpStatusCode.NotFound, "Unassigned lecturer cannot download PDF");
        c.That((await student.GetAsync(StudentRoot + "/Files/source/" + first.SubmissionId)).StatusCode == HttpStatusCode.NotFound, "Missing optional source returns 404");
        c.That((await student.GetAsync("/App_Data/ThesisFiles/" + first.ReportFileUrl)).StatusCode == HttpStatusCode.NotFound, "Private bundle is not served as static content");
        var beforeFeedback = await ReportForm(app, f, f.FirstMilestone, "stale");
        var teacherPage = await Use(app, s => s.Report.DetailsAsync(f.Group, f.Teacher)); var row = teacherPage.Reports.Single();
        c.That((await teacher.PostAsync(LecturerRoot + "/Reports/" + f.Group + "/Feedback/" + row.Id, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Lecturer feedback requires CSRF");
        c.That(Checks.Redirect(await Checks.Post(teacher, LecturerRoot + "/Reports/" + f.Group, LecturerRoot + "/Reports/" + f.Group + "/Feedback/" + row.Id,
            new() { ["Version"] = row.VersionToken, ["Content"] = "Please revise fixture", ["Decision"] = "NeedsRevision", ["AuthorUserId"] = f.OtherLecturer.ToString() })), "Assigned lecturer requests revision through HTTP");
        await Reject(c, () => Use(app, s => s.Report.FeedbackAsync(f.Group, row.Id, new() { Version = row.VersionToken, Content = "Replayed feedback", Decision = "Approved" }, f.Teacher)), 409,
            "Replayed lecturer feedback is stale and cannot add another decision");
        await Reject(c, () => Use(app, s => s.Report.SubmitAsync(f.Group, beforeFeedback, f.Student)), 409, "Feedback invalidates an older submission form");
        await Use(app, async s => await s.Report.SubmitAsync(f.Group, await ReportForm(app, f, f.FirstMilestone, "v2"), f.Student));
        var history = await Use(app, s => s.Report.DetailsAsync(f.Group, f.Student));
        c.That(history.Total == 2 && history.Reports.Any(r => r.Version == 1 && r.Feedback.Count == 1) && history.Reports.Any(r => r.Version == 2 && r.IsCurrent),
            "Resubmission creates v2 while retaining v1 and its feedback");
        var old = (await Use(app, s => s.Report.DetailsAsync(f.Group, f.Teacher))).Reports.Single(r => r.Version == 1);
        await Reject(c, () => Use(app, s => s.Report.FeedbackAsync(f.Group, old.Id, new() { Version = old.VersionToken, Content = "Old fixture decision", Decision = "Approved" }, f.Teacher)), 409, "Lecturer cannot approve superseded version");
        row = (await Use(app, s => s.Report.DetailsAsync(f.Group, f.Teacher))).Reports.Single(r => r.IsCurrent);
        await Use(app, s => s.Report.FeedbackAsync(f.Group, row.Id, new() { Version = row.VersionToken, Content = "Fixture accepted", Decision = "Approved" }, f.Teacher));
        await Reject(c, () => Use(app, async s => await s.Report.SubmitAsync(f.Group, await ReportForm(app, f, f.FirstMilestone), f.Student)), 409, "An approved current report requires a new revision request before resubmitting");
        row = (await Use(app, s => s.Report.DetailsAsync(f.Group, f.Reader))).Reports.Single(r => r.IsCurrent);
        await Use(app, s => s.Report.FeedbackAsync(f.Group, row.Id, new() { Version = row.VersionToken, Content = "Reviewer requests update", Decision = "NeedsRevision" }, f.Reader));
        c.That((await Use(app, s => s.Report.DetailsAsync(f.Group, f.Student))).Reports.Single(r => r.IsCurrent).Status == "NeedsRevision", "Assigned reviewer can request a new revision");
        await RollbackUpload(app, c, f, FileCount);
        var deadline = await app.ReadAsync(db => db.ThesisMilestones.Where(m => m.MilestoneId == f.FirstMilestone).Select(m => m.DueDate).SingleAsync());
        app.Clock.Advance(deadline.AddMinutes(1) - app.Clock.GetUtcNow().UtcDateTime);
        await Use(app, async s => await s.Report.SubmitAsync(f.Group, await ReportForm(app, f, f.FirstMilestone, "late v3"), f.Student));
        c.That((await Use(app, s => s.Report.DetailsAsync(f.Group, f.Student))).Reports.Single(r => r.IsCurrent).IsLate, "Late resubmission is recorded from server time");
        var final = await ReportForm(app, f, f.FinalMilestone, "final"); final.Source = File(Zip(), "source.zip");
        await Use(app, s => s.Report.SubmitAsync(f.Group, final, f.Student));
        var finalRow = (await Use(app, s => s.Report.DetailsAsync(f.Group, f.Student))).Reports.Single(r => r.MilestoneId == f.FinalMilestone);
        var zipDownload = await Use(app, s => s.Report.DownloadAsync(finalRow.Id, true, f.Student));
        using (zipDownload.Stream) using (var zip = new ZipArchive(zipDownload.Stream, ZipArchiveMode.Read))
            c.That(zip.Entries.Single().FullName == "src/app.cs", "Final submission stores and serves the original ZIP without extracting it");
        var progress = await Use(app, s => s.Mile.ProgressAsync(f.Round, 1, f.AdminActor));
        c.That(progress.OnTime == 1 && progress.Late == 1 && progress.Missing == 2 && progress.OverdueMissing == 1,
            "Progress summary counts latest versions, on-time/late/missing/overdue groups correctly");
        var mile = await Use(app, s => s.Mile.ListAsync(f.Round, f.AdminActor));
        await Reject(c, () => Use(app, s => s.Mile.DeleteAsync(f.Round, f.FirstMilestone, new() { Version = mile.Version }, f.AdminActor)), 409, "Milestones cannot be removed after submissions exist");
        await Reject(c, () => Use(app, s => s.Mile.SaveAsync(f.Round, 0, new() { Version = mile.Version, Name = "New final", Order = 3, DueDate = deadline.AddDays(2).AddHours(7) }, f.AdminActor)), 409,
            "Adding a new final milestone cannot reinterpret existing submissions");
        await IntegrityAndPermissions(app, c, f, first, originalPdf);
        c.That(f.StudentSnapshot == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToArrayAsync())),
            "Full manual workflow preserves all fixture student profile/GPA/credit fields");
        var defense = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == f.Round).Select(r => r.DefenseDate).SingleAsync());
        app.Clock.Advance(defense!.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7) - app.Clock.GetUtcNow().UtcDateTime);
        foreach (var decision in new[] { "Defense", "Closed" }) await Use(app, async s => { var rr = (await s.Round.ListAsync(new(f.Admin, AppRoles.Admin), null, null, 1)).Rows.Single(r => r.Id == f.Round);
            return await s.Round.SetStatusAsync(f.Round, new() { Version = rr.Version, Decision = decision }, new(f.Admin, AppRoles.Admin)); });
        await Reject(c, () => Use(app, async s => await s.Report.SubmitAsync(f.Group, await ReportForm(app, f, f.FirstMilestone), f.Student)), 409, "Closed round blocks further submissions");
    }
    private static async Task RollbackUpload(TestApp app, Checks c, Data f, Func<int> fileCount)
    {
        var beforeRows = await app.ReadAsync(db => db.ThesisSubmissions.CountAsync()); var beforeFiles = fileCount(); var form = await ReportForm(app, f, f.FirstMilestone, "rollback");
        using (var scope = app.Services.CreateScope())
        {
            var source = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            using var db = new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlite(source.Database.GetDbConnection(), contextOwnsConnection: false).AddInterceptors(new FailAudit()).Options);
            var service = new ThesisReportService(db, app.Clock, scope.ServiceProvider.GetRequiredService<PrivateThesisFiles>());
            try { await service.SubmitAsync(f.Group, form, f.Student); throw new InvalidOperationException("Expected audit failure."); }
            catch (DbUpdateException) { c.That(true, "Injected audit failure rejects report transaction"); }
        }
        c.That(beforeRows == await app.ReadAsync(db => db.ThesisSubmissions.CountAsync()) && beforeFiles == fileCount(), "Audit failure rolls back report row and removes only newly-created bundle files");
    }
    private sealed class FailAudit : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"AuditLogs\"", StringComparison.Ordinal)) throw new InvalidOperationException("Synthetic audit failure.");
            return ValueTask.FromResult(result);
        }
    }
    private static async Task IntegrityAndPermissions(TestApp app, Checks c, Data f, ThesisSubmission first, byte[] original)
    {
        var root = Path.GetFullPath(Path.Combine(app.TempRoot, "thesis")); var file = Path.GetFullPath(Path.Combine(root, first.ReportFileUrl.Split('/')[1], "report.pdf"));
        c.That(file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Integrity probe stays inside owned TEMP thesis directory");
        await System.IO.File.WriteAllBytesAsync(file, Pdf("tampered"));
        await Reject(c, () => Use(app, s => s.Report.DownloadAsync(first.SubmissionId, false, f.Student)), 409, "Download rejects a file whose hash differs from immutable version metadata");
        await System.IO.File.WriteAllBytesAsync(file, original);
        var restored = await Use(app, s => s.Report.DownloadAsync(first.SubmissionId, false, f.Student));
        using (restored.Stream) { using var memory = new MemoryStream(); await restored.Stream.CopyToAsync(memory); c.That(original.SequenceEqual(memory.ToArray()), "Original v1 PDF remains downloadable after later versions"); }
        var details = await Use(app, s => s.Assign.DetailsAsync(f.Group, f.AdminActor));
        await Use(app, s => s.Assign.AssignAsync(f.Group, new() { Version = details.Preferences.Version, SupervisorId = f.Supervisor2, ReviewerId = f.Reviewer }, f.AdminActor));
        await Reject(c, () => Use(app, s => s.Report.DetailsAsync(f.Group, f.Teacher)), 404, "Former supervisor loses access immediately after reassignment");
        c.That((await Use(app, s => s.Report.DetailsAsync(f.Group, new(f.Supervisor2, AppRoles.Lecturer)))).Reports.Count > 0, "New supervisor receives access based on current assignment");
        await app.ReadAsync(async db => { (await db.Users.FindAsync(f.Supervisor2))!.IsActive = false; await db.SaveChangesAsync(); return 0; });
        await Reject(c, () => Use(app, s => s.Report.DetailsAsync(f.Group, new(f.Supervisor2, AppRoles.Lecturer))), 403, "Inactive lecturer cannot use an existing assignment to read reports");
        await app.ReadAsync(async db => { (await db.Users.FindAsync(f.Supervisor2))!.IsActive = true; await db.SaveChangesAsync(); return 0; });
    }
}

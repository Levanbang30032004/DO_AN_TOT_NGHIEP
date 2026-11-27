using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Models.ViewModels;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ThesisTopicsChecks;

internal static class Entry
{
    private const string LecturerRoot = "/Lecturer/ThesisTopics", AdminRoot = "/Admin/ThesisTopics";
    public static async Task Main(string[] args)
    {
        Checks? checks = null;
        try
        {
            if (args.Length != 0 && !args.SequenceEqual(new[] { "--browser-host" })) throw new InvalidOperationException("SQLite RAM only; SQL flags are not supported.");
            using var app = new TestApp();
            await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? Task.FromResult(0) : throw new InvalidOperationException("Refusing fixture writes outside SQLite RAM."));
            await app.SeedAsync();
            var ownRound = await Fixtures(app);
            if (args.Length > 0) { await BrowserHost.Run(app); return; }
            checks = new Checks(app);
            await Run(app, checks, ownRound);
            Console.WriteLine($"Passed: {checks.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. No main SQL Server, K63 data, migrations or TCP website host accessed.");
        }
        catch (Exception error) { Console.Error.WriteLine($"Passed: {checks?.Passed ?? 0}, Failed: 1, Skipped: 0\n{error}"); Environment.ExitCode = 1; }
    }

    private static async Task<int> Fixtures(TestApp app) => await app.ReadAsync(async db => {
        var department = await db.Lecturers.Select(l => l.DepartmentId).SingleAsync();
        var otherDepartment = await db.Departments.Where(d => d.DepartmentId != department).Select(d => d.DepartmentId).FirstAsync();
        var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Lecturer);
        var other = new User { FullName = "Second lecturer fixture", Email = "lecturer2@example.invalid", IsActive = true, CreatedAt = app.Clock.GetUtcNow().UtcDateTime };
        other.PasswordHash = new PasswordHasher<User>().HashPassword(other, TestApp.Password);
        other.UserRoles.Add(new UserRole { Role = role, AssignedAt = app.Clock.GetUtcNow().UtcDateTime });
        other.Lecturer = new Lecturer { LecturerCode = "LEC2", DepartmentId = department, MaxInternshipQuota = 5, MaxThesisQuota = 5 };
        db.Users.Add(other);
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var term = new AcademicTerm { AcademicYear = "2026-2027", Semester = 1, TermName = "Topic fixture term", StartDate = DateOnly.FromDateTime(now.AddDays(-20)), EndDate = DateOnly.FromDateTime(now.AddDays(120)) };
        db.AcademicTerms.Add(term);
        ThesisRound Round(string name, int dep, string status = "Draft") => new() { Term = term, DepartmentId = dep, RoundName = name, MaxGroupSize = 3,
            TopicProposalEnd = now.AddHours(1), RegistrationStart = now.AddHours(2), RegistrationEnd = now.AddDays(1), DefenseDate = DateOnly.FromDateTime(now.AddDays(3)), Status = status };
        var own = Round("Topic own round", department);
        db.ThesisRounds.AddRange(own, Round("Topic second round", department), Round("Topic other faculty", otherDepartment), Round("Topic closed round", department, "Closed"));
        await db.SaveChangesAsync(); return own.ThesisRoundId;
    });

    private static async Task Run(TestApp app, Checks c, int roundId)
    {
        var lecturerId = await c.Id("lecturer"); var adminId = await c.Id("admin");
        var round = await app.ReadAsync(db => db.ThesisRounds.AsNoTracking().SingleAsync(r => r.ThesisRoundId == roundId));
        var otherRound = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == "Topic other faculty").Select(r => r.ThesisRoundId).SingleAsync());
        var closedRound = await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == "Topic closed round").Select(r => r.ThesisRoundId).SingleAsync());
        async Task<string> School() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Users = await db.Users.AsNoTracking().OrderBy(u => u.UserId).ToListAsync(), Students = await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToListAsync(),
            Lecturers = await db.Lecturers.AsNoTracking().OrderBy(l => l.LecturerId).ToListAsync(), Roles = await db.UserRoles.AsNoTracking().OrderBy(r => r.UserId).ThenBy(r => r.RoleId).ToListAsync()
        }));
        var school = await School();
        async Task<string> Fingerprint() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Topics = await db.ThesisTopics.AsNoTracking().OrderBy(t => t.TopicId).ToListAsync(), Logs = await db.AuditLogs.AsNoTracking().OrderBy(l => l.LogId).ToListAsync(),
            Rounds = await db.ThesisRounds.AsNoTracking().OrderBy(r => r.ThesisRoundId).ToListAsync()
        }));
        async Task Reject(Func<Task<HttpResponseMessage>> action, int status, string label)
        {
            var before = await Fingerprint(); var response = await action();
            c.That((int)response.StatusCode == status, label);
            c.That(await Fingerprint() == before, label + " preserves topics/audit");
        }
        Dictionary<string, string> Form(string title, int? selectedRound = null) => new() { ["ThesisRoundId"] = (selectedRound ?? roundId).ToString(), ["Title"] = title,
            ["Description"] = "Mô tả đề tài kiểm thử", ["Requirements"] = "Yêu cầu kiểm thử", ["Technologies"] = "C#, MVC", ["MaxGroupCount"] = "2", ["MaxStudentsPerGroup"] = "3" };
        Task<HttpResponseMessage> Post(HttpClient client, string route, Dictionary<string, string> fields) => Checks.Post(client, "/Account/ChangePassword", route, fields);
        Task<int> TopicId(string title) => app.ReadAsync(db => db.ThesisTopics.Where(t => t.Title == title && t.LecturerId == lecturerId).Select(t => t.TopicId).SingleAsync());
        async Task<string> Version(int id) => await app.ReadAsync(async db => (await new ThesisTopicService(db, app.Clock).DetailsAsync(id, new(adminId, AppRoles.Admin))).Version);
        async Task<HttpResponseMessage> Review(HttpClient client, int id, string decision, string? note = null, string? version = null) =>
            await Post(client, AdminRoot + "/Review/" + id, new() { ["Version"] = version ?? await Version(id), ["Decision"] = decision, ["Note"] = note ?? "" });

        using (var anonymous = app.Client())
            foreach (var root in new[] { LecturerRoot, AdminRoot }) c.That(Checks.Denied(await anonymous.GetAsync(root)), "Anonymous cannot list " + root);
        foreach (var name in new[] { "student", "employer" })
        {
            using var client = await c.Login(name);
            foreach (var root in new[] { LecturerRoot, AdminRoot }) {
                c.That(Checks.Denied(await client.GetAsync(root)), name + " cannot list " + root);
                c.That(Checks.Denied(await client.GetAsync(root + "/Details/1")), name + " cannot view topic details");
            }
            c.That(Checks.Denied(await Post(client, LecturerRoot + "/Create", Form("Forbidden"))), name + " cannot propose with valid CSRF");
            c.That(Checks.Denied(await Post(client, AdminRoot + "/Review/1", new() { ["Decision"] = "Approved", ["Version"] = "x" })), name + " cannot review with valid CSRF");
        }
        using var lecturer = await c.Login("lecturer"); using var second = await c.Login("lecturer2"); using var admin = await c.Login("admin");
        c.That(Checks.Denied(await admin.GetAsync(LecturerRoot + "/Create")), "Admin alone cannot propose as Lecturer");
        c.That(Checks.Denied(await lecturer.PostAsync(AdminRoot + "/Review/1", Checks.Form())), "Lecturer cannot self-approve");
        var createPage = await lecturer.GetStringAsync(LecturerRoot + "/Create");
        c.That(createPage.Contains("Topic own round") && !createPage.Contains("Topic other faculty") && !createPage.Contains("Topic closed round"), "Proposal choices contain only eligible rounds in own faculty");
        await Reject(() => lecturer.PostAsync(LecturerRoot + "/Create", Checks.Form(Form("No token"))), 400, "Creation requires CSRF");
        foreach (var (field, value) in new[] { ("Title", " "), ("Title", new string('x', 301)), ("Description", " "), ("Description", new string('x', 10001)),
            ("Requirements", new string('x', 5001)), ("Technologies", new string('x', 301)), ("MaxGroupCount", "0"), ("MaxGroupCount", "1.5"), ("MaxStudentsPerGroup", "0"), ("MaxStudentsPerGroup", "4") })
        {
            var bad = Form("Invalid"); bad[field] = value;
            await Reject(() => Post(lecturer, LecturerRoot + "/Create", bad), 422, "Reject invalid " + field);
        }
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("Cross faculty", otherRound)), 403, "Cannot propose to another faculty");
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("Closed", closedRound)), 422, "Cannot propose to a closed round");
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("Unknown", 99999)), 404, "Unknown round is rejected");
        var submitted = Form("First topic"); submitted["LecturerId"] = (await c.Id("lecturer2")).ToString(); submitted["ProposedByStudentId"] = (await c.Id("student")).ToString();
        submitted["ApprovalStatus"] = "Approved"; submitted["DepartmentHeadNote"] = "forged"; submitted["CreatedAt"] = "2000-01-01";
        c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Create", submitted)), "Lecturer submits topic using PRG");
        var id = await TopicId("First topic");
        c.That(await app.ReadAsync(db => db.ThesisTopics.AnyAsync(t => t.TopicId == id && t.LecturerId == lecturerId && t.ProposedByStudentId == null && t.ApprovalStatus == "Pending" && t.DepartmentHeadNote == null)), "Posted owner/status/student/note cannot override server fields");
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("First topic")), 409, "Repeated create cannot duplicate topic");
        c.That(Checks.Redirect(await Post(second, LecturerRoot + "/Create", Form("Second lecturer topic"))), "Second lecturer may submit own topic");
        await Reject(() => second.GetAsync(LecturerRoot + "/Details/" + id), 404, "Other Lecturer cannot read private proposal");
        await Reject(() => second.GetAsync(LecturerRoot + "/Edit/" + id), 404, "Other Lecturer cannot edit proposal");
        var foreignPost = Form("Stolen"); foreignPost["Version"] = await Version(id);
        await Reject(() => Post(second, LecturerRoot + "/Edit/" + id, foreignPost), 404, "Other Lecturer cannot edit via direct POST");
        var listing = Checks.Decode(await admin.GetStringAsync(AdminRoot));
        c.That(listing.Contains("First topic") && listing.Contains("Second lecturer topic"), "Admin sees proposals across lecturers");
        c.That(!Checks.Decode(await lecturer.GetStringAsync(LecturerRoot)).Contains("Second lecturer topic"), "Lecturer list contains only own proposals");
        c.That((await admin.GetAsync("/Admin/Dashboard/Theses")).Headers.Location?.ToString() == AdminRoot, "Legacy Admin topic link redirects to working workflow");
        foreach (var (client, root) in new[] { (admin, AdminRoot), (lecturer, LecturerRoot), (admin, "/Admin/ThesisRounds") }) {
            var html = await client.GetStringAsync(root);
            c.That(Regex.Matches(html, "<li class=\"current-page\"").Count == 1, root + " highlights only its correct sidebar entry");
        }
        var originalVersion = await Version(id);
        var edited = Form("First topic"); edited["Version"] = originalVersion;
        c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Edit/" + id, edited)), "Pending proposal may be edited before deadline");
        await Reject(() => Post(lecturer, LecturerRoot + "/Edit/" + id, edited), 409, "Same-value update still rejects stale revision");
        await Reject(() => Review(admin, id, "Approved", version: originalVersion), 409, "Admin review rejects form stale after Lecturer edit");
        var transfer = Form("Moved", await app.ReadAsync(db => db.ThesisRounds.Where(r => r.RoundName == "Topic second round").Select(r => r.ThesisRoundId).SingleAsync())); transfer["Version"] = await Version(id);
        await Reject(() => Post(lecturer, LecturerRoot + "/Edit/" + id, transfer), 409, "Cannot move proposal to a different round");
        await Reject(() => admin.PostAsync(AdminRoot + "/Review/" + id, Checks.Form(("Decision", "Approved"), ("Version", originalVersion))), 400, "Review requires CSRF");
        await Reject(() => Review(admin, id, "Rejected", " "), 422, "Rejection requires a reason");
        await Reject(() => Review(admin, id, "Approved", new string('x', 501)), 422, "Review note length is checked");
        await Reject(() => Review(admin, id, "Unknown"), 422, "Unknown decision is rejected");
        c.That(Checks.Redirect(await Review(admin, id, "Rejected", "Cần bổ sung phạm vi")), "Admin rejects pending proposal with reason");
        c.That(Checks.Decode(await lecturer.GetStringAsync(LecturerRoot + "/Details/" + id)).Contains("Cần bổ sung phạm vi"), "Lecturer sees Admin feedback");
        var resend = Form("Revised topic"); resend["Version"] = await Version(id);
        c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Edit/" + id, resend)), "Rejected proposal can be revised and resubmitted before deadline");
        c.That(await app.ReadAsync(db => db.ThesisTopics.AnyAsync(t => t.TopicId == id && t.ApprovalStatus == "Pending" && t.DepartmentHeadNote == "Cần bổ sung phạm vi")) &&
            await app.ReadAsync(db => db.AuditLogs.AnyAsync(l => l.ActionType == "Thesis.TopicReviewed" && l.DetailDescription!.Contains("Cần bổ sung phạm vi"))), "Resubmission keeps last feedback and its audit history");
        var auditBeforeApproval = await app.ReadAsync(db => db.AuditLogs.CountAsync());
        c.That(Checks.Redirect(await Review(admin, id, "Approved", "Đồng ý")), "Admin approves revised proposal");
        c.That(await app.ReadAsync(db => db.ThesisTopics.AnyAsync(t => t.TopicId == id && t.ApprovalStatus == "Approved")) && await app.ReadAsync(db => db.AuditLogs.CountAsync()) == auditBeforeApproval + 1, "Approval and audit are saved atomically");
        await Reject(() => lecturer.GetAsync(LecturerRoot + "/Edit/" + id), 409, "Approved topic cannot be edited by GET");
        resend["Version"] = await Version(id);
        await Reject(() => Post(lecturer, LecturerRoot + "/Edit/" + id, resend), 409, "Approved content/capacity cannot be overwritten by POST");
        await Reject(() => Review(admin, id, "Rejected", "Overwrite"), 409, "Final review cannot be overwritten by repeated POST");
        var roundForm = await app.ReadAsync(db => new ThesisRoundService(db, app.Clock, new(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build())).EditAsync(roundId, new(adminId, AppRoles.Admin)));
        Dictionary<string, string> RoundForm() => new() { ["Name"] = roundForm.Name, ["TermId"] = roundForm.TermId.ToString(), ["DepartmentId"] = roundForm.DepartmentId.ToString(),
            ["MaxGroupSize"] = roundForm.MaxGroupSize.ToString(), ["TopicProposalEnd"] = roundForm.TopicProposalEnd!.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"),
            ["RegistrationStart"] = roundForm.RegistrationStart!.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"), ["RegistrationEnd"] = roundForm.RegistrationEnd!.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"),
            ["DefenseDate"] = roundForm.DefenseDate!.Value.ToString("yyyy-MM-dd"), ["Version"] = roundForm.Version! };
        var changeFaculty = RoundForm(); changeFaculty["DepartmentId"] = (await app.ReadAsync(db => db.ThesisRounds.Where(r => r.ThesisRoundId == otherRound).Select(r => r.DepartmentId).SingleAsync())).ToString();
        await Reject(() => Post(admin, "/Admin/ThesisRounds/Edit/" + roundId, changeFaculty), 422, "Round containing proposals cannot move to another faculty");
        var reduceSize = RoundForm(); reduceSize["MaxGroupSize"] = "2";
        await Reject(() => Post(admin, "/Admin/ThesisRounds/Edit/" + roundId, reduceSize), 422, "Round size cannot shrink below an approved topic capacity");
        await app.ReadAsync(async db => {
            var service = new ThesisTopicService(db, app.Clock);
            try { await service.ListAsync(new(lecturerId, AppRoles.Admin), null, null, null, 1); c.That(false, "Forged Admin actor must fail"); }
            catch (ThesisTopicRuleException error) { c.That(error.Status == 403, "Service independently rechecks assigned role"); }
            return 0;
        });
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_topic_audit BEFORE INSERT ON AuditLogs WHEN NEW.EntityName='ThesisTopic' BEGIN SELECT RAISE(ABORT,'fixture topic audit failure'); END;"); return 0; });
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("Must rollback")), 409, "Audit failure rolls back creation");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_topic_audit;"); return 0; });
        foreach (var title in new[] { "Deadline proposal", "Deadline review", "Before start review" })
            c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Create", Form(title))), "Create timing fixture: " + title);
        var expiredId = await TopicId("Deadline proposal"); var reviewId = await TopicId("Deadline review"); var beforeId = await TopicId("Before start review");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_topic_review BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Thesis.TopicReviewed' BEGIN SELECT RAISE(ABORT,'fixture review failure'); END;"); return 0; });
        await Reject(() => Review(admin, reviewId, "Approved"), 409, "Audit failure rolls back review decision");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_topic_review;"); return 0; });
        c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Create", Form("Concurrent review"))), "Create concurrent-review fixture");
        var concurrentId = await TopicId("Concurrent review");
        var concurrentVersion = await Version(concurrentId);
        using (var admin2 = await c.Login("admin2"))
        {
            var results = await Task.WhenAll(Review(admin, concurrentId, "Approved", version: concurrentVersion), Review(admin2, concurrentId, "Rejected", "Concurrent decision", concurrentVersion));
            c.That(results.Count(Checks.Redirect) == 1 && results.Count(r => (int)r.StatusCode == 409) == 1, "Concurrent reviews yield one success and one conflict");
            c.That(await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.ActionType == "Thesis.TopicReviewed" && l.EntityId == concurrentId.ToString())) == 1, "Concurrent review stores one decision audit");
        }
        app.Clock.Advance(round.TopicProposalEnd.AddSeconds(-1) - app.Clock.GetUtcNow().UtcDateTime);
        c.That(Checks.Redirect(await Post(lecturer, LecturerRoot + "/Create", Form("Last proposal second"))), "Proposal succeeds one second before deadline");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        await Reject(() => Post(lecturer, LecturerRoot + "/Create", Form("Too late")), 422, "Proposal blocked at exact proposal deadline");
        var expiredEdit = Form("Too late edit"); expiredEdit["Version"] = await Version(expiredId);
        await Reject(() => Post(lecturer, LecturerRoot + "/Edit/" + expiredId, expiredEdit), 422, "Editing blocked at exact proposal deadline");
        c.That(Checks.Redirect(await Review(admin, reviewId, "Approved")), "Admin may review after proposal deadline but before registration starts");
        app.Clock.Advance(round.RegistrationStart.AddSeconds(-1) - app.Clock.GetUtcNow().UtcDateTime);
        c.That(Checks.Redirect(await Review(admin, beforeId, "Approved")), "Review succeeds one second before registration starts");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        c.That(Checks.Redirect(await Checks.LoginInto(admin, "admin")), "Admin signs in again after the two-hour test cookie expires");
        await Reject(() => Review(admin, expiredId, "Approved"), 422, "Review blocked exactly at registration start");
        c.That(!(await admin.GetStringAsync(AdminRoot + "/Details/" + expiredId)).Contains("Lưu kết quả xét duyệt"), "Expired review controls are hidden as well as enforced on server");
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        await Reject(() => Review(admin, expiredId, "Rejected", "Late"), 422, "Review blocked after registration starts");
        await app.ReadAsync(async db => {
            for (int i = 0; i < 25; i++) db.ThesisTopics.Add(new ThesisTopic { ThesisRoundId = roundId, LecturerId = lecturerId, Title = "Paging " + i.ToString("D2"), Description = "Fixture", MaxGroupCount = 1, MaxStudentsPerGroup = 1, ApprovalStatus = "Pending", CreatedAt = app.Clock.GetUtcNow().UtcDateTime });
            await db.SaveChangesAsync(); return 0;
        });
        var page1 = await admin.GetStringAsync(AdminRoot + "?search=Paging&status=Pending&roundId=" + roundId);
        c.That(Regex.Matches(page1, "data-topic-id=").Count == 20 && page1.Contains("status=Pending") && page1.Contains("roundId=" + roundId), "Filtering/pagination preserves topic filters with 20 rows");
        c.That(Regex.Matches(await admin.GetStringAsync(AdminRoot + "?search=Paging&page=99999"), "data-topic-id=").Count == 5, "Oversized page clamps to remaining five topics");
        await Reject(() => admin.GetAsync(AdminRoot + "?status=Unknown"), 400, "Unknown list filter rejected");
        c.That(await School() == school, "Topic workflow preserves all account, role, lecturer and student fixture data");
        c.That(await app.ReadAsync(async db => await db.ThesisGroups.CountAsync() + await db.ThesisRegistrations.CountAsync() + await db.ThesisMilestones.CountAsync()) == 0, "Proposal/review does not create groups, wishes or milestones");
    }
}

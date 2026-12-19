using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;

internal static partial class Entry
{
    private static async Task WorkflowThesisExcel()
    {
        using var config = new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection = new SqlConnectionStringBuilder(config.Connection)
        {
            InitialCatalog = "DO_AN_STAGE1_TEST_STAGE3_20261128"
        }.ConnectionString;
        var fixture = JsonSerializer.Deserialize<WorkflowFixture>(
            File.ReadAllText(Path.Combine(WorkflowFactory.Folder, "browser-fixture.json")))!;
        var runId = Guid.NewGuid().ToString("N")[..10];
        var round = await WorkflowPrepareThesis("[TEST FIXLAB-03 THESIS EXCEL " + runId + "]");
        var directory = Path.Combine(WorkflowFactory.Folder, "thesis-excel-" + runId);
        using var app = new WorkflowFactory(connection, directory);
        using var scope = app.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<SupervisionService>();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var admin = fixture.Admin;
        var rows = await db.CourseEnrollments.AsNoTracking().Where(e => e.ThesisRoundId == round)
            .Include(e => e.Student).OrderBy(e => e.Student.StudentCode).ToArrayAsync();
        var eligible = rows.Where(e => e.SupervisorLecturerId == null && e.Student.Gpa >= 2).Take(2).ToArray();
        var missing = rows.First(e => e.Student.Gpa == null);
        var official = rows.Single(e => e.SupervisorLecturerId != null);
        var teachers = await db.Lecturers.AsNoTracking().Where(l => fixture.Lecturers.Contains(l.LecturerId))
            .ToDictionaryAsync(l => l.LecturerId, l => l.LecturerCode);
        var first = (Code: eligible[0].Student.StudentCode, Teacher: teachers[fixture.Lecturers[0]], Round: round);
        var second = (Code: eligible[1].Student.StudentCode, Teacher: teachers[fixture.Lecturers[1]], Round: round);

        var source = scope.ServiceProvider.GetRequiredService<SupervisionDraftStore>();
        source.Save(new("synthetic-source", DateTime.UtcNow,
            [new(eligible[0].StudentId, fixture.Lecturers[1], "Synthetic PDF source", "Enrolled", null)],
            "Synthetic legacy PDF", 0, ["Thesis"]));
        var sourcePath = Path.Combine(directory, "school-plan.dat");
        var sourceHash = SHA256.HashData(File.ReadAllBytes(sourcePath));
        Task<SupervisionPlanPage> Page(Guid id) => service.PlanAsync(id, admin);
        Task<Guid> Auto() => service.PreviewAsync(new()
        {
            Module = "Thesis", RoundId = round, Mode = "Auto",
            Reason = "Synthetic auto comparison", Reference = "Legacy PDF fixture"
        }, admin);
        byte[] Workbook(params (string Code, string Teacher, int Round)[] entries)
        {
            using var book = new XLWorkbook();
            var sheet = book.AddWorksheet("PhanCong");
            var header = new[] { "StudentCode", "LecturerCodeOrName", "Module", "RoundId", "RegistrationStatus" };
            for (var i = 0; i < header.Length; i++) sheet.Cell(1, i + 1).Value = header[i];
            for (var i = 0; i < entries.Length; i++)
            {
                var (code, teacher, target) = entries[i];
                sheet.Cell(i + 2, 1).Value = code;
                sheet.Cell(i + 2, 2).Value = teacher;
                sheet.Cell(i + 2, 3).Value = "Thesis";
                sheet.Cell(i + 2, 4).Value = target.ToString();
                sheet.Cell(i + 2, 5).Value = "Enrolled";
            }
            using var stream = new MemoryStream();
            book.SaveAs(stream);
            return stream.ToArray();
        }
        async Task<Guid> Excel(params (string Code, string Teacher, int Round)[] entries)
        {
            using var stream = new MemoryStream(Workbook(entries));
            return await service.PreviewAsync(new()
            {
                Module = "Thesis", RoundId = round, Mode = "School",
                Reason = "Use exact pre-reviewed pairs", Reference = "Synthetic owner-provided list",
                File = new FormFile(stream, 0, stream.Length, "File", "pairs.xlsx")
            }, admin);
        }

        var count = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            count++;
            Console.WriteLine("PASS THESIS EXCEL " + label);
        }
        async Task Reject(Func<Task> attempt, int status, string label)
        {
            try { await attempt(); }
            catch (InternshipRuleException error) when (error.Status == status) { Check(true, label); return; }
            throw new InvalidOperationException("Expected rejection: " + label);
        }
        using var logins = JsonDocument.Parse(File.ReadAllText(Path.GetFullPath("../../.qa/fixlab03-workflow-20261208/logins.json")));
        var email = await db.Users.Where(user => user.UserId == admin).Select(user => user.Email).SingleAsync();
        var account = logins.RootElement.EnumerateArray().Single(item => item.GetProperty("Email").GetString() == email);
        using var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var login = await Checks.LoginInto(client, email, account.GetProperty("Password").GetString());
        Check(Checks.Redirect(login), "MVC signs in with the synthetic Admin account");
        var index = await client.GetStringAsync("/Admin/Supervision?module=Thesis&roundId=" + round);
        Check(index.Contains("Xem trước danh sách Excel", StringComparison.Ordinal), "the workflow-enabled Thesis page renders the import form");
        var beforeFeedback = await CaptureExistingAsync(connection);
        var auto = await service.GetPreviewAsync(await Auto(), admin);
        Check(auto.Rows.Any(row => row.StudentId == eligible[0].StudentId && row.Error != null && !row.CanAdjust),
            "the legacy PDF still protects automatic allocation");

        await Reject(async () => await service.CreatePlanAsync(await Excel(first, first), admin, true), 422, "duplicate Excel rows");
        await Reject(async () => await service.CreatePlanAsync(await Excel(first, (second.Code, second.Teacher, round + 1)), admin, true),
            422, "one wrong round blocks the entire file");
        await Reject(async () => await service.CreatePlanAsync(await Excel(first, (missing.Student.StudentCode, second.Teacher, round)), admin, true),
            422, "one missing GPA blocks the entire file");
        await Reject(async () => await service.CreatePlanAsync(await Excel(first, (official.Student.StudentCode, second.Teacher, round)), admin, true),
            422, "an official assignment cannot be overwritten");
        using var upload = new MultipartFormDataContent();
        upload.Add(new ByteArrayContent(Workbook(first, second)), "File", "pairs.xlsx");
        foreach (var (key, value) in new[]
        {
            ("__RequestVerificationToken", Checks.Token(index)), ("Module", "Thesis"), ("RoundId", round.ToString()),
            ("Mode", "School"), ("Reason", "Use exact pre-reviewed pairs"), ("Reference", "Synthetic owner-provided list")
        }) upload.Add(new StringContent(value), key);
        using var previewResponse = await client.PostAsync("/Admin/Supervision/Preview", upload);
        var review = previewResponse.Headers.Location?.ToString() ?? "";
        Check(previewResponse.StatusCode == HttpStatusCode.Redirect && review.StartsWith("/Admin/Supervision/Review/", StringComparison.OrdinalIgnoreCase),
            "MVC accepts the multipart workbook and opens the review page");
        var reviewHtml = await client.GetStringAsync(review);
        Check(reviewHtml.Contains("name=\"ConfirmExcelMapping\"", StringComparison.Ordinal),
            "Razor review requires confirmation of the imported pairs");
        var token = Guid.Parse(Checks.Field(reviewHtml, "PreviewToken"));
        await Reject(() => service.ConfirmAsync(token, admin, true), 409, "direct confirmation cannot bypass lecturer feedback");
        await Reject(() => service.CreatePlanAsync(token, admin), 422, "Admin must confirm the exact Excel mapping");
        using var created = await client.PostAsync("/Admin/Supervision/Plans/Create", Checks.Form(
            ("__RequestVerificationToken", Checks.Token(reviewHtml)), ("PreviewToken", token.ToString()), ("ConfirmExcelMapping", "true")));
        var details = created.Headers.Location?.ToString() ?? "";
        Check(created.StatusCode == HttpStatusCode.Redirect && Guid.TryParse(details.Split('/').Last(), out _),
            "MVC maps the checkbox and creates the reviewed draft");
        var id = Guid.Parse(details.Split('/').Last());
        var plan = await Page(id);
        bool Exact(SupervisionPlanPage page) => page.Plan.Current.Preview.IsThesisExcel &&
            page.Plan.Current.Preview.Rows.Select(row => (row.StudentId, row.LecturerId))
                .SequenceEqual(eligible.Select((student, index) => (student.StudentId, fixture.Lecturers[index]))) &&
            page.Plan.Current.Preview.Reference.Contains("SHA256", StringComparison.Ordinal);
        Check(Exact(plan) && plan.Plan.Status == "Draft" && !plan.CanCommit, "draft preserves the exact pairs and workbook hash");
        await Reject(() => service.EditPlanAsync(id, new()
        {
            Sequence = plan.Plan.Sequence, Reason = "Attempted override", Changes = [new(eligible[0].StudentId, fixture.Lecturers[1])]
        }, admin), 422, "Excel pairs cannot be reassigned through the auto-plan editor");
        await service.SendPlanAsync(id, plan.Plan.Sequence, admin);
        plan = await Page(id);
        var mine = await service.LecturerPlanAsync(id, fixture.Lecturers[0]);
        Check(mine.Students.Count == 1 && mine.Students[0].StudentId == eligible[0].StudentId,
            "only the assigned lecturer sees each student's proposed pair");
        var lecturerEmail = await db.Users.Where(user => user.UserId == fixture.Lecturers[0])
            .Select(user => user.Email).SingleAsync();
        var lecturerAccount = logins.RootElement.EnumerateArray().Single(item => item.GetProperty("Email").GetString() == lecturerEmail);
        using var lecturerClient = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var lecturerLogin = await Checks.LoginInto(lecturerClient, lecturerEmail, lecturerAccount.GetProperty("Password").GetString());
        Check(Checks.Redirect(lecturerLogin), "MVC signs in with the synthetic lecturer account");
        var replyPath = $"/Lecturer/Supervision/Plans/{id}";
        var replyHtml = await lecturerClient.GetStringAsync(replyPath);
        Task<HttpResponseMessage> Reply(string decision, string reason) => lecturerClient.PostAsync(replyPath + "/Reply", Checks.Form(
            ("__RequestVerificationToken", Checks.Token(replyHtml)),
            ("VersionToken", Checks.Field(replyHtml, "VersionToken")), ("RequestId", Checks.Field(replyHtml, "RequestId")),
            ("PreviousReply", Checks.Field(replyHtml, "PreviousReply")), ("Decision", decision), ("Reason", reason)));
        using (var rejected = await Reply("RequestChanges", "   "))
        {
            var message = Checks.Decode(await rejected.Content.ReadAsStringAsync());
            Check(rejected.StatusCode == HttpStatusCode.UnprocessableEntity &&
                message.Contains("Đề nghị điều chỉnh cần lý do từ 3 đến 1000 ký tự.", StringComparison.Ordinal) &&
                (await Page(id)).Plan.Current.Replies.Count == 0, "MVC rejects a change request without a reason");
        }
        using (var accepted = await Reply("Agree", ""))
        {
            var reply = (await Page(id)).Plan.Current.Replies.SingleOrDefault();
            Check(accepted.StatusCode == HttpStatusCode.Redirect && reply is { Decision: "Agree", Reason: "" },
                "MVC accepts an agreement with an empty reason");
        }
        plan = await Page(id);
        await Reject(() => service.CommitPlanAsync(id, plan.Plan.Sequence, admin), 409, "one of two replies cannot finalize the plan");
        await VerifyExistingAsync(connection, beforeFeedback);
        Check(true, "draft, send and reply preserve existing SQL records");

        async Task Quota(int limit)
        {
            var page = await service.ListAsync("Thesis", round, null, null, null, 1, admin);
            var lecturer = page.Lecturers.Single(item => item.Id == fixture.Lecturers[1]);
            await service.SaveQuotaAsync(new()
            {
                Module = "Thesis", RoundId = round, LecturerId = lecturer.Id, Version = lecturer.Version, StudentLimit = limit
            }, admin);
        }
        await Quota(0);
        await Reject(async () => await service.CreatePlanAsync(await Excel(first, second), admin, true), 422,
            "an exhausted quota blocks the whole Excel file");
        await Reject(() => service.RebasePlanAsync(id, plan.Plan.Sequence, admin), 409, "refresh cannot silently change or drop a pair");
        await Quota(4);
        await service.RebasePlanAsync(id, plan.Plan.Sequence, admin);
        plan = await Page(id);
        Check(Exact(plan) && plan.Plan.Current.Replies.Count == 0 && plan.Plan.Versions[0].Replies.Count == 1,
            "refresh preserves the exact pairs and asks for new replies on the new version");
        await service.SendPlanAsync(id, plan.Plan.Sequence, admin);
        foreach (var teacher in fixture.Lecturers)
        {
            var reply = await service.LecturerPlanAsync(id, teacher);
            await service.ReplyPlanAsync(id, new() { VersionToken = reply.VersionToken, RequestId = Guid.NewGuid(), Decision = "Agree" }, teacher);
        }
        plan = await Page(id);
        Check(plan.CanCommit, "all current lecturer replies permit Admin confirmation");
        app.Faults.Next = "SqlCommitted";
        try { await service.CommitPlanAsync(id, plan.Plan.Sequence, admin); throw new InvalidOperationException("Expected commit interruption."); }
        catch (IOException) { Check((await Page(id)).Plan.Status == "Committing", "interrupted file commit retains the intent"); }
        await service.RecoverPlanAsync(id, admin);
        Check((await Page(id)).Plan.Status == "Committed", "recovery recognizes the imported assignments without replay");
        var assigned = await db.CourseEnrollments.AsNoTracking().Where(e => e.ThesisRoundId == round && e.SupervisorLecturerId != null)
            .OrderBy(e => e.Student.StudentCode).ToArrayAsync();
        Check(assigned.Length == 3 && assigned.Any(e => e.EnrollmentId == official.EnrollmentId && e.SupervisorLecturerId == official.SupervisorLecturerId) &&
            eligible.Select((e, i) => assigned.Any(a => a.EnrollmentId == e.EnrollmentId && a.SupervisorLecturerId == fixture.Lecturers[i] &&
                a.AssignmentSource == "Manual" && a.AssignmentReference!.Contains("SHA256", StringComparison.Ordinal))).All(ok => ok),
            "SQL contains both exact imported pairs with Admin provenance and preserves the prior assignment");
        Check(sourceHash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(sourcePath))), "the original PDF file is untouched");
        Console.WriteLine($"Passed: {count}, Failed: 0; isolated Development SQL fixture #{round}");
    }
}

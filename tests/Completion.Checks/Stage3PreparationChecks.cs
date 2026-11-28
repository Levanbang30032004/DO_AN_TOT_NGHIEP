using System.Net;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task Stage3PreparationChecks(Checks c)
    {
        using var app = new TestApp();
        await app.SeedAsync();
        var local = new Checks(app, c);
        var adminId = await local.Id("admin"); var otherAdminId = await local.Id("admin2");
        var studentId = await local.Id("student");
        var data = await app.ReadAsync(async db => {
            var s = (await db.Students.FindAsync(studentId))!; s.Gpa = 1.99m; s.AccumulatedCredits = 0;
            var classId = s.ClassId; var major = await db.Classes.Where(cl => cl.ClassId == classId).Select(cl => cl.Major).SingleAsync();
            var now = app.Clock.GetUtcNow().UtcDateTime;
            var term = new AcademicTerm { TermName = "Stage3 technical fixture", AcademicYear = "2026-2027", Semester = 1,
                StartDate = DateOnly.FromDateTime(now.AddDays(-30)), EndDate = DateOnly.FromDateTime(now.AddDays(90)) };
            var round = new InternshipRound { Term = term, DepartmentId = major.DepartmentId, RoundName = "Stage3 preparation fixture", Status = "Draft",
                RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddDays(2), InternshipStart = DateOnly.FromDateTime(now.AddDays(3)), InternshipEnd = DateOnly.FromDateTime(now.AddDays(30)) };
            db.InternshipRounds.Add(round);
            db.ThesisRounds.Add(new() { Term = term, DepartmentId = major.DepartmentId, RoundName = "Stage3 thesis fixture", Status = "Draft",
                TopicProposalEnd = now.AddDays(-2), MaxGroupSize = 3, RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddDays(2), DefenseDate = DateOnly.FromDateTime(now.AddDays(30)) });
            var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Student);
            for (var i = 0; i < 24; i++) db.Users.Add(new() { FullName = i == 0 ? "=TECHNICAL_NAME" : "Stage3 synthetic " + i,
                Email = "stage3-" + i + "@example.invalid", PasswordHash = "synthetic-not-a-login", IsActive = i != 23, CreatedAt = now,
                UserRoles = [new() { Role = role }], Student = new() { StudentCode = "000TECH" + i.ToString("D2"), ClassId = classId, Gpa = i == 0 ? 2m : i == 1 ? 4m : null, AccumulatedCredits = 0 } });
            await db.SaveChangesAsync(); return (Round: round.InternshipRoundId, Class: classId);
        });
        CourseEnrollmentPreparationForm Form(string codes = "student\nSTUDENT2\nNOTFOUND\nstudent") => new() {
            Module = "Internship", RoundId = data.Round, InputKind = "Manual", ManualCodes = codes, SourceReference = "=TECHNICAL_SOURCE_ONLY" };
        Task<Guid> Prepare(CourseEnrollmentPreparationForm form, int? actor = null) => Use<CourseEnrollmentPreparationService, Guid>(app, s => s.PreviewAsync(form, actor ?? adminId));
        Task<CoursePreparationPage> Page(Guid token, int? actor = null, string? filter = null, string? search = null, int page = 1) =>
            Use<CourseEnrollmentPreparationService, CoursePreparationPage>(app, s => s.PageAsync(token, actor ?? adminId, search, filter, page));
        async Task Reject(Func<Task> action, int status, string label) {
            try { await action(); c.That(false, label); }
            catch (InternshipRuleException e) { c.That(e.Status == status, label); }
        }
        using var admin = await local.Login("admin"); using var admin2 = await local.Login("admin2");
        using var student = await local.Login("student"); using var lecturer = await local.Login("lecturer"); using var employer = await local.Login("employer"); using var guest = app.Client();
        const string root = "/Admin/CourseEnrollments";
        var html = Checks.Decode(await admin.GetStringAsync(root));
        c.That(html.Contains("Chuẩn bị danh sách học phần") && html.Contains("Stage3 preparation fixture") && html.Contains("Chưa xác nhận nhập"), "Stage3 Admin screen is connected to actual rounds and clearly marks preparation mode");
        c.That((await admin.GetAsync(root + "?module=Thesis")).StatusCode == HttpStatusCode.OK, "Preparation supports both module round catalogs");
        c.That((await admin.GetAsync(root + "?module=Other")).StatusCode == HttpStatusCode.NotFound, "Preparation rejects an unknown module");
        var token = await Prepare(Form()); var preview = await Page(token);
        c.That(preview.Snapshot.Rows.Count == 4 && preview.Rows.Count(r => r.Validation.StudentCode.Equals("student", StringComparison.OrdinalIgnoreCase)) == 2, "Manual preview retains both duplicate source lines with case-insensitive account matching");
        c.That(preview.Rows.Where(r => r.Validation.StudentId == studentId).All(r => r.Validation.Gpa == 1.99m && !r.Validation.GpaPassed), "Official-source preparation retains low-GPA students without changing their GPA");
        c.That(preview.Rows.Any(r => r.Validation.Errors.Any(e => e.Code == "WrongDepartment")) && preview.Rows.Any(r => r.Validation.Errors.Any(e => e.Code == "UnknownStudent")), "Preview reports wrong-department and unknown codes without creating accounts");
        c.That(preview.Snapshot.Errors.Any(e => e.Code == "StorageUnavailable") && preview.Snapshot.Errors.Any(e => e.Code == "ScopeUnconfirmed") && preview.Rows.Any(r => r.Validation.Errors.Any(e => e.Code == "UnconfirmedProgram")), "Unavailable storage and authoritative program mapping remain blocking even for recognized accounts");
        foreach (var denied in new[] { student, lecturer, employer, guest }) {
            foreach (var route in new[] { root, root + "/Preview/" + token, root + "/Export/" + token, root + "/Template?module=Internship&roundId=" + data.Round })
                c.That(Checks.Denied(await denied.GetAsync(route)), "Preparation, preview and exports remain Admin-only");
            c.That(Checks.Denied(await denied.PostAsync(root + "/Preview", Checks.Form())), "Non-Admin cannot POST preparation");
        }
        c.That((await admin2.GetAsync(root + "/Preview/" + token)).StatusCode == HttpStatusCode.NotFound &&
            (await admin2.GetAsync(root + "/Export/" + token)).StatusCode == HttpStatusCode.NotFound, "A second Admin cannot read or export another Admin snapshot");
        await Reject(() => Page(token, studentId), 403, "Service independently rejects a non-Admin actor");
        await Reject(() => Page(token, otherAdminId), 404, "Service ownership check resists direct invocation");
        c.That((await admin.PostAsync(root + "/Preview", Checks.Form(("Module", "Internship"), ("RoundId", data.Round.ToString())))).StatusCode == HttpStatusCode.BadRequest, "Preparation POST requires anti-forgery token");
        var posted = await Checks.Post(admin, root, root + "/Preview", new() {
            ["Module"] = "Internship", ["RoundId"] = data.Round.ToString(), ["InputKind"] = "Manual", ["SourceReference"] = "Technical manual fixture", ["ManualCodes"] = "student",
            ["ActorId"] = otherAdminId.ToString(), ["StudentId"] = "999999", ["Gpa"] = "4", ["IsApproved"] = "true", ["ProgramVersionId"] = "999" });
        c.That(Checks.Redirect(posted) && posted.Headers.Location!.ToString().StartsWith(root + "/Preview/"), "Real POST redirects to private preview without accepting forged actor, scope or GPA fields");
        var postedPage = Checks.Decode(await admin.GetStringAsync(posted.Headers.Location!));
        c.That(postedPage.Contains("1,99") && postedPage.Contains("Chỉ xem trước") && !postedPage.Contains("Xác nhận tiếp nhận</button>"), "POST result uses server GPA and exposes no official confirmation action");
        await Reject(() => Page(token), 404, "A new preview invalidates the previous snapshot for the same Admin");
        foreach (var bad in new[] { new CourseEnrollmentPreparationForm { Module = "Internship", RoundId = data.Round, InputKind = "Manual", ManualCodes = "student" },
            new CourseEnrollmentPreparationForm { Module = "Internship", RoundId = data.Round, SourceReference = "Technical", InputKind = "Other" },
            new CourseEnrollmentPreparationForm { Module = "Internship", RoundId = data.Round, SourceReference = "Technical", InputKind = "Manual", ManualCodes = " " },
            Form(new string('a', 220001)), Form(string.Join('\n', Enumerable.Repeat("student", 10001))) })
            await Reject(() => Prepare(bad), 422, "Preparation validates source, input mode, empty lists and input bounds");
        var unknownRound = Form(); unknownRound.RoundId = int.MaxValue;
        await Reject(() => Prepare(unknownRound), 404, "Preparation requires an existing selected round");
        var codes = string.Join('\n', Enumerable.Range(0, 24).Select(i => "000TECH" + i.ToString("D2")));
        app.Commands.Reset(); await Prepare(Form("000TECH00")); var singleReads = app.Commands.Reads;
        c.That(app.Commands.Writes == 0, "Single-row preparation issues no database writes");
        app.Commands.Reset(); token = await Prepare(Form(codes)); var manyReads = app.Commands.Reads;
        c.That(singleReads == manyReads && manyReads == 3 && app.Commands.Writes == 0, "Measured SQLite command count is three reads for both one and 24 students, with zero writes");
        var first = await Page(token); var last = await Page(token, page: int.MaxValue);
        c.That(first.Total == 24 && first.Rows.Count == 20 && last.Page == 2 && last.Rows.Count == 4, "Private preview pages 20 rows and bounds excessive page numbers");
        c.That((await Page(token, page: -10)).Page == 1, "Negative preview pages are bounded");
        c.That((await Page(token, filter: "GpaPassed")).Total == 2 && (await Page(token, filter: "GpaFailed")).Total == 22, "GPA filters keep missing/invalid grades visible without treating them as enrolled");
        c.That((await Page(token, search: "000TECH00")).Total == 1 && (await Page(token, search: "=TECHNICAL_NAME")).Total == 1, "Preview supports account code and name searches");
        c.That(first.Snapshot.Rows.Last().Validation.Errors.Any(e => e.Code == "InactiveStudent"), "Inactive students stay visible with blocking explanation");
        await Reject(() => Page(token, filter: "Approved"), 400, "Preview rejects unrecognized filter values");
        var export = await Use<CourseEnrollmentPreparationService, byte[]>(app, s => s.ExportAsync(token, adminId));
        using (var book = new XLWorkbook(new MemoryStream(export))) {
            var sheet = book.Worksheet("XemTruoc");
            c.That(sheet.LastRowUsed()!.RowNumber() == 25, "Excel export includes all source rows rather than only the displayed page");
            c.That(sheet.Cell(2, 2).GetString() == "000TECH00" && sheet.Cell(2, 3).GetString() == "=TECHNICAL_NAME" && !sheet.Cell(2, 3).HasFormula,
                "Export preserves leading zeroes and treats formula-like account names as text");
            c.That(book.Worksheet("LuuY").Cell(2, 1).GetString() == "=TECHNICAL_SOURCE_ONLY" && !book.Worksheet("LuuY").Cell(2, 1).HasFormula, "Exported source reference cannot become an Excel formula");
            c.That(book.Worksheet("LuuY").Cell(3, 1).GetString().Contains("Internship · đợt " + data.Round) &&
                book.Worksheet("LuuY").Cell(4, 1).GetString().Contains(app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm:ss")),
                "Preview export identifies the module, round and actual snapshot time for reconciliation");
        }
        var template = await Use<CourseEnrollmentPreparationService, byte[]>(app, s => s.TemplateAsync("Internship", data.Round, adminId));
        using (var book = new XLWorkbook(new MemoryStream(template))) {
            c.That(book.Worksheet("DanhSach").LastRowUsed()!.RowNumber() == 1 && book.Worksheet("DanhSach").LastColumnUsed()!.ColumnNumber() == 4 &&
                book.Worksheet("HuongDan").Cell(1, 1).GetString().Contains("KHÔNG PHẢI BIỂU MẪU CHÍNH THỨC"), "Technical XLSX is empty and explicitly distinguished from an official school template");
        }
        using (var book = new XLWorkbook(new MemoryStream(template))) {
            var sheet = book.Worksheet("DanhSach"); sheet.Cell(2, 1).Value = "000TECH00"; sheet.Cell(2, 2).Value = "Thesis"; sheet.Cell(2, 3).Value = data.Round.ToString(); sheet.Cell(2, 4).Value = "UNTRUSTED_SOURCE_COHORT";
            using var bytes = new MemoryStream(); book.SaveAs(bytes); bytes.Position = 0;
            var excel = new CourseEnrollmentPreparationForm { Module = "Internship", RoundId = data.Round, SourceReference = "Technical Excel fixture", InputKind = "Excel", File = new FormFile(bytes, 0, bytes.Length, "File", "technical.xlsx") };
            var excelToken = await Prepare(excel); var row = (await Page(excelToken)).Rows.Single().Validation;
            c.That(row.StudentCode == "000TECH00" && row.Errors.Any(e => e.Code == "WrongModule") && row.Errors.Any(e => e.Code == "UnconfirmedCohort"), "Connected Excel path validates module metadata and never trusts source cohort as official mapping");
            excel.ManualCodes = "student"; await Reject(() => Prepare(excel), 422, "Excel and manual sources cannot be combined accidentally");
        }
        c.That(app.Commands.Writes == 0, "Preparation, private search, template and export perform zero database writes after fixture setup");
        c.That(await app.ReadAsync(db => db.Students.AnyAsync(s => s.StudentId == studentId && s.Gpa == 1.99m && s.AccumulatedCredits == 0)), "Preparation preserves existing academic values");
        var maximum = await Prepare(Form(string.Join("\r\n", Enumerable.Repeat(new string('X', 20), 10000))));
        c.That((await Page(maximum)).Snapshot.Rows.Count == 10000, "The 10,000-row boundary accepts 20-character codes with Windows CRLF line endings");
        token = await Prepare(Form());
        await app.ReadAsync(async db => { (await db.Users.FindAsync(adminId))!.IsActive = false; await db.SaveChangesAsync(); return 0; });
        await Reject(() => Page(token), 403, "Cached preview rechecks current Admin activity on every read");
        await Reject(() => Use<CourseEnrollmentPreparationService, byte[]>(app, s => s.ExportAsync(token, adminId)), 403, "Cached export rechecks current Admin activity");
        await app.ReadAsync(async db => { (await db.Users.FindAsync(adminId))!.IsActive = true; await db.SaveChangesAsync(); return 0; });
        app.Clock.Advance(TimeSpan.FromMinutes(16));
        await Reject(() => Page(token), 404, "Private preview expires after 15 minutes without persisting uploaded data");
    }
}

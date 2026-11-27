using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage2Checks;

internal static class Workflow
{
    public static async Task Run(Checks c)
    {
        var app = c.App;
        using var admin = await c.Login("admin"); using var student = await c.Login("student");
        using var employer = await c.Login("employer"); using var lecturer = await c.Login("lecturer");
        using var otherStudent = await c.Login("student2"); using var otherEmployer = await c.Login("employer2");
        using var otherLecturer = await c.Login("lecturer2"); using var low = await c.Login("low");
        using var anonymous = app.Client();
        foreach (var path in new[] { "/Admin/InternshipRounds", "/Student/Internships", "/Employer/Internships", "/Lecturer/Internships" })
            c.That(Checks.Denied(await anonymous.GetAsync(path)), "Anonymous is denied " + path);
        c.That(Checks.Denied(await student.GetAsync("/Admin/InternshipRounds")), "Student cannot manage internship rounds");
        var oldRoute = await admin.GetAsync("/Admin/Dashboard/Internships");
        c.That(Checks.Redirect(oldRoute) && oldRoute.Headers.Location?.ToString() == "/Admin/InternshipRounds", "Existing Admin internship URL redirects to the new workflow");
        c.That((await admin.PostAsync("/Admin/InternshipRounds/Create", Checks.Form(("Name", "No CSRF")))).StatusCode == HttpStatusCode.BadRequest, "Round creation enforces CSRF");
        var now = app.Clock.GetUtcNow().UtcDateTime; var today = DateOnly.FromDateTime(now.AddHours(7));
        var term = await app.ReadAsync(db => db.AcademicTerms.Select(x => x.TermId).SingleAsync());
        var dept = await app.ReadAsync(db => db.Departments.Where(x => x.DepartmentCode == "DA").Select(x => x.DepartmentId).SingleAsync());
        var form = new Dictionary<string,string> { ["Version"] = "", ["Name"] = "STAGE2_ROUND", ["TermId"] = term.ToString(), ["DepartmentId"] = dept.ToString(),
            ["RegistrationStart"] = Http.Local(now.AddDays(-20)), ["RegistrationEnd"] = Http.Local(now.AddDays(10)),
            ["Start"] = today.AddDays(-14).ToString("yyyy-MM-dd"), ["End"] = today.AddDays(45).ToString("yyyy-MM-dd"), ["Status"] = "Open" };
        var invalid = new Dictionary<string,string>(form) { ["RegistrationEnd"] = Http.Local(now.AddDays(-30)) };
        c.That((await Http.Post(admin, "/Admin/InternshipRounds/Create", "/Admin/InternshipRounds/Create", invalid)).StatusCode == HttpStatusCode.UnprocessableEntity, "Invalid round dates are rejected");
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds/Create", "/Admin/InternshipRounds/Create", form)), "Admin creates the internship round over HTTP");
        var roundId = await app.ReadAsync(db => db.InternshipRounds.Select(r => r.InternshipRoundId).SingleAsync());
        c.That(await app.ReadAsync(db => db.InternshipRounds.AllAsync(r => r.Status == "Draft" && r.DepartmentId == dept)), "Forged status cannot open a newly created round");
        var config = app.Services.GetRequiredService<IConfiguration>();
        config["Internship:Eligibility:Default:MinimumGpa"] = null;
        c.That((await Http.Post(admin, "/Admin/InternshipRounds", $"/Admin/InternshipRounds/SetStatus/{roundId}", new() { ["Decision"] = "Open" }, true)).StatusCode == HttpStatusCode.UnprocessableEntity, "Opening fails closed when GPA policy is missing");
        config["Internship:Eligibility:Default:MinimumGpa"] = "2.0";
        var roundPage = await admin.GetStringAsync("/Admin/InternshipRounds");
        var openVersion = Http.Version(roundPage, $"/Admin/InternshipRounds/SetStatus/{roundId}");
        c.That(openVersion.Length == 64, "Round status form carries the real concurrency version");
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds", $"/Admin/InternshipRounds/SetStatus/{roundId}", new() { ["Decision"] = "Open" }, true)), "Admin opens the round with explicit synthetic eligibility policy");
        c.That((await Http.Post(admin, "/Admin/InternshipRounds", $"/Admin/InternshipRounds/SetStatus/{roundId}", new() { ["Decision"] = "Closed", ["Version"] = openVersion })).StatusCode == HttpStatusCode.Conflict, "Stale round status form cannot overwrite the new state");
        var posForm = new Dictionary<string,string> { ["Version"] = "", ["RoundId"] = roundId.ToString(), ["Title"] = "STAGE2_POSITION", ["Description"] = "Fixture description",
            ["Requirements"] = "Fixture requirements", ["Quota"] = "1", ["Deadline"] = Http.Local(now.AddDays(5)), ["CompanyId"] = "9999", ["ApprovalStatus"] = "Approved" };
        c.That(Checks.Redirect(await Http.Post(employer, "/Employer/Internships/Create", "/Employer/Internships/Create", posForm)), "Approved Employer posts its internship position");
        var positionId = await app.ReadAsync(db => db.InternshipPositions.Select(p => p.PositionId).SingleAsync());
        c.That(await app.ReadAsync(db => db.InternshipPositions.AllAsync(p => p.CompanyId != 9999 && p.ApprovalStatus == "Pending")), "Company and approval status are assigned by the server");
        c.That((await student.GetAsync($"/Student/Internships/Position/{positionId}")).StatusCode == HttpStatusCode.NotFound, "Student cannot read an unapproved position");
        c.That((await otherEmployer.GetAsync($"/Employer/Internships/Edit/{positionId}")).StatusCode == HttpStatusCode.NotFound, "Employer cannot edit another company's position");
        c.That((await Http.Post(admin, "/Admin/InternshipRounds/Positions", $"/Admin/InternshipRounds/ReviewPosition/{positionId}", new() { ["Decision"] = "Rejected" }, true)).StatusCode == HttpStatusCode.UnprocessableEntity, "Position rejection requires a reason");
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds/Positions", $"/Admin/InternshipRounds/ReviewPosition/{positionId}", new() { ["Decision"] = "Approved" }, true)), "Admin approves the position");
        c.That((await student.GetAsync($"/Student/Internships/Position/{positionId}")).StatusCode == HttpStatusCode.OK, "Eligible department can read the approved position");
        c.That((await otherStudent.GetAsync($"/Student/Internships/Position/{positionId}")).StatusCode == HttpStatusCode.NotFound, "Students from another department cannot read the position");
        var apply = $"/Student/Internships/Apply/{positionId}";
        c.That((await Http.Upload(student, apply, apply, "Cv", name: "fake.pdf", data: "not a PDF file"u8.ToArray())).StatusCode == HttpStatusCode.UnprocessableEntity, "A disguised non-PDF CV is rejected");
        c.That((await Http.Upload(student, apply, apply, "Cv", name: "cv.exe")).StatusCode == HttpStatusCode.UnprocessableEntity, "Executable extensions are rejected even with a PDF header");
        c.That((await Http.Upload(low, apply, apply, "Cv")).StatusCode == HttpStatusCode.UnprocessableEntity, "Low synthetic GPA prevents applying");
        var studentId = await c.Id("student");
        await app.ReadAsync(async db => { var s = await db.Students.FindAsync(studentId); s!.AccumulatedCredits = 0; await db.SaveChangesAsync(); return 0; });
        c.That((await Http.Upload(student, apply, apply, "Cv")).StatusCode == HttpStatusCode.UnprocessableEntity, "Insufficient accumulated credits prevent applying");
        await app.ReadAsync(async db => { var s = await db.Students.FindAsync(studentId); s!.AccumulatedCredits = 90; s.Gpa = null; await db.SaveChangesAsync(); return 0; });
        c.That((await Http.Upload(student, apply, apply, "Cv")).StatusCode == HttpStatusCode.UnprocessableEntity, "Missing GPA is not silently randomized during real business processing");
        await app.ReadAsync(async db => { var s = await db.Students.FindAsync(studentId); s!.Gpa = 3.25m; await db.SaveChangesAsync(); return 0; });
        c.That(Checks.Redirect(await Http.Upload(student, apply, apply, "Cv", new() { ["CoverLetter"] = "Stage2 cover letter", ["StudentId"] = "9999" }, "../../cv.pdf")), "Student submits its own CV and application over HTTP");
        var appId = await app.ReadAsync(db => db.InternshipApplications.Select(a => a.ApplicationId).SingleAsync());
        c.That(await app.ReadAsync(db => db.InternshipApplications.AllAsync(a => a.StudentId == studentId && a.Status == "Pending" && a.CvFileUrl.StartsWith("internship/cv/"))), "Forged student ID and original filename cannot change ownership or storage path");
        c.That((await Http.Upload(student, apply, apply, "Cv")).StatusCode == HttpStatusCode.Conflict, "Duplicate applications are rejected");
        var ownCv = await student.GetAsync($"/InternshipFiles/cv/{appId}");
        c.That(ownCv.StatusCode == HttpStatusCode.OK && ownCv.Content.Headers.ContentDisposition?.DispositionType == "attachment" &&
            ownCv.Headers.CacheControl?.NoStore == true && ownCv.Headers.GetValues("X-Content-Type-Options").Single() == "nosniff", "CV downloads require authorization and use private attachment headers");
        foreach (var client in new[] { otherStudent, otherEmployer, lecturer })
            c.That((await client.GetAsync($"/InternshipFiles/cv/{appId}")).StatusCode == HttpStatusCode.NotFound, "Unrelated Student/Employer/unassigned Lecturer cannot download the CV");
        c.That((await otherEmployer.PostAsync($"/Employer/Internships/Decide/{appId}", Checks.Form(("__RequestVerificationToken", Checks.Token(await otherEmployer.GetStringAsync("/Employer/Internships/Applications"))), ("Version", "fake"), ("Decision", "Confirmed")))).StatusCode == HttpStatusCode.NotFound, "Another Employer cannot accept this application");
        c.That(Checks.Redirect(await Http.Post(employer, "/Employer/Internships/Applications", $"/Employer/Internships/Decide/{appId}", new() { ["Decision"] = "Confirmed", ["CompanyId"] = "9999" }, true)), "Employer acceptance creates the official placement atomically");
        var placementId = await app.ReadAsync(db => db.InternshipPlacements.Select(p => p.PlacementId).SingleAsync());
        c.That(await app.ReadAsync(db => db.InternshipPlacements.AllAsync(p => p.StudentId == studentId && p.ApplicationId == appId && p.Status == "Active" && p.CompanyId != 9999)), "Placement preserves the application's student, round, company and status");
        c.That((await Http.Post(employer, "/Employer/Internships/Applications", $"/Employer/Internships/Decide/{appId}", new() { ["Decision"] = "Confirmed", ["Version"] = "old" })).StatusCode == HttpStatusCode.Conflict, "An acceptance cannot be replayed");
        c.That((await Http.Upload(low, apply, apply, "Cv")).StatusCode != HttpStatusCode.Redirect, "An already full position cannot receive a successful extra application");
        var lecturerId = await c.Id("lecturer");
        await app.ReadAsync(async db => { (await db.Lecturers.FindAsync(lecturerId))!.MaxInternshipQuota = 0; await db.SaveChangesAsync(); return 0; });
        var adminDetail = $"/Admin/InternshipRounds/Placement/{placementId}";
        c.That((await Http.Post(admin, adminDetail, $"/Admin/InternshipRounds/Assign/{placementId}", new() { ["LecturerId"] = lecturerId.ToString() }, true)).StatusCode == HttpStatusCode.Conflict, "A Lecturer quota of zero is enforced");
        await app.ReadAsync(async db => { (await db.Lecturers.FindAsync(lecturerId))!.MaxInternshipQuota = 1; await db.SaveChangesAsync(); return 0; });
        c.That(Checks.Redirect(await Http.Post(admin, adminDetail, $"/Admin/InternshipRounds/Assign/{placementId}", new() { ["LecturerId"] = lecturerId.ToString() }, true)), "Admin assigns the same-department Lecturer within quota");
        c.That((await lecturer.GetAsync($"/Lecturer/Internships/Placement/{placementId}")).StatusCode == HttpStatusCode.OK, "The assigned Lecturer can monitor the placement");
        c.That((await otherLecturer.GetAsync($"/Lecturer/Internships/Placement/{placementId}")).StatusCode == HttpStatusCode.NotFound, "Other Lecturers cannot read the placement");
        c.That((await lecturer.GetAsync($"/InternshipFiles/cv/{appId}")).StatusCode == HttpStatusCode.OK, "Assigned Lecturer can download the relevant CV");
        var diaryPath = $"/Student/Internships/Diary/{placementId}";
        var diaryForm = new Dictionary<string,string> { ["Week"] = "1", ["Start"] = today.AddDays(-14).ToString("yyyy-MM-dd"), ["End"] = today.AddDays(-8).ToString("yyyy-MM-dd"), ["Tasks"] = "STAGE2_TASKS", ["Results"] = "Fixture results", ["IsConfirmedByEnterprise"] = "true" };
        c.That(Checks.Redirect(await Http.Post(student, diaryPath, diaryPath, diaryForm)), "Student submits a weekly diary for its own placement");
        var diaryId = await app.ReadAsync(db => db.InternshipDiaries.Select(d => d.DiaryId).SingleAsync());
        c.That(await app.ReadAsync(db => db.InternshipDiaries.AllAsync(d => !d.IsConfirmedByEnterprise)), "Student cannot forge enterprise confirmation");
        c.That((await Http.Post(student, diaryPath, diaryPath, diaryForm)).StatusCode == HttpStatusCode.Conflict, "A submitted week is not overwritten by a duplicate submission");
        c.That(Checks.Redirect(await Http.Post(lecturer, $"/Lecturer/Internships/Placement/{placementId}", $"/Lecturer/Internships/ReviewDiary/{diaryId}", new() { ["Note"] = "Lecturer fixture feedback", ["placementId"] = placementId.ToString(), ["Confirm"] = "true" }, true)), "Assigned Lecturer records diary feedback");
        c.That(await app.ReadAsync(db => db.InternshipDiaries.AllAsync(d => !d.IsConfirmedByEnterprise && d.LecturerFeedback != null)), "Lecturer feedback does not forge enterprise confirmation");
        c.That(Checks.Redirect(await Http.Post(employer, $"/Employer/Internships/Placement/{placementId}", $"/Employer/Internships/ReviewDiary/{diaryId}", new() { ["Note"] = "Enterprise fixture confirmation", ["Confirm"] = "true", ["placementId"] = placementId.ToString() }, true)), "Owning Employer confirms the diary");
        var reportPath = $"/Student/Internships/Report/{placementId}";
        for (var n = 1; n <= 2; n++) c.That(Checks.Redirect(await Http.Upload(student, reportPath, reportPath, "File", new() { ["Type"] = "Final", ["Note"] = "Fixture version " + n })), "Student submits report version " + n);
        c.That(await app.ReadAsync(async db => (await db.InternshipReports.OrderBy(r => r.VersionNumber).Select(r => r.VersionNumber).ToListAsync()).SequenceEqual(new[] { 1, 2 })), "Report resubmission preserves both versions");
        var reportId = await app.ReadAsync(db => db.InternshipReports.OrderBy(r => r.ReportId).Select(r => r.ReportId).FirstAsync());
        c.That((await student.GetAsync($"/InternshipFiles/report/{reportId}")).StatusCode == HttpStatusCode.OK && (await otherStudent.GetAsync($"/InternshipFiles/report/{reportId}")).StatusCode == HttpStatusCode.NotFound, "Report download enforces placement ownership");
        c.That(Checks.Redirect(await Http.Post(lecturer, $"/Lecturer/Internships/Placement/{placementId}", $"/Lecturer/Internships/ReviewReport/{reportId}", new() { ["Note"] = "Please revise fixture report", ["RequireRevision"] = "true", ["placementId"] = placementId.ToString() }, true)), "Lecturer requests a revision on the selected version");
        c.That(await app.ReadAsync(db => db.InternshipReports.AnyAsync(r => r.ReportId == reportId && r.Status == "RevisionRequired" && r.SubmissionFeedbacks.Count == 1)), "Revision feedback references the exact report version");
        c.That(await app.ReadAsync(db => db.InternshipPlacements.AllAsync(p => p.FinalScore == null)), "Phase 2 feedback does not invent or publish final grades");
        c.That((await student.GetStringAsync($"/Student/Internships/Placement/{placementId}")).Contains("Lecturer fixture feedback"), "Student sees the authorized diary/report feedback");
    }
}

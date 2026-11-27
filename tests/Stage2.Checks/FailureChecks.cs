using DoAnTotNghiep.Features.Internship.Services;
using System.Net;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage2Checks;

internal static class FailureChecks
{
    public static async Task Run(Checks c)
    {
        var app = c.App;
        using var admin = await c.Login("admin"); using var employer = await c.Login("employer"); using var employer2 = await c.Login("employer2");
        using var student = await c.Login("student"); using var student3 = await c.Login("student3"); using var student4 = await c.Login("student4");
        using var foreignStudent = await c.Login("student2"); using var lecturer2 = await c.Login("lecturer2");
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var roundId = await app.ReadAsync(db => db.InternshipRounds.Select(r => r.InternshipRoundId).SingleAsync());
        var companyId = await c.Id("employer");
        var positionId = await app.ReadAsync(async db => {
            var p = new InternshipPosition { InternshipRoundId = roundId, CompanyId = companyId, Title = "CAPACITY_POSITION", Description = "Capacity fixture", Requirements = "Capacity fixture", Quota = 1,
                Deadline = now.AddDays(5), ApprovalStatus = "Approved", CreatedAt = now };
            db.InternshipPositions.Add(p); await db.SaveChangesAsync(); return p.PositionId;
        });
        var apply = $"/Student/Internships/Apply/{positionId}";
        var filesBefore = Directory.GetFiles(Path.Combine(app.TempRoot, "internship-files"), "*.pdf", SearchOption.AllDirectories).Length;
        c.That((await Http.Upload(student3, apply, apply, "Cv", data: new byte[5 * 1024 * 1024 + 1])).StatusCode == HttpStatusCode.UnprocessableEntity, "Oversized CV is rejected before persisting a file");
        c.That(Directory.GetFiles(Path.Combine(app.TempRoot, "internship-files"), "*.pdf", SearchOption.AllDirectories).Length == filesBefore, "Rejected uploads leave no orphan files");
        var foreignApplication = await Http.Upload(foreignStudent, "/Account/ChangePassword", apply, "Cv");
        c.That(foreignApplication.StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.NotFound &&
            !await app.ReadAsync(db => db.InternshipApplications.AnyAsync(a => a.PositionId == positionId && a.Student.StudentCode == "STUDENT2")), "Forged direct application cannot bypass round department scope");
        c.That((await Http.Upload(student, apply, apply, "Cv")).StatusCode == HttpStatusCode.Conflict, "A Student with an existing placement cannot apply again in the same round");
        foreach (var client in new[] { student3, student4 }) c.That(Checks.Redirect(await Http.Upload(client, apply, apply, "Cv")), "An eligible synthetic Student submits for the quota race");
        var ids = await app.ReadAsync(db => db.InternshipApplications.Where(a => a.PositionId == positionId).OrderBy(a => a.ApplicationId).Select(a => a.ApplicationId).ToListAsync());
        var pageA = await employer.GetStringAsync("/Employer/Internships/Applications");
        using var secondEmployerSession = await c.Login("employer");
        var pageB = await secondEmployerSession.GetStringAsync("/Employer/Internships/Applications");
        var races = await Task.WhenAll(employer.PostAsync($"/Employer/Internships/Decide/{ids[0]}", Checks.Form(("__RequestVerificationToken", Checks.Token(pageA)), ("Version", Http.Version(pageA, $"/Employer/Internships/Decide/{ids[0]}")), ("Decision", "Confirmed"))),
            secondEmployerSession.PostAsync($"/Employer/Internships/Decide/{ids[1]}", Checks.Form(("__RequestVerificationToken", Checks.Token(pageB)), ("Version", Http.Version(pageB, $"/Employer/Internships/Decide/{ids[1]}")), ("Decision", "Confirmed"))));
        c.That(races.Count(Checks.Redirect) == 1 && races.All(r => r.StatusCode != HttpStatusCode.InternalServerError), "Concurrent SQLite acceptances have only one successful response");
        c.That(await app.ReadAsync(db => db.InternshipPlacements.CountAsync(p => p.Application != null && p.Application.PositionId == positionId)) == 1 &&
            await app.ReadAsync(db => db.InternshipApplications.CountAsync(a => a.PositionId == positionId && a.Status == "Confirmed")) == 1, "Quota race creates exactly one consistent placement");
        var placementId = await app.ReadAsync(db => db.InternshipPlacements.Where(p => p.Student.StudentCode == "STUDENT").Select(p => p.PlacementId).SingleAsync());
        var adminDetail = $"/Admin/InternshipRounds/Placement/{placementId}";
        var otherLecturerId = await c.Id("lecturer2");
        c.That((await Http.Post(admin, adminDetail, $"/Admin/InternshipRounds/Assign/{placementId}", new() { ["LecturerId"] = otherLecturerId.ToString() }, true)).StatusCode == HttpStatusCode.UnprocessableEntity, "Admin cannot assign a Lecturer from a different department");
        var extraPlacement = await app.ReadAsync(db => db.InternshipPlacements.Where(p => p.PlacementId != placementId).Select(p => p.PlacementId).SingleAsync());
        var originalLecturer = await c.Id("lecturer");
        c.That((await Http.Post(admin, $"/Admin/InternshipRounds/Placement/{extraPlacement}", $"/Admin/InternshipRounds/Assign/{extraPlacement}", new() { ["LecturerId"] = originalLecturer.ToString() }, true)).StatusCode == HttpStatusCode.Conflict, "Per-round Lecturer quota prevents assigning a second Student");
        c.That(!(await employer2.GetStringAsync("/Employer/Internships/Applications")).Contains("STAGE2_POSITION") &&
            !(await lecturer2.GetStringAsync("/Lecturer/Internships")).Contains("STAGE2_ROUND"), "Other Employer and unassigned Lecturer list queries do not leak rows");
        var diaryId = await app.ReadAsync(db => db.InternshipDiaries.Select(d => d.DiaryId).SingleAsync());
        var badDiary = new Dictionary<string,string> { ["Week"] = "2", ["Start"] = "2099-01-01", ["End"] = "2099-01-02", ["Tasks"] = "Future fixture" };
        c.That((await Http.Post(student, $"/Student/Internships/Diary/{placementId}", $"/Student/Internships/Diary/{placementId}", badDiary)).StatusCode == HttpStatusCode.UnprocessableEntity, "Diary dates cannot be in the future or outside their week");
        var review = $"/Employer/Internships/ReviewDiary/{diaryId}";
        c.That((await Http.Post(employer2, "/Employer/Internships/Placements", review, new() { ["Version"] = "fake", ["Note"] = "Forged comment", ["placementId"] = placementId.ToString() })).StatusCode == HttpStatusCode.NotFound, "Other Employer cannot write diary feedback");
        var reportPath = $"/Student/Internships/Report/{placementId}";
        c.That((await Http.Upload(student, reportPath, reportPath, "File", new() { ["Type"] = "Thesis" })).StatusCode == HttpStatusCode.UnprocessableEntity, "Unknown report types are rejected");
        c.That((await Http.Upload(foreignStudent, "/Account/ChangePassword", reportPath, "File", new() { ["Type"] = "Final" })).StatusCode == HttpStatusCode.NotFound, "Student cannot upload reports to another Student's placement");
        var reportId = await app.ReadAsync(db => db.InternshipReports.OrderByDescending(r => r.ReportId).Select(r => r.ReportId).FirstAsync());
        var employerReportPage = await employer.GetStringAsync($"/Employer/Internships/Placement/{placementId}");
        var reportAction = $"/Employer/Internships/ReviewReport/{reportId}";
        var reportVersion = Http.Version(employerReportPage, reportAction);
        var reportFeedback = new Dictionary<string,string> { ["Version"] = reportVersion, ["Note"] = "Employer report assessment", ["placementId"] = placementId.ToString() };
        c.That(Checks.Redirect(await Http.Post(employer, $"/Employer/Internships/Placement/{placementId}", reportAction, reportFeedback)), "Employer records a report assessment without publishing a score");
        c.That((await Http.Post(employer, $"/Employer/Internships/Placement/{placementId}", reportAction, reportFeedback)).StatusCode == HttpStatusCode.Conflict, "Review version includes feedback changes even when report status is unchanged");
        c.That((await (await student.GetAsync($"/InternshipFiles/report/{reportId}")).Content.ReadAsByteArrayAsync()).SequenceEqual(Http.Pdf), "Stored report PDF remains intact after feedback");
        var existingVersion = await employer.GetStringAsync($"/Employer/Internships/Placement/{placementId}");
        var version = Http.Version(existingVersion, review);
        c.That(Checks.Redirect(await Http.Post(employer, $"/Employer/Internships/Placement/{placementId}", review, new() { ["Version"] = version, ["Note"] = "Updated enterprise comment", ["Confirm"] = "true", ["placementId"] = placementId.ToString() })), "Diary feedback can be updated with its current version");
        c.That((await Http.Post(employer, $"/Employer/Internships/Placement/{placementId}", review, new() { ["Version"] = version, ["Note"] = "Stale enterprise comment", ["placementId"] = placementId.ToString() })).StatusCode == HttpStatusCode.Conflict, "A stale diary review cannot overwrite a newer review");
        var edited = await employer.GetStringAsync($"/Employer/Internships/Edit/{positionId}");
        c.That(Checks.Redirect(await Http.Post(employer, $"/Employer/Internships/Edit/{positionId}", $"/Employer/Internships/Edit/{positionId}", new() {
            ["Version"] = Checks.Field(edited, "Version"), ["RoundId"] = roundId.ToString(), ["Title"] = "CAPACITY_EDITED", ["Description"] = "Changed fixture",
            ["Requirements"] = "Changed fixture", ["Quota"] = "1", ["Deadline"] = Http.Local(now.AddDays(4)) })), "Employer edits its own position");
        c.That(await app.ReadAsync(db => db.InternshipPositions.AnyAsync(p => p.PositionId == positionId && p.ApprovalStatus == "Pending")) &&
            (await student3.GetAsync($"/Student/Internships/Position/{positionId}")).StatusCode == HttpStatusCode.NotFound, "Edited positions require Admin approval again");
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds/Positions", $"/Admin/InternshipRounds/ReviewPosition/{positionId}", new() { ["Decision"] = "Rejected", ["Note"] = "STAGE2_VISIBLE_REJECTION" }, true)), "Admin records a position rejection reason");
        c.That((await employer.GetStringAsync($"/Employer/Internships/Position/{positionId}")).Contains("STAGE2_VISIBLE_REJECTION"), "Position owner can read the Admin rejection reason");
        var missingDeadline = new Dictionary<string,string> { ["RoundId"] = roundId.ToString(), ["Title"] = "MISSING_DEADLINE", ["Description"] = "Fixture", ["Requirements"] = "Fixture", ["Quota"] = "1" };
        c.That((await Http.Post(employer, "/Employer/Internships/Create", "/Employer/Internships/Create", missingDeadline)).StatusCode == HttpStatusCode.UnprocessableEntity, "A missing deadline returns validation feedback instead of a server error");
        var expiredId = await app.ReadAsync(async db => {
            var p = new InternshipPosition { InternshipRoundId = roundId, CompanyId = companyId, Title = "EXPIRED_FIXTURE", Description = "Expired", Requirements = "Expired", Quota = 1, Deadline = now.AddMinutes(-1), ApprovalStatus = "Approved", CreatedAt = now };
            db.InternshipPositions.Add(p); await db.SaveChangesAsync(); return p.PositionId;
        });
        c.That((await Http.Upload(student3, "/Account/ChangePassword", $"/Student/Internships/Apply/{expiredId}", "Cv")).StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.NotFound, "Direct POST cannot bypass an expired position deadline");
        await app.ReadAsync(async db => {
            for (var n = 0; n < 24; n++) db.InternshipPositions.Add(new InternshipPosition { InternshipRoundId = roundId, CompanyId = companyId,
                Title = "PAGING_FIXTURE_" + n, Description = "Paging", Requirements = "Paging", Quota = 1, Deadline = now.AddDays(5), ApprovalStatus = "Approved", CreatedAt = now });
            await db.SaveChangesAsync(); return 0;
        });
        var paging = await employer.GetStringAsync("/Employer/Internships?search=PAGING_FIXTURE&page=2");
        c.That(Regex.Matches(paging, "<tr>").Count == 5 && Checks.Decode(paging).Contains("24 bản ghi"), "Position search and pagination execute on the server with twenty rows per page");
        var gpaBefore = await app.ReadAsync(db => db.Students.Where(s => s.StudentCode == "STUDENT").Select(s => s.Gpa).SingleAsync());
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds", $"/Admin/InternshipRounds/SetStatus/{roundId}", new() { ["Decision"] = "InProgress" }, true)), "Admin starts the internship and stops new registrations");
        c.That((await Http.Upload(student3, "/Account/ChangePassword", $"/Student/Internships/Apply/{expiredId}", "Cv")).StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.NotFound, "Starting the internship does not reopen applications");
        c.That(Checks.Redirect(await Http.Post(admin, "/Admin/InternshipRounds", $"/Admin/InternshipRounds/SetStatus/{roundId}", new() { ["Decision"] = "Closed" }, true)), "Admin closes the round");
        c.That((await Http.Upload(student, reportPath, reportPath, "File", new() { ["Type"] = "Final" })).StatusCode == HttpStatusCode.UnprocessableEntity, "A closed round rejects further report submissions");
        c.That(await app.ReadAsync(db => db.Students.Where(s => s.StudentCode == "STUDENT").Select(s => s.Gpa).SingleAsync()) == gpaBefore, "Business workflows preserve the Student GPA");
        c.That(await app.ReadAsync(db => db.AuditLogs.AnyAsync(l => l.ActionType == "Internship.Applied")) &&
            await app.ReadAsync(db => db.AuditLogs.AnyAsync(l => l.ActionType == "Internship.ReportReviewed")), "Internship mutations create actor-attributed audit entries");
        var config = app.Services.GetRequiredService<IConfiguration>();
        config["Internship:FileDirectory"] = Path.Combine(Path.GetFullPath("wwwroot"), "not-permitted");
        var fileId = await app.ReadAsync(db => db.InternshipReports.Select(r => r.ReportId).FirstAsync());
        using var scope = app.Services.CreateScope();
        var rejected = false;
        try { scope.ServiceProvider.GetRequiredService<DoAnTotNghiep.Features.Internship.Services.PrivateInternshipFiles>().Open("internship/reports/" + new string('a',32) + ".pdf"); }
        catch (InvalidOperationException) { rejected = true; }
        c.That(rejected, "Private file storage refuses a directory inside wwwroot");
        config["Internship:FileDirectory"] = Path.Combine(app.TempRoot, "internship-files");
    }
}

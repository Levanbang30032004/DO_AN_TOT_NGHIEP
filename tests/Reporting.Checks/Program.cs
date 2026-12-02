using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.Globalization;
using System.Net;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ReportingChecks;

internal sealed record Fixture(int Admin, int Student, int Member, int Teacher, int Employer, int Department, int OtherDepartment,
    int InternshipRound, int ThesisRound, int ReviewRound, int Group, int InviteGroup, int MatchingGroup, int PendingTopic,
    int RejectedTopic, int Application, int Placement, int Submission, int OwnNotice, int ForeignNotice, int PendingCompany, int RejectedCompany);

internal static partial class Entry
{
    public static async Task Main(string[] args)
    {
        Checks? c = null;
        try {
            if (args.Length > 0 && !args.SequenceEqual(new[] { "--browser-host" })) throw new InvalidOperationException("Only SQLite RAM/TestServer is supported.");
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
            using var app = new TestApp(); app.AdditionalConfiguration["Thesis:FileDirectory"] = Path.Combine(app.TempRoot, "thesis");
            await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? Task.FromResult(0) : throw new InvalidOperationException("SQLite RAM required."));
            await app.SeedAsync(); var f = await Fixtures(app);
            if (args.Length > 0) { await BrowserHost.Run(app); return; }
            c = new Checks(app); await Notifications(app, c, f); await Reporting(app, c, f); await Events(app, c, f);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. No main SQL Server, K63, migration, seed, publication, final-score or account changes outside isolated fixtures.");
        } catch (Exception e) { Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{e}"); Environment.ExitCode = 1; }
    }
    private static async Task<T> Use<TService,T>(TestApp app, Func<TService,Task<T>> action) where TService: notnull
    { using var scope = app.Services.CreateScope(); return await action(scope.ServiceProvider.GetRequiredService<TService>()); }
    private static async Task Reject(Checks c, Func<Task> action, string label)
    {
        try { await action(); } catch (Exception e) when (e is GradingRuleException or ThesisGroupRuleException or ThesisTopicRuleException or ThesisWorkflowException or InternshipRuleException or DbUpdateException) { c.That(true, label); return; }
        throw new InvalidOperationException("Expected rejection: " + label);
    }
    private static async Task Notifications(TestApp app, Checks c, Fixture f)
    {
        using var guest = app.Client(); using var student = await c.Login("student"); using var other = await c.Login("student2");
        c.That(Checks.Denied(await guest.GetAsync("/Notifications")), "Anonymous cannot read notifications");
        var page = await student.GetAsync("/Notifications?userId=" + f.Member); var html = await page.Content.ReadAsStringAsync();
        c.That(page.IsSuccessStatusCode && html.Contains("Student notice 25") && !html.Contains("FOREIGN PRIVATE NOTICE"), "Inbox ignores forged userId and hides other recipients");
        c.That(html.Contains("&lt;script&gt;") && !html.Contains("<script>fixture-unsafe"), "Notification body and title are HTML encoded");
        c.That(!html.Contains("href=\"https://evil") && !html.Contains("href=\"/Lecturer/ThesisTopics/Details/1"), "Inbox suppresses external and wrong-role destination links");
        c.That(html.IndexOf("Student notice 25", StringComparison.Ordinal) < html.IndexOf("Student notice 24", StringComparison.Ordinal), "Equal timestamps are sorted newest ID first");
        var second = await student.GetStringAsync("/Notifications?page=2"); c.That(second.Contains("Student notice 0") && !second.Contains("Student notice 25"), "Inbox paginates on server");
        c.That((await student.GetStringAsync("/Notifications?page=2147483647")).Contains("Student notice 0"), "Oversized page is clamped without overflow");
        c.That((await student.GetStringAsync("/Notifications?page=-8")).Contains("Student notice 25"), "Negative notification page is clamped");
        c.That((await student.PostAsync("/Notifications/Read/" + f.OwnNotice, Checks.Form())).StatusCode == HttpStatusCode.BadRequest, "Read mutation requires CSRF");
        var getRead=await student.GetAsync("/Notifications/Read/" + f.OwnNotice);
        c.That(!getRead.IsSuccessStatusCode && !await app.ReadAsync(db=>db.Notifications.Where(n=>n.NotificationId==f.OwnNotice).Select(n=>n.IsRead).SingleAsync()), "GET cannot mark read (HTTP " + (int)getRead.StatusCode + ")");
        c.That((await Checks.Post(other,"/Notifications","/Notifications/Read/" + f.OwnNotice,new())).StatusCode == HttpStatusCode.NotFound, "Other recipient cannot mark a known notification read");
        c.That((await Checks.Post(student,"/Notifications","/Notifications/Read/" + f.ForeignNotice,new())).StatusCode == HttpStatusCode.NotFound, "IDOR read returns 404");
        var unread = await Use<NotificationService,int>(app,s => s.UnreadAsync(f.Student));
        c.That(Checks.Redirect(await Checks.Post(student,"/Notifications","/Notifications/Read/" + f.OwnNotice,new() { ["RecipientUserId"] = f.Member.ToString() })), "Recipient from cookie marks own notice read");
        c.That(await Use<NotificationService,int>(app,s => s.UnreadAsync(f.Student)) == unread - 1, "Unread counter updates after read");
        c.That(Checks.Redirect(await Checks.Post(student,"/Notifications","/Notifications/Read/" + f.OwnNotice,new())), "Repeated mark-read is idempotent");
        c.That(await Use<NotificationService,int>(app,s => s.UnreadAsync(f.Student)) == unread - 1, "Repeated mark-read does not decrement twice");
        c.That(!(await student.GetStringAsync("/Notifications?unreadOnly=true")).Contains("Student notice 0</h2>"), "Unread-only hides read rows");
        foreach (var unsafeUrl in new[] { "https://evil.invalid", "//evil.invalid", "javascript:alert(1)", "/Student/Thesis/Reports/1?userId=2", "/Student/Thesis/Reports/1\n", "/Student/Thesis/Reports/1/../2", "/Employer/Internships/Applications" })
            c.That(NotificationService.SafeUrl(unsafeUrl, [AppRoles.Student]) is null, "Reject unsafe notification target " + JsonSerializer.Serialize(unsafeUrl));
        c.That(NotificationService.SafeUrl("/Student/Thesis/Reports/1", [AppRoles.Student]) is not null, "Known authorized destination remains available");
        c.That(page.Headers.CacheControl?.NoStore == true, "Inbox response is not cacheable");
    }
    private static async Task Reporting(TestApp app, Checks c, Fixture f)
    {
        using var admin = await c.Login("admin"); using var student = await c.Login("student"); using var teacher = await c.Login("lecturer"); using var employer = await c.Login("employer"); using var guest = app.Client();
        foreach(var client in new[] { student, teacher, employer, guest }) foreach(var url in new[] { "/Admin/Reports", "/Admin/Reports/Export?Kind=Evaluations" }) c.That(Checks.Denied(await client.GetAsync(url)), "Reports and Excel enforce Admin authorization");
        await Reject(c, () => Use<AdminReportingService,ReportPage>(app,s => s.PageAsync(f.Student,new())), "Service also rejects non-Admin caller");
        var original = await app.ReadAsync(async db => JsonSerializer.Serialize(new { Users = await db.Users.AsNoTracking().OrderBy(u=>u.UserId).ToListAsync(), Grades = await db.Evaluations.AsNoTracking().OrderBy(e=>e.EvaluationId).ToListAsync(), Audit = await db.AuditLogs.AsNoTracking().OrderBy(a=>a.LogId).ToListAsync() }));
        var filters = new[] {
            new ReportFilter(),
            new ReportFilter { DepartmentId = f.Department, InternshipRoundId = f.InternshipRound },
            new ReportFilter { Kind = "Placements", Status = "Completed", InternshipRoundId = f.InternshipRound },
            new ReportFilter { Kind = "Groups", DepartmentId = f.Department, ThesisRoundId = f.ThesisRound, Status = "Matched" },
            new ReportFilter { Kind = "Groups", Status = "Unmatched" },
            new ReportFilter { Kind = "Progress", ThesisRoundId = f.ThesisRound },
            new ReportFilter { Kind = "Progress", ThesisRoundId = f.ThesisRound, Status = "Late" },
            new ReportFilter { Kind = "Evaluations", DepartmentId = f.Department, Module = "Internship" },
            new ReportFilter { Kind = "Evaluations", ThesisRoundId = f.ThesisRound, Module = "Thesis" },
            new ReportFilter { Kind = "Placements", DepartmentId = f.OtherDepartment, Status = "Completed" }
        };
        foreach(var filter in filters) {
            var report = await Use<AdminReportingService,ReportPage>(app,s => s.PageAsync(f.Admin,filter));
            var response = await admin.GetAsync(filter.Url("/Admin/Reports")); var html = await response.Content.ReadAsStringAsync();
            c.That(response.IsSuccessStatusCode && Checks.Decode(html).Contains(ReportText.DataNotice), "Report renders with explicit data source and access scope: " + filter.Kind);
            var exported = await admin.GetAsync(filter.Url("/Admin/Reports/Export"));
            c.That(exported.IsSuccessStatusCode && exported.Content.Headers.ContentType?.MediaType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Excel response is authorized and valid: " + filter.Kind);
            using var book = new XLWorkbook(new MemoryStream(await exported.Content.ReadAsByteArrayAsync())); var sheet=book.Worksheet("Du lieu");
            c.That(sheet.LastRowUsed()!.RowNumber() - 1 == report.Total, "Excel contains every filtered row including empty set: " + filter.Kind);
            var expectedRows = new List<ReportDataRow>(); for(int page=1;page<=report.Pages;page++) { filter.Page=page; expectedRows.AddRange((await Use<AdminReportingService,ReportPage>(app,s => s.PageAsync(f.Admin,filter))).Rows); }
            for(int row=0;row<expectedRows.Count;row++) {
                var cells=AdminReportingService.Cells(filter.Kind,expectedRows[row]);
                c.That(cells.Select((value,col) => value is decimal score ? sheet.Cell(row+2,col+1).GetValue<decimal>()==score : sheet.Cell(row+2,col+1).GetString()==Convert.ToString(value,CultureInfo.InvariantCulture)).All(x=>x), "Excel row equals filtered paged query: " + filter.Kind + " #" + row);
            }
            c.That(book.Worksheets.SelectMany(s=>s.CellsUsed()).All(cell=>!cell.HasFormula), "Export never interprets user names as formulas");
            c.That(book.Worksheet("Pham vi").Cell(1,1).GetString()==ReportText.DataNotice, "Excel retains data-source notice");
            c.That(exported.Headers.CacheControl?.NoStore==true, "Export is not cacheable");
        }
        var progress=await Use<AdminReportingService,ReportPage>(app,s=>s.PageAsync(f.Admin,new() { Kind="Progress", ThesisRoundId=f.ThesisRound }));
        c.That(progress.Total==8 && progress.Rows.Count(r=>r.Status=="OnTime")==1 && progress.Rows.Count(r=>r.Status=="Late")==1 && progress.Rows.Count(r=>r.Status=="Missing")==4 && progress.Rows.Count(r=>r.Status=="Upcoming")==2, "Progress counts matched group/milestone pairs, latest version, exact deadline, and future deadline");
        c.That(progress.Rows.Single(r=>r.Status=="OnTime").Submitted==progress.Rows.Single(r=>r.Status=="OnTime").Due, "Exactly at deadline is on time");
        c.That(progress.Metrics.Single(m=>m.Label=="Phiếu theo phân công hiện tại: đã chấm").Value==2 && progress.Metrics.Single(m=>m.Label=="Phiếu theo phân công hiện tại: chưa chấm").Value==4, "Grading statistics count current eligible assignment slots without inventing individual obligations");
        c.That((await Use<AdminReportingService,ReportPage>(app,s=>s.PageAsync(f.Admin,new() { DepartmentId=f.Department }))).Metrics.Single(m=>m.Label=="Sinh viên theo khoa").Value==3, "Department student count uses academic department");
        foreach(var query in new[] { "Kind=Unknown", "Module=Invalid", "DepartmentId=abc", "DepartmentId=-1", "DepartmentId=999999", "Kind=Progress&Status=Completed", $"DepartmentId={f.OtherDepartment}&ThesisRoundId={f.ThesisRound}" })
            foreach(var path in new[] { "/Admin/Reports?", "/Admin/Reports/Export?" }) c.That((int)(await admin.GetAsync(path+query)).StatusCode==422,"Invalid filter is rejected equally on screen and export: "+query);
        var after = await app.ReadAsync(async db => JsonSerializer.Serialize(new { Users = await db.Users.AsNoTracking().OrderBy(u=>u.UserId).ToListAsync(), Grades = await db.Evaluations.AsNoTracking().OrderBy(e=>e.EvaluationId).ToListAsync(), Audit = await db.AuditLogs.AsNoTracking().OrderBy(a=>a.LogId).ToListAsync() }));
        c.That(after==original,"Reporting and export leave accounts, component scores and audit unchanged");
        var result=await student.GetStringAsync("/Student/Results"); c.That(!result.Contains("8.25") && !result.Contains("6.75"),"Student still cannot obtain component scores before publication");
        using var empty = new TestApp(); await empty.SeedAsync(); var emptyAdmin=await empty.ReadAsync(db=>db.Users.Where(u=>u.Email=="admin@example.invalid").Select(u=>u.UserId).SingleAsync());
        foreach(var kind in ReportText.Kinds) {
            var report=await Use<AdminReportingService,ReportPage>(empty,s=>s.PageAsync(emptyAdmin,new() { Kind=kind }));
            c.That(report.Rows.Count==0 && report.Pages==1,"Empty database report has one empty page: "+kind);
            using var book=new XLWorkbook(new MemoryStream(await Use<AdminReportingService,byte[]>(empty,s=>s.ExportAsync(emptyAdmin,new() { Kind=kind })))); c.That(book.Worksheet("Du lieu").LastRowUsed()!.RowNumber()==1,"Empty Excel contains headers: "+kind);
        }
    }
}

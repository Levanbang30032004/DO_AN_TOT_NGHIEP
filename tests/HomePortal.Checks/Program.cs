using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace HomePortalChecks;

internal static class Entry
{
    private static readonly string[] PublicPages = ["/", "/Home/About", "/Home/Guide"];
    // Independent route contract; also request every rendered link against the real MVC application.
    private static readonly Dictionary<string, string[]> Destinations = new() {
        [AppRoles.Student] = ["/Student", "/Student/Internships", "/Student/Internships/Applications", "/Student/Internships/Placements", "/Student/ThesisGroups", "/Student/Thesis", "/Account/Profile"],
        [AppRoles.Lecturer] = ["/Lecturer", "/Lecturer/ThesisTopics", "/Lecturer/Thesis", "/Lecturer/Internships", "/Account/Profile"],
        [AppRoles.Employer] = ["/Employer", "/Employer/Internships", "/Employer/Internships/Create", "/Employer/Internships/Applications", "/Employer/Internships/Placements", "/Account/Profile"],
        [AppRoles.Admin] = ["/Admin", "/Admin/Accounts", "/Admin/Students", "/Admin/Registrations", "/Admin/InternshipRounds", "/Admin/InternshipRounds/Positions", "/Admin/ThesisRounds", "/Admin/ThesisTopics", "/Admin/ThesisWorkflow", "/Account/Profile"]
    };
    public static async Task Main(string[] args)
    {
        Checks? c = null;
        try
        {
            if (args.Length > 0 && !args.SequenceEqual(new[] { "--browser-host" })) throw new InvalidOperationException("SQLite RAM only. SQL flags are forbidden.");
            using var app = new TestApp(); await app.SeedAsync();
            if (args.Length > 0) { await BrowserHost.Run(app); return; }
            c = new Checks(app); await Run(app, c);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("Public portal, four-role navigation, protected destinations and empty states tested with SQLite RAM/TestServer only. No main SQL Server or real student data accessed.");
        }
        catch (Exception error) { Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{error}"); Environment.ExitCode = 1; }
    }

    private static string[] Links(string html) => Regex.Matches(html, "<a\\b[^>]*href=\"([^\"]+)\"", RegexOptions.IgnoreCase)
        .Select(m => Checks.Decode(m.Groups[1].Value)).Distinct().ToArray();
    private static string[] Roles(string html) => Regex.Matches(html, "data-portal-role=\"([^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().Order().ToArray();
    private static async Task<HttpResponseMessage> Follow(HttpClient client, string url)
    {
        for (var i = 0; i < 6; i++)
        {
            var response = await client.GetAsync(url);
            if (!Checks.Redirect(response)) return response;
            url = response.Headers.Location!.ToString(); response.Dispose();
        }
        throw new InvalidOperationException("Redirect loop in portal navigation.");
    }
    private static async Task Crawl(Checks c, HttpClient client, string page, string html, HashSet<string> seen)
    {
        foreach (var link in Links(html))
        {
            c.That(link.StartsWith('/') || link.StartsWith('#'), "Portal link stays within existing local application: " + link);
            var uri = new Uri(new Uri("http://localhost" + page), link);
            if (!seen.Add(uri.PathAndQuery + uri.Fragment)) continue;
            using var response = await Follow(client, uri.PathAndQuery);
            c.That(response.StatusCode == HttpStatusCode.OK, "Rendered link resolves successfully: " + uri.PathAndQuery);
            if (uri.Fragment.Length > 1)
            {
                var body = await response.Content.ReadAsStringAsync(); var fragment = uri.Fragment[1..];
                c.That(body.Contains("id=\"" + fragment + "\"") || body.Contains("data-guide-hash=\"" + fragment + "\""), "Fragment has a real target or supported guide tab: " + fragment);
            }
        }
    }
    private static async Task Run(TestApp app, Checks c)
    {
        var before = await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId)
            .Select(s => new { s.StudentId, s.StudentCode, s.ClassId, s.Gpa, s.AccumulatedCredits }).ToArrayAsync()));
        using var guest = app.Client(); var seenGuest = new HashSet<string>();
        foreach (var page in PublicPages)
        {
            using var response = await guest.GetAsync(page); var html = await response.Content.ReadAsStringAsync();
            c.That(response.StatusCode == HttpStatusCode.OK, "Guest opens public page " + page);
            c.That(response.Headers.CacheControl?.NoStore == true, "Role-sensitive public page prevents shared caching: " + page);
            c.That(Roles(html).Length == 0 && !html.Contains("href=\"/Student/") && !html.Contains("href=\"/Admin/"), "Guest sees no protected work links: " + page);
            c.That(html.Contains("/Account/Login") && html.Contains("/Account/RegisterEmployer") && !html.Contains("/Account/RegisterStudent"), "Public account links preserve Admin-issued student accounts: " + page);
            c.That(!Checks.Decode(html).Contains("Fixture student") && !html.Contains("student@example.invalid"), "Public page does not reveal private fixture profiles: " + page);
            await Crawl(c, guest, page, html, seenGuest);
        }
        var about = Checks.Decode(await guest.GetStringAsync("/Home/About"));
        c.That(about.Contains("công bố hợp lệ") && about.Contains("đính chính") && !about.Contains("chấm điểm theo rubric và công bố điểm chưa được triển khai"), "About explains implemented grading/publication and the pending correction workflow");
        var guide = Checks.Decode(await guest.GetStringAsync("/Home/Guide"));
        c.That(guide.Contains("một báo cáo chung") && guide.Contains("GPA từ 2.0/4") && guide.Contains("danh sách đăng ký học phần chính thức") &&
            !guide.Contains("được xác minh không nợ môn") && guide.Contains("Không yêu cầu tín chỉ tối thiểu") && guide.Contains("Chưa triển khai:"),
            "Guide explains group reporting, GPA/official course enrollment and pending scope");
        foreach (var url in Destinations.Values.SelectMany(x => x).Distinct())
            c.That(Checks.Denied(await guest.GetAsync(url)), "Server rejects guest access to protected destination " + url);

        foreach (var role in AppRoles.All)
        {
            using var user = await c.Login(role.ToLowerInvariant()); var seen = new HashSet<string>();
            foreach (var page in PublicPages)
            {
                using var response = await user.GetAsync(page); var html = await response.Content.ReadAsStringAsync();
                c.That(response.StatusCode == HttpStatusCode.OK, role + " opens " + page);
                c.That(!html.Contains("href=\"/Account/RegisterEmployer\"") && html.Contains("/Account/Dashboard"), "Signed-in public navigation offers existing account workspace: " + role + page);
                if (page != "/Home/About")
                {
                    c.That(Roles(html).SequenceEqual(new[] { role }), "Only actual role has work shortcuts: " + role + page);
                    var links = Links(html);
                    c.That(Destinations[role].All(links.Contains), "All required role destinations appear: " + role + page);
                }
                await Crawl(c, user, page, html, seen);
            }
            foreach (var other in Destinations.Where(x => x.Key != role).SelectMany(x => x.Value).Distinct().Except(Destinations[role]))
                c.That(Checks.Denied(await user.GetAsync(other)), role + " cannot bypass server role protection for " + other);
        }
        using var student = await c.Login("student");
        foreach (var (url, emptyText) in new[] { ("/Student/Internships", "Chưa có vị trí phù hợp"), ("/Student/Internships/Applications", "Chưa có hồ sơ ứng tuyển phù hợp"),
            ("/Student/Internships/Placements", "Chưa có phân công trong phạm vi của bạn"), ("/Student/Thesis", "Chưa có nhóm phù hợp") })
            c.That(Checks.Decode(await student.GetStringAsync(url)).Contains(emptyText), "Existing destination explains empty data: " + url);
        c.That(before == await app.ReadAsync(async db => JsonSerializer.Serialize(await db.Students.AsNoTracking().OrderBy(s => s.StudentId)
            .Select(s => new { s.StudentId, s.StudentCode, s.ClassId, s.Gpa, s.AccumulatedCredits }).ToArrayAsync())), "Portal browsing preserves student identity and academic data");
        c.That(await app.ReadAsync(async db => await db.InternshipPositions.CountAsync() + await db.ThesisGroups.CountAsync() + await db.ThesisSubmissions.CountAsync()) == 0,
            "Opening portal and its destinations creates no business records");

        // Access claims come from existing cookie validation, including approval revocation.
        using var employer = await c.Login("employer");
        await app.ReadAsync(async db => { (await db.Companies.SingleAsync())!.VerificationStatus = "Pending"; await db.SaveChangesAsync(); return 0; });
        c.That(Roles(await employer.GetStringAsync("/")).Length == 0, "Revoked Employer approval removes portal shortcuts from an existing session");
        c.That(Checks.Denied(await employer.GetAsync("/Employer/Internships")), "Revoked Employer cannot follow old work links");
        using var pending = app.Client();
        c.That(!Checks.Redirect(await Checks.LoginInto(pending, "employer")), "Pending Employer cannot sign in as an approved employer");
        await app.ReadAsync(async db => {
            var lecturer = await db.Users.Include(u => u.UserRoles).SingleAsync(u => u.Email == "lecturer@example.invalid");
            lecturer.Student = new Student { StudentCode = "MULTI_FIXTURE", ClassId = await db.Classes.Select(x => x.ClassId).FirstAsync() };
            lecturer.UserRoles.Add(new() { RoleId = await db.Roles.Where(r => r.RoleCode == AppRoles.Student).Select(r => r.RoleId).SingleAsync() });
            await db.SaveChangesAsync(); return 0;
        });
        using var multi = await c.Login("lecturer");
        c.That(Roles(await multi.GetStringAsync("/")).SequenceEqual(new[] { AppRoles.Lecturer, AppRoles.Student }.Order()), "A multi-role account receives both authorized workspaces");
        c.That((await multi.GetAsync("/Student/Thesis")).StatusCode == HttpStatusCode.OK && (await multi.GetAsync("/Lecturer/Thesis")).StatusCode == HttpStatusCode.OK,
            "Multi-role shortcuts work with existing server authorization");
    }
}

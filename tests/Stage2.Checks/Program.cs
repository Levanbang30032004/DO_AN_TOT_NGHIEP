using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage2Checks;

internal static class Entry
{
    public static async Task Main(string[] args)
    {
        Checks? c = null;
        try
        {
            if (args.Any(a => a.Contains("sql", StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("This runner only permits SQLite memory.");
            using var app = new TestApp(); app.UseAcceptedInternshipEnrollments = true;
            app.AdditionalConfiguration["Internship:FileDirectory"] = Path.Combine(app.TempRoot, "internship-files");
            app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"] = "2.0";
            app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"] = "60";
            await app.SeedAsync(); await Seed(app);
            if (args.Contains("--browser-host")) { await BrowserHost.Run(app); return; }
            c = new Checks(app); await Workflow.Run(c); await FailureChecks.Run(c);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite memory/TestServer only. GPA is synthetic; no SQL Server, real accounts or SMTP accessed.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{error}"); Environment.ExitCode = 1;
        }
    }
    private static async Task Seed(TestApp app)
    {
        await app.ReadAsync(async db => {
            if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new InvalidOperationException("Memory provider required.");
            var classroom = await db.Classes.Include(x => x.Major).FirstAsync(x => x.ClassName == "TEST_A");
            var departmentB = await db.Departments.SingleAsync(x => x.DepartmentCode == "DB");
            var roles = await db.Roles.ToDictionaryAsync(r => r.RoleCode);
            var random = new Random(20261119);
            foreach (var student in await db.Students.ToListAsync()) { student.Gpa = random.Next(200, 401) / 100m; student.AccumulatedCredits = 90; }
            foreach (var lecturer in await db.Lecturers.ToListAsync()) lecturer.MaxInternshipQuota = 2;
            var hasher = new PasswordHasher<User>();
            foreach (var name in new[] { "student3", "student4", "low", "employer2", "lecturer2" })
            {
                var role = name.StartsWith("employer") ? AppRoles.Employer : name.StartsWith("lecturer") ? AppRoles.Lecturer : AppRoles.Student;
                var user = new User { FullName = "Stage2 fixture " + name, Email = name + "@example.invalid", IsActive = true, CreatedAt = DateTime.UtcNow };
                user.PasswordHash = hasher.HashPassword(user, TestApp.Password);
                user.UserRoles.Add(new UserRole { Role = roles[role], AssignedAt = DateTime.UtcNow });
                if (role == AppRoles.Student) user.Student = new Student { ClassId = classroom.ClassId, StudentCode = name.ToUpperInvariant(),
                    Gpa = name == "low" ? random.Next(0, 200) / 100m : random.Next(200, 401) / 100m, AccumulatedCredits = 90 };
                if (role == AppRoles.Employer) user.CompanyCompanyNavigation = new Company { CompanyName = "Other fixture employer", VerificationStatus = "Approved" };
                if (role == AppRoles.Lecturer) user.Lecturer = new Lecturer { LecturerCode = name.ToUpperInvariant(), DepartmentId = departmentB.DepartmentId, MaxInternshipQuota = 1 };
                db.Users.Add(user);
            }
            var today = DateOnly.FromDateTime(app.Clock.GetUtcNow().UtcDateTime.AddHours(7));
            db.AcademicTerms.Add(new AcademicTerm { AcademicYear = "2026-2027", Semester = 1, TermName = "Stage2 fixture term", StartDate = today.AddDays(-60), EndDate = today.AddDays(120) });
            await db.SaveChangesAsync(); return 0;
        });
    }
}

internal static class Http
{
    public static string Version(string html, string action) => Checks.Field(Regex.Match(html,
        "<form\\b[^>]*action=\"" + Regex.Escape(action) + "\"[^>]*>([\\s\\S]*?)</form>", RegexOptions.IgnoreCase).Groups[1].Value, "Version");
    public static async Task<HttpResponseMessage> Post(HttpClient client, string page, string action, Dictionary<string, string> fields, bool version = false)
    {
        var html = await client.GetStringAsync(page);
        fields["__RequestVerificationToken"] = Checks.Token(html);
        if (version) fields["Version"] = Version(html, action);
        return await client.PostAsync(action, Checks.Form(fields));
    }
    public static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\n%%EOF\n");
    public static async Task<HttpResponseMessage> Upload(HttpClient client, string page, string action, string field, Dictionary<string,string>? values = null, string name = "fixture.pdf", byte[]? data = null)
    {
        var html = await client.GetStringAsync(page);
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(Checks.Token(html)), "__RequestVerificationToken");
        foreach (var pair in values ?? []) content.Add(new StringContent(pair.Value), pair.Key);
        var bytes = new ByteArrayContent(data ?? Pdf); bytes.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(bytes, field, name);
        return await client.PostAsync(action, content);
    }
    public static string Local(DateTime value) => value.AddHours(7).ToString("yyyy-MM-ddTHH:mm");
}

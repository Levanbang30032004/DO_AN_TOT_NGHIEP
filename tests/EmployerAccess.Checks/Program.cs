using DoAnTotNghiep.Features.Account.Services;
using System.Net;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;

internal static class EmployerAccessChecks
{
    private const string Password = "Checks_Only_2026!";
    private static int passed;

    public static async Task Main()
    {
        try
        {
            await RunAsync();
            Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite :memory: and TestServer only; no SQL Server, real accounts, email or listening ports.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0");
            Console.Error.WriteLine(error);
            Environment.ExitCode = 1;
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
        passed++;
        Console.WriteLine("PASS: " + message);
    }

    private static async Task RunAsync()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        connection.CreateFunction("sysutcdatetime", () => DateTime.UtcNow.ToString("O"));
        connection.CreateCollation("Latin1_General_100_BIN2", string.CompareOrdinal);
        using var factory = new EmployerApp(connection);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            Check(db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" &&
                db.Database.GetDbConnection() == connection, "The application uses only the isolated SQLite memory connection");
            await db.Database.EnsureCreatedAsync();
            var roles = AppRoles.All.ToDictionary(code => code, code => new Role { RoleCode = code, RoleName = code });
            db.Roles.AddRange(roles.Values);
            var department = new Department { DepartmentCode = "CHECK", DepartmentName = "Checks department" };
            var classroom = new Class { ClassName = "CHECK", Major = new Major {
                MajorCode = "CHECK", MajorName = "Checks major", Department = department } };
            db.Classes.Add(classroom);
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            void Add(string name, string? status, bool active, params string[] assigned)
            {
                var user = new User { Email = name + "@example.invalid", FullName = name,
                    IsActive = active, CreatedAt = DateTime.UtcNow };
                user.PasswordHash = hasher.HashPassword(user, Password);
                foreach (var role in assigned) user.UserRoles.Add(new UserRole { Role = roles[role], AssignedAt = DateTime.UtcNow });
                if (status is not null) user.CompanyCompanyNavigation = new Company {
                    CompanyName = "Checks " + name, VerificationStatus = status };
                if (assigned.Contains(AppRoles.Student)) user.Student = new Student { StudentCode = name, Class = classroom };
                if (assigned.Contains(AppRoles.Lecturer)) user.Lecturer = new Lecturer { LecturerCode = name, Department = department };
                db.Users.Add(user);
            }
            Add("approved", "Approved", true, AppRoles.Employer);
            Add("pending", "Pending", true, AppRoles.Employer);
            Add("rejected", "Rejected", true, AppRoles.Employer);
            Add("missing", null, true, AppRoles.Employer);
            Add("inactive", "Approved", false, AppRoles.Employer);
            Add("no-role", "Approved", true);
            Add("student", null, true, AppRoles.Student);
            Add("lecturer", null, true, AppRoles.Lecturer);
            Add("admin", null, true, AppRoles.Admin);
            Add("mix-student", "Pending", true, AppRoles.Student, AppRoles.Employer);
            Add("mix-lecturer", "Rejected", true, AppRoles.Lecturer, AppRoles.Employer);
            Add("mix-admin", null, true, AppRoles.Admin, AppRoles.Employer);
            Add("mixed", "Approved", true, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer, AppRoles.Employer);
            await db.SaveChangesAsync();
        }

        using (var wrongPassword = Client(factory))
        {
            using var denied = await LoginAsync(wrongPassword, "approved", "Wrong_Checks_Password!");
            Check(denied.StatusCode == HttpStatusCode.OK && !HasSessionCookie(denied) &&
                WebUtility.HtmlDecode(await denied.Content.ReadAsStringAsync()).Contains("tài khoản chưa được phép đăng nhập"),
                "Approval cannot bypass password verification");
        }
        using var approved = Client(factory);
        using var accepted = await LoginAsync(approved, "approved");
        Check(accepted.StatusCode == HttpStatusCode.Redirect && accepted.Headers.Location?.ToString() == "/Employer",
            "An active Approved Employer signs in and goes to the Employer dashboard");
        Check((await approved.GetAsync("/Employer")).StatusCode == HttpStatusCode.OK,
            "The real cookie and server-side role authorization allow an Approved Employer");
        foreach (var name in new[] { "pending", "rejected", "missing", "inactive", "no-role" })
        {
            using var client = Client(factory);
            using var response = await LoginAsync(client, name);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Check(response.StatusCode == HttpStatusCode.OK && html.Contains("tài khoản chưa được phép đăng nhập") &&
                !HasSessionCookie(response), name + " cannot receive an authenticated session");
            Check(IsLoginChallenge(await client.GetAsync("/Employer")), name + " cannot access the Employer endpoint");
        }

        await StatusAsync(factory, "approved", "Pending");
        Check(IsLoginChallenge(await approved.GetAsync("/Employer")),
            "An Employer-only cookie is rejected on the next request after approval is withdrawn");

        foreach (var (name, role) in new[] { ("student", AppRoles.Student), ("lecturer", AppRoles.Lecturer), ("admin", AppRoles.Admin),
            ("mix-student", AppRoles.Student), ("mix-lecturer", AppRoles.Lecturer), ("mix-admin", AppRoles.Admin) })
        {
            using var client = Client(factory);
            using var response = await LoginAsync(client, name);
            Check(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.ToString() == AppRoles.Dashboard(role),
                name + " signs in with its valid non-Employer role");
            Check((await client.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK,
                name + " retains access to its own dashboard");
            Check(IsForbidden(await client.GetAsync("/Employer")), name + " has no usable Employer permission");
        }

        using var mixed = Client(factory);
        using var mixedLogin = await LoginAsync(mixed, "mixed");
        Check(mixedLogin.StatusCode == HttpStatusCode.Redirect, "A fully approved multi-role account signs in");
        Check((await mixed.GetAsync("/Employer")).StatusCode == HttpStatusCode.OK, "Multi-role Employer access initially works");
        foreach (var status in new[] { "Pending", "Rejected" })
        {
            await StatusAsync(factory, "mixed", status);
            Check(IsForbidden(await mixed.GetAsync("/Employer")), "The existing multi-role cookie loses Employer access when " + status);
            foreach (var role in new[] { AppRoles.Student, AppRoles.Lecturer, AppRoles.Admin })
                Check((await mixed.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK,
                    role + " survives Employer status " + status + " on subsequent requests");
        }
        await StatusAsync(factory, "mixed", null);
        Check(IsForbidden(await mixed.GetAsync("/Employer")), "Removing Company also removes Employer access from an existing cookie");
        Check((await mixed.GetAsync("/Admin")).StatusCode == HttpStatusCode.OK, "Admin survives removal of Company");

        // Recreate only an isolated memory fixture to verify a later approval and password-change cookie.
        await StatusAsync(factory, "mixed", "Approved");
        Check((await mixed.GetAsync("/Employer")).StatusCode == HttpStatusCode.OK,
            "The next request rechecks a restored Approved Company instead of trusting stale role claims");
        var changePage = await mixed.GetStringAsync("/Account/ChangePassword");
        using var change = await mixed.PostAsync("/Account/ChangePassword", Form(new() {
            ["__RequestVerificationToken"] = Token(changePage), ["CurrentPassword"] = Password,
            ["NewPassword"] = "Changed_Checks_2026!", ["ConfirmPassword"] = "Changed_Checks_2026!" }));
        Check(change.StatusCode == HttpStatusCode.Redirect, "Changing a mixed account password succeeds using the real controller");
        Check((await mixed.GetAsync("/Employer")).StatusCode == HttpStatusCode.OK,
            "The password-change cookie keeps Approved Employer access because Company is loaded");
        await StatusAsync(factory, "mixed", "Rejected");
        Check(IsForbidden(await mixed.GetAsync("/Employer")) && (await mixed.GetAsync("/Student")).StatusCode == HttpStatusCode.OK,
            "The password-change cookie still enforces approval without blocking Student");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var user = await db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .Include(u => u.CompanyCompanyNavigation).SingleAsync(u => u.Email == "mixed@example.invalid");
            Check(AccountService.Roles(user).Contains(AppRoles.Employer) && !AccountService.AccessRoles(user).Contains(AppRoles.Employer),
                "Assigned Employer remains visible to administration while its access is denied");
            user.CompanyCompanyNavigation!.VerificationStatus = "Approved";
            db.UserRoles.Remove(user.UserRoles.Single(role => role.Role.RoleCode == AppRoles.Employer));
            await db.SaveChangesAsync();
        }
        Check(IsForbidden(await mixed.GetAsync("/Employer")), "Approved Company cannot preserve a revoked Employer role in an old cookie");
        foreach (var role in new[] { AppRoles.Student, AppRoles.Lecturer, AppRoles.Admin })
            Check((await mixed.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK,
                role + " survives withdrawal of the Employer role itself");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "mixed@example.invalid");
            user.IsActive = false;
            await db.SaveChangesAsync();
        }
        Check(IsLoginChallenge(await mixed.GetAsync("/Admin")), "A global account lock still invalidates every role");
    }

    private static HttpClient Client(WebApplicationFactory<global::Program> factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
    private static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html,
        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    private static FormUrlEncodedContent Form(Dictionary<string, string> fields) => new(fields);
    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string name, string password = Password)
    {
        var page = await client.GetStringAsync("/Account/Login");
        return await client.PostAsync("/Account/Login", Form(new() { ["__RequestVerificationToken"] = Token(page),
            ["Email"] = name + "@example.invalid", ["Password"] = password }));
    }
    private static bool HasSessionCookie(HttpResponseMessage response) => response.Headers.TryGetValues("Set-Cookie", out var cookies) &&
        cookies.Any(cookie => cookie.StartsWith("DoAnTotNghiep.Session=", StringComparison.Ordinal));
    private static bool IsLoginChallenge(HttpResponseMessage response) => response.StatusCode == HttpStatusCode.Unauthorized ||
        response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.AbsoluteOrRelativePath().StartsWith("/Account/Login", StringComparison.Ordinal) == true;
    private static bool IsForbidden(HttpResponseMessage response) => response.StatusCode == HttpStatusCode.Forbidden ||
        response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.AbsoluteOrRelativePath().StartsWith("/Account/AccessDenied", StringComparison.Ordinal) == true;

    private static async Task StatusAsync(EmployerApp factory, string name, string? status)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var user = await db.Users.Include(u => u.CompanyCompanyNavigation).SingleAsync(u => u.Email == name + "@example.invalid");
        if (status is null) db.Companies.Remove(user.CompanyCompanyNavigation!);
        else if (user.CompanyCompanyNavigation is { } company) company.VerificationStatus = status;
        else user.CompanyCompanyNavigation = new Company { CompanyName = "Checks " + name, VerificationStatus = status };
        await db.SaveChangesAsync();
    }
}

internal sealed class EmployerApp(SqliteConnection connection) : WebApplicationFactory<global::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development").UseContentRoot(Path.GetFullPath("."));
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> {
            ["Account:DataProtectionKeyDirectory"] = null, ["ConnectionStrings:DefaultConnection"] = "Data Source=:memory:" }));
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services => {
            services.RemoveAll<DoAnDbContext>();
            services.RemoveAll<DbContextOptions<DoAnDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddScoped<DoAnDbContext>(_ => new MemoryDbContext(
                new DbContextOptionsBuilder<DoAnDbContext>().UseSqlite(connection).Options));
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
    }
    private sealed class MemoryDbContext(DbContextOptions<DoAnDbContext> options) : DoAnDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder model)
        {
            base.OnModelCreating(model);
            model.Entity<User>().Property(u => u.Email).UseCollation("NOCASE");
            model.Entity<Student>().Property(s => s.StudentCode).UseCollation("NOCASE");
            model.Entity<Class>().Property(c => c.ClassName).UseCollation("NOCASE");
        }
    }
}

internal static class CheckUri
{
    public static string AbsoluteOrRelativePath(this Uri uri) => uri.IsAbsoluteUri ? uri.AbsolutePath : uri.OriginalString;
}

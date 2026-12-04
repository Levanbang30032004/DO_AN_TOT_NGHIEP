using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Account.Controllers;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using System.Data.Common;
using System.Security.Claims;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

internal static class ProvisioningInMemoryChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        // SQLite chỉ tồn tại trong RAM. Không đọc ConnectionString hoặc khởi động app chính.
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        connection.CreateFunction("sysutcdatetime", () => DateTime.UtcNow.ToString("O"));
        connection.CreateCollation("Latin1_General_100_BIN2", string.CompareOrdinal);
        var options = new DbContextOptionsBuilder<DoAnDbContext>().UseSqlite(connection)
            .AddInterceptors(new SqliteLockSyntax()).Options;
        await using var db = new DemoDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var adminRole = new Role { RoleCode = AppRoles.Admin, RoleName = "Admin demo" };
        var studentRole = new Role { RoleCode = AppRoles.Student, RoleName = "Student demo" };
        db.Roles.AddRange(adminRole, studentRole);
        var classroom = new Class { ClassName = "DEMO_K63", CohortYear = "K63", Major = new Major {
            MajorCode = "DEMO", MajorName = "Ngành demo", Department = new Department { DepartmentCode = "DEMO", DepartmentName = "Khoa demo" } } };
        db.Classes.Add(classroom);
        var hasher = new PasswordHasher<User>();
        var admin = new User { FullName = "Admin demo trong RAM", Email = "owner@example.invalid", IsActive = true, CreatedAt = DateTime.UtcNow };
        admin.PasswordHash = hasher.HashPassword(admin, TemporaryStudentPassword.Generate());
        admin.UserRoles.Add(new UserRole { Role = adminRole, AssignedAt = DateTime.UtcNow });
        var untouched = new User { FullName = "Tài khoản cũ trong RAM", Email = "existing@example.invalid", IsActive = true, CreatedAt = DateTime.UtcNow,
            Student = new Student { StudentCode = "EXIST001", Class = classroom } };
        untouched.PasswordHash = hasher.HashPassword(untouched, TemporaryStudentPassword.Generate());
        var unchangedHash = untouched.PasswordHash;
        untouched.UserRoles.Add(new UserRole { Role = studentRole, AssignedAt = DateTime.UtcNow });
        db.Users.AddRange(admin, untouched);
        await db.SaveChangesAsync();
        var protection = new EphemeralDataProtectionProvider();
        using var handovers = new StudentHandoverStore(protection, TimeProvider.System);
        var service = new StudentAccountService(db, hasher, handovers);
        check(db.Model.FindEntityType(typeof(User))!.FindProperty("MustChangePassword") is null,
            "User model has no first-login password flag");
        var input = Enumerable.Range(1, 1000).Select(i => new StudentImportInput(i + 1, $"DEMO{i:D5}", $"Sinh viên trong RAM {i}",
            $"student{i}@example.invalid", classroom.ClassName, null)).ToList();
        input.AddRange([
            new(1002, "DUPCODE", "Demo", "dup1@example.invalid", classroom.ClassName, null),
            new(1003, "dupcode", "Demo", "dup2@example.invalid", classroom.ClassName, null),
            new(1004, "DUPMAIL1", "Demo", "dup@example.invalid", classroom.ClassName, null),
            new(1005, "DUPMAIL2", "Demo", "DUP@example.invalid", classroom.ClassName, null),
            new(1006, "EXIST001", "Demo", "other@example.invalid", classroom.ClassName, null),
            new(1007, "EXISTMAIL", "Demo", untouched.Email, classroom.ClassName, null),
            new(1008, "BADCLASS", "Demo", "class@example.invalid", "NO_SUCH_CLASS", null),
            new(1009, "NONAME", "", "noname@example.invalid", classroom.ClassName, null)
        ]);
        var result = await service.SaveAsync(input, admin.UserId);
        check(result.Rows.Count(r => r.UserId is not null) == 1000 && result.Rows.Count(r => !r.Valid) == 8,
            "Bulk service creates 1,000 accounts and preserves eight per-row validation errors in RAM");
        check(await db.Users.CountAsync() == 1002 && await db.Students.CountAsync() == 1001,
            "Only valid account/profile rows were committed in the in-memory fixture");
        var file = handovers.Take(admin.UserId, result.HandoverId);
        check(file is not null && handovers.Take(admin.UserId, result.HandoverId) is null,
            "A committed import has a downloadable Excel exactly once");
        using var fileStream = new MemoryStream(file!);
        using var workbook = new XLWorkbook(fileStream);
        var sheet = workbook.Worksheet("TaiKhoan");
        var credentials = Enumerable.Range(2, 1000).ToDictionary(r => sheet.Cell(r, 3).GetString(), r => sheet.Cell(r, 5).GetString());
        var students = await db.Users.AsNoTracking().Where(u => u.Email.StartsWith("student")).Include(u => u.UserRoles).ThenInclude(r => r.Role).ToListAsync();
        check(students.Count == 1000 && students.All(u => u.IsActive && u.PasswordHash != credentials[u.Email] &&
            u.UserRoles.Count == 1 && u.UserRoles.Single().Role.RoleCode == AppRoles.Student),
            "Each new Student is active, has only Student role and stores a hash instead of its exported password");
        check(students.Select(u => u.PasswordHash).Distinct().Count() == 1000 && await db.AuditLogs.CountAsync() == 1000,
            "1,000 hashes and audit records are distinct and complete");

        var manual = await service.CreateAsync(new CreateStudentForm { FullName = "Sinh viên thêm riêng trong RAM", Email = "manual@example.invalid",
            StudentCode = "MANUAL001", ClassId = classroom.ClassId }, admin.UserId);
        check(manual.Rows.Single().UserId is not null && handovers.Take(admin.UserId, manual.HandoverId) is not null,
            "Manual creation uses the same one-time password handover");

        var accounts = new AccountService(db, hasher);
        var first = await accounts.FindByEmailAsync("student1@example.invalid");
        var initialPassword = credentials[first!.Email];
        check(accounts.Verify(first, initialPassword) != PasswordVerificationResult.Failed,
            "Exported initial password can authenticate immediately");
        var oldPasswordVersion = AccountClaims.Version(first.PasswordHash);
        var reissued = await service.ReissueAsync(first.UserId, oldPasswordVersion, admin.UserId);
        check(reissued is not null, "Admin can reissue an individual Student password");
        using var resetData = new MemoryStream(handovers.Take(admin.UserId, reissued!.HandoverId)!);
        using var resetBook = new XLWorkbook(resetData);
        var reissuedPassword = resetBook.Worksheet("TaiKhoan").Cell(2, 5).GetString();
        var staleReset = await service.ReissueAsync(first.UserId, oldPasswordVersion, admin.UserId);
        check(staleReset is null && accounts.Verify(first, initialPassword) == PasswordVerificationResult.Failed &&
            accounts.Verify(first, reissuedPassword) != PasswordVerificationResult.Failed,
            "Reissue revokes the old password and rejects a stale reissue form");

        var services = new ServiceCollection();
        services.AddLogging(); services.AddDataProtection().UseEphemeralDataProtectionProvider(); services.AddControllersWithViews();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
        using var provider = services.BuildServiceProvider();
        using var requestScope = provider.CreateScope();
        var context = new DefaultHttpContext { RequestServices = requestScope.ServiceProvider };
        context.Request.Scheme = "http"; context.Request.Host = new HostString("localhost");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Account:PublicBaseUrl"] = "http://localhost:5107" }).Build();
        var recovery = new PasswordRecoveryService(protection, db, accounts, new DemoEnvironment(), configuration,
            new ConfiguredEmailSender(new DemoEnvironment(), configuration, new SystemSmtpTransport()));
        var controller = new AccountController(accounts, recovery, db, new RegistrationService(db, hasher),
            new InitialPasswordService(protection, db, accounts, hasher, configuration),
            new AccountProfileService(db, new PrivateAvatarFiles(new DemoEnvironment(), configuration, NullLogger<PrivateAvatarFiles>.Instance), accounts),
            NullLogger<AccountController>.Instance);
        controller.ControllerContext = new ControllerContext { HttpContext = context,
            RouteData = new Microsoft.AspNetCore.Routing.RouteData(), ActionDescriptor = new ControllerActionDescriptor() };
        controller.Url = new UrlHelper(controller.ControllerContext);
        var login = await controller.Login(new LoginViewModel { Email = first.Email, Password = reissuedPassword });
        check(login is LocalRedirectResult { Url: "/Student" },
            "Actual Login action sends the Student straight to /Student without requiring a password change");
        var principalBeforeChange = accounts.Principal(first);
        context.User = principalBeforeChange;
        var chosenPassword = TemporaryStudentPassword.Generate();
        var changed = await controller.ChangePassword(new ChangePasswordViewModel { CurrentPassword = reissuedPassword,
            NewPassword = chosenPassword, ConfirmPassword = chosenPassword });
        var afterChange = await accounts.FindByEmailAsync(first.Email);
        check(changed is RedirectToActionResult && accounts.Verify(afterChange, chosenPassword) != PasswordVerificationResult.Failed &&
            accounts.Verify(afterChange, reissuedPassword) == PasswordVerificationResult.Failed,
            "Voluntary ChangePassword action saves the chosen password and revokes the previous one");
        check(AccountClaims.Version(afterChange!.PasswordHash) != principalBeforeChange.FindFirstValue(AccountClaims.PasswordVersion),
            "Password version changes so earlier cookies cannot remain valid");
        var hashes = await db.Users.AsNoTracking().Select(u => u.PasswordHash).ToListAsync();
        check(await db.Users.AsNoTracking().Where(u => u.UserId == untouched.UserId).Select(u => u.PasswordHash).SingleAsync() == unchangedHash,
            "Creating, reissuing and voluntarily changing passwords leaves an unrelated account unchanged");

        var countBeforeFailure = await db.Users.CountAsync();
        using var failingStore = new StudentHandoverStore(new FailingProtection(), TimeProvider.System);
        var failingService = new StudentAccountService(db, hasher, failingStore);
        var failed = false;
        try { await failingService.CreateAsync(new CreateStudentForm { StudentCode = "FAIL001", FullName = "Demo lỗi trong RAM",
            Email = "failed@example.invalid", ClassId = classroom.ClassId }, admin.UserId); }
        catch (InvalidOperationException) { failed = true; }
        check(failed && await db.Users.CountAsync() == countBeforeFailure && !await db.Users.AnyAsync(u => u.Email == "failed@example.invalid"),
            "A handover encryption failure rolls back account/profile/audit creation");
    }

    private sealed class DemoDbContext(DbContextOptions<DoAnDbContext> options) : DoAnDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder model)
        {
            base.OnModelCreating(model);
            model.Entity<User>().Property(u => u.Email).UseCollation("NOCASE");
            model.Entity<Student>().Property(s => s.StudentCode).UseCollation("NOCASE");
            model.Entity<Class>().Property(c => c.ClassName).UseCollation("NOCASE");
        }
    }

    // Chỉ chuyển cú pháp khóa SQL Server thành SELECT thường trong test SQLite.
    // Production vẫn dùng nguyên transaction/UPDLOCK/HOLDLOCK trên SQL Server.
    private sealed class SqliteLockSyntax : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.StartsWith("SELECT ", StringComparison.Ordinal) && command.CommandText.Contains("UPDLOCK"))
                command.CommandText = command.CommandText.Replace("dbo.", "").Replace(" WITH (UPDLOCK, HOLDLOCK)", "");
            return ValueTask.FromResult(result);
        }
    }

    private sealed class FailingProtection : IDataProtectionProvider, IDataProtector
    {
        public IDataProtector CreateProtector(string purpose) => this;
        public byte[] Protect(byte[] plaintext) => throw new InvalidOperationException("Intentional in-memory export failure.");
        public byte[] Unprotect(byte[] protectedData) => throw new NotSupportedException();
    }

    private sealed class DemoEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "InMemoryChecks";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = ".";
        public string WebRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}

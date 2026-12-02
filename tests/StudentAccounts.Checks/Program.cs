using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Account.Controllers;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using System.Data.Common;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal static class StudentChecks
{
public static async Task Main(string[] args)
{
// Chạy từ thư mục gốc repository. Không CREATE/DROP/ALTER database.
// Interceptor luôn ROLLBACK trước COMMIT, kể cả khi một assertion bị lỗi.
var rollback = new RollbackGuard();
var readOnly = args.Contains("--read-only");
var selectOnly = new SelectOnlyGuard();
var root = Directory.GetCurrentDirectory();
using var factory = new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
{
    builder.UseContentRoot(root);
    builder.UseEnvironment("Development");
    builder.ConfigureLogging(logging => logging.ClearProviders());
    builder.ConfigureTestServices(services =>
    {
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddDbContext<DoAnDbContext>(options =>
        {
            if (readOnly) options.AddInterceptors(selectOnly);
            else options.AddInterceptors(rollback);
        });
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "Checks";
            options.DefaultChallengeScheme = "Checks";
            options.DefaultForbidScheme = "Checks";
        }).AddScheme<AuthenticationSchemeOptions, CheckAuthentication>("Checks", _ => { });
    });
});
using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
if (readOnly)
{
    await ReadOnlyStudentChecks.RunAsync(factory, client, selectOnly);
    return;
}
using (var safetyScope = factory.Services.CreateScope())
{
    var target = safetyScope.ServiceProvider.GetRequiredService<DoAnDbContext>().Database.GetDbConnection().Database;
    if (target.Equals("DO_AN_TOT_NGHIEP", StringComparison.OrdinalIgnoreCase) && !args.Contains("--allow-main-rollback-tests"))
    {
        Console.Error.WriteLine("Stopped: tests insert synthetic records inside rollback transactions. The main database requires prior explicit permission. Use a separately approved test database, or explicitly pass --allow-main-rollback-tests after permission is granted.");
        Environment.ExitCode = 2;
        return;
    }
}

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
}
async Task<int[]> Snapshot()
{
    using var scope = factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
    return [await db.Users.CountAsync(), await db.Students.CountAsync(), await db.UserRoles.CountAsync(), await db.AuditLogs.CountAsync(), await db.Classes.CountAsync()];
}
var baseline = await Snapshot();
int adminId;
string existingEmail;
string className;
int classId;
using (var scope = factory.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
    // Admin tổng hợp chỉ tồn tại trong transaction thử, không đổi role/tài khoản thật.
    adminId = (await db.Users.MaxAsync(u => (int?)u.UserId) ?? 0) + 1;
    rollback.ActorId = adminId;
    existingEmail = await db.Users.Select(u => u.Email).FirstAsync();
    var c = await db.Classes.AsNoTracking().FirstAsync(); classId = c.ClassId; className = c.ClassName;
}
client.DefaultRequestHeaders.Add("X-Check-User", adminId.ToString());
var suffix = Guid.NewGuid().ToString("N")[..8];
var code = "QA_" + suffix;
var email = "qa-" + suffix + "@example.invalid";

// HTTP authorization, tombstone public route, employer-only registration and antiforgery.
Check((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous cannot access Admin students");
foreach (var role in new[] { "Student", "Lecturer", "Employer" })
{
    client.DefaultRequestHeaders.Remove("X-Check-Role"); client.DefaultRequestHeaders.Add("X-Check-Role", role);
    Check((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.Forbidden, role + " cannot access Admin students");
}
client.DefaultRequestHeaders.Remove("X-Check-Role");
var closed = await client.GetAsync("/Account/RegisterStudent");
Check(closed.StatusCode == HttpStatusCode.Gone, "Student self-registration is closed");
var registration = await client.GetAsync("/Account/Register");
Check(registration.Headers.Location?.ToString() == "/Account/RegisterEmployer", "Public registration redirects to Employer");
client.DefaultRequestHeaders.Add("X-Check-Role", "Admin");
var listHtml = await client.GetStringAsync("/Admin/Students");
Check(WebUtility.HtmlDecode(listHtml).Contains("Thêm sinh viên") && listHtml.Contains("Nhập từ Excel"), "Student management displays both required buttons");
var createPage = await client.GetStringAsync("/Admin/Students/Create");
string Field(string html, string name) => WebUtility.HtmlDecode(Regex.Match(html,
    "name=\"" + Regex.Escape(name) + "\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
var csrf = Field(createPage, "__RequestVerificationToken");
Check(csrf.Length > 0, "Admin form contains antiforgery token");
Check((await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest,
    "POST without antiforgery is rejected");
Check((await client.PostAsync("/Account/RegisterStudent", new FormUrlEncodedContent(new Dictionary<string, string> {
    ["__RequestVerificationToken"] = csrf, ["Email"] = email, ["StudentCode"] = code }))).StatusCode == HttpStatusCode.Gone,
    "Student registration POST is closed even with a valid antiforgery token");
var form = new Dictionary<string, string> { ["__RequestVerificationToken"] = csrf, ["StudentCode"] = code,
    ["FullName"] = "QA sinh viên", ["Email"] = email, ["ClassId"] = classId.ToString(), ["Roles"] = "Admin", ["Gpa"] = "4", ["IsActive"] = "false" };
rollback.BeforeRollback = async db =>
{
    var u = await db.Users.Include(u => u.Student).Include(u => u.UserRoles).ThenInclude(r => r.Role).SingleAsync(u => u.Email == email);
    Check(u.Student?.StudentCode == code && u.Student.ClassId == classId, "Manual create links Users and Students");
    Check(u.UserRoles.Count == 1 && u.UserRoles.Single().Role.RoleCode == AppRoles.Student && u.IsActive && u.Student?.Gpa is null,
        "Manual create fixes Student role and ignores posted privilege/academic fields");
    Check(u.PasswordHash.Length > 50 && !u.PasswordHash.Contains(code), "Initial password is hashed and is not based on student code");
};
var created = await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(form));
Check(created.IsSuccessStatusCode && (await created.Content.ReadAsStringAsync()).Contains("DownloadHandover"), "Manual create returns a one-time private Excel handover");
Check((await Snapshot()).SequenceEqual(baseline), "Manual creation test was rolled back");
rollback.BeforeRollback = null;

// Workbook input: two valid, database duplicate, file duplicate, missing field, bad class, formula.
byte[] MakeWorkbook()
{
    using var book = new XLWorkbook(); var sheet = book.AddWorksheet("SinhVien");
    string[] headers = ["MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai"];
    for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
    string[][] values = [
        [code + "1", "QA Một", "1" + email, className, "0900123456"],
        ["000" + suffix, "QA Hai", "2" + email, className, ""],
        [code + "3", "QA Trùng DB", existingEmail.ToUpperInvariant(), className, ""],
        [code + "4", "QA Trùng file A", "duplicate-" + email, className, ""],
        [code + "5", "QA Trùng file B", ("duplicate-" + email).ToUpperInvariant(), className, ""],
        [code + "6", "", "6" + email, className, ""],
        [code + "7", "QA Sai lớp", "7" + email, "NONEXISTENT_" + suffix, ""],
        [code + "8", "QA Công thức", "8" + email, className, ""]
    ];
    for (int r = 0; r < values.Length; r++) for (int c = 0; c < 5; c++) sheet.Cell(r + 2, c + 1).Value = values[r][c];
    sheet.Cell(9, 2).FormulaA1 = "1+1";
    using var stream = new MemoryStream(); book.SaveAs(stream); return stream.ToArray();
}
var workbook = MakeWorkbook();
using (var scope = factory.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var excel = services.GetRequiredService<StudentExcelService>();
    using var data = new MemoryStream(workbook);
    var input = await excel.ReadAsync(new FormFile(data, 0, data.Length, "file", "students.xlsx"));
    var checkedRows = await services.GetRequiredService<StudentAccountService>().ValidateAsync(input);
    Check(checkedRows.Count(r => r.Valid) == 2 && checkedRows[1].Input.StudentCode.StartsWith("000"), "Excel preserves leading zeros and reports only two valid rows");
    Check(checkedRows[2].Errors.Any(e => e.Contains("Email đã tồn tại")), "Duplicate email matches SQL case-insensitive comparison");
    Check(checkedRows[3].Errors.Any(e => e.Contains("trùng với dòng khác")) && !checkedRows[4].Valid, "Both duplicate email rows in Excel are rejected");
    Check(!checkedRows[5].Valid && !checkedRows[6].Valid && !checkedRows[7].Valid, "Required fields, unknown class and formula are rejected");
    var duplicateCode = await services.GetRequiredService<StudentAccountService>().ValidateAsync([
        new(2, code, "QA", "a" + email, className, null), new(3, code.ToLowerInvariant(), "QA", "b" + email, className, null)]);
    Check(duplicateCode.All(r => !r.Valid), "Duplicate student codes in Excel are rejected");
    var store = services.GetRequiredService<StudentImportStore>();
    var id = store.Save(adminId, input);
    Check(store.Take(-1, id) is null && store.Take(adminId, id) is not null && store.Take(adminId, id) is null, "Import preview belongs to its Admin and can be consumed only once");
    var template = excel.Template([className]);
    using var templateStream = new MemoryStream(template); using var templateBook = new XLWorkbook(templateStream);
    Check(templateBook.Worksheet(1).Cell(1, 1).GetString() == "MaSinhVien" && templateBook.Worksheet(2).Cell(2, 1).GetString() == className,
        "Template includes correct headers and current classes");
}
var importPage = await client.GetStringAsync("/Admin/Students/Import");
using var upload = new MultipartFormDataContent();
upload.Add(new StringContent(Field(importPage, "__RequestVerificationToken")), "__RequestVerificationToken");
upload.Add(new ByteArrayContent(workbook), "file", "students.xlsx");
var preview = await client.PostAsync("/Admin/Students/Preview", upload);
var previewHtml = await preview.Content.ReadAsStringAsync(); var previewId = Field(previewHtml, "previewId");
Check(preview.IsSuccessStatusCode && previewId.Length == 32, "HTTP preview renders row results and confirmation");
rollback.BeforeRollback = async db =>
{
    var students = await db.Students.Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles)
        .Where(s => s.StudentNavigation.Email == "1" + email || s.StudentNavigation.Email == "2" + email).ToListAsync();
    Check(students.Count == 2 && await db.Users.CountAsync() == baseline[0] + 3, "Import persists exactly the two valid rows plus transaction-only Admin fixture");
    using var checkScope = factory.Services.CreateScope();
    var validation = await new StudentAccountService(db,
        checkScope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.IPasswordHasher<User>>(),
        checkScope.ServiceProvider.GetRequiredService<StudentHandoverStore>()).ValidateAsync([
        new(2, students[0].StudentCode, "QA", "new" + email, className, null)]);
    Check(validation[0].Errors.Any(e => e.Contains("Mã sinh viên đã tồn tại")), "Existing database student code is rejected");
};
var confirmation = new Dictionary<string, string> { ["__RequestVerificationToken"] = Field(importPage, "__RequestVerificationToken"), ["previewId"] = previewId };
var imported = await client.PostAsync("/Admin/Students/ConfirmImport", new FormUrlEncodedContent(confirmation));
Check(imported.IsSuccessStatusCode && WebUtility.HtmlDecode(await imported.Content.ReadAsStringAsync()).Contains("Đã lưu 2 sinh viên"), "HTTP import result reports saved and failed rows");
Check((await Snapshot()).SequenceEqual(baseline), "Import integration test was rolled back");
rollback.BeforeRollback = null;
var replay = await client.PostAsync("/Admin/Students/ConfirmImport", new FormUrlEncodedContent(confirmation));
Check(WebUtility.HtmlDecode(await replay.Content.ReadAsStringAsync()).Contains("Bản xem trước đã hết hạn"), "Replayed confirmation cannot save twice");

// Force failure after inserts, immediately before commit: all three account tables and audit roll back.
rollback.BeforeRollback = _ => throw new InvalidOperationException("Forced test failure before commit.");
await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(form));
rollback.BeforeRollback = null;
Check((await Snapshot()).SequenceEqual(baseline), "Failure after account inserts rolls back the entire operation");

// Setup token and profile checks run inside one explicit transaction, rolled back in finally.
using (var scope = factory.Services.CreateScope())
{
    var services = scope.ServiceProvider; var db = services.GetRequiredService<DoAnDbContext>();
    var passwords = services.GetRequiredService<InitialPasswordService>();
    await using var tx = await db.Database.BeginTransactionAsync();
    try
    {
        var roleId = await db.Roles.Where(r => r.RoleCode == AppRoles.Student).Select(r => r.RoleId).SingleAsync();
        var user = new User { FullName = "QA thiết lập", Email = email, IsActive = true, CreatedAt = DateTime.UtcNow,
            Student = new Student { StudentCode = code, ClassId = classId } };
        passwords.AssignUnknownPassword(user); user.UserRoles.Add(new UserRole { RoleId = roleId, AssignedAt = DateTime.UtcNow });
        db.Users.Add(user); await db.SaveChangesAsync();
        var token = QueryHelpers.ParseQuery(new Uri(passwords.CreateLink(user)).Query)["token"].ToString();
        Check(await passwords.ValidateAsync(token) is not null && await passwords.ValidateAsync(token + "bad") is null, "Setup token accepts valid and rejects altered payloads");
        var provider = services.GetRequiredService<IDataProtectionProvider>();
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { user.UserId, PasswordVersion = AccountClaims.Version(user.PasswordHash) });
        var expired = WebEncoders.Base64UrlEncode(provider.CreateProtector("DoAnTotNghiep.InitialPassword.v1").ToTimeLimitedDataProtector().Protect(payload, DateTimeOffset.UtcNow.AddMinutes(-1)));
        Check(await passwords.ValidateAsync(expired) is null, "Expired setup token is rejected");
        var otherPurpose = WebEncoders.Base64UrlEncode(provider.CreateProtector("DoAnTotNghiep.PasswordReset.v1").ToTimeLimitedDataProtector().Protect(payload, TimeSpan.FromMinutes(30)));
        Check(await passwords.ValidateAsync(otherPurpose) is null, "Password recovery token cannot be substituted for setup token");
        passwords.AssignUnknownPassword(user); await db.SaveChangesAsync();
        Check(await passwords.ValidateAsync(token) is null, "Issuing a new unknown password revokes an earlier setup link");
        var nextToken = QueryHelpers.ParseQuery(new Uri(passwords.CreateLink(user)).Query)["token"].ToString();
        var staleUser = await db.Users.AsNoTracking().SingleAsync(u => u.UserId == user.UserId);
        Check(await passwords.SetAsync(nextToken, "QA_Strong_Password_2026!"), "Student can set an initial password");
        Check(!await passwords.SetAsync(nextToken, "QA_Another_Password_2026!"), "Used setup link is rejected");
        Check(!await services.GetRequiredService<AccountService>().ReplacePasswordAsync(staleUser, "QA_Stale_Password_2026!"), "Compare-and-swap prevents a stale simultaneous password reset");
        var reloaded = await services.GetRequiredService<AccountService>().FindByEmailAsync(email);
        Check(services.GetRequiredService<AccountService>().Verify(reloaded, "QA_Strong_Password_2026!") != Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
            "New password verifies against the persisted safe hash");
        var lockedToken = QueryHelpers.ParseQuery(new Uri(passwords.CreateLink(reloaded!)).Query)["token"].ToString();
        await db.Users.Where(u => u.UserId == user.UserId).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        Check(await passwords.ValidateAsync(lockedToken) is null, "Locked student cannot use setup link");
        await db.Users.Where(u => u.UserId == user.UserId).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, true));
        var context = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()), new Claim(ClaimTypes.Role, AppRoles.Student)], "Checks")) };
        var controller = ActivatorUtilities.CreateInstance<AccountController>(services);
        controller.ControllerContext = new ControllerContext { HttpContext = context,
            RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor() };
        var changed = await controller.EditProfile(new ProfileEditForm { PhoneNumber = "0900999888", Skills = "C#, SQL" });
        var student = await db.Students.AsNoTracking().Include(s => s.StudentNavigation).SingleAsync(s => s.StudentId == user.UserId);
        Check(changed is RedirectToActionResult && student.Skills == "C#, SQL" && student.StudentNavigation.PhoneNumber == "0900999888" &&
            student.StudentCode == code && student.ClassId == classId && student.Gpa is null && student.StudentNavigation.Email == email,
            "Student profile update changes only phone and skills");
    }
    finally { await tx.RollbackAsync(); }
}
Check((await Snapshot()).SequenceEqual(baseline), "All test data and audit entries are absent after rollback");
Console.WriteLine("All student account checks passed. No database was created, dropped or altered.");
}
}

sealed class RollbackGuard : DbTransactionInterceptor
{
    public int ActorId { get; set; }
    public Func<DoAnDbContext, Task>? BeforeRollback { get; set; }
    public override InterceptionResult TransactionCommitting(DbTransaction transaction,
        TransactionEventData eventData, InterceptionResult result)
    {
        transaction.Rollback();
        return InterceptionResult.Suppress();
    }
    public override async ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection,
        TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        using var command = connection.CreateCommand();
        command.Transaction = result;
        command.CommandText = "IF EXISTS(SELECT 1 FROM dbo.Users WHERE UserId=@id) THROW 50010, 'Fixture ID is already in use; aborting test.', 1; " +
            "SET IDENTITY_INSERT dbo.Users ON; BEGIN TRY " +
            "INSERT dbo.Users(UserId,Email,PasswordHash,FullName,IsActive) VALUES(@id,@email,@hash,N'QA transaction-only Admin',1); " +
            "SET IDENTITY_INSERT dbo.Users OFF; " +
            "INSERT dbo.UserRoles(UserId,RoleId) SELECT @id,RoleId FROM dbo.Roles WHERE RoleCode='Admin'; " +
            "END TRY BEGIN CATCH SET IDENTITY_INSERT dbo.Users OFF; THROW; END CATCH;";
        var fixture = new User();
        foreach (var (name, value) in new (string, object)[] { ("@id", ActorId), ("@email", "qa-admin-" + Guid.NewGuid().ToString("N") + "@example.invalid"),
            ("@hash", new Microsoft.AspNetCore.Identity.PasswordHasher<User>().HashPassword(fixture, Guid.NewGuid().ToString("N"))) })
        { var p = command.CreateParameter(); p.ParameterName = name; p.Value = value; command.Parameters.Add(p); }
        await command.ExecuteNonQueryAsync(cancellationToken);
        return result;
    }
    public override async ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
        TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        try { if (BeforeRollback is not null) await BeforeRollback((DoAnDbContext)eventData.Context!); }
        finally { await transaction.RollbackAsync(cancellationToken); }
        return InterceptionResult.Suppress();
    }
}

sealed class CheckAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Check-Role"].ToString();
        if (!AppRoles.All.Contains(role)) return Task.FromResult(AuthenticateResult.NoResult());
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Request.Headers["X-Check-User"].ToString()),
            new Claim(ClaimTypes.Name, "QA"), new Claim(ClaimTypes.Role, role)], Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}

static class ReadOnlyStudentChecks
{
    public static async Task RunAsync(WebApplicationFactory<global::Program> factory, HttpClient client, SelectOnlyGuard guard)
    {
        static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException("FAIL: " + message);
            Console.WriteLine("PASS: " + message);
        }
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        async Task<int[]> Counts() => [await db.Users.CountAsync(), await db.Students.CountAsync(),
            await db.UserRoles.CountAsync(), await db.AuditLogs.CountAsync()];
        var before = await Counts();
        Check((await client.GetAsync("/Account/RegisterStudent")).StatusCode == HttpStatusCode.Gone,
            "Public Student registration GET is closed");
        var redirect = await client.GetAsync("/Account/Register");
        Check(redirect.Headers.Location?.ToString() == "/Account/RegisterEmployer", "Public registration is Employer-only");
        var login = WebUtility.HtmlDecode(await client.GetStringAsync("/Account/Login"));
        Check(!login.Contains("href=\"/Account/RegisterStudent\""), "Login has no Student registration link");
        static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        static FormUrlEncodedContent LoginForm(string? csrf = null)
        {
            var fields = new Dictionary<string, string>
            {
                ["Email"] = "csrf-check@example.invalid", ["Password"] = "not-a-real-account-password"
            };
            if (csrf is not null) fields["__RequestVerificationToken"] = csrf;
            return new(fields);
        }
        var missingToken = await client.PostAsync("/Account/Login", LoginForm());
        Check(missingToken.StatusCode == HttpStatusCode.Redirect &&
            missingToken.Headers.Location?.ToString() == "/Account/Login?formExpired=True",
            "Login without CSRF redirects to a fresh GET instead of an empty browser error");
        var reopenedLogin = await client.GetAsync(missingToken.Headers.Location);
        var recoveryPage = WebUtility.HtmlDecode(await reopenedLogin.Content.ReadAsStringAsync());
        Check(reopenedLogin.StatusCode == HttpStatusCode.OK && Token(recoveryPage).Length > 0 &&
            recoveryPage.Contains("Vui lòng nhập lại thông tin") && !recoveryPage.Contains("not-a-real-account-password") &&
            !recoveryPage.Contains("csrf-check@example.invalid") && missingToken.Headers.CacheControl?.NoStore == true,
            "Recovered login has a fresh token and notice, without caching or retaining submitted credentials");
        var malformedToken = await client.PostAsync("/Account/Login", LoginForm("invalid-token"));
        Check(malformedToken.StatusCode == HttpStatusCode.Redirect &&
            malformedToken.Headers.Location?.ToString() == "/Account/Login?formExpired=True",
            "Malformed CSRF token cannot authenticate and redirects safely to a new Login form");
        using (var otherBrowser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
        {
            await otherBrowser.GetAsync("/Account/Login");
            var mismatchedToken = await otherBrowser.PostAsync("/Account/Login", LoginForm(Token(login)));
            Check(mismatchedToken.StatusCode == HttpStatusCode.Redirect &&
                mismatchedToken.Headers.Location?.ToString() == "/Account/Login?formExpired=True",
                "A login token from a different browser session cannot bypass CSRF");
        }
        var freshLogin = await client.GetStringAsync("/Account/Login");
        var invalidCredentials = await client.PostAsync("/Account/Login", LoginForm(Token(freshLogin)));
        Check(invalidCredentials.StatusCode == HttpStatusCode.OK &&
            WebUtility.HtmlDecode(await invalidCredentials.Content.ReadAsStringAsync()).Contains("Email hoặc mật khẩu"),
            "A fresh login form reaches credential validation rather than failing with HTTP 400");
        Check((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous cannot manage students");
        client.DefaultRequestHeaders.Add("X-Check-User", "1");
        foreach (var role in new[] { AppRoles.Student, AppRoles.Lecturer, AppRoles.Employer })
        {
            client.DefaultRequestHeaders.Remove("X-Check-Role");
            client.DefaultRequestHeaders.Add("X-Check-Role", role);
            Check((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.Forbidden, role + " cannot manage students");
        }
        client.DefaultRequestHeaders.Remove("X-Check-Role");
        client.DefaultRequestHeaders.Add("X-Check-Role", AppRoles.Admin);
        var staleLogin = await client.PostAsync("/Account/Login", LoginForm(Token(freshLogin)));
        Check(staleLogin.StatusCode == HttpStatusCode.Redirect &&
            (await client.GetAsync(staleLogin.Headers.Location)).Headers.Location?.ToString() == "/Account/Dashboard",
            "An old Login tab after signing in returns the authenticated user to their dashboard");
        var index = WebUtility.HtmlDecode(await client.GetStringAsync("/Admin/Students"));
        Check(index.Contains("Thêm sinh viên") && index.Contains("Nhập từ Excel"), "Admin proactively creates or imports students");
        var create = await client.GetStringAsync("/Admin/Students/Create");
        var token = WebUtility.HtmlDecode(Regex.Match(create,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        Check(token.Length > 0, "Admin create form is protected by antiforgery");
        var posted = await client.PostAsync("/Account/RegisterStudent", new FormUrlEncodedContent(new Dictionary<string, string> {
            ["__RequestVerificationToken"] = token }));
        Check(posted.StatusCode == HttpStatusCode.Gone, "Student registration POST is closed even with valid antiforgery");
        var registrations = WebUtility.HtmlDecode(await client.GetStringAsync("/Admin/Registrations"));
        Check(registrations.Contains("Duyệt doanh nghiệp") && !registrations.Contains("Đối chiếu mã sinh viên"),
            "Admin registration review displays Employer workflow only");
        var service = scope.ServiceProvider.GetRequiredService<RegistrationService>();
        var requests = await service.RequestsAsync();
        Check(requests.All(r => r.Role == AppRoles.Employer), "Registration service returns Employer requests only");
        var submittedQueries = guard.Queries.Where(q => q.Contains("AuditLogs") && q.Contains("Registration.Submitted")).ToArray();
        Check(submittedQueries.Length > 0 && submittedQueries.All(q => q.Contains("Employer")),
            "SQL filters submitted requests by Employer before loading results");
        await db.Students.AsNoTracking().Include(s => s.Class).ThenInclude(c => c.Major).ThenInclude(m => m.Department).FirstOrDefaultAsync();
        Check(guard.Queries.Any(q => q.Contains("MajorName") && q.Contains("DepartmentName")),
            "Existing class-major-department relationships can load student academic information");
        // Mẫu file chỉ nằm trong bộ nhớ, không có tài khoản/mật khẩu thật hoặc ghi SQL.
        var handovers = factory.Services.GetRequiredService<StudentHandoverStore>();
        var sample = System.Text.Encoding.UTF8.GetBytes("in-memory-demo-handover");
        var handoverId = handovers.Save(1, sample);
        client.DefaultRequestHeaders.Remove("X-Check-Role");
        var anonymousDownload = await client.PostAsync("/Admin/Students/DownloadHandover", new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = handoverId }));
        Check(anonymousDownload.StatusCode == HttpStatusCode.Unauthorized, "Anonymous cannot download account handovers");
        client.DefaultRequestHeaders.Add("X-Check-Role", AppRoles.Student);
        var studentDownload = await client.PostAsync("/Admin/Students/DownloadHandover", new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = handoverId }));
        Check(studentDownload.StatusCode == HttpStatusCode.Forbidden, "Student cannot download the Admin credential file");
        client.DefaultRequestHeaders.Remove("X-Check-Role");
        client.DefaultRequestHeaders.Add("X-Check-Role", AppRoles.Admin);
        var withoutCsrf = await client.PostAsync("/Admin/Students/DownloadHandover", new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = handoverId }));
        Check(withoutCsrf.StatusCode == HttpStatusCode.BadRequest, "Handover POST requires antiforgery");
        Check((await withoutCsrf.Content.ReadAsStringAsync()).Contains("href=\"/Account/Dashboard\""),
            "An invalid Admin form links to the correct dashboard outside the Admin area");
        async Task<HttpResponseMessage> Download()
        {
            var page = await client.GetStringAsync("/Admin/Students/Import");
            var csrf = WebUtility.HtmlDecode(Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
            return await client.PostAsync("/Admin/Students/DownloadHandover", new FormUrlEncodedContent(new Dictionary<string, string> {
                ["token"] = handoverId, ["__RequestVerificationToken"] = csrf }));
        }
        client.DefaultRequestHeaders.Remove("X-Check-User"); client.DefaultRequestHeaders.Add("X-Check-User", "2");
        Check((await Download()).StatusCode == HttpStatusCode.Gone, "A different Admin cannot consume the owner's handover");
        client.DefaultRequestHeaders.Remove("X-Check-User"); client.DefaultRequestHeaders.Add("X-Check-User", "1");
        var ownedFile = await Download();
        Check(ownedFile.IsSuccessStatusCode && (await ownedFile.Content.ReadAsByteArrayAsync()).SequenceEqual(sample) && ownedFile.Headers.CacheControl?.NoStore == true,
            "Owner downloads original bytes with no-store cache policy");
        Check((await Download()).StatusCode == HttpStatusCode.Gone, "The same handover cannot be downloaded a second time over HTTP");
        var downloadByGet = await client.GetAsync("/Admin/Students/DownloadHandover");
        Check(downloadByGet.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotFound,
            $"GET cannot consume or download the handover file (HTTP {(int)downloadByGet.StatusCode})");
        Check((await Counts()).SequenceEqual(before) && guard.BlockedCommands == 0, "Only SELECT commands ran; account and audit counts are unchanged");
        Console.WriteLine("Read-only checks passed. No SQL Server fixtures, password changes, migrations or database creation were run. Student profile rendering with real student data still requires an existing approved test scenario.");
    }
}

sealed class SelectOnlyGuard : DbCommandInterceptor
{
    public List<string> Queries { get; } = [];
    public int BlockedCommands { get; private set; }
    private void Verify(DbCommand command, bool nonQuery = false)
    {
        if (nonQuery || !Regex.IsMatch(command.CommandText, @"^\s*SELECT\b", RegexOptions.IgnoreCase) ||
            Regex.IsMatch(command.CommandText, @"\b(INTO|INSERT|UPDATE|DELETE|MERGE|CREATE|ALTER|DROP|TRUNCATE|EXEC|EXECUTE)\b", RegexOptions.IgnoreCase))
        {
            BlockedCommands++;
            throw new InvalidOperationException("Read-only checks block every non-SELECT database command.");
        }
        Queries.Add(command.CommandText);
    }
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result)
    { Verify(command); return result; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { Verify(command); return ValueTask.FromResult(result); }
    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData data, InterceptionResult<object> result)
    { Verify(command); return result; }
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData data,
        InterceptionResult<object> result, CancellationToken cancellationToken = default)
    { Verify(command); return ValueTask.FromResult(result); }
    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData data, InterceptionResult<int> result)
    { Verify(command, true); return result; }
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData data,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Verify(command, true); return ValueTask.FromResult(result); }
}

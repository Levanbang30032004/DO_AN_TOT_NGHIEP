using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data.Common;
using System.Net;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Stage1Checks;

internal sealed class TestApp : WebApplicationFactory<global::Program>
{
    public const string Password = "Stage1_Checks_2026!";
    private readonly string connectionString = $"Data Source=Stage1_{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True;Default Timeout=3";
    private readonly SqliteConnection? anchor;
    private readonly string? sqlConnection;
    public bool IsSqlServer => sqlConnection is not null;
    public bool UseStage3Sql {get;set;}
    // Optional isolated session name for loopback acceptance hosts. Other check
    // configurations retain their original authentication behavior.
    public string? SessionCookieName {get;set;}
    public ChecksClock Clock { get; } = new();
    public CheckCommandCounter Commands { get; } = new();
    public Dictionary<string, string?> AdditionalConfiguration { get; } = new();
    public bool UseAcceptedThesisEnrollments { get; set; }
    public bool UseAcceptedInternshipEnrollments { get; set; }
    public Dictionary<(int StudentId, string Module, int RoundId), OfficialCourseEnrollment?> CourseEnrollments { get; } = new();
    public OfficialCourseEnrollment Enrollment(int studentId, string module, int roundId, int departmentId = 1) =>
        new(1, studentId, module, roundId, departmentId, "TEST_COHORT", ["TEST_COHORT"], true, 1,
            "Synthetic school-approved course list", 1, Clock.GetUtcNow().AddDays(-1), "enrollment-fixture-v1") {
                Program = new(101, 101, 1, "FIXTURE_PROGRAM", 1, 3m, 7m)
            };
    private sealed class FixtureEnrollmentSource(TestApp app) : ICourseEnrollmentSource
    {
        public CourseEnrollmentLookup Read(int studentId, string module, int roundId)
        {
            if (app.IsSqlServer) return new(false, []); // Synthetic enrollments are never installed for SQL.
            if (app.CourseEnrollments.TryGetValue((studentId, module, roundId), out var enrollment))
                return new(true, enrollment is null ? [] : [enrollment]);
            var accepted = module == "Internship" ? app.UseAcceptedInternshipEnrollments : module == "Thesis" && app.UseAcceptedThesisEnrollments;
            return new(true, accepted ? [app.Enrollment(studentId, module, roundId)] : []);
        }
    }
    public string TempRoot { get; } = Path.Combine(Path.GetTempPath(), "DoAnStage1-" + Guid.NewGuid().ToString("N"));
    public string MailDirectory => Path.Combine(TempRoot, "mail");
    private int clients;

    public TestApp(string? approvedSqlTestConnection = null)
    {
        if (approvedSqlTestConnection is null) anchor = OpenConnection();
        else
        {
            var target = new SqlConnectionStringBuilder(approvedSqlTestConnection);
            if (!target.InitialCatalog.StartsWith("DO_AN_STAGE1_TEST_", StringComparison.OrdinalIgnoreCase) ||
                target.InitialCatalog.Equals("DO_AN_TOT_NGHIEP", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(target.DataSource))
                throw new InvalidOperationException("SQL checks require an explicitly approved DO_AN_STAGE1_TEST_* database; the main database is forbidden.");
            sqlConnection = approvedSqlTestConnection;
        }
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        connection.CreateFunction("sysutcdatetime", () => DateTime.UtcNow.ToString("O"));
        connection.CreateCollation("Latin1_General_100_BIN2", string.CompareOrdinal);
        return connection;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development").UseContentRoot(Path.GetFullPath("."));
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> {
            ["ConnectionStrings:DefaultConnection"] = sqlConnection ?? "Data Source=:memory:",
            ["Account:DataProtectionKeyDirectory"] = null,
            ["Account:DevMailDirectory"] = MailDirectory,
            ["Email:Provider"] = "DevMail",
            ["Notifications:Reminders:Enabled"] = "false",
            ["Account:PublicBaseUrl"] = "http://stage1.invalid" }).AddInMemoryCollection(AdditionalConfiguration));
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services => {
            services.RemoveAll<ICourseEnrollmentSource>();
            if(UseStage3Sql&&IsSqlServer)services.AddScoped<ICourseEnrollmentSource>(sp=>sp.GetRequiredService<SqlCourseEnrollmentSource>());
            else services.AddSingleton<ICourseEnrollmentSource>(new FixtureEnrollmentSource(this));
            services.RemoveAll<Stage3SchemaState>();services.AddSingleton(new Stage3SchemaState(UseStage3Sql&&IsSqlServer));
            services.RemoveAll<DoAnDbContext>();
            services.RemoveAll<DbContextOptions<DoAnDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddScoped<DoAnDbContext>(_ => sqlConnection is null
                ? new MemoryDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlite(OpenConnection(), contextOwnsConnection: true)
                    .AddInterceptors(new LockAdapter(), Commands).Options)
                : new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(sqlConnection).AddInterceptors(Commands).Options,new(UseStage3Sql)));
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IMemoryCache>();
#pragma warning disable CS0618
            services.AddSingleton<IMemoryCache>(_ => new MemoryCache(new MemoryCacheOptions { Clock = Clock }));
#pragma warning restore CS0618
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            if(SessionCookieName is string cookieName)services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,o=>o.Cookie.Name=cookieName);
            services.AddTransient<IStartupFilter, ClientAddress>();
        });
    }

    public HttpClient Client(bool cookies = true)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = cookies });
        client.DefaultRequestHeaders.Add("X-Stage1-Client", "10.20.0." + Interlocked.Increment(ref clients));
        return client;
    }

    public async Task<T> ReadAsync<T>(Func<DoAnDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<DoAnDbContext>());
    }

    public async Task SeedAsync(bool admins = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        if (sqlConnection is null)
        {
            if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new InvalidOperationException("Only SQLite memory is permitted by default.");
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.OpenConnectionAsync();
            var actual = db.Database.GetDbConnection().Database;
            if (!actual.StartsWith("DO_AN_STAGE1_TEST_", StringComparison.OrdinalIgnoreCase) ||
                actual != new SqlConnectionStringBuilder(sqlConnection).InitialCatalog || await db.Users.AnyAsync())
                throw new InvalidOperationException("Refusing SQL fixtures: target must be an approved test database with an existing schema and no Users.");
            // Never create/drop a SQL database or initialize its schema from this runner.
        }
        var roles = await db.Roles.ToDictionaryAsync(role => role.RoleCode);
        if (roles.Count == 0)
        {
            roles = AppRoles.All.ToDictionary(code => code, code => new Role { RoleCode = code, RoleName = code });
            db.Roles.AddRange(roles.Values);
        }
        if (!roles.Keys.Order().SequenceEqual(AppRoles.All.Order())) throw new InvalidOperationException("The test database must have exactly the four approved roles.");
        var deptA = new Department { DepartmentCode = "DA", DepartmentName = "Khoa kiểm tra A" };
        var deptB = new Department { DepartmentCode = "DB", DepartmentName = "Khoa kiểm tra B" };
        var classA = new Class { ClassName = "TEST_A", Major = new Major { MajorCode = "MA", MajorName = "Ngành kiểm tra A", Department = deptA } };
        var classB = new Class { ClassName = "TEST_B", Major = new Major { MajorCode = "MB", MajorName = "Ngành kiểm tra B", Department = deptB } };
        db.Classes.AddRange(classA, classB);
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        void Add(string name, string role)
        {
            var user = new User { FullName = "Fixture " + name, Email = name + "@example.invalid", IsActive = true, CreatedAt = DateTime.UtcNow,
                PhoneNumber = name == "student2" ? "0900000002" : "0900000001" };
            user.PasswordHash = hasher.HashPassword(user, Password);
            user.UserRoles.Add(new UserRole { Role = roles[role], AssignedAt = DateTime.UtcNow });
            if (role == AppRoles.Student) user.Student = new Student { StudentCode = name.ToUpperInvariant(), Class = name == "student2" ? classB : classA };
            if (role == AppRoles.Lecturer) user.Lecturer = new Lecturer { LecturerCode = "LEC", Department = deptA, MaxInternshipQuota = 0, MaxThesisQuota = 0 };
            if (role == AppRoles.Employer) user.CompanyCompanyNavigation = new Company { CompanyName = "Fixture company", VerificationStatus = "Approved" };
            db.Users.Add(user);
        }
        if (admins) { Add("admin", AppRoles.Admin); Add("admin2", AppRoles.Admin); }
        Add("student", AppRoles.Student); Add("student2", AppRoles.Student);
        Add("lecturer", AppRoles.Lecturer); Add("employer", AppRoles.Employer);
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        anchor?.Dispose();
        var resolved = Path.GetFullPath(TempRoot);
        var temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!resolved.StartsWith(temp, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(resolved).StartsWith("DoAnStage1-", StringComparison.Ordinal))
            throw new InvalidOperationException("Refusing cleanup outside the owned temporary directory.");
        if (Directory.Exists(resolved)) Directory.Delete(resolved, true);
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

    // Test-only SQL dialect adaptation. SQLite concurrency does not prove SQL Server locking.
    private sealed class LockAdapter : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.StartsWith("SELECT ", StringComparison.Ordinal) && command.CommandText.Contains("UPDLOCK"))
                command.CommandText = command.CommandText.Replace("dbo.", "").Replace(" WITH (UPDLOCK, HOLDLOCK)", "").Replace(" WITH (UPDLOCK,HOLDLOCK)", "");
            return ValueTask.FromResult(result);
        }
    }

    private sealed class ClientAddress : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app => {
            app.Use(async (context, continuation) => {
                if (IPAddress.TryParse(context.Request.Headers["X-Stage1-Client"].ToString(), out var address)) context.Connection.RemoteIpAddress = address;
                await continuation();
            });
            next(app);
        };
    }
}

#pragma warning disable CS0618
internal sealed class ChecksClock : TimeProvider, Microsoft.Extensions.Internal.ISystemClock
#pragma warning restore CS0618
{
    private DateTimeOffset now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => now;
    public DateTimeOffset UtcNow => now;
    public void Advance(TimeSpan duration) => now += duration;
}

// Counts commands only in the RAM fixture; never records SQL text or parameter values.
internal sealed class CheckCommandCounter : DbCommandInterceptor
{
    public bool FailAudit {get;set;}
    private int reads, writes, failures, timeouts;
    public int Reads => Volatile.Read(ref reads);
    public int Writes => Volatile.Read(ref writes);
    public int Failures => Volatile.Read(ref failures);
    public int SqlTimeouts => Volatile.Read(ref timeouts);
    public void Reset() { Interlocked.Exchange(ref reads, 0); Interlocked.Exchange(ref writes, 0); Interlocked.Exchange(ref failures,0); Interlocked.Exchange(ref timeouts,0); }
    private void Failed(CommandErrorEventData data)
    {
        Interlocked.Increment(ref failures);
        if(data.Exception is SqlException {Number:-2})Interlocked.Increment(ref timeouts);
    }
    public override void CommandFailed(DbCommand command,CommandErrorEventData data)=>Failed(data);
    public override Task CommandFailedAsync(DbCommand command,CommandErrorEventData data,CancellationToken cancellationToken=default){Failed(data);return Task.CompletedTask;}
    private void Count(DbCommand command)
    {
        if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)) Interlocked.Increment(ref reads);
        else Interlocked.Increment(ref writes);
    }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { Count(command); if(FailAudit&&command.CommandText.Contains("INSERT INTO [AuditLogs]",StringComparison.Ordinal))command.CommandText="THROW 51297, 'Synthetic SQL audit failure', 1;"; return ValueTask.FromResult(result); }
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result)
    {Count(command);return result;}
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData data,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Count(command); return ValueTask.FromResult(result); }
}

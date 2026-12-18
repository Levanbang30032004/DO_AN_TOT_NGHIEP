using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StudentAccountMailChecks;

internal static class SqlRestartCheck
{
    private const string Database = "DO_AN_STAGE1_TEST_STAGE3_20261128";
    private sealed record Receipt(Guid Batch, int Owner, int FirstId, int SecondId);

    public static async Task RunAsync(string phase, string folder)
    {
        if (phase is not ("interrupted" or "recover")) throw new ArgumentException("Unknown SQL rehearsal phase.");
        var server = Environment.GetEnvironmentVariable("STUDENT_MAIL_REHEARSAL_SERVER");
        if (server != "." && server != "(local)" && server != "localhost" &&
            !string.Equals(server, Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("This rehearsal requires the local default SQL Server instance.");
        var connection = new SqlConnectionStringBuilder {
            DataSource = server, InitialCatalog = Database, IntegratedSecurity = true,
            TrustServerCertificate = true, ConnectTimeout = 5
        }.ConnectionString;
        await using (var guard = new SqlConnection(connection))
        {
            await guard.OpenAsync();
            using var sql = guard.CreateCommand();
            sql.CommandText = "SELECT DB_NAME() + '|' + CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))";
            var actual = (string?)await sql.ExecuteScalarAsync();
            if (!string.Equals(actual, $"{Database}|{Environment.MachineName}", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The target is not the authorized local synthetic SQL database.");
        }
        await Stage3SchemaVerifier.VerifyAsync(connection);
        folder = Path.GetFullPath(folder);
        if (!Path.GetFileName(folder).StartsWith("student-mail-sql-restart-", StringComparison.Ordinal) ||
            string.Equals(Path.GetPathRoot(folder), folder, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use a dedicated rehearsal folder.");
        if (phase == "interrupted" && Directory.Exists(folder))
            throw new InvalidOperationException("Use a fresh rehearsal folder for a new run.");
        if (phase == "recover" && !File.Exists(Path.Combine(folder, "keys", "ready.marker")))
            throw new InvalidOperationException("No rehearsal key ring receipt.");
        Directory.CreateDirectory(folder);
        var keyDirectory = Directory.CreateDirectory(Path.Combine(folder, "keys"));
        // The two actual processes share a persistent DP key ring only for this synthetic rehearsal.
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StudentAccountEmail:Enabled"] = "true",
            ["StudentAccountEmail:Directory"] = Path.Combine(folder, "spool"),
            ["StudentAccountEmail:SendIntervalMs"] = "250",
            ["Email:Provider"] = "DevMail",
            ["Account:PublicBaseUrl"] = "http://localhost:5127"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        var keys = services.AddDataProtection().PersistKeysToFileSystem(keyDirectory).SetApplicationName("StudentAccountMail.SqlRestart.Test");
        if (OperatingSystem.IsWindows()) keys.ProtectKeysWithDpapi();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<IWebHostEnvironment>(new RehearsalEnvironment(folder));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<StudentHandoverStore>();
        services.AddSingleton<StudentAccountMailStore>();
        services.AddScoped<StudentAccountService>();
        services.AddScoped<StudentAccountMailService>();
        services.AddScoped<AccountService>();
        var smtp = new InterruptedSender(folder, phase == "interrupted");
        services.AddSingleton<IEmailSender>(smtp);
        services.AddDbContext<DoAnDbContext>(options => options.UseSqlServer(connection));
        services.AddSingleton(new Stage3SchemaState(true));
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var store = provider.GetRequiredService<StudentAccountMailStore>();
        var mail = scope.ServiceProvider.GetRequiredService<StudentAccountMailService>();
        var receiptPath = Path.Combine(folder, "rehearsal.json");
        Receipt receipt;
        if (phase == "interrupted")
        {
            var admin = await db.Users.AsNoTracking().Where(u => u.IsActive && u.Email.EndsWith(".invalid") &&
                u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin)).OrderBy(u => u.UserId).Select(u => u.UserId).FirstAsync();
            var group = await db.Classes.AsNoTracking().OrderBy(c => c.ClassId).Select(c => c.ClassName).FirstAsync();
            var nonce = Guid.NewGuid().ToString("N")[..10];
            StudentImportInput Student(int number) => new(number, $"MAILR{nonce}{number}", $"Sinh viên thử {number}",
                $"restart-{nonce}-{number}@example.invalid", group, "0900123456", GpaText: "3.25", AccumulatedCreditsText: "23");
            var result = await scope.ServiceProvider.GetRequiredService<StudentAccountService>().SaveAsync([Student(1), Student(2)], admin);
            if (result.NewAccounts is not { Length: 2 } recipients) throw new InvalidOperationException("Expected two newly provisioned synthetic accounts.");
            var batch = mail.Offer(admin, recipients) ?? throw new InvalidOperationException("No committed rehearsal batch.");
            receipt = new(batch, admin, recipients[0].UserId, recipients[1].UserId);
            if (!await mail.QueueAsync(admin, batch, retry: false)) throw new InvalidOperationException("Synthetic consent was not persisted.");
            await File.WriteAllTextAsync(receiptPath, JsonSerializer.Serialize(receipt));
            await File.WriteAllTextAsync(Path.Combine(keyDirectory.FullName, "ready.marker"), "synthetic SQL rehearsal");
        }
        else
        {
            receipt = JsonSerializer.Deserialize<Receipt>(await File.ReadAllTextAsync(receiptPath))!;
            var interrupted = store.ReadBatch(receipt.Batch) ?? throw new InvalidOperationException("Batch did not survive process exit.");
            if (store.ReadDelivery(interrupted, receipt.FirstId).Status != StudentMailStatus.Sending ||
                store.ReadDelivery(interrupted, receipt.SecondId).Status != StudentMailStatus.Pending)
                throw new InvalidOperationException("Durable interrupted and pending states not found.");
            var ids = new[] { receipt.FirstId, receipt.SecondId };
            if (await db.Students.CountAsync(row => ids.Contains(row.StudentId) && row.Gpa == 3.25m && row.AccumulatedCredits == 23) != 2)
                throw new InvalidOperationException("The original synthetic SQL accounts or academic fields do not match.");
        }

        using var worker = new StudentAccountMailWorker(store, provider.GetRequiredService<IServiceScopeFactory>(),
            config, provider.GetRequiredService<ILogger<StudentAccountMailWorker>>());
        await worker.StartAsync(CancellationToken.None);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            if (phase == "interrupted")
            {
                await worker.ExecuteTask!.WaitAsync(deadline.Token);
                throw new InvalidOperationException("Expected the synthetic sender to terminate the process.");
            }
            var batch = store.ReadBatch(receipt.Batch)!;
            while (store.ReadDelivery(batch, receipt.SecondId).Status != StudentMailStatus.Accepted)
                await Task.Delay(100, deadline.Token);
            if (store.ReadDelivery(batch, receipt.FirstId).Status != StudentMailStatus.Uncertain || smtp.Count != 1)
                throw new InvalidOperationException("The uncertain recipient was retried, or the pending recipient was not sent exactly once.");
            if (await db.Students.CountAsync(s => s.StudentId == receipt.FirstId || s.StudentId == receipt.SecondId) != 2)
                throw new InvalidOperationException("Reopening the queue recreated or lost SQL accounts.");
            Console.WriteLine("PASS: independent SQL Server process restart recovered the pending recipient once; interrupted recipient was not resent; two original synthetic accounts preserved.");
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }
    }

    private sealed class InterruptedSender(string folder, bool exit) : IEmailSender
    {
        private int count;
        public bool Available => true;
        public int Count => Volatile.Read(ref count);
        public Task SendAsync(OutgoingEmail message, CancellationToken cancellation = default)
        {
            if (!message.Recipient.EndsWith("@example.invalid", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The rehearsal sender refuses real addresses.");
            Interlocked.Increment(ref count);
            if (exit)
            {
                File.WriteAllText(Path.Combine(folder, "synthetic-accepted-before-exit.marker"), "fixed synthetic marker");
                Environment.Exit(73);
            }
            return Task.CompletedTask;
        }
    }

    private sealed class RehearsalEnvironment(string root) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "StudentAccountMail.SqlRestart.Test";
        public string ContentRootPath { get; set; } = root;
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Stage1Checks;

namespace StudentAccountMailChecks;

internal static class Entry
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--sql-restart-fixture")
        {
            await SqlRestartCheck.RunAsync(args[1], args[2]);
            return;
        }
        using var fixture = new TestApp();
        fixture.AdditionalConfiguration["Stage3:Enabled"] = "false";
        fixture.AdditionalConfiguration["Internship:Preferences:Enabled"] = "false";
        fixture.AdditionalConfiguration["Internship:PreferenceAllocation:Enabled"] = "false";
        fixture.AdditionalConfiguration["Supervision:Workflow:Enabled"] = "false";
        fixture.AdditionalConfiguration["StudentAccountEmail:Enabled"] = "false";
        await fixture.SeedAsync();
        var checks = new Checks(fixture);
        if (args.SequenceEqual(["--smtp-wire"]))
        {
            checks.That(await LoopbackSmtpCheck.RunAsync(), "Loopback SMTP receives one recipient and both text and HTML parts");
            return;
        }
        var smtp = new FakeSmtp();
        var settings = new Dictionary<string,string?>
        {
            ["StudentAccountEmail:Enabled"] = "true",
            ["StudentAccountEmail:Directory"] = Path.Combine(fixture.TempRoot, "student-mail"),
            ["StudentAccountEmail:SendIntervalMs"] = "250",
            ["Account:PublicBaseUrl"] = "http://localhost:5127",
            ["Email:Provider"] = "Smtp",
            ["Email:Smtp:Host"] = "127.0.0.1",
            ["Email:Smtp:Port"] = "587",
            ["Email:Smtp:From"] = "fixture@example.invalid",
            ["Notifications:Reminders:Enabled"] = "false"
        };
        using var factory = fixture.WithWebHostBuilder(web => {
            web.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
            web.ConfigureTestServices(services => {
                services.RemoveAll<ISmtpTransport>();
                services.AddSingleton<ISmtpTransport>(smtp);
            });
        });
        var options = new WebApplicationFactoryClientOptions { AllowAutoRedirect = false };
        if (args.SequenceEqual(["--browser-host"]))
        {
            await BrowserHost.RunAsync(factory, smtp);
            return;
        }
        if (args.Length != 0) throw new ArgumentException("Unknown synthetic test mode.");
        var clientNumber = 0;
        HttpClient Client()
        {
            var client = factory.CreateClient(options);
            client.DefaultRequestHeaders.Add("X-Stage1-Client", $"10.20.1.{Interlocked.Increment(ref clientNumber)}");
            return client;
        }
        using var administrator = Client();
        using var second = Client();
        using var ordinary = Client();
        checks.That(Checks.Redirect(await Checks.LoginInto(administrator, "admin")), "Admin signs in");
        checks.That(Checks.Redirect(await Checks.LoginInto(second, "admin2")), "Second Admin signs in");
        checks.That(Checks.Redirect(await Checks.LoginInto(ordinary, "student")), "Existing Student signs in");
        var store = factory.Services.GetRequiredService<StudentAccountMailStore>();
        var before = await LegacyData();

        var classId = await fixture.ReadAsync(db => db.Classes.Where(x => x.ClassName == "TEST_A").Select(x => x.ClassId).SingleAsync());
        var manualPage = "/Admin/Students/Create";
        var manualResult = await Checks.Post(administrator, manualPage, manualPage, new() {
            ["ClassId"] = classId.ToString(CultureInfo.InvariantCulture), ["StudentCode"] = "MAIL_MANUAL",
            ["FullName"] = "Sinh viên <Thử> & Kiểm", ["Email"] = "manual@example.invalid", ["PhoneNumber"] = "0900010001",
            ["GpaText"] = "3.75", ["AccumulatedCreditsText"] = "22"
        });
        var manualHtml = await manualResult.Content.ReadAsStringAsync();
        var manual = BatchId(manualHtml);
        var manualPath = Details(manual);
        checks.That(manualResult.IsSuccessStatusCode && smtp.Accepted.IsEmpty, "Manual creation does not send mail before consent");
        checks.That((await second.GetAsync(manualPath)).StatusCode == HttpStatusCode.NotFound, "Another Admin cannot open the batch");
        checks.That(Checks.Denied(await ordinary.GetAsync(manualPath)), "Student cannot open Admin mail details");
        checks.That(Checks.Denied(await ordinary.PostAsync("/Admin/StudentAccountEmails/Queue/" + manual, Checks.Form(("confirm","true")))),
            "Student cannot queue email");
        using var download = await Checks.Post(administrator, manualPath, "/Admin/Students/DownloadHandover",
            new() { ["token"] = Checks.Field(manualHtml, "token") });
        checks.That(download.IsSuccessStatusCode, "New account can still download the ordinary Excel handover");
        using var handoverStream = await download.Content.ReadAsStreamAsync();
        using var handover = new XLWorkbook(handoverStream);
        var initialPassword = handover.Worksheets.First().Cell(2, 5).GetString();
        checks.That(!string.IsNullOrWhiteSpace(initialPassword), "Handover contains the initial password");
        smtp.RejectPermanent["manual@example.invalid"] = true;
        await Queue(manual, confirm: false);
        checks.That(store.ReadBatch(manual)!.QueuedAt is null, "Unchecked consent does not queue");
        await Queue(manual);
        await Queue(manual);
        await WaitUntil(() => store.ReadDelivery(store.ReadBatch(manual)!, store.ReadBatch(manual)!.Recipients.Single().UserId).Status == StudentMailStatus.Failed);
        checks.That(smtp.Attempts.Count(x => x.Recipient == "manual@example.invalid") == 1, "Duplicate consent does not send twice or retry permanent rejection");
        var rejectedToken = LinkToken(smtp.Attempts.Single(x => x.Recipient == "manual@example.invalid"));
        smtp.RejectPermanent.TryRemove("manual@example.invalid", out _);
        await Checks.Post(administrator, manualPath, "/Admin/StudentAccountEmails/Retry/" + manual, new() { ["confirm"] = "true" });
        await WaitUntil(() => smtp.Accepted.Any(x => x.Recipient == "manual@example.invalid"));
        var delivered = smtp.Accepted.Single(x => x.Recipient == "manual@example.invalid");
        var token = LinkToken(delivered);
        checks.That(delivered.Html.Contains("&lt;Th") && delivered.Html.Contains("&amp;") && delivered.PlainText!.Contains("MAIL_MANUAL") &&
            !delivered.Html.Contains(initialPassword, StringComparison.Ordinal), "Email is personalized, escaped, multipart-ready and contains no initial password");
        var setup = "/Account/SetStudentAccountPassword";
        using var recipientClient = Client();
        checks.That((await recipientClient.GetAsync(setup)).IsSuccessStatusCode, "Public setup page renders without consuming link");
        var newPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "Aa1!";
        checks.That(!Checks.Redirect(await Set(rejectedToken)), "Old link is invalid after retry");
        checks.That(!Checks.Redirect(await Set((token[0] == 'A' ? "B" : "A") + token[1..])), "Tampered token is rejected");
        checks.That(Checks.Redirect(await Set(token)), "Valid link sets password");
        checks.That(!Checks.Redirect(await Set(token)), "Replaying the link fails");
        using var loginOld = Client();
        using var loginNew = Client();
        checks.That(!Checks.Redirect(await Checks.LoginInto(loginOld, "manual", initialPassword)) &&
            Checks.Redirect(await Checks.LoginInto(loginNew, "manual", newPassword)), "New password works and original Excel password fails");
        checks.That(Checks.Decode(await administrator.GetStringAsync(manualPath)).Contains("Đã thiết lập", StringComparison.Ordinal),
            "Admin sees the completed password setup");

        var importOne = await Import("MAIL_ONE", 1, false);
        smtp.TemporaryFailures["mail_one1@example.invalid"] = 1;
        await Queue(importOne);
        await WaitUntil(() => smtp.Attempts.Any(x => x.Recipient == "mail_one1@example.invalid"));
        fixture.Clock.Advance(TimeSpan.FromMinutes(2));
        await WaitUntil(() => smtp.Accepted.Any(x => x.Recipient == "mail_one1@example.invalid"));
        checks.That(smtp.Attempts.Count(x => x.Recipient == "mail_one1@example.invalid") == 2, "Temporary SMTP failure retries with backoff");
        var expiring = LinkToken(smtp.Accepted.Single(x => x.Recipient == "mail_one1@example.invalid"));
        fixture.Clock.Advance(TimeSpan.FromMinutes(31));
        checks.That(!Checks.Redirect(await Set(expiring)), "Token expires after 30 minutes");

        var ten = await Import("MAIL_TEN", 10, true);
        await Queue(ten);
        await WaitUntil(() => smtp.Accepted.Count(x => x.Recipient.StartsWith("mail_ten", StringComparison.Ordinal)) == 10);
        var bulk = await Import("MAIL_BULK", 318, true);
        checks.That(smtp.Accepted.All(x => !x.Recipient.StartsWith("mail_bulk", StringComparison.Ordinal)), "Bulk import does not send before confirmation");
        await Queue(bulk);
        await WaitUntil(() => smtp.Accepted.Count(x => x.Recipient.StartsWith("mail_bulk", StringComparison.Ordinal)) == 318,
            TimeSpan.FromMinutes(4));
        var roster = store.ReadBatch(bulk)!.Recipients;
        checks.That(roster.Length == 318 && roster.All(row => smtp.Accepted.Count(m =>
            m.Recipient == row.Email && m.PlainText!.Contains(row.Code, StringComparison.Ordinal)) == 1), "318 generated recipients get exactly one matching email");
        checks.That(smtp.Accepted.All(x => x.Recipient.EndsWith(".invalid", StringComparison.Ordinal)) &&
            smtp.Accepted.All(x => x.Recipient != "student@example.invalid"), "Excluded rows and existing accounts get no mail");
        checks.That(await LegacyData() == before, "Existing Student credentials, GPA, credits and business counts are unchanged");
        checks.That(await fixture.ReadAsync(db => db.Students.AnyAsync(s => s.StudentCode == "MAIL_BULK1" && s.Gpa == 3.25m && s.AccumulatedCredits == 23)),
            "Academic fields persist for new imports only");

        var interrupted = await Import("MAIL_CRASH", 1, false);
        using (var lease = await SenderLease())
        {
            using var locker = await store.LockAsync();
            var batch = store.ReadBatch(interrupted)!;
            store.SaveBatch(batch with { QueuedAt = fixture.Clock.GetUtcNow() });
            store.SaveDelivery(interrupted, batch.Recipients.Single().UserId, new(StudentMailStatus.Sending, 1, LinkVersion: Guid.NewGuid()));
        }
        await WaitUntil(() => store.ReadDelivery(store.ReadBatch(interrupted)!, store.ReadBatch(interrupted)!.Recipients.Single().UserId).Status == StudentMailStatus.Uncertain);
        checks.That(smtp.Attempts.All(x => !x.Recipient.StartsWith("mail_crash", StringComparison.Ordinal)),
            "An interrupted SMTP attempt becomes uncertain and is not sent again");
        Console.WriteLine($"Passed: {checks.Passed}; isolated SQLite, synthetic SMTP transport, no Internet.");

        async Task<FileStream> SenderLease()
        {
            FileStream? stream = null;
            await WaitUntil(() => (stream = store.TryBecomeSender()) is not null);
            return stream!;
        }

        async Task<Guid> Import(string prefix, int count, bool addRejected)
        {
            var path = "/Admin/Students/Import";
            using var xlsx = new XLWorkbook();
            var sheet = xlsx.AddWorksheet("SinhVien");
            var titles = new[] { "MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai", "GPA", "TinChiTichLuy" };
            for (var i = 0; i < titles.Length; i++) sheet.Cell(1, i + 1).Value = titles[i];
            for (var i = 1; i <= count; i++) Row(i + 1, prefix + i, prefix.ToLowerInvariant() + i + "@example.invalid");
            if (addRejected)
            {
                Row(count + 2, "STUDENT", "student@example.invalid");
                Row(count + 3, prefix + "_BAD", "invalid-email");
            }
            using var bytes = new MemoryStream();
            xlsx.SaveAs(bytes);
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(Checks.Token(await administrator.GetStringAsync(path))), "__RequestVerificationToken");
            form.Add(new ByteArrayContent(bytes.ToArray()), "file", "synthetic.xlsx");
            using var preview = await administrator.PostAsync("/Admin/Students/Preview", form);
            var html = await preview.Content.ReadAsStringAsync();
            var previewId = Checks.Field(html, "previewId");
            checks.That(preview.IsSuccessStatusCode && previewId.Length > 0, $"Excel preview for {count} new rows");
            using var save = await administrator.PostAsync("/Admin/Students/ConfirmImport", Checks.Form(
                ("__RequestVerificationToken", Checks.Token(html)), ("previewId", previewId)));
            var result = await save.Content.ReadAsStringAsync();
            var id = BatchId(result);
            checks.That(save.IsSuccessStatusCode && store.ReadBatch(id)!.Recipients.Length == count, $"Committed batch for {count} new rows excludes rejected rows");
            return id;

            void Row(int row, string code, string email)
            {
                sheet.Cell(row, 1).Value = code;
                sheet.Cell(row, 2).Value = "Sinh viên " + code;
                sheet.Cell(row, 3).Value = email;
                sheet.Cell(row, 4).Value = "TEST_A";
                sheet.Cell(row, 5).Value = "0900010001";
                sheet.Cell(row, 6).Value = 3.25;
                sheet.Cell(row, 7).Value = 23;
            }
        }

        async Task Queue(Guid id, bool confirm = true)
        {
            using var response = await Checks.Post(administrator, Details(id), "/Admin/StudentAccountEmails/Queue/" + id,
                new() { ["confirm"] = confirm ? "true" : "false" });
            if (!Checks.Redirect(response)) throw new InvalidOperationException("Queue did not return the details redirect.");
        }

        Task<HttpResponseMessage> Set(string value) => Checks.Post(recipientClient, setup, setup, new() {
            ["Token"] = value, ["NewPassword"] = newPassword, ["ConfirmPassword"] = newPassword
        });
        static string Details(Guid id) => "/Admin/StudentAccountEmails/Details/" + id;

        static Guid BatchId(string html)
        {
            var match = Regex.Match(Checks.Decode(html), @"/Admin/StudentAccountEmails/Details/([a-f0-9-]{36})", RegexOptions.IgnoreCase);
            return Guid.TryParse(match.Groups[1].Value, out var id) ? id : throw new InvalidOperationException("Missing new mail batch.");
        }
        static string LinkToken(OutgoingEmail message) =>
            Regex.Match(Checks.Decode(message.Html), @"SetStudentAccountPassword#([A-Za-z0-9_-]+)").Groups[1].Value;

        async Task<string> LegacyData() => await fixture.ReadAsync(async db =>
        {
            var old = await db.Students.Where(x => x.StudentCode.StartsWith("STUDENT")).OrderBy(x => x.StudentId).Select(x => new
            {
                x.StudentId, x.StudentCode, x.Gpa, x.AccumulatedCredits, x.StudentNavigation.Email, x.StudentNavigation.PasswordHash
            }).ToListAsync();
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                old, Placements = await db.InternshipPlacements.CountAsync(), Groups = await db.ThesisGroups.CountAsync()
            });
        });

        static async Task WaitUntil(Func<bool> predicate, TimeSpan? timeout = null)
        {
            var stop = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(25));
            while (!predicate())
            {
                if (DateTime.UtcNow >= stop) throw new TimeoutException("Synthetic mail state did not advance.");
                await Task.Delay(150);
            }
        }
    }
}

sealed class FakeSmtp : ISmtpTransport
{
    public ConcurrentQueue<OutgoingEmail> Attempts { get; } = new();
    public ConcurrentQueue<OutgoingEmail> Accepted { get; } = new();
    public ConcurrentDictionary<string, bool> RejectPermanent { get; } = new();
    public ConcurrentDictionary<string, int> TemporaryFailures { get; } = new();

    public Task SendAsync(SmtpSettings settings, OutgoingEmail message, CancellationToken cancellation)
    {
        if (settings.Host != "127.0.0.1" || !message.Recipient.EndsWith(".invalid", StringComparison.Ordinal))
            throw new Exception("Synthetic transport refused an external recipient or host.");
        Attempts.Enqueue(message);
        if (RejectPermanent.ContainsKey(message.Recipient)) throw new SmtpException(SmtpStatusCode.MailboxUnavailable);
        if (TemporaryFailures.TryRemove(message.Recipient, out _)) throw new SmtpException(SmtpStatusCode.MailboxBusy);
        Accepted.Enqueue(message);
        return Task.CompletedTask;
    }
}

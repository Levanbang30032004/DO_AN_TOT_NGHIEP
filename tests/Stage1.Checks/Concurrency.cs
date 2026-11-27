using System.Net;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace Stage1Checks;

internal static class Concurrency
{
    public static async Task Run(Checks c, bool useExistingApp = false)
    {
        using var ownedApp = useExistingApp ? null : new TestApp();
        var app = ownedApp ?? c.App;
        if (ownedApp is not null) await app.SeedAsync();
        var provider = app.IsSqlServer ? "SQL Server" : "SQLite";
        var scopeChecks = new Checks(app, c);
        using var a = await scopeChecks.Login("admin");
        using var sameAdmin = await scopeChecks.Login("admin");
        using var b = await scopeChecks.Login("admin2");
        var target = await scopeChecks.Id("student");
        var listA = await a.GetStringAsync("/Admin/Students?search=STUDENT");
        var listB = await b.GetStringAsync("/Admin/Students?search=STUDENT");
        var version = Checks.Field(listA, "passwordVersion");
        var reissues = await Task.WhenAll(a.PostAsync("/Admin/Students/ReissuePassword/" + target,
                Checks.Form(("__RequestVerificationToken", Checks.Token(listA)), ("passwordVersion", version))),
            b.PostAsync("/Admin/Students/ReissuePassword/" + target,
                Checks.Form(("__RequestVerificationToken", Checks.Token(listB)), ("passwordVersion", version))));
        var issued = await Task.WhenAll(reissues.Select(async response => Checks.Field(await response.Content.ReadAsStringAsync(), "token")));
        c.That(issued.Count(token => token.Length == 43) == 1 && await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.ActionType == "Account.InitialPasswordReissued" &&
            l.EntityId == target.ToString())) == 1, "Concurrent reissue produces exactly one password change and one handover in " + provider);

        var preview = await Students.Preview(a, Students.Workbook([["CONCURRENT", "Concurrent import", "concurrent@example.invalid", "TEST_A", ""]]));
        var previewId = Checks.Field(await preview.Content.ReadAsStringAsync(), "previewId");
        var pageA = await a.GetStringAsync("/Admin/Students/Import");
        var pageB = await sameAdmin.GetStringAsync("/Admin/Students/Import");
        var confirms = await Task.WhenAll(a.PostAsync("/Admin/Students/ConfirmImport", Checks.Form(("__RequestVerificationToken", Checks.Token(pageA)), ("previewId", previewId))),
            sameAdmin.PostAsync("/Admin/Students/ConfirmImport", Checks.Form(("__RequestVerificationToken", Checks.Token(pageB)), ("previewId", previewId))));
        var confirmations = await Task.WhenAll(confirms.Select(async response => Checks.Decode(await response.Content.ReadAsStringAsync())));
        c.That(confirmations.Count(html => html.Contains("Đã lưu 1 sinh viên")) == 1 &&
            await app.ReadAsync(db => db.Users.CountAsync(u => u.Email == "concurrent@example.invalid")) == 1,
            "Concurrent confirmation consumes a preview only once");
        using var publicClient = app.Client();
        await Checks.Post(publicClient, "/Account/RegisterEmployer", "/Account/RegisterEmployer", new() {
            ["FullName"] = "Concurrent company", ["Email"] = "concurrent-company@example.invalid", ["PhoneNumber"] = "0900000060",
            ["CompanyName"] = "Concurrent company", ["TaxCode"] = "CONCURRENT", ["Address"] = "Fixture address",
            ["Password"] = TestApp.Password, ["ConfirmPassword"] = TestApp.Password });
        var company = await scopeChecks.Id("concurrent-company");
        var review = "/Admin/Registrations/Review/" + company;
        var reviewA = await a.GetStringAsync(review); var reviewB = await b.GetStringAsync(review);
        var decisions = await Task.WhenAll(a.PostAsync("/Admin/Registrations/Approve/" + company, Checks.Form(("__RequestVerificationToken", Checks.Token(reviewA)), ("Verified", "true"))),
            b.PostAsync("/Admin/Registrations/Approve/" + company, Checks.Form(("__RequestVerificationToken", Checks.Token(reviewB)), ("Verified", "true"))));
        c.That(decisions.Count(Checks.Redirect) == 1 && decisions.Count(r => r.StatusCode == HttpStatusCode.Conflict) == 1 &&
            await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.EntityId == company.ToString() && l.EntityName == "AccountRegistration" && l.ActionType == "Registration.Approved")) == 1,
            "Concurrent company review creates exactly one approval in " + provider);
        var aId = await scopeChecks.Id("admin"); var bId = await scopeChecks.Id("admin2");
        var aEdit = await a.GetStringAsync("/Admin/Accounts/Edit/" + bId);
        var bEdit = await b.GetStringAsync("/Admin/Accounts/Edit/" + aId);
        var locks = await Task.WhenAll(a.PostAsync("/Admin/Accounts/SetStatus/" + bId,
                Checks.Form(("__RequestVerificationToken", Checks.Token(aEdit)), ("Version", Checks.Field(aEdit, "Version")), ("Activate", "false"))),
            b.PostAsync("/Admin/Accounts/SetStatus/" + aId,
                Checks.Form(("__RequestVerificationToken", Checks.Token(bEdit)), ("Version", Checks.Field(bEdit, "Version")), ("Activate", "false"))));
        c.That(locks.All(r => r.StatusCode != HttpStatusCode.InternalServerError) && await app.ReadAsync(db => db.Users.CountAsync(u => u.IsActive &&
            u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin))) >= 1, "Concurrent cross-locking never removes the final active Admin in " + provider);

        using var cliApp = new TestApp(); await cliApp.SeedAsync(admins: false);
        var originalOutput = Console.Out;
        using var output = new StringWriter();
        using var inputA = new StringReader("cli-a@example.invalid\nCLI A\n" + TestApp.Password + "\n" + TestApp.Password + "\n");
        using var inputB = new StringReader("cli-b@example.invalid\nCLI B\n" + TestApp.Password + "\n" + TestApp.Password + "\n");
        try
        {
            Console.SetOut(output);
            await Task.WhenAll(Task.Run(() => AdminBootstrap.RunAsync(cliApp.Services, inputA)), Task.Run(() => AdminBootstrap.RunAsync(cliApp.Services, inputB)));
        }
        finally { Console.SetOut(originalOutput); }
        c.That(await cliApp.ReadAsync(db => db.Users.CountAsync(u => u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin))) == 1,
            "Concurrent bootstrap attempts produce only one first Admin in SQLite");
    }
}

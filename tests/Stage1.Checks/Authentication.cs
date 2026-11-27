using DoAnTotNghiep.Features.Account.Services;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Stage1Checks;

internal static class Authentication
{
    public static async Task Run(Checks c)
    {
        using var anonymous = c.App.Client();
        c.That(Checks.Denied(await anonymous.GetAsync("/Admin")), "Anonymous users cannot enter a dashboard");
        var missing = await anonymous.PostAsync("/Account/Login", Checks.Form(("Email", "student@example.invalid"), ("Password", TestApp.Password)));
        c.That(Checks.Redirect(missing) && missing.Headers.Location?.ToString().Contains("formExpired") == true && Checks.SessionCookie(missing) == "",
            "A login without CSRF cannot authenticate and returns to a fresh login form");
        using var otherBrowser = c.App.Client();
        var wrongToken = Checks.Token(await anonymous.GetStringAsync("/Account/Login"));
        await otherBrowser.GetStringAsync("/Account/Login");
        var mismatched = await otherBrowser.PostAsync("/Account/Login", Checks.Form(("__RequestVerificationToken", wrongToken),
            ("Email", "student@example.invalid"), ("Password", TestApp.Password)));
        c.That(Checks.Redirect(mismatched) && Checks.SessionCookie(mismatched) == "", "A token from another browser cannot bypass login CSRF");
        foreach (var (name, role) in new[] { ("admin", AppRoles.Admin), ("student", AppRoles.Student), ("lecturer", AppRoles.Lecturer), ("employer", AppRoles.Employer) })
        {
            using var client = await c.Login(name);
            foreach (var target in AppRoles.All)
            {
                var response = await client.GetAsync(AppRoles.Dashboard(target));
                c.That(target == role ? response.StatusCode == HttpStatusCode.OK : Checks.Denied(response), role + " -> " + target + " follows the 4x4 role matrix");
            }
            var page = await client.GetStringAsync("/Account/ChangePassword");
            var logoutWithoutCsrf = await client.PostAsync("/Account/Logout", Checks.Form(("unused", "x")));
            c.That(logoutWithoutCsrf.StatusCode == HttpStatusCode.BadRequest && (await client.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK,
                role + " logout requires a valid CSRF token");
            var logout = await client.PostAsync("/Account/Logout", Checks.Form(("__RequestVerificationToken", Checks.Token(page))));
            c.That(Checks.Redirect(logout) && Checks.Denied(await client.GetAsync(AppRoles.Dashboard(role))), role + " logout removes dashboard access");
        }
        using var externalReturn = c.App.Client();
        var returned = await Checks.LoginInto(externalReturn, "student", returnUrl: "https://outside.invalid/steal");
        c.That(returned.Headers.Location?.ToString() == "/Student", "An external ReturnUrl cannot redirect outside the application");
        var ownId = await c.Id("student"); var otherId = await c.Id("student2");
        var ownProfile = Checks.Decode(await externalReturn.GetStringAsync("/Account/Profile?userId=" + otherId));
        c.That(ownProfile.Contains("student@example.invalid") && !ownProfile.Contains("student2@example.invalid"), "A query-string user ID cannot expose another student's profile");
        var originalClass = await c.App.ReadAsync(db => db.Students.Where(s => s.StudentId == ownId).Select(s => s.ClassId).SingleAsync());
        var changed = await Checks.Post(externalReturn, "/Account/EditProfile", "/Account/EditProfile", new() {
            ["PhoneNumber"] = "0900000077", ["Skills"] = "Fixture skills", ["UserId"] = otherId.ToString(), ["Email"] = "hijack@example.invalid",
            ["StudentCode"] = "HIJACK", ["ClassId"] = "99999", ["Gpa"] = "4" });
        c.That(Checks.Redirect(changed) && await c.App.ReadAsync(db => db.Users.Where(u => u.UserId == ownId).AllAsync(u =>
            u.Email == "student@example.invalid" && u.PhoneNumber == "0900000077" && u.Student!.ClassId == originalClass && u.Student.StudentCode == "STUDENT" && u.Student.Gpa == null)) &&
            await c.App.ReadAsync(db => db.Users.Where(u => u.UserId == otherId).Select(u => u.PhoneNumber).SingleAsync()) == "0900000002",
            "Student edits only its own phone/skills; forged identity and academic fields are ignored");
        c.That(Checks.Denied(await externalReturn.GetAsync("/Admin/Accounts/Edit/" + otherId)), "Student cannot use an Admin edit URL for another user");
        using var oldStudent = await c.Login("student");
        var wrongCurrent = await Checks.Post(externalReturn, "/Account/ChangePassword", "/Account/ChangePassword", new() {
            ["CurrentPassword"] = "Wrong_password!", ["NewPassword"] = "Voluntary_Stage1_2026!", ["ConfirmPassword"] = "Voluntary_Stage1_2026!" });
        c.That(!Checks.Redirect(wrongCurrent) && (await oldStudent.GetAsync("/Student")).StatusCode == HttpStatusCode.OK, "A wrong current password cannot change a Student password");
        var passwordChange = await Checks.Post(externalReturn, "/Account/ChangePassword", "/Account/ChangePassword", new() {
            ["CurrentPassword"] = TestApp.Password, ["NewPassword"] = "Voluntary_Stage1_2026!", ["ConfirmPassword"] = "Voluntary_Stage1_2026!" });
        c.That(Checks.Redirect(passwordChange) && (await externalReturn.GetAsync("/Student")).StatusCode == HttpStatusCode.OK && Checks.Denied(await oldStudent.GetAsync("/Student")),
            "Voluntary password change keeps the current session and revokes another existing cookie");

        using var recoverySession = await c.Login("lecturer");
        var forgot = await Checks.Post(anonymous, "/Account/ForgotPassword", "/Account/ForgotPassword", new() { ["Email"] = "lecturer@example.invalid" });
        var unknown = await Checks.Post(otherBrowser, "/Account/ForgotPassword", "/Account/ForgotPassword", new() { ["Email"] = "absent@example.invalid" });
        var mails = Directory.GetFiles(c.App.MailDirectory, "*.html");
        c.That(Checks.Redirect(forgot) && forgot.Headers.Location == unknown.Headers.Location && mails.Length == 1,
            "Forgot-password returns the same public result for existing and unknown emails, with only one local fixture email");
        var mail = await File.ReadAllTextAsync(mails.Single());
        var link = new Uri(Checks.Decode(Regex.Match(mail, "href=\"([^\"]+)\"").Groups[1].Value));
        c.That(link.Host == "stage1.invalid", "Recovery links use configured PublicBaseUrl rather than the request Host");
        var token = QueryHelpers.ParseQuery(link.Query)["token"].ToString();
        using (var scope = c.App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DoAnTotNghiep.Data.DoAnDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "lecturer@example.invalid");
            var protection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var payload = JsonSerializer.SerializeToUtf8Bytes(new { UserId = user.UserId, PasswordVersion = AccountClaims.Version(user.PasswordHash) });
            var expired = WebEncoders.Base64UrlEncode(protection.CreateProtector("DoAnTotNghiep.PasswordReset.v1").ToTimeLimitedDataProtector()
                .Protect(payload, DateTimeOffset.UtcNow.AddMinutes(-1)));
            var service = scope.ServiceProvider.GetRequiredService<PasswordRecoveryService>();
            c.That(await service.ValidateAsync("malformed-token") is null && await service.ValidateAsync(expired) is null, "Malformed and expired recovery tokens are rejected");
        }
        using var resetA = c.App.Client(); using var resetB = c.App.Client();
        var resetPage = "/Account/ResetPassword?token=" + Uri.EscapeDataString(token);
        var passwords = new[] { "Recovered_Stage1_A_2026!", "Recovered_Stage1_B_2026!" };
        var resetPages = new[] { await resetA.GetStringAsync(resetPage), await resetB.GetStringAsync(resetPage) };
        var resetResponses = await Task.WhenAll(resetA.PostAsync("/Account/ResetPassword", Checks.Form(("__RequestVerificationToken", Checks.Token(resetPages[0])),
                ("Token", token), ("NewPassword", passwords[0]), ("ConfirmPassword", passwords[0]))),
            resetB.PostAsync("/Account/ResetPassword", Checks.Form(("__RequestVerificationToken", Checks.Token(resetPages[1])),
                ("Token", token), ("NewPassword", passwords[1]), ("ConfirmPassword", passwords[1]))));
        c.That(resetResponses.Count(Checks.Redirect) == 1, "A recovery token permits exactly one successful concurrent reset in " + (c.App.IsSqlServer ? "SQL Server" : "SQLite"));
        c.That(Checks.Denied(await recoverySession.GetAsync("/Lecturer")), "Recovery invalidates an old Lecturer cookie");
        var winner = Array.FindIndex(resetResponses, Checks.Redirect);
        using var recovered = await c.Login("lecturer", passwords[winner]);
        c.That((await recovered.GetAsync("/Lecturer")).StatusCode == HttpStatusCode.OK, "The password from the successful recovery works");
        var replay = await Checks.Post(resetA, "/Account/Login", "/Account/ResetPassword", new() {
            ["Token"] = token, ["NewPassword"] = "Replay_Stage1_2026!", ["ConfirmPassword"] = "Replay_Stage1_2026!" });
        c.That(!Checks.Redirect(replay), "A used recovery token cannot be replayed");
        await PasswordRoles(c);
    }

    private static async Task PasswordRoles(Checks c)
    {
        using var app = new TestApp(); await app.SeedAsync();
        var checks = new Checks(app, c);
        foreach (var (name, role) in new[] { ("admin", AppRoles.Admin), ("student", AppRoles.Student), ("lecturer", AppRoles.Lecturer), ("employer", AppRoles.Employer) })
        {
            using var current = await checks.Login(name);
            using var previous = await checks.Login(name);
            var password = "Changed_" + name + "_2026!";
            var response = await Checks.Post(current, "/Account/ChangePassword", "/Account/ChangePassword", new() {
                ["CurrentPassword"] = TestApp.Password, ["NewPassword"] = password, ["ConfirmPassword"] = password });
            c.That(Checks.Redirect(response) && (await current.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK,
                role + " can voluntarily change password and keep the current role/session");
            c.That(Checks.Denied(await previous.GetAsync(AppRoles.Dashboard(role))), role + " password change invalidates a different existing cookie");
            using var fresh = await checks.Login(name, password);
            c.That((await fresh.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK, role + " signs in using the new password");

            var previousMail = Directory.Exists(app.MailDirectory) ? Directory.GetFiles(app.MailDirectory, "*.html") : [];
            using var recovery = app.Client();
            var forgot = await Checks.Post(recovery, "/Account/ForgotPassword", "/Account/ForgotPassword", new() { ["Email"] = name + "@example.invalid" });
            var newMail = Directory.GetFiles(app.MailDirectory, "*.html").Except(previousMail).ToArray();
            c.That(Checks.Redirect(forgot) && newMail.Length == 1, role + " receives one local recovery email");
            var html = await File.ReadAllTextAsync(newMail.Single());
            var link = new Uri(Checks.Decode(Regex.Match(html, "href=\"([^\"]+)\"").Groups[1].Value));
            var token = QueryHelpers.ParseQuery(link.Query)["token"].ToString();
            var recoveredPassword = "Recovered_" + name + "_2026!";
            var reset = await Checks.Post(recovery, link.PathAndQuery, "/Account/ResetPassword", new() {
                ["Token"] = token, ["NewPassword"] = recoveredPassword, ["ConfirmPassword"] = recoveredPassword });
            c.That(Checks.Redirect(reset) && reset.Headers.Location?.ToString() == "/Account/Login", role + " resets its password through the local recovery form");
            c.That(Checks.Denied(await current.GetAsync(AppRoles.Dashboard(role))) && Checks.Denied(await fresh.GetAsync(AppRoles.Dashboard(role))),
                role + " recovery invalidates all existing sessions");
            using var recovered = await checks.Login(name, recoveredPassword);
            c.That((await recovered.GetAsync(AppRoles.Dashboard(role))).StatusCode == HttpStatusCode.OK, role + " retains its valid dashboard after recovery");
            using var oldPassword = app.Client();
            var oldLogin = await Checks.LoginInto(oldPassword, name, password);
            c.That(!Checks.Redirect(oldLogin) && Checks.SessionCookie(oldLogin) == "", role + " cannot sign in with its password from before recovery");
            var replay = await Checks.Post(recovery, "/Account/Login", "/Account/ResetPassword", new() {
                ["Token"] = token, ["NewPassword"] = "Replay_" + name + "_2026!", ["ConfirmPassword"] = "Replay_" + name + "_2026!" });
            c.That(!Checks.Redirect(replay), role + " cannot reuse its recovery token");
        }
    }
}

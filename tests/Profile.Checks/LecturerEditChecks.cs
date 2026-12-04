using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ProfileChecks;

internal static class LecturerEditChecks
{
    public static async Task Run(TestApp app, Checks c)
    {
        var id = await c.Id("lecturer");
        var studentId = await c.Id("student");
        async Task<string> State() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            User = await db.Users.Where(u => u.UserId == id).Select(u => new { u.FullName, u.Email, u.PhoneNumber }).SingleAsync(),
            Professional = await db.Lecturers.Where(l => l.LecturerId == id).Select(l => new { l.AcademicDegree, l.Specialization }).SingleAsync(),
            Audits = await db.AuditLogs.CountAsync()
        }));
        async Task<string> Protected() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Users = await db.Users.OrderBy(u => u.UserId).Select(u => new { u.UserId, u.IsActive, u.PasswordHash, u.CreatedAt }).ToArrayAsync(),
            Roles = await db.UserRoles.OrderBy(u => u.UserId).ThenBy(u => u.RoleId).Select(u => new { u.UserId, u.RoleId }).ToArrayAsync(),
            Lecturers = await db.Lecturers.OrderBy(l => l.LecturerId).Select(l => new { l.LecturerId, l.LecturerCode, l.DepartmentId, l.MaxInternshipQuota, l.MaxThesisQuota }).ToArrayAsync(),
            Students = await db.Students.OrderBy(s => s.StudentId).Select(s => new { s.StudentId, s.StudentCode, s.ClassId, s.Gpa, s.TrainingProgramVersionId, s.AccumulatedCredits }).ToArrayAsync()
        }));
        var protectedBaseline = await Protected();
        using var client = await c.Login("lecturer");
        async Task<Dictionary<string, string>> Form()
        {
            var html = await client.GetStringAsync("/Account/EditProfile");
            return new() {
                ["__RequestVerificationToken"] = Checks.Token(html), ["EditVersion"] = Checks.Field(html, "EditVersion"),
                ["FullName"] = Checks.Field(html, "FullName"), ["Email"] = Checks.Field(html, "Email"),
                ["PhoneNumber"] = Checks.Field(html, "PhoneNumber"), ["AcademicDegree"] = Checks.Field(html, "AcademicDegree"),
                ["Specialization"] = await app.ReadAsync(db => db.Lecturers.Where(l => l.LecturerId == id).Select(l => l.Specialization).SingleAsync()) ?? ""
            };
        }
        var attempt = 0;
        async Task<HttpResponseMessage> Submit(Dictionary<string,string> form)
        {
            // Independent synthetic clients retain cookies; production rate limiting stays enabled.
            client.DefaultRequestHeaders.Remove("X-Stage1-Client");
            client.DefaultRequestHeaders.Add("X-Stage1-Client", "10.29.0." + ++attempt);
            return await client.PostAsync("/Account/EditProfile", Checks.Form(form));
        }

        var initial = await Form();
        c.That(initial["EditVersion"].Length == 64 && initial["AcademicDegree"] == "Thạc sĩ", "Lecturer edit loads its current identity, professional data and version");
        var baseline = await State();
        var noCsrf = new Dictionary<string,string>(initial); noCsrf.Remove("__RequestVerificationToken");
        c.That((await Submit(noCsrf)).StatusCode == HttpStatusCode.BadRequest && await State() == baseline, "Lecturer edits cannot bypass antiforgery");
        foreach (var (field, value) in new[] {
            ("FullName", "   "), ("FullName", new string('x', 101)), ("Email", ""), ("Email", "invalid"),
            ("Email", "tên@example.invalid"), ("AcademicDegree", new string('x', 51)), ("Specialization", new string('x', 301)), ("PhoneNumber", "<script>") })
        {
            var form = await Form(); form[field] = value;
            var response = await Submit(form);
            c.That((int)response.StatusCode is 200 or 422 && await State() == baseline, "Invalid " + field + " is rejected atomically");
        }
        foreach (var password in new[] { "", "Incorrect_Profile_Password_42!" })
        {
            var form = await Form(); form["Email"] = "changed@example.invalid"; form["CurrentPassword"] = password;
            form["PhoneNumber"] = "0999999999";
            var response = await Submit(form);
            var html = await response.Content.ReadAsStringAsync();
            c.That((int)response.StatusCode == 422 && await State() == baseline && Checks.Field(html, "CurrentPassword") == "" && !html.Contains("Incorrect_Profile_Password_42!"),
                "Email change with missing/wrong password saves nothing and never echoes the password");
        }
        var duplicate = await Form(); duplicate["Email"] = "STUDENT@example.invalid"; duplicate["CurrentPassword"] = TestApp.Password;
        c.That((int)(await Submit(duplicate)).StatusCode == 422 && await State() == baseline, "Duplicate email is checked case-insensitively without partial saves");

        var stale = await Form();
        var saved = await Form();
        saved["FullName"] = "Giảng viên kiểm thử cập nhật"; saved["PhoneNumber"] = "0900987654";
        saved["AcademicDegree"] = "Tiến sĩ"; saved["Specialization"] = "Công nghệ phần mềm <script>test</script>";
        saved["UserId"] = studentId.ToString(); saved["DepartmentId"] = "999"; saved["LecturerCode"] = "HACK";
        saved["MaxInternshipQuota"] = "999"; saved["MaxThesisQuota"] = "999"; saved["Roles"] = "Admin";
        c.That(Checks.Redirect(await Submit(saved)), "Lecturer saves name, phone, degree and specialization together");
        var profile = await client.GetStringAsync("/Account/Profile");
        c.That(Checks.Decode(profile).Contains("Giảng viên kiểm thử cập nhật") && Checks.Decode(profile).Contains("Tiến sĩ") && !profile.Contains("<script>test</script>"), "Updated name/professional data appear with HTML encoding");
        c.That(await Protected() == protectedBaseline, "Self editing cannot alter target user, roles, school identity, quotas, GPA or password");
        var audit = await app.ReadAsync(db => db.AuditLogs.Where(a => a.ActorUserId == id && a.ActionType == "Profile.Update").OrderByDescending(a => a.LogId).Select(a => a.DetailDescription).FirstAsync());
        c.That(audit!.Contains("Before") && audit.Contains("After") && !audit.Contains("PasswordHash") && !audit.Contains(TestApp.Password), "Profile audit records before/after without passwords or hashes");
        var afterSave = await State();
        stale["PhoneNumber"] = "0988888888";
        c.That((int)(await Submit(stale)).StatusCode == 409 && await State() == afterSave, "Stale form cannot overwrite a newer profile");

        using (var other = await c.Login("student"))
        {
            var beforeOther = await State();
            var response = await Checks.Post(other, "/Account/EditProfile", "/Account/EditProfile", new() {
                ["UserId"] = id.ToString(), ["FullName"] = "Overpost", ["Email"] = "overpost@example.invalid", ["AcademicDegree"] = "HACK", ["Specialization"] = "HACK" });
            c.That(Checks.Redirect(response) && await State() == beforeOther, "Student cannot use lecturer fields to edit another account");
        }

        // A failed update must roll back both Users and Lecturers and leave no success audit.
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_lecturer_profile BEFORE UPDATE OF AcademicDegree ON Lecturers BEGIN SELECT RAISE(ABORT,'fixture failure'); END;"); return 0; });
        var failed = await Form(); failed["FullName"] = "Must roll back"; failed["AcademicDegree"] = "Rollback";
        var beforeFailure = await State();
        c.That((int)(await Submit(failed)).StatusCode == 409 && await State() == beforeFailure, "Database failure rolls back personal/professional changes and audit");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_lecturer_profile;"); return 0; });

        string TokenFromMail() => WebUtility.HtmlDecode(Regex.Match(File.ReadAllText(Directory.GetFiles(app.MailDirectory).OrderBy(File.GetLastWriteTimeUtc).Last()), "token=([^\"&< ]+)").Groups[1].Value);
        using (var scope = app.Services.CreateScope())
        {
            var recovery = scope.ServiceProvider.GetRequiredService<PasswordRecoveryService>();
            var accounts = scope.ServiceProvider.GetRequiredService<AccountService>();
            await recovery.SendAsync((await accounts.FindByEmailAsync("lecturer@example.invalid"))!);
        }
        var oldRecoveryToken = TokenFromMail();
        using var oldSession = await c.Login("lecturer");
        var emailForm = await Form(); emailForm["Email"] = "new-lecturer@example.invalid"; emailForm["CurrentPassword"] = TestApp.Password;
        var changed = await Submit(emailForm);
        c.That(Checks.Redirect(changed) && changed.Headers.Location?.ToString() == "/Account/Login", "Successful email change signs out and returns to Login");
        c.That(Checks.Denied(await oldSession.GetAsync("/Account/Profile")), "Email change revokes other existing sessions");
        using (var scope = app.Services.CreateScope())
        {
            var recovery = scope.ServiceProvider.GetRequiredService<PasswordRecoveryService>();
            c.That(oldRecoveryToken.Length > 0 && await recovery.ValidateAsync(oldRecoveryToken) is null, "Recovery link delivered to the old email is revoked");
            await recovery.SendAsync((await scope.ServiceProvider.GetRequiredService<AccountService>().FindByEmailAsync("new-lecturer@example.invalid"))!);
        }
        var newRecoveryToken = TokenFromMail();
        using (var scope = app.Services.CreateScope())
            c.That(await scope.ServiceProvider.GetRequiredService<PasswordRecoveryService>().ValidateAsync(newRecoveryToken) is not null, "New recovery link remains valid for the new email");
        using var fresh = app.Client();
        c.That(!Checks.Redirect(await Checks.LoginInto(fresh, "lecturer@example.invalid")), "Old email no longer signs in");
        c.That(Checks.Redirect(await Checks.LoginInto(fresh, "new-lecturer@example.invalid")), "New email signs in with the unchanged password");
        c.That(await Protected() == protectedBaseline, "Email change preserves password, school data and all protected identities");
        using (var scope = app.Services.CreateScope())
        {
            var recovery = scope.ServiceProvider.GetRequiredService<PasswordRecoveryService>();
            c.That(!await recovery.ResetAsync(oldRecoveryToken, "Synthetic_Revoked_2026!"), "Revoked recovery token cannot change the password");
            c.That(await recovery.ResetAsync(newRecoveryToken, "Synthetic_Recovery_2026!"), "Current recovery token can reset the synthetic account atomically");
            c.That(!await recovery.ResetAsync(newRecoveryToken, "Synthetic_Replay_2026!"), "Recovery token cannot be replayed after use");
        }
    }
}

using System.Net;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace Stage1Checks;

internal static class Registrations
{
    public static async Task Run(Checks c)
    {
        using var admin = await c.Login("admin");
        using var anonymous = c.App.Client();
        var before = await c.App.ReadAsync(db => db.Users.CountAsync());
        c.That((await anonymous.GetAsync("/Account/RegisterStudent")).StatusCode == HttpStatusCode.Gone, "Public Student registration stays closed");
        c.That((await anonymous.GetAsync("/Account/Register")).Headers.Location?.ToString() == "/Account/RegisterEmployer", "Public registration leads only to Employer");
        foreach (var name in new[] { "pending-approve", "pending-reject" })
        {
            var registered = await Checks.Post(anonymous, "/Account/RegisterEmployer", "/Account/RegisterEmployer", new() {
                ["FullName"] = "Employer fixture", ["Email"] = name + "@example.invalid", ["PhoneNumber"] = "0900000050",
                ["CompanyName"] = "Company " + name, ["TaxCode"] = name, ["Address"] = "Fixture address", ["Password"] = TestApp.Password,
                ["ConfirmPassword"] = TestApp.Password, ["Role"] = "Admin", ["IsActive"] = "true", ["VerifiedByUserId"] = "9999" });
            c.That(Checks.Redirect(registered), name + " registers through the actual Employer form");
            var id = await c.Id(name);
            c.That(await c.App.ReadAsync(db => db.Users.Where(u => u.UserId == id).AllAsync(u => !u.IsActive && u.UserRoles.Count == 1 &&
                u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer) && u.CompanyCompanyNavigation!.VerificationStatus == "Pending" &&
                u.CompanyCompanyNavigation.VerifiedByUserId == null)), "Public form cannot forge activation, role or verifier for " + name);
            c.That(!Checks.Redirect(await Checks.LoginInto(anonymous, name)), name + " cannot sign in while Pending");
            var attempt = await Management.SetStatus(admin, id, true);
            c.That(Checks.Redirect(attempt) && !await c.App.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.IsActive).SingleAsync()),
                "Admin unlock cannot bypass a Pending registration");
        }
        var approveId = await c.Id("pending-approve");
        var review = "/Admin/Registrations/Review/" + approveId;
        var noVerification = await Checks.Post(admin, review, "/Admin/Registrations/Approve/" + approveId, new() { ["Verified"] = "false" });
        c.That(noVerification.StatusCode == HttpStatusCode.OK && Checks.Decode(await noVerification.Content.ReadAsStringAsync()).Contains("xác nhận đã đối chiếu"),
            "Approval requires explicit verification");
        var approved = await Checks.Post(admin, review, "/Admin/Registrations/Approve/" + approveId,
            new() { ["Verified"] = "true", ["Note"] = "Verified fixture", ["VerifiedByUserId"] = "9999" });
        var actor = await c.Id("admin");
        c.That(Checks.Redirect(approved) && await c.App.ReadAsync(db => db.Companies.Where(x => x.CompanyId == approveId)
            .AllAsync(x => x.VerificationStatus == "Approved" && x.VerifiedByUserId == actor)), "Approval records the authenticated Admin rather than a posted verifier");
        using var employer = await c.Login("pending-approve");
        c.That((await employer.GetAsync("/Employer")).StatusCode == HttpStatusCode.OK, "Approved registration gains Employer access");
        var repeated = await Checks.Post(admin, review, "/Admin/Registrations/Approve/" + approveId, new() { ["Verified"] = "true" });
        c.That(repeated.StatusCode == HttpStatusCode.Conflict && await c.App.ReadAsync(db => db.AuditLogs.CountAsync(l => l.EntityName == "AccountRegistration" &&
            l.EntityId == approveId.ToString() && l.ActionType == "Registration.Approved")) == 1, "Repeated approval cannot create another decision");
        var rejectId = await c.Id("pending-reject");
        var rejectPage = "/Admin/Registrations/Review/" + rejectId;
        var noReason = await Checks.Post(admin, rejectPage, "/Admin/Registrations/Reject/" + rejectId, new() { ["Note"] = " " });
        c.That(noReason.StatusCode == HttpStatusCode.OK && Checks.Decode(await noReason.Content.ReadAsStringAsync()).Contains("ghi lý do từ chối"), "Rejection requires a reason");
        var rejected = await Checks.Post(admin, rejectPage, "/Admin/Registrations/Reject/" + rejectId, new() { ["Note"] = "Fixture rejection reason" });
        c.That(Checks.Redirect(rejected) && await c.App.ReadAsync(db => db.Companies.Where(x => x.CompanyId == rejectId)
            .AllAsync(x => x.VerificationStatus == "Rejected" && x.VerifiedByUserId == actor)), "Rejection records status and the real Admin verifier");
        c.That(!Checks.Redirect(await Checks.LoginInto(anonymous, "pending-reject")), "Rejected registration cannot sign in");
        await Management.SetStatus(admin, rejectId, true);
        c.That(!await c.App.ReadAsync(db => db.Users.Where(u => u.UserId == rejectId).Select(u => u.IsActive).SingleAsync()), "Admin unlock cannot bypass a Rejected registration");
        using var student = await c.Login("student");
        var wrongRole = await Checks.Post(student, "/Account/ChangePassword", "/Admin/Registrations/Approve/" + rejectId, new() { ["Verified"] = "true" });
        c.That(Checks.Denied(wrongRole), "A Student cannot approve registration with a valid CSRF token");
        c.That(await c.App.ReadAsync(db => db.Users.CountAsync()) == before + 2, "Review changes existing registrations without extra accounts");
    }
}

using System.Globalization;
using System.Net;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv04Checks;

internal static partial class Entry
{
    private static async Task PartnerPosition()
    {
        const string database = "DO_AN_STAGE1_TEST_SELF_FOUND_20261219";
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GV04_POSITION_TEST_CONNECTION")
            ?? throw new InvalidOperationException("An isolated position test connection is required."));
        if (connection.InitialCatalog != database)
            throw new InvalidOperationException("Only the isolated SelfFound trial database is allowed.");
        await Stage3SchemaVerifier.VerifyAsync(connection.ConnectionString);

        using var app = App(connection.ConnectionString);
        var checks = new Checks(app);
        using var scope = app.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var fixture = await app.ReadAsync(async db =>
        {
            await db.Database.OpenConnectionAsync();
            if (db.Database.GetDbConnection().Database != database)
                throw new InvalidOperationException("Unexpected database for position test fixtures.");
            var tag = "G4P" + Guid.NewGuid().ToString("N")[..8];
            var now = app.Clock.GetUtcNow().UtcDateTime;
            var roles = await db.Roles.ToDictionaryAsync(r => r.RoleCode);
            User Account(string name, string role)
            {
                var user = new User { Email = $"{tag}-{name}@example.invalid", FullName = $"{tag} {name}",
                    IsActive = true, CreatedAt = now, UserRoles = [new() { Role = roles[role], AssignedAt = now }] };
                user.PasswordHash = hasher.HashPassword(user, TestApp.Password);
                return user;
            }
            var admin = Account("admin", AppRoles.Admin);
            var company = new Company { CompanyName = $"{tag} Partner", VerificationStatus = "Approved",
                PartnershipStatus = "Active", CompanyNavigation = Account("employer", AppRoles.Employer) };
            var dept = new Department { DepartmentCode = tag, DepartmentName = tag };
            var major = new Major { MajorCode = tag, MajorName = tag, Department = dept };
            var term = new AcademicTerm { TermName = tag, AcademicYear = tag, Semester = 1,
                StartDate = DateOnly.FromDateTime(now.AddDays(-20)), EndDate = DateOnly.FromDateTime(now.AddDays(90)) };
            var round = new InternshipRound { Department = dept, Term = term, RoundName = tag, Status = "Open",
                RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddDays(7),
                InternshipStart = DateOnly.FromDateTime(now.AddDays(10)), InternshipEnd = DateOnly.FromDateTime(now.AddDays(60)) };
            db.AddRange(admin, company, major, round);
            await db.SaveChangesAsync();
            return new { admin.Email, company.CompanyId, round.InternshipRoundId, major.MajorId,
                Deadline = now.AddDays(3).AddHours(7).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture) };
        });

        using var adminClient = await checks.Login(fixture.Email);
        var path = $"/Admin/Partners/{fixture.CompanyId}/Position";
        var createPage = await adminClient.GetStringAsync(path);
        checks.That(!createPage.Contains("name=\"Version\""), "create form has no version field");
        var fields = new Dictionary<string, string> {
            ["__RequestVerificationToken"] = Checks.Token(createPage), ["RoundId"] = fixture.InternshipRoundId.ToString(),
            ["TargetMajorId"] = fixture.MajorId.ToString(), ["Title"] = "Synthetic position", ["Description"] = "Synthetic tasks",
            ["Requirements"] = "Synthetic requirements", ["Quota"] = "5", ["Deadline"] = fixture.Deadline,
            ["ApprovalStatus"] = "Approved", ["AllocationEnabled"] = "false"
        };
        Task<HttpResponseMessage> Post(string url) => adminClient.PostAsync(url, Checks.Form(fields));
        Task<InternshipPosition> Position() => app.ReadAsync(db => db.InternshipPositions.AsNoTracking()
            .SingleAsync(p => p.CompanyId == fixture.CompanyId && p.Title == "Synthetic position"));

        checks.That(Checks.Redirect(await Post(path)), "POST creates a position without Version");
        var saved = await Position();
        checks.That(saved.Quota == 5 && saved.TargetMajorId == fixture.MajorId && !saved.AllocationEnabled, "create stores quota, major and unchecked allocation");
        fields["Title"] = "Synthetic legacy form";
        fields["Version"] = "";
        checks.That(Checks.Redirect(await Post(path)), "create accepts an empty Version from an older form");

        var edit = $"{path}/{saved.PositionId}";
        var editPage = await adminClient.GetStringAsync(edit);
        var version = Checks.Field(editPage, "Version");
        checks.That(version.Length > 0, "edit form carries the current version");
        fields["__RequestVerificationToken"] = Checks.Token(editPage);
        fields["Title"] = saved.Title;
        fields["Quota"] = "8";
        fields["AllocationEnabled"] = "true";
        fields["Version"] = version;
        checks.That(Checks.Redirect(await Post(edit)), "edit accepts the current version");
        saved = await Position();
        checks.That(saved.Quota == 8 && saved.AllocationEnabled, "edit persists quota and enables school allocation");

        fields["Quota"] = "9";
        fields["AllocationEnabled"] = "false";
        checks.That((await Post(edit)).StatusCode == HttpStatusCode.Conflict, "stale version returns HTTP 409");
        fields.Remove("Version");
        fields["Id"] = "0";
        fields["positionId"] = "0";
        checks.That((await Post(edit)).StatusCode == HttpStatusCode.Conflict, "missing version returns HTTP 409 even when the form sends zero IDs");
        fields.Remove("Id");
        fields.Remove("positionId");
        fields["Version"] = "";
        checks.That((await Post(edit)).StatusCode == HttpStatusCode.Conflict, "blank version on edit returns HTTP 409");
        saved = await Position();
        checks.That(saved.Quota == 8 && saved.AllocationEnabled, "rejected edits preserve the stored position");
        var freshPage = await adminClient.GetStringAsync(edit);
        fields["__RequestVerificationToken"] = Checks.Token(freshPage);
        fields["Version"] = Checks.Field(freshPage, "Version");
        checks.That(Checks.Redirect(await Post(edit)) && !(await Position()).AllocationEnabled, "a fresh edit can disable school allocation");
        Console.WriteLine($"Partner position checks: {checks.Passed} passed.");
    }
}

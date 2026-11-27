using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Stage1Checks;

internal static class RoleProfiles
{
    public static async Task Run(Checks parent)
    {
        using var app = new TestApp();
        var c = new Checks(app, parent);
        await app.ReadAsync(async db =>
        {
            if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite")
                throw new InvalidOperationException("Role profile fixtures require SQLite memory.");
            await db.Database.EnsureCreatedAsync();
            // Match the existing SQL role IDs, including their gap; permissions use RoleCode.
            db.Roles.AddRange(new Role { RoleId = 1, RoleCode = AppRoles.Student, RoleName = "Student" },
                new Role { RoleId = 2, RoleCode = AppRoles.Lecturer, RoleName = "Lecturer" },
                new Role { RoleId = 4, RoleCode = AppRoles.Employer, RoleName = "Employer" },
                new Role { RoleId = 5, RoleCode = AppRoles.Admin, RoleName = "Admin" });
            await db.SaveChangesAsync();
            return 0;
        });
        await app.SeedAsync();
        await app.ReadAsync(async db =>
        {
            var roles = await db.Roles.ToDictionaryAsync(r => r.RoleCode);
            var hasher = new PasswordHasher<User>();
            void Add(string name, params string[] assigned)
            {
                var user = new User { Email = name + "@example.invalid", FullName = "Role profile fixture",
                    IsActive = true, CreatedAt = DateTime.UtcNow };
                user.PasswordHash = hasher.HashPassword(user, TestApp.Password);
                foreach (var role in assigned) user.UserRoles.Add(new UserRole { Role = roles[role], AssignedAt = DateTime.UtcNow });
                if (assigned.Contains(AppRoles.Employer)) user.CompanyCompanyNavigation = new Company {
                    CompanyName = "Role profile fixture", VerificationStatus = "Approved" };
                db.Users.Add(user);
            }
            Add("missing-student", AppRoles.Student);
            Add("missing-lecturer", AppRoles.Lecturer);
            Add("admin-missing-student", AppRoles.Admin, AppRoles.Student);
            Add("employer-missing-lecturer", AppRoles.Employer, AppRoles.Lecturer);
            await db.SaveChangesAsync();
            return 0;
        });

        foreach (var (name, role) in new[] { ("admin", AppRoles.Admin), ("student", AppRoles.Student),
            ("lecturer", AppRoles.Lecturer), ("employer", AppRoles.Employer) })
        {
            using var client = await c.Login(name);
            foreach (var target in AppRoles.All)
            {
                var response = await client.GetAsync(AppRoles.Dashboard(target));
                c.That(target == role ? response.StatusCode == HttpStatusCode.OK : Checks.Denied(response),
                    role + " permissions follow RoleCode with SQL-style nonsequential IDs: " + target);
            }
        }

        foreach (var name in new[] { "missing-student", "missing-lecturer" })
        {
            using var client = app.Client();
            var response = await Checks.LoginInto(client, name);
            c.That(response.StatusCode == HttpStatusCode.OK && Checks.SessionCookie(response) == "",
                name + " cannot sign in using a role without its matching profile");
        }
        foreach (var (name, validRole, invalidRole) in new[] {
            ("admin-missing-student", AppRoles.Admin, AppRoles.Student),
            ("employer-missing-lecturer", AppRoles.Employer, AppRoles.Lecturer) })
        {
            using var client = app.Client();
            var login = await Checks.LoginInto(client, name);
            c.That(Checks.Redirect(login) && login.Headers.Location?.ToString() == AppRoles.Dashboard(validRole),
                name + " selects its valid role instead of the role missing a profile");
            c.That((await client.GetAsync(AppRoles.Dashboard(validRole))).StatusCode == HttpStatusCode.OK &&
                (await client.GetAsync(AppRoles.Dashboard(validRole))).StatusCode == HttpStatusCode.OK,
                name + " retains a usable cookie across requests despite the invalid assigned role");
            c.That(Checks.Denied(await client.GetAsync(AppRoles.Dashboard(invalidRole))),
                name + " cannot use the role missing its profile");
        }
        foreach (var (name, role) in new[] { ("student", AppRoles.Student), ("lecturer", AppRoles.Lecturer) })
        {
            using var client = await c.Login(name);
            await app.ReadAsync(async db =>
            {
                if (role == AppRoles.Student) db.Students.Remove(await db.Students.SingleAsync(s => s.StudentNavigation.Email == name + "@example.invalid"));
                else db.Lecturers.Remove(await db.Lecturers.SingleAsync(l => l.LecturerNavigation.Email == name + "@example.invalid"));
                await db.SaveChangesAsync();
                return 0;
            });
            c.That(Checks.Denied(await client.GetAsync(AppRoles.Dashboard(role))),
                role + " loses existing cookie access when its matching profile is removed");
            using var fresh = app.Client();
            var login = await Checks.LoginInto(fresh, name);
            c.That(login.StatusCode == HttpStatusCode.OK && Checks.SessionCookie(login) == "",
                role + " cannot obtain a new session after losing its profile");
        }
    }
}

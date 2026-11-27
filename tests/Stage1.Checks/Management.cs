using System.Net;
using DoAnTotNghiep.Areas.Admin.Models;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Stage1Checks;

internal static class Management
{
    public static async Task Run(Checks c)
    {
        using var admin = await c.Login("admin");
        var app = c.App;
        var dept = await app.ReadAsync(db => db.Departments.Where(d => d.DepartmentCode == "DA").Select(d => d.DepartmentId).SingleAsync());
        var created = await Checks.Post(admin, "/Admin/Accounts/CreateLecturer", "/Admin/Accounts/CreateLecturer", new() {
            ["FullName"] = "New lecturer fixture", ["Email"] = "new-lecturer@example.invalid", ["LecturerCode"] = "NEW_LEC",
            ["DepartmentId"] = dept.ToString(), ["MaxInternshipQuota"] = "0", ["MaxThesisQuota"] = "0",
            ["Password"] = TestApp.Password, ["ConfirmPassword"] = TestApp.Password, ["Roles"] = "Admin", ["UserId"] = "1" });
        c.That(Checks.Redirect(created), "Admin creates a Lecturer over HTTP");
        var id = await c.Id("new-lecturer");
        c.That(await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).AllAsync(u => u.IsActive && u.Lecturer!.DepartmentId == dept &&
            u.Lecturer.MaxInternshipQuota == 0 && u.Lecturer.MaxThesisQuota == 0 && u.UserRoles.Count == 1 &&
            u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer))), "Lecturer receives the selected department, zero quotas and a fixed server-side role");
        using var lecturer = await c.Login("new-lecturer");
        using var oldLecturer = await c.Login("new-lecturer");
        var edit = await admin.GetStringAsync("/Admin/Accounts/Edit/" + id);
        var staleVersion = Checks.Field(edit, "Version");
        Dictionary<string,string> Fields(string version, string name) => new() { ["Version"] = version, ["FullName"] = name,
            ["Email"] = "new-lecturer@example.invalid", ["LecturerCode"] = "NEW_LEC", ["DepartmentId"] = dept.ToString(),
            ["MaxInternshipQuota"] = "0", ["MaxThesisQuota"] = "0", ["Roles"] = AppRoles.Lecturer };
        var updated = await Checks.Post(admin, "/Admin/Accounts/Edit/" + id, "/Admin/Accounts/Edit/" + id, Fields(staleVersion, "Updated lecturer fixture"));
        c.That(Checks.Redirect(updated) && await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.FullName).SingleAsync()) == "Updated lecturer fixture",
            "Admin edits a Lecturer profile without resetting zero quotas");
        var stale = await Checks.Post(admin, "/Admin/Accounts/Edit/" + id, "/Admin/Accounts/Edit/" + id, Fields(staleVersion, "Stale overwrite"));
        c.That(Checks.Decode(await stale.Content.ReadAsStringAsync()).Contains("Dữ liệu đã thay đổi") &&
            await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.FullName).SingleAsync()) == "Updated lecturer fixture",
            "A stale Lecturer edit cannot overwrite the current profile");
        c.That(Checks.Denied(await lecturer.GetAsync("/Lecturer")), "Profile/role management invalidates an earlier Lecturer cookie");
        using var beforeLock = await c.Login("new-lecturer");
        var lockResult = await SetStatus(admin, id, false);
        c.That(Checks.Redirect(lockResult) && !await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.IsActive).SingleAsync()), "Admin locks a Lecturer without deleting its profile");
        var unlockResult = await SetStatus(admin, id, true);
        c.That(Checks.Redirect(unlockResult) && await app.ReadAsync(db => db.Lecturers.AnyAsync(l => l.LecturerId == id)), "Admin unlocks the same Lecturer profile");
        c.That(Checks.Denied(await beforeLock.GetAsync("/Lecturer")) && Checks.Denied(await oldLecturer.GetAsync("/Lecturer")),
            "Cookies from before lock/update stay invalid after unlock");
        using var reopened = await c.Login("new-lecturer");
        c.That((await reopened.GetAsync("/Lecturer")).StatusCode == HttpStatusCode.OK, "A new Lecturer login works after unlock");
        c.That((await admin.GetAsync("/Account/RegisterLecturer")).StatusCode == HttpStatusCode.NotFound,
            "There is no self-registration endpoint for Lecturer");

        var department = await Checks.Post(admin, "/Admin/Catalogs/Create?kind=Departments", "/Admin/Catalogs/Create?kind=Departments",
            new() { ["Code"] = "UNUSED", ["Name"] = "Unused department" });
        c.That(Checks.Redirect(department), "Admin creates an unused training department");
        var departmentId = await app.ReadAsync(db => db.Departments.Where(d => d.DepartmentCode == "UNUSED").Select(d => d.DepartmentId).SingleAsync());
        var depPage = await admin.GetStringAsync("/Admin/Catalogs/Edit/" + departmentId + "?kind=Departments");
        var depVersion = Checks.Field(depPage, "Version");
        var saved = await Checks.Post(admin, "/Admin/Catalogs/Edit/" + departmentId + "?kind=Departments", "/Admin/Catalogs/Edit/" + departmentId + "?kind=Departments",
            new() { ["Version"] = depVersion, ["Code"] = "UNUSED", ["Name"] = "Renamed department" });
        c.That(Checks.Redirect(saved), "Admin edits a training department");
        var oldEdit = await Checks.Post(admin, "/Admin/Catalogs/Edit/" + departmentId + "?kind=Departments", "/Admin/Catalogs/Edit/" + departmentId + "?kind=Departments",
            new() { ["Version"] = depVersion, ["Code"] = "UNUSED", ["Name"] = "Old form" });
        c.That(Checks.Decode(await oldEdit.Content.ReadAsStringAsync()).Contains("Danh mục đã thay đổi"), "A stale catalog form is rejected");
        var deletePage = await admin.GetStringAsync("/Admin/Catalogs/Delete/" + departmentId + "?kind=Departments");
        await Checks.Post(admin, "/Admin/Catalogs/Delete/" + departmentId + "?kind=Departments", "/Admin/Catalogs/Remove/" + departmentId + "?kind=Departments",
            new() { ["version"] = Checks.Field(deletePage, "Version") });
        c.That(!await app.ReadAsync(db => db.Departments.AnyAsync(d => d.DepartmentId == departmentId)), "An unused department can be deleted");
        var usedDelete = await admin.GetStringAsync("/Admin/Catalogs/Delete/" + dept + "?kind=Departments");
        await Checks.Post(admin, "/Admin/Catalogs/Delete/" + dept + "?kind=Departments", "/Admin/Catalogs/Remove/" + dept + "?kind=Departments",
            new() { ["version"] = Checks.Field(usedDelete, "Version") });
        c.That(await app.ReadAsync(db => db.Departments.AnyAsync(d => d.DepartmentId == dept)), "Foreign keys prevent deleting a department in use");

        using (var scope = app.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<AdminCatalogService>();
            var actor = await c.Id("admin");
            var major = await app.ReadAsync(db => db.Majors.Where(m => m.MajorCode == "MA").Select(m => m.MajorId).SingleAsync());
            var otherDept = await app.ReadAsync(db => db.Departments.Where(d => d.DepartmentCode == "DB").Select(d => d.DepartmentId).SingleAsync());
            var form = (await service.EditAsync("Majors", major))!; form.ParentId = otherDept;
            c.That(!(await service.SaveAsync("Majors", major, form, actor)).Success, "A major with classes cannot move to another department");
        }
        using (var scope = app.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<AdminCatalogService>();
            var actor = await c.Id("admin");
            var classId = await app.ReadAsync(db => db.Classes.Where(x => x.ClassName == "TEST_A").Select(x => x.ClassId).SingleAsync());
            var otherMajor = await app.ReadAsync(db => db.Majors.Where(m => m.MajorCode == "MB").Select(m => m.MajorId).SingleAsync());
            var form = (await service.EditAsync("Classes", classId))!; form.ParentId = otherMajor;
            c.That(!(await service.SaveAsync("Classes", classId, form, actor)).Success, "A class with students cannot move to another major");
        }
        foreach (var semester in new[] { 1, 2 })
            c.That(Checks.Redirect(await Checks.Post(admin, "/Admin/Catalogs/Create?kind=Terms", "/Admin/Catalogs/Create?kind=Terms", new() {
                ["Name"] = "Term fixture " + semester, ["AcademicYear"] = "2026-2027", ["Semester"] = semester.ToString(),
                ["StartDate"] = "2026-09-01", ["EndDate"] = "2027-01-31", ["IsCurrent"] = "true" })), "Admin creates current term " + semester);
        c.That(await app.ReadAsync(db => db.AcademicTerms.CountAsync(t => t.IsCurrent)) == 1, "Switching terms leaves exactly one current term");
        var duplicateTerm = await Checks.Post(admin, "/Admin/Catalogs/Create?kind=Terms", "/Admin/Catalogs/Create?kind=Terms", new() {
            ["Name"] = "Duplicate term", ["AcademicYear"] = "2026-2027", ["Semester"] = "2", ["StartDate"] = "2026-09-01", ["EndDate"] = "2027-01-31" });
        c.That(Checks.Decode(await duplicateTerm.Content.ReadAsStringAsync()).Contains("Năm học và học kỳ đã tồn tại"), "A duplicate academic year/semester is rejected");

        var ownId = await c.Id("admin");
        c.That(Checks.Redirect(await SetStatus(admin, ownId, false)) &&
            await app.ReadAsync(db => db.Users.Where(u => u.UserId == ownId).Select(u => u.IsActive).SingleAsync()), "An Admin cannot lock its own active account");
        var own = await admin.GetStringAsync("/Admin/Accounts/Edit/" + ownId);
        var selfDemote = await Checks.Post(admin, "/Admin/Accounts/Edit/" + ownId, "/Admin/Accounts/Edit/" + ownId,
            new() { ["Version"] = Checks.Field(own, "Version"), ["FullName"] = "Fixture admin", ["Email"] = "admin@example.invalid", ["Roles"] = AppRoles.Student });
        c.That(Checks.Decode(await selfDemote.Content.ReadAsStringAsync()).Contains("không thể tự bỏ quyền Admin"), "An Admin cannot remove its own Admin role");
    }

    public static async Task<HttpResponseMessage> SetStatus(HttpClient client, int id, bool active)
    {
        var page = "/Admin/Accounts/Edit/" + id;
        var html = await client.GetStringAsync(page);
        return await Checks.Post(client, page, "/Admin/Accounts/SetStatus/" + id,
            new() { ["Version"] = Checks.Field(html, "Version"), ["Activate"] = active.ToString().ToLowerInvariant() });
    }
}

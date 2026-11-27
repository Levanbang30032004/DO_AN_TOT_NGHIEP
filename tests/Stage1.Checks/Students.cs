using DoAnTotNghiep.Features.Account.Services;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Stage1Checks;

internal static class Students
{
    public static async Task Run(Checks c)
    {
        using var admin = await c.Login("admin");
        using var other = await c.Login("admin2");
        var app = c.App;
        var index = Checks.Decode(await admin.GetStringAsync("/Admin/Students"));
        c.That(index.Contains("Ngành kiểm tra A") && index.Contains("Khoa kiểm tra A") && index.Contains("Ngành kiểm tra B") && index.Contains("Khoa kiểm tra B"),
            "Admin student list reads the correct major and department from two different classes");
        var firstClass = await app.ReadAsync(db => db.Classes.Where(x => x.ClassName == "TEST_A").Select(x => x.ClassId).SingleAsync());
        var filtered = Checks.Decode(await admin.GetStringAsync("/Admin/Students?classId=" + firstClass));
        c.That(filtered.Contains("STUDENT") && !filtered.Contains("student2@example.invalid"), "Class filtering preserves academic information without mixing students");
        var empty = await admin.GetStringAsync("/Admin/Students?search=NO_SUCH_STUDENT");
        c.That(empty.Contains("colspan=\"8\""), "The empty table spans all eight student columns");
        using var template = new XLWorkbook(new MemoryStream(await admin.GetByteArrayAsync("/Admin/Students/Template")));
        c.That(template.Worksheet(1).LastColumnUsed()!.ColumnNumber() == 5 && template.Worksheet("DanhSachLop").CellsUsed().Any(x => x.GetString() == "TEST_A"),
            "Excel input still has five columns and obtains classes from the school catalog");

        var created = await Checks.Post(admin, "/Admin/Students/Create", "/Admin/Students/Create", new() {
            ["StudentCode"] = "MANUAL", ["FullName"] = "Manual fixture", ["Email"] = "manual@example.invalid", ["ClassId"] = firstClass.ToString(),
            ["Roles"] = "Admin", ["IsActive"] = "false", ["Gpa"] = "4" });
        var createdHtml = await created.Content.ReadAsStringAsync();
        var handover = Checks.Field(createdHtml, "token");
        c.That(created.StatusCode == HttpStatusCode.OK && handover.Length == 43, "Admin manual creation returns a one-time credential handover");
        var manualId = await c.Id("manual");
        c.That(await app.ReadAsync(db => db.Users.Where(u => u.UserId == manualId).AllAsync(u => u.IsActive &&
            u.UserRoles.Count == 1 && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) && u.Student!.ClassId == firstClass && u.Student.Gpa == null)),
            "Forged role, activation and GPA fields cannot change Student provisioning");
        var wrongOwner = await Download(other, handover);
        c.That(wrongOwner.StatusCode == HttpStatusCode.Gone, "A different authenticated Admin cannot download the owner's workbook");
        var workbook = await Download(admin, handover);
        var credentials = Credentials(await workbook.Content.ReadAsByteArrayAsync());
        var password = credentials.Single(x => x.Email == "manual@example.invalid").Password;
        c.That(workbook.IsSuccessStatusCode && workbook.Headers.CacheControl?.NoStore == true && !createdHtml.Contains(password),
            "The password is confined to the no-store download, not the result HTML");
        c.That((await Download(admin, handover)).StatusCode == HttpStatusCode.Gone, "A handover cannot be downloaded twice");
        using var student = await c.Login("manual", password);
        c.That((await student.GetAsync("/Student")).StatusCode == HttpStatusCode.OK, "A newly provisioned Student can use the initial password immediately");

        var importData = Workbook([
            ["IMP_OK", "Imported fixture", "imported@example.invalid", "TEST_B", "0900000010"],
            ["IMP_DUP", "Duplicate one", "duplicate@example.invalid", "TEST_A", ""],
            ["IMP_DUP", "Duplicate two", "other@example.invalid", "TEST_A", ""],
            ["IMP_BAD", "Unknown class", "unknown@example.invalid", "NO_CLASS", ""],
            ["IMP_NO", "", "invalid-email", "TEST_A", ""]]);
        var beforeImport = await app.ReadAsync(db => db.Users.CountAsync());
        var preview = await Preview(admin, importData);
        var previewHtml = Checks.Decode(await preview.Content.ReadAsStringAsync());
        var previewId = Checks.Field(previewHtml, "previewId");
        c.That(preview.StatusCode == HttpStatusCode.OK && previewId.Length > 0 && previewHtml.Contains("1 dòng hợp lệ") &&
            previewHtml.Contains("4 dòng lỗi"), "Import preview reports valid and invalid lines separately");
        c.That(await app.ReadAsync(db => db.Users.CountAsync()) == beforeImport, "Preview does not create accounts");
        var otherConfirm = await Checks.Post(other, "/Admin/Students/Import", "/Admin/Students/ConfirmImport", new() { ["previewId"] = previewId });
        c.That(Checks.Decode(await otherConfirm.Content.ReadAsStringAsync()).Contains("Bản xem trước đã hết hạn") &&
            await app.ReadAsync(db => db.Users.CountAsync()) == beforeImport, "An Admin cannot confirm another Admin's preview");
        var confirmed = await Checks.Post(admin, "/Admin/Students/Import", "/Admin/Students/ConfirmImport", new() { ["previewId"] = previewId });
        var savedHtml = Checks.Decode(await confirmed.Content.ReadAsStringAsync());
        c.That(savedHtml.Contains("Đã lưu 1 sinh viên") && await app.ReadAsync(db => db.Users.CountAsync()) == beforeImport + 1,
            "Confirmation inserts only valid rows");
        var repeated = await Checks.Post(admin, "/Admin/Students/Import", "/Admin/Students/ConfirmImport", new() { ["previewId"] = previewId });
        c.That(Checks.Decode(await repeated.Content.ReadAsStringAsync()).Contains("Bản xem trước đã hết hạn") &&
            await app.ReadAsync(db => db.Users.CountAsync()) == beforeImport + 1, "The same import cannot be confirmed twice");
        var importHandover = Checks.Field(savedHtml, "token");
        var importedCredentials = Credentials(await (await Download(admin, importHandover)).Content.ReadAsByteArrayAsync());
        c.That(importedCredentials.Count == 1 && importedCredentials[0].Email == "imported@example.invalid" &&
            !savedHtml.Contains(importedCredentials[0].Password), "Import hands over only created accounts and never renders passwords");

        var expiringPreview = Checks.Field(await (await Preview(admin, Workbook([["EXPIRE", "Expire fixture", "expire@example.invalid", "TEST_A", ""]]))).Content.ReadAsStringAsync(), "previewId");
        var expiredHandover = await Checks.Post(admin, "/Admin/Students/Create", "/Admin/Students/Create", new() {
            ["StudentCode"] = "EXP_HAND", ["FullName"] = "Expiry fixture", ["Email"] = "expiry-handover@example.invalid", ["ClassId"] = firstClass.ToString() });
        var expiredToken = Checks.Field(await expiredHandover.Content.ReadAsStringAsync(), "token");
        app.Clock.Advance(TimeSpan.FromMinutes(16));
        var expired = await Checks.Post(admin, "/Admin/Students/Import", "/Admin/Students/ConfirmImport", new() { ["previewId"] = expiringPreview });
        c.That(Checks.Decode(await expired.Content.ReadAsStringAsync()).Contains("Bản xem trước đã hết hạn") &&
            !await app.ReadAsync(db => db.Users.AnyAsync(u => u.Email == "expire@example.invalid")), "Import expiry is enforced before any insert");
        c.That((await Download(admin, expiredToken)).StatusCode == HttpStatusCode.Gone, "The handover expires after fifteen minutes");

        // A real Student cookie remains in this client while the Admin reissues its password.
        var listHtml = await admin.GetStringAsync("/Admin/Students?search=MANUAL");
        var oldVersion = Checks.Field(listHtml, "passwordVersion");
        var reissued = await Checks.Post(admin, "/Admin/Students?search=MANUAL", "/Admin/Students/ReissuePassword/" + manualId,
            new() { ["passwordVersion"] = oldVersion });
        var reissuedHtml = await reissued.Content.ReadAsStringAsync();
        c.That(Checks.Field(reissuedHtml, "token").Length == 43, "The Admin reissue HTTP endpoint creates a fresh handover");
        var replacement = Credentials(await (await Download(admin, Checks.Field(reissuedHtml, "token"))).Content.ReadAsByteArrayAsync()).Single().Password;
        c.That(replacement != password && !reissuedHtml.Contains(replacement), "Reissue uses a new secret outside HTML");
        c.That(Checks.Denied(await student.GetAsync("/Student")), "Reissue invalidates an existing Student cookie");
        using var loginAttempt = app.Client();
        c.That(!Checks.Redirect(await Checks.LoginInto(loginAttempt, "manual", password)), "The previous password no longer logs in");
        using var replacementLogin = await c.Login("manual", replacement);
        var stale = await Checks.Post(admin, "/Admin/Students", "/Admin/Students/ReissuePassword/" + manualId, new() { ["passwordVersion"] = oldVersion });
        c.That(Checks.Redirect(stale), "A stale reissue form is rejected without a second handover");
        c.That(await app.ReadAsync(async db => {
            var user = await db.Users.SingleAsync(u => u.UserId == manualId);
            using var scope = app.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<AccountService>().Verify(user, replacement) != Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed;
        }), "Rejecting a stale form preserves the current password");

        foreach (var roleUser in new[] { "student", "lecturer", "employer" })
        {
            using var client = await c.Login(roleUser);
            var response = await Checks.Post(client, "/Account/ChangePassword", "/Admin/Students/ReissuePassword/" + manualId,
                new() { ["passwordVersion"] = oldVersion });
            c.That(Checks.Denied(response), roleUser + " cannot call Admin reissue even with a valid antiforgery token");
        }
        foreach (var state in new[] { "locked", "no-role", "no-profile" })
        {
            var name = "unavailable-" + state;
            var result = await Checks.Post(admin, "/Admin/Students/Create", "/Admin/Students/Create", new() {
                ["StudentCode"] = "U_" + state, ["FullName"] = "Unavailable fixture", ["Email"] = name + "@example.invalid", ["ClassId"] = firstClass.ToString() });
            var id = await c.Id(name);
            var version = await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.PasswordHash).SingleAsync());
            await app.ReadAsync(async db => {
                var user = await db.Users.Include(u => u.UserRoles).Include(u => u.Student).SingleAsync(u => u.UserId == id);
                if (state == "locked") user.IsActive = false;
                if (state == "no-role") db.UserRoles.RemoveRange(user.UserRoles);
                if (state == "no-profile") db.Students.Remove(user.Student!);
                await db.SaveChangesAsync(); return 0;
            });
            var denied = await Checks.Post(admin, "/Admin/Students", "/Admin/Students/ReissuePassword/" + id,
                new() { ["passwordVersion"] = AccountClaims.Version(version) });
            c.That(Checks.Redirect(denied) && await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.PasswordHash).SingleAsync()) == version,
                "Reissue rejects " + state + " without changing its password");
        }
    }

    public static async Task<HttpResponseMessage> Download(HttpClient client, string token) =>
        await Checks.Post(client, "/Admin/Students/Import", "/Admin/Students/DownloadHandover", new() { ["token"] = token });
    public static async Task<HttpResponseMessage> Preview(HttpClient client, byte[] bytes)
    {
        var page = await client.GetStringAsync("/Admin/Students/Import");
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(Checks.Token(page)), "__RequestVerificationToken");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(file, "file", "students.xlsx");
        return await client.PostAsync("/Admin/Students/Preview", form);
    }
    public static byte[] Workbook(string[][] rows)
    {
        using var book = new XLWorkbook(); var sheet = book.AddWorksheet("SinhVien");
        var headers = new[] { "MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < rows.Length; i++) for (var j = 0; j < rows[i].Length; j++) sheet.Cell(i + 2, j + 1).Value = rows[i][j];
        using var stream = new MemoryStream(); book.SaveAs(stream); return stream.ToArray();
    }
    public static List<(string Email, string Password)> Credentials(byte[] bytes)
    {
        using var book = new XLWorkbook(new MemoryStream(bytes));
        var sheet = book.Worksheet("TaiKhoan");
        return Enumerable.Range(2, (sheet.LastRowUsed()?.RowNumber() ?? 1) - 1)
            .Select(row => (sheet.Cell(row, 3).GetString(), sheet.Cell(row, 5).GetString())).ToList();
    }
}

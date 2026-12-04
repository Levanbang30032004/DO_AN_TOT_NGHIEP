using DoAnTotNghiep.Features.Account.Services;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Stage1Checks;

namespace ProfileChecks;

internal static class Entry
{
    public static async Task Main(string[] args)
    {
        Checks? checks = null;
        try
        {
            if (args.Length != 0 && !args.SequenceEqual(new[] { "--browser-host" }) && !args.SequenceEqual(new[] { "--lecturer-edit" }))
                throw new InvalidOperationException("Only SQLite RAM/TestServer is supported.");
            using var app = new TestApp();
            app.AdditionalConfiguration["Stage3:Enabled"] = "false"; // Explicit SQLite-only runner, never the main SQL schema verifier.
            app.AdditionalConfiguration["Account:AvatarDirectory"] = Path.Combine(app.TempRoot, "avatars");
            await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
                ? Task.FromResult(0) : throw new InvalidOperationException("SQLite RAM is required before creating fixtures."));
            await app.SeedAsync();
            await app.ReadAsync(async db => {
                var lecturer = await db.Lecturers.SingleAsync();
                lecturer.AcademicDegree = "Thạc sĩ"; lecturer.Specialization = "Công nghệ phần mềm";
                var company = await db.Companies.SingleAsync();
                company.Industry = "Công nghệ thông tin"; company.TaxCode = "TEST_ONLY";
                company.Address = "Địa chỉ kiểm thử"; company.ContactPerson = "Liên hệ kiểm thử";
                company.Description = "Dữ liệu tổng hợp chỉ trong RAM";
                await db.SaveChangesAsync(); return 0;
            });
            if (args.SequenceEqual(new[] { "--browser-host" })) { await BrowserHost.Run(app); return; }
            checks = new Checks(app);
            if (args.Length == 0) await Run(app, checks);
            await LecturerEditChecks.Run(app, checks);
            Console.WriteLine($"Passed: {checks.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer and owned temporary avatar files only. No main SQL Server accessed.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Passed: {checks?.Passed ?? 0}, Failed: 1, Skipped: 0\n{error}");
            Environment.ExitCode = 1;
        }
    }

    public static byte[] ImageBytes(string format = "png", int width = 32, int height = 32)
    {
        using var pixels = new SKBitmap(width, height);
        pixels.Erase(new SKColor(25, 130, 92));
        using var image = SKImage.FromBitmap(pixels);
        using var encoded = image.Encode(format switch { "jpg" => SKEncodedImageFormat.Jpeg, "webp" => SKEncodedImageFormat.Webp, _ => SKEncodedImageFormat.Png }, 100);
        return encoded.ToArray();
    }

    private static async Task Run(TestApp app, Checks c)
    {
        var directory = Path.Combine(app.TempRoot, "avatars");
        int FileCount() => Directory.Exists(directory) ? Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length : 0;
        Task<string?> Key(int id) => app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.AvatarUrl).SingleAsync());
        async Task<string> Protected() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Users = await db.Users.AsNoTracking().OrderBy(u => u.UserId).Select(u => new { u.UserId, u.Email, u.FullName, u.PasswordHash, u.IsActive, u.CreatedAt }).ToListAsync(),
            Roles = await db.UserRoles.AsNoTracking().OrderBy(u => u.UserId).ThenBy(u => u.RoleId).Select(u => new { u.UserId, u.RoleId, u.AssignedAt }).ToListAsync(),
            Students = await db.Students.AsNoTracking().OrderBy(s => s.StudentId).Select(s => new { s.StudentId, s.StudentCode, s.ClassId, s.Gpa, s.AccumulatedCredits }).ToListAsync(),
            Lecturers = await db.Lecturers.AsNoTracking().OrderBy(l => l.LecturerId).Select(l => new { l.LecturerId, l.LecturerCode, l.DepartmentId, l.AcademicDegree, l.Specialization, l.MaxInternshipQuota, l.MaxThesisQuota }).ToListAsync(),
            Companies = await db.Companies.AsNoTracking().OrderBy(x => x.CompanyId).Select(x => new { x.CompanyId, x.CompanyName, x.TaxCode, x.Industry, x.Address, x.VerificationStatus, x.VerifiedByUserId }).ToListAsync()
        }));
        var baseline = await Protected();
        var otherId = await c.Id("student2");
        using (var anonymous = app.Client())
        {
            foreach (var route in new[] { "/Account/Profile", "/Account/EditProfile", "/Account/Avatar" })
                c.That(Checks.Denied(await anonymous.GetAsync(route)), "Anonymous cannot access " + route);
            c.That(Checks.Denied(await anonymous.PostAsync("/Account/EditProfile", Checks.Form())), "Anonymous cannot edit profiles");
            c.That(Checks.Denied(await anonymous.PostAsync("/Account/UploadAvatar", Checks.Form())), "Anonymous cannot upload avatars");
        }
        foreach (var role in new[] { "admin", "student", "lecturer", "employer" })
        {
            using var client = await c.Login(role);
            var id = await c.Id(role);
            var profile = Checks.Decode(await client.GetStringAsync("/Account/Profile"));
            c.That(profile.Contains("sp-cover") && profile.Contains("sp-avatar") && profile.Contains("Bảo mật tài khoản") &&
                profile.Contains("student-profile.css") && profile.Contains("UploadAvatar"), role + " has cover, avatar, security and upload in the shared Student design");
            c.That(!profile.Contains("chưa được hỗ trợ"), role + " has no obsolete avatar notice");
            c.That((await client.GetAsync("/Account/Avatar")).Headers.Location?.ToString().EndsWith("default-student-avatar.svg") == true, role + " uses default avatar before upload");
            if (role == "student") c.That(profile.Contains("Thông tin sinh viên") && profile.Contains("Kỹ năng") && profile.Contains("Nhà trường quản lý"), "Student academic and skills cards remain");
            if (role == "lecturer") c.That(profile.Contains("Thạc sĩ") && profile.Contains("Công nghệ phần mềm") && profile.Contains("Hạn mức thực tập") && profile.Contains("Hạn mức khóa luận"), "Lecturer shows real degree, specialization and both quotas including zero");
            if (role == "employer") c.That(profile.Contains("Fixture company") && profile.Contains("TEST_ONLY") && profile.Contains("Đã xác minh") && profile.Contains("Địa chỉ kiểm thử"), "Employer shows stored identity and verified status");
            var edit = await client.GetStringAsync("/Account/EditProfile");
            var inputNames = Regex.Matches(edit, "name=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
            c.That(!inputNames.Intersect(new[] { "UserId", "Roles", "StudentCode", "LecturerCode", "DepartmentId", "Gpa", "AccumulatedCredits", "MaxInternshipQuota", "MaxThesisQuota", "VerificationStatus", "CompanyName" }).Any(), role + " edit form contains no protected school fields");
            c.That(inputNames.Contains("FullName") == (role == "lecturer") && inputNames.Contains("Email") == (role == "lecturer") && inputNames.Contains("AcademicDegree") == (role == "lecturer"), role + " personal identity/professional edits follow the lecturer permission");
            c.That(inputNames.Contains("Skills") == (role == "student") && inputNames.Contains("Website") == (role == "employer"), role + " receives only its editable section");
            c.That((await client.PostAsync("/Account/EditProfile", Checks.Form(("PhoneNumber", "0900123456")))).StatusCode == HttpStatusCode.BadRequest, role + " profile edit requires CSRF");
            var fields = new Dictionary<string, string> {
                ["PhoneNumber"] = "0900123456", ["Skills"] = "C#, SQL", ["ContactPerson"] = "Người liên hệ mới", ["ContactPosition"] = "Tuyển dụng",
                ["Website"] = "https://example.invalid/company", ["Description"] = "Giới thiệu cập nhật",
                ["UserId"] = otherId.ToString(), ["FullName"] = "Forbidden", ["Email"] = "forbidden@example.invalid", ["Roles"] = "Admin",
                ["StudentCode"] = "Forbidden", ["LecturerCode"] = "Forbidden", ["Gpa"] = "4", ["AccumulatedCredits"] = "999",
                ["MaxThesisQuota"] = "999", ["MaxInternshipQuota"] = "999", ["CompanyName"] = "Forbidden", ["TaxCode"] = "Forbidden",
                ["VerificationStatus"] = "Rejected", ["VerifiedByUserId"] = id.ToString(), ["AvatarUrl"] = "../../forbidden.png"
            };
            if (role == "lecturer")
            {
                fields["FullName"] = Checks.Field(edit, "FullName");
                fields["Email"] = Checks.Field(edit, "Email");
                fields["EditVersion"] = Checks.Field(edit, "EditVersion");
                fields["AcademicDegree"] = "Thạc sĩ";
                fields["Specialization"] = "Công nghệ phần mềm";
            }
            c.That(Checks.Redirect(await Checks.Post(client, "/Account/EditProfile", "/Account/EditProfile", fields)), role + " can save permitted contact data despite overposted protected fields");
            c.That(await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.PhoneNumber).SingleAsync()) == "0900123456", role + " saves its own phone");
            c.That(await Protected() == baseline, role + " cannot alter protected account, school or verification data");
            c.That(await app.ReadAsync(db => db.Users.Where(u => u.UserId == otherId).Select(u => u.PhoneNumber).SingleAsync()) == "0900000002", role + " cannot edit the posted target user");
            if (role == "student") c.That(await app.ReadAsync(db => db.Students.Where(s => s.StudentId == id).Select(s => s.Skills).SingleAsync()) == "C#, SQL", "Student saves skills");
            if (role == "employer") c.That(await app.ReadAsync(db => db.Companies.AnyAsync(x => x.CompanyId == id && x.ContactPerson == "Người liên hệ mới" && x.ContactPosition == "Tuyển dụng" && x.Website == "https://example.invalid/company" && x.Description == "Giới thiệu cập nhật" && x.VerificationStatus == "Approved")), "Employer saves contacts, website and description without reapproval");
            c.That((await Checks.Post(client, "/Account/EditProfile", "/Account/EditProfile", new() { ["PhoneNumber"] = "<script>invalid</script>" })).StatusCode == HttpStatusCode.OK &&
                await app.ReadAsync(db => db.Users.Where(u => u.UserId == id).Select(u => u.PhoneNumber).SingleAsync()) == "0900123456", role + " invalid phone is rejected without saving");

            var noCsrf = await Upload(client, ImageBytes(), "image.png", "image/png", token: false);
            c.That(noCsrf.StatusCode == HttpStatusCode.BadRequest && await Key(id) is null, role + " avatar upload requires CSRF");
            string? previous = null;
            foreach (var (extension, mime) in new[] { ("png", "image/png"), ("jpg", "image/jpeg"), ("webp", "image/webp") })
            {
                var response = await Upload(client, ImageBytes(extension), "avatar." + extension, mime);
                var key = await Key(id);
                c.That(Checks.Redirect(response) && PrivateAvatarFiles.Owns(id, key), role + " uploads valid " + extension + " using its own random storage key");
                c.That(FileCount() == new[] { "admin", "student", "lecturer", "employer" }.TakeWhile(x => x != role).Count() + 1, role + " replacement cleans the previous owned file");
                c.That(previous is null || !File.Exists(Path.Combine(directory, id.ToString(), Path.GetFileName(previous))), role + " old avatar removed only after successful replacement");
                var served = await client.GetAsync("/Account/Avatar?userId=" + otherId);
                var bytes = await served.Content.ReadAsByteArrayAsync();
                using var decoded = SKBitmap.Decode(bytes);
                c.That(served.StatusCode == HttpStatusCode.OK && served.Content.Headers.ContentType?.MediaType == "image/png" &&
                    served.Headers.CacheControl?.NoStore == true && served.Headers.GetValues("X-Content-Type-Options").Single() == "nosniff" && decoded.Width == 32,
                    role + " protected endpoint serves its normalized pixels with no-store/nosniff despite another user ID");
                c.That(await Key(otherId) is null, role + " upload cannot change another account avatar");
                previous = key;
            }
        }

        using var student = await c.Login("student");
        var studentId = await c.Id("student");
        var current = await Key(studentId); var fileCount = FileCount();
        foreach (var (bytes, name, mime, label) in new[] {
            (Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'/>"), "avatar.svg", "image/svg+xml", "SVG"),
            (Encoding.UTF8.GetBytes("<script>alert(1)</script>"), "avatar.jpg", "image/jpeg", "fake image"),
            (ImageBytes("jpg"), "avatar.png", "image/png", "extension/content mismatch"),
            (ImageBytes()[..12], "avatar.png", "image/png", "truncated image"),
            (Array.Empty<byte>(), "avatar.png", "image/png", "empty file"),
            (new byte[PrivateAvatarFiles.MaximumBytes + 1], "avatar.png", "image/png", "more than 2 MB"),
            (ImageBytes(), "../../avatar.png", "image/png", "forward path traversal"),
            (ImageBytes(), "..\\..\\avatar.png", "image/png", "Windows path traversal"),
            (ImageBytes(), "avatar.png.exe", "image/png", "double executable extension"),
            (ImageBytes(), "avatar.png", "application/octet-stream", "wrong declared MIME"),
            (ImageBytes(width: 4097, height: 1), "avatar.png", "image/png", "excessive dimensions") })
        {
            c.That(Checks.Redirect(await Upload(student, bytes, name, mime)), "Invalid " + label + " returns to Profile");
            var html = Checks.Decode(await student.GetStringAsync("/Account/Profile"));
            c.That(html.Contains("Chưa lưu được ảnh đại diện") && await Key(studentId) == current && FileCount() == fileCount,
                "Invalid " + label + " shows feedback and preserves current avatar/files");
        }
        var pngWithPayload = ImageBytes().Concat(Encoding.UTF8.GetBytes("PROFILE_TEST_SCRIPT_PAYLOAD")).ToArray();
        await Upload(student, pngWithPayload, "pixels.png", "image/png");
        c.That(!Encoding.UTF8.GetString(await student.GetByteArrayAsync("/Account/Avatar")).Contains("PROFILE_TEST_SCRIPT_PAYLOAD"), "Re-encoding removes trailing non-image payload");
        var landscapeJpeg = ImageBytes("jpg", width: 80, height: 40);
        byte[] orientation = [0xff, 0xe1, 0, 34, 69, 120, 105, 102, 0, 0, 73, 73, 42, 0, 8, 0, 0, 0, 1, 0, 18, 1, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0];
        var phoneJpeg = landscapeJpeg[..2].Concat(orientation).Concat(landscapeJpeg[2..]).ToArray();
        await Upload(student, phoneJpeg, "phone.jpg", "image/jpeg");
        using (var portrait = SKBitmap.Decode(await student.GetByteArrayAsync("/Account/Avatar")))
            c.That(portrait.Width == 40 && portrait.Height == 80, "Phone JPEG orientation is applied before metadata is discarded");
        current = await Key(studentId);
        var oldBytes = await student.GetByteArrayAsync("/Account/Avatar");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_avatar BEFORE UPDATE OF AvatarUrl ON Users BEGIN SELECT RAISE(ABORT,'avatar fixture failure'); END;"); return 0; });
        c.That(Checks.Redirect(await Upload(student, ImageBytes(), "new.png", "image/png")), "Avatar database failure returns recoverable feedback");
        var afterFailureBytes = await student.GetByteArrayAsync("/Account/Avatar");
        c.That(await Key(studentId) == current && FileCount() == fileCount && oldBytes.SequenceEqual(afterFailureBytes), "Failed avatar transaction cleans new file and preserves old URL and pixels");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_avatar;"); return 0; });
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_profile BEFORE UPDATE OF PhoneNumber ON Users BEGIN SELECT RAISE(ABORT,'profile fixture failure'); END;"); return 0; });
        var previousSkills = await app.ReadAsync(db => db.Students.Where(s => s.StudentId == studentId).Select(s => s.Skills).SingleAsync());
        c.That((int)(await Checks.Post(student, "/Account/EditProfile", "/Account/EditProfile", new() { ["PhoneNumber"] = "0999999999", ["Skills"] = "Must rollback" })).StatusCode == 409, "Failed profile save has recoverable response");
        c.That(await app.ReadAsync(db => db.Students.Where(s => s.StudentId == studentId).Select(s => s.Skills).SingleAsync()) == previousSkills, "Failed profile transaction rolls back skills as well");
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_profile;"); return 0; });
        using var employer = await c.Login("employer");
        c.That((int)(await Checks.Post(employer, "/Account/EditProfile", "/Account/EditProfile", new() { ["Website"] = "javascript:alert(1)", ["PhoneNumber"] = "0900123456" })).StatusCode == 422,
            "Employer cannot store an executable website scheme");
        c.That(await Protected() == baseline, "Entire profile/upload workflow preserves protected fixture data");
        await app.ReadAsync(async db => { (await db.Companies.SingleAsync()).VerificationStatus = "Pending"; await db.SaveChangesAsync(); return 0; });
        c.That(Checks.Denied(await employer.GetAsync("/Account/Profile")) && Checks.Denied(await employer.PostAsync("/Account/EditProfile", Checks.Form(("VerificationStatus", "Approved")))), "Pending Employer loses access and cannot self-approve through Profile");
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, byte[] bytes, string name, string mime, bool token = true)
    {
        using var form = new MultipartFormDataContent();
        if (token) form.Add(new StringContent(Checks.Token(await client.GetStringAsync("/Account/Profile"))), "__RequestVerificationToken");
        var file = new ByteArrayContent(bytes); file.Headers.ContentType = new MediaTypeHeaderValue(mime);
        form.Add(file, "avatar", name);
        form.Add(new StringContent("99999"), "UserId");
        form.Add(new StringContent("../../untrusted.png"), "AvatarUrl");
        return await client.PostAsync("/Account/UploadAvatar", form);
    }
}

using DoAnTotNghiep.Areas.Admin.Services;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

// Kiểm tra trong bộ nhớ; phần tích hợp cuối dùng SQLite :memory:.
// Không kết nối SQL Server, thay đổi tài khoản thật hoặc gửi email.
static void Check(bool value, string message)
{
    if (!value) throw new InvalidOperationException("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

await StudentAcademicImportChecks.RunAsync(Check);
if (args.SequenceEqual(["--academic-input-only"])) return;

var passwords = Enumerable.Range(0, 10_000).Select(_ => TemporaryStudentPassword.Generate()).ToArray();
Check(passwords.Distinct().Count() == 10_000, "10,000 generated temporary passwords are distinct");
Check(passwords.All(p => p.Length == 16 && p.Any(char.IsUpper) && p.Any(char.IsLower) && p.Any(char.IsDigit) && p.Any(c => !char.IsLetterOrDigit(c))),
    "Every password has 16 characters and all four character groups");
var user = new User(); var hasher = new PasswordHasher<User>();
var hash = hasher.HashPassword(user, passwords[0]);
Check(hash != passwords[0] && hasher.VerifyHashedPassword(user, hash, passwords[0]) != PasswordVerificationResult.Failed &&
    hasher.VerifyHashedPassword(user, hash, passwords[1]) == PasswordVerificationResult.Failed, "PasswordHasher verifies only the correct temporary password");

var credentials = Enumerable.Range(0, passwords.Length).Select(i => new StudentHandoverCredential(
    "DEMO" + i.ToString("D6"), "Sinh viên thử trong bộ nhớ " + i, $"student{i}@example.invalid", "DEMO_CLASS", passwords[i])).ToArray();
Check(!credentials[0].ToString().Contains(passwords[0]) && !JsonSerializer.Serialize(credentials[0]).Contains(passwords[0]),
    "Credential is redacted from default text and JSON output");
byte[]? handover = null;
foreach (var count in new[] { 100, 300, 1000, 10_000 })
{
    var data = StudentHandoverExcel.Create(credentials.Take(count).ToArray());
    using var stream = new MemoryStream(data);
    using var book = new XLWorkbook(stream);
    Check(book.Worksheet("TaiKhoan").LastRowUsed()!.RowNumber() == count + 1 &&
          book.Worksheet("TronThuRieng").LastRowUsed()!.RowNumber() == count + 1,
          $"Excel contains all {count} accounts and individual mail-merge rows");
    var accounts = book.Worksheet("TaiKhoan");
    Check(accounts.Cell(2, 5).GetString() == passwords[0] && accounts.Cell(count + 1, 5).GetString() == passwords[count - 1],
        $"Excel preserves the first and last password for a {count}-row handover");
    Check(accounts.Cell(1, 6).GetString() == "DoiMatKhau" && accounts.Cell(2, 6).GetString() == "Tự nguyện",
        "Handover describes password changes as voluntary");
    var mail = book.Worksheet("TronThuRieng");
    Check(mail.Cell(2, 1).GetString() == credentials[0].Email && mail.Cell(2, 3).GetString().Contains(passwords[0]) &&
        !mail.Cell(2, 3).GetString().Contains(passwords[1]), "Individual message contains only its recipient's credential");
    if (count == 1000) handover = data;
}

// Đọc dữ liệu import lớn bằng đúng StudentExcelService; không ghi file/SQL.
using (var book = new XLWorkbook())
{
    var sheet = book.AddWorksheet("SinhVien");
    string[] headers = ["MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai"];
    for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
    for (var i = 0; i < 10_000; i++)
    {
        var row = credentials[i];
        sheet.Cell(i + 2, 1).Value = row.StudentCode;
        sheet.Cell(i + 2, 2).Value = row.FullName;
        sheet.Cell(i + 2, 3).Value = row.Email;
        sheet.Cell(i + 2, 4).Value = row.ClassName;
    }
    using var data = new MemoryStream(); book.SaveAs(data); data.Position = 0;
    var imported = await new StudentExcelService().ReadAsync(new FormFile(data, 0, data.Length, "file", "demo.xlsx"));
    Check(imported.Count == 10_000 && imported[^1].StudentCode == credentials[^1].StudentCode, "Import parser accepts all 10,000 rows without truncation");
    sheet.Cell(10_002, 1).Value = "ONE_TOO_MANY";
    using var oversized = new MemoryStream(); book.SaveAs(oversized); oversized.Position = 0;
    var rejected = false;
    try { await new StudentExcelService().ReadAsync(new FormFile(oversized, 0, oversized.Length, "file", "demo.xlsx")); }
    catch (InvalidDataException) { rejected = true; }
    Check(rejected, "Files above the declared per-batch row limit are rejected");
}

var protection = new EphemeralDataProtectionProvider();
var clock = new DemoClock();
using var store = new StudentHandoverStore(protection, clock);
var id = store.Save(1, handover!);
Check(store.Take(2, id) is null, "Another Admin cannot download the owner's batch");
Check(store.Take(1, id)!.SequenceEqual(handover!), "Owner receives exactly the original Excel bytes");
Check(store.Take(1, id) is null, "An already-downloaded batch cannot be downloaded again");
var concurrentId = store.Save(1, handover!);
var attempts = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(() => store.Take(1, concurrentId))));
Check(attempts.Count(r => r is not null) == 1, "Only one of 16 simultaneous download attempts succeeds");
var expired = store.Save(1, handover!); clock.Advance(TimeSpan.FromMinutes(16));
Check(store.Take(1, expired) is null, "An expired batch cannot be downloaded");
var revoked = store.Save(1, handover!); store.Discard(2, revoked);
Check(store.Take(1, revoked) is not null, "Another Admin cannot discard the owner's batch");
var cancelled = store.Save(1, handover!); store.Discard(1, cancelled);
Check(store.Take(1, cancelled) is null, "A cancelled/failed transaction's handover can be discarded");
Check(store.Take(1, "invalid") is null, "Malformed handover identifiers are rejected");
var restartId = store.Save(1, handover!);
using var restarted = new StudentHandoverStore(protection, clock);
Check(restarted.Take(1, restartId) is null, "An application restart does not expose or recover old handover data");
if (args.SequenceEqual(["--no-database"]))
{
    Console.WriteLine("Provisioning checks without database writes passed.");
    return;
}
await ProvisioningInMemoryChecks.RunAsync(Check);
Console.WriteLine("All provisioning checks passed. Only in-memory SQLite was used; no SQL Server or email service was accessed.");

sealed class DemoClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 11, 14, 0, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan amount) => now += amount;
}

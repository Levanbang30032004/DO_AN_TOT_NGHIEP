using System.Reflection;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Http;

internal static class StudentAcademicImportChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var service = new StudentExcelService();
        var validate = typeof(StudentExcelService).Assembly
            .GetType("DoAnTotNghiep.Areas.Admin.Services.StudentAcademicInput", throwOnError: true)!
            .GetMethod("Validate", BindingFlags.NonPublic | BindingFlags.Static)!;

        var cases = new (object? Gpa, object? Credits, decimal? ExpectedGpa, int? ExpectedCredits, string? Error)[]
        {
            (3.25, 120, 3.25m, 120, null),
            ("3,25", "120", 3.25m, 120, null),
            ("4.00", 0, 4m, 0, null),
            (0, null, 0m, 0, null),
            (1.85, 10, 1.85m, 10, null),
            (null, null, null, 0, null),
            (4.01, 10, null, 10, "GPA:"),
            (-1, 10, null, 10, "GPA:"),
            ("ba", 10, null, 10, "GPA:"),
            (3.251, 10, null, 10, "GPA:"),
            ("=3+0.25", 10, null, 10, "GPA: không chấp nhận công thức"),
            (3.25, -1, 3.25m, null, "Tín chỉ tích lũy:"),
            (3.25, 1.5, 3.25m, null, "Tín chỉ tích lũy:"),
            (3.25, "=10+1", 3.25m, null, "Tín chỉ tích lũy: không chấp nhận công thức"),
            (3.25, int.MaxValue, 3.25m, int.MaxValue, null),
            (3.25, "2147483648", 3.25m, null, "Tín chỉ tích lũy:")
        };
        var template = service.Template(["LOP-TEST"]);
        using var templateStream = new MemoryStream(template);
        using var book = new XLWorkbook(templateStream);
        var sheet = book.Worksheet(1);
        check(sheet.Cell("F1").GetString() == "GPA" && sheet.Cell("G1").GetString() == "TinChiTichLuy" &&
            book.Worksheet(2).Cell("A2").GetString() == "LOP-TEST" && book.Worksheets.Contains("HuongDan"),
            "New template preserves the class sheet and adds academic columns and guidance");
        for (var i = 0; i < 300; i++)
        {
            var row = i + 2;
            var item = cases[i % cases.Length];
            sheet.Cell(row, 1).Value = (i + 1).ToString("D8");
            sheet.Cell(row, 2).Value = $"Hồ sơ giả {i + 1}";
            sheet.Cell(row, 3).Value = $"import{i}@example.invalid";
            sheet.Cell(row, 4).Value = "LOP-TEST";
            sheet.Cell(row, 5).Value = "0123456789";
            Set(sheet.Cell(row, 6), item.Gpa);
            Set(sheet.Cell(row, 7), item.Credits);
        }
        using var mixedWorkbook = new MemoryStream();
        book.SaveAs(mixedWorkbook);
        var inputs = await ReadAsync(service, mixedWorkbook);
        check(inputs.Count == 300 && inputs[0].StudentCode == "00000001" && inputs[0].PhoneNumber == "0123456789",
            "300 source rows retain student code and phone leading zeros");
        var matched = 0;
        for (var i = 0; i < inputs.Count; i++)
        {
            var errors = new List<string>();
            var result = ((decimal? Gpa, int? Credits))validate.Invoke(null, [inputs[i], errors])!;
            var item = cases[i % cases.Length];
            var correct = inputs[i].RowNumber == i + 2 && result.Gpa == item.ExpectedGpa &&
                result.Credits == item.ExpectedCredits &&
                (item.Error is null ? errors.Count == 0 : errors.Count == 1 && errors[0].StartsWith(item.Error));
            if (i < cases.Length) check(correct, $"Academic values validated on Excel row {i + 2}");
            if (correct) matched++;
        }
        check(matched == 300, "All 300 mixed workbook rows classify as expected");
        check(!CourseEnrollmentEligibility.PassesGpa(1.85m) && !CourseEnrollmentEligibility.PassesGpa(null) &&
            CourseEnrollmentEligibility.PassesGpa(3.25m), "Existing course eligibility rule remains the same");
        if (Environment.GetEnvironmentVariable("IMPORT_GPA_ARTIFACTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(Path.Combine(folder, "MauNhapSinhVien.xlsx"), template);
            await File.WriteAllBytesAsync(Path.Combine(folder, "DuLieuGiaNhapSinhVien.xlsx"), mixedWorkbook.ToArray());
        }
        sheet.Columns(6, 7).Delete();
        using var legacyWorkbook = new MemoryStream();
        book.SaveAs(legacyWorkbook);
        var legacy = await ReadAsync(service, legacyWorkbook);
        var legacyErrors = new List<string>();
        var legacyValues = ((decimal? Gpa, int? Credits))validate.Invoke(null, [legacy[0], legacyErrors])!;
        check(legacy.Count == 300 && legacyValues == (null, 0) && legacyErrors.Count == 0,
            "Five-column legacy workbook keeps NULL GPA and credits default zero");
    }

    private static void Set(IXLCell cell, object? value)
    {
        switch (value)
        {
            case double number: cell.Value = number; break;
            case int integer: cell.Value = integer; break;
            case string formula when formula.StartsWith('='): cell.FormulaA1 = formula[1..]; break;
            case string text: cell.Value = text; break;
        }
    }

    private static Task<IReadOnlyList<StudentImportInput>> ReadAsync(StudentExcelService service, MemoryStream stream)
    {
        stream.Position = 0;
        return service.ReadAsync(new FormFile(stream, 0, stream.Length, "file", "academic.xlsx"));
    }
}

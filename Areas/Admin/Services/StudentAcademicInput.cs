using System.Globalization;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Areas.Admin.ViewModels;

namespace DoAnTotNghiep.Areas.Admin.Services;

internal static class StudentAcademicInput
{
    internal static (decimal? Gpa, int? Credits) Validate(StudentImportInput input, List<string> errors)
    {
        decimal? gpa = null;
        var gpaText = input.GpaText?.Trim();
        if (input.GpaHasFormula)
            errors.Add("GPA: không chấp nhận công thức Excel.");
        else if (!string.IsNullOrEmpty(gpaText))
        {
            if (!Regex.IsMatch(gpaText, @"\A[0-9]+(?:[.,][0-9]{1,2})?\z") ||
                !decimal.TryParse(gpaText.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ||
                value is < 0m or > 4m)
                errors.Add("GPA: nhập số từ 0 đến 4, tối đa hai chữ số thập phân.");
            else
                gpa = value;
        }

        int? credits = 0;
        var creditsText = input.AccumulatedCreditsText?.Trim();
        if (input.CreditsHasFormula)
        {
            credits = null;
            errors.Add("Tín chỉ tích lũy: không chấp nhận công thức Excel.");
        }
        else if (!string.IsNullOrEmpty(creditsText))
        {
            if (creditsText.Any(c => !char.IsAsciiDigit(c)) ||
                !int.TryParse(creditsText, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            {
                credits = null;
                errors.Add("Tín chỉ tích lũy: nhập số nguyên từ 0 đến 2.147.483.647.");
            }
            else
                credits = value;
        }
        return (gpa, credits);
    }
}

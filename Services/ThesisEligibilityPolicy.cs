using System.Globalization;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;

namespace DoAnTotNghiep.Services;

public sealed record ThesisEligibility(decimal? MinimumGpa, int? MinimumCredits)
{
    public bool Configured => MinimumGpa is >= 0 and <= 4 && MinimumCredits is >= 0;
    public string Label => !Configured ? "Chưa có cấu hình GPA/tín chỉ hợp lệ; chưa thể gửi đăng ký nguyện vọng chính thức. Việc lập nhóm vẫn được phép."
        : $"Điều kiện đăng ký nguyện vọng: GPA tối thiểu {MinimumGpa:0.00}/4; tối thiểu {MinimumCredits} tín chỉ.";

    // Academic fields always come from Students -> Classes -> Majors, never from the submitted form.
    public bool Allows(Student student, int departmentId) => Configured && student.Gpa is >= 0 and <= 4 &&
        student.Gpa >= MinimumGpa && student.AccumulatedCredits >= MinimumCredits &&
        student.Class.Major.DepartmentId == departmentId && student.StudentNavigation.IsActive &&
        student.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student);
}

public sealed class ThesisEligibilityPolicy(IConfiguration configuration)
{
    public ThesisEligibility ForRound(int roundId)
    {
        var specific = configuration.GetSection($"Thesis:Eligibility:Rounds:{roundId}");
        // A partial override is invalid: do not inherit missing values from Default.
        var section = specific.Exists() ? specific : configuration.GetSection("Thesis:Eligibility:Default");
        return new(decimal.TryParse(section["MinimumGpa"], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var gpa) ? gpa : null,
            int.TryParse(section["MinimumCredits"], NumberStyles.None, CultureInfo.InvariantCulture, out var credits) ? credits : null);
    }
}

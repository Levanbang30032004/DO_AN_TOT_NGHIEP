using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace DoAnTotNghiep.Security;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Student = "Student";
    public const string Lecturer = "Lecturer";
    public const string Employer = "Employer";
    public static readonly string[] All = [Admin, Student, Lecturer, Employer];

    public static string Label(string role) => role switch
    {
        Admin => "Quản trị hệ thống", Student => "Sinh viên",
        Lecturer => "Giảng viên", Employer => "Doanh nghiệp", _ => "Tài khoản"
    };

    public static string Dashboard(string role) => role == Admin ? "/Admin" : $"/{role}";
    public static string? DefaultRole(ClaimsPrincipal user) => All.FirstOrDefault(user.IsInRole);
}

public static class AccountClaims
{
    public const string PasswordVersion = "account:password-version";
    public const string SessionStartedAt = "account:session-started-at";
    public static string Version(string hash) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash)));

    public static int UserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0
            ? id : throw new InvalidOperationException("Phiên đăng nhập không hợp lệ.");
}

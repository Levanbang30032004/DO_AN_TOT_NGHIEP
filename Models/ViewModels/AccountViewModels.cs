using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Models.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập email.")]
    [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
    [StringLength(150)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập mật khẩu.")]
    [StringLength(128)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập mật khẩu hiện tại.")]
    [StringLength(128, ErrorMessage = "Mật khẩu không được vượt quá 128 ký tự.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập mật khẩu mới.")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "Mật khẩu cần từ 10 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập lại mật khẩu mới.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Hai mật khẩu chưa trùng nhau.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập email.")]
    [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
    [StringLength(150)]
    public string Email { get; set; } = "";
}

public sealed class ResetPasswordViewModel
{
    [Required]
    [StringLength(4096)]
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập mật khẩu mới.")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "Mật khẩu cần từ 10 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập lại mật khẩu mới.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Hai mật khẩu chưa trùng nhau.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed record ProfileViewModel(string FullName, string Email, string? PhoneNumber,
    IReadOnlyList<string> Roles, IReadOnlyList<ProfileField> Fields)
{
    public string? AvatarUrl { get; init; }
    public StudentProfileDetails? Student { get; init; }
}
public sealed record StudentProfileDetails(string StudentCode, string ClassName, string MajorName,
    string DepartmentName, string? CohortYear, string? Skills);
public sealed record ProfileField(string Label, string Value);

public sealed class StudentProfileEditForm
{
    [StringLength(20), RegularExpression(@"[0-9+(). \-]*", ErrorMessage = "Số điện thoại chưa đúng định dạng.")]
    public string? PhoneNumber { get; set; }
    [StringLength(500, ErrorMessage = "Kỹ năng tối đa 500 ký tự.")]
    public string? Skills { get; set; }
}

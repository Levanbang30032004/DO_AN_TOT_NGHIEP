using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Account.ViewModels;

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
    public string AvatarSource { get; init; } = "/images/default-student-avatar.svg";
    public StudentProfileDetails? Student { get; init; }
    public LecturerProfileDetails? Lecturer { get; init; }
    public CompanyProfileDetails? Company { get; init; }
    public string? EditVersion { get; init; }
}
public sealed record LecturerProfileDetails(string LecturerCode, string DepartmentName, string? AcademicDegree,
    string? Specialization, int MaxInternshipQuota, int MaxThesisQuota);
public sealed record CompanyProfileDetails(string CompanyName, string? TaxCode, string? Industry, string? Address,
    string? Website, string? ContactPerson, string? ContactPosition, string? Description, string VerificationStatus);
public sealed record StudentProfileDetails(string StudentCode, string ClassName, string MajorName,
    string DepartmentName, string? CohortYear, string? Skills);
public sealed record ProfileField(string Label, string Value);

public sealed class ProfileEditForm
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public ProfileViewModel? Profile { get; set; }
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? FullName { get; set; }
    [StringLength(150, ErrorMessage = "Email tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
    public string? Email { get; set; }
    [StringLength(50, ErrorMessage = "Học vị tối đa 50 ký tự.")]
    public string? AcademicDegree { get; set; }
    [StringLength(300, ErrorMessage = "Chuyên môn tối đa 300 ký tự.")]
    public string? Specialization { get; set; }
    [StringLength(128, ErrorMessage = "Mật khẩu không được vượt quá 128 ký tự.")]
    [DataType(DataType.Password)]
    public string? CurrentPassword { get; set; }
    [StringLength(64)]
    public string? EditVersion { get; set; }
    [StringLength(20), RegularExpression(@"[0-9+(). \-]*", ErrorMessage = "Số điện thoại chưa đúng định dạng.")]
    public string? PhoneNumber { get; set; }
    [StringLength(500, ErrorMessage = "Kỹ năng tối đa 500 ký tự.")]
    public string? Skills { get; set; }
    [StringLength(100, ErrorMessage = "Người liên hệ tối đa 100 ký tự.")]
    public string? ContactPerson { get; set; }
    [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự.")]
    public string? ContactPosition { get; set; }
    [StringLength(200, ErrorMessage = "Website tối đa 200 ký tự.")]
    public string? Website { get; set; }
    [StringLength(4000, ErrorMessage = "Mô tả tối đa 4.000 ký tự.")]
    public string? Description { get; set; }
}

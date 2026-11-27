using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DoAnTotNghiep.Features.Account.ViewModels;

public abstract class RegisterAccountViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập họ tên người đăng ký.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập email.")]
    [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
    [StringLength(150)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập số điện thoại liên hệ.")]
    [StringLength(20, ErrorMessage = "Điện thoại tối đa 20 ký tự.")]
    public string PhoneNumber { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập mật khẩu.")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "Mật khẩu cần từ 10 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu chưa trùng nhau.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
    [BindNever, ValidateNever]
    public bool RegistrationOpen { get; set; }
    [BindNever, ValidateNever]
    public bool RegistrationLoadFailed { get; set; }
}

public sealed class RegisterEmployerViewModel : RegisterAccountViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập tên doanh nghiệp.")]
    [StringLength(200)]
    public string CompanyName { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập mã số thuế hoặc mã tổ chức.")]
    [StringLength(50)]
    public string TaxCode { get; set; } = "";
    [Required(ErrorMessage = "Bạn hãy nhập địa chỉ doanh nghiệp.")]
    [StringLength(300)]
    public string Address { get; set; } = "";
    [StringLength(150)]
    public string? Industry { get; set; }
}

public sealed record RegistrationResult(bool Success, string? Field = null, string? Error = null);
public sealed record RegistrationListRow(int UserId, string FullName, string Email, string Company, string? TaxCode, string Status, DateTime SubmittedAt);
public sealed record RegistrationPage(IReadOnlyList<RegistrationListRow> Rows, int Total, int Pending, int Page, string? Search, string? Status)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}
public sealed record RegistrationRequestDetail(int UserId, string FullName, string Email, string? PhoneNumber,
    string Role, string Status, DateTime SubmittedAt, bool IsActive, IReadOnlyList<ProfileField> Fields, string? ReviewNote);
public class RegistrationDecisionViewModel
{
    public bool Verified { get; set; }
    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }
}
public sealed class RegistrationReviewViewModel : RegistrationDecisionViewModel
{
    public required RegistrationRequestDetail Request { get; init; }
}

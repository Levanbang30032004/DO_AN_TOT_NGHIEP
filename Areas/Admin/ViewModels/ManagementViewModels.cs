using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public record ManagementOption(int Id, string Label);
public record ManagementResult(bool Success, string? Error = null, int Id = 0);
public sealed record AccountListRow(int Id, string Name, string Email, bool Active, string[] Roles);
public sealed record AccountListModel(IReadOnlyList<AccountListRow> Rows, string? Search, int Page, int Total)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public class AccountIdentityForm
{
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập email."), EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string? PhoneNumber { get; set; }
}
public sealed class CreateLecturerForm : AccountIdentityForm
{
    [Required, StringLength(20)] public string LecturerCode { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Chọn khoa.")] public int DepartmentId { get; set; }
    [StringLength(50)] public string? AcademicDegree { get; set; }
    [StringLength(300)] public string? Specialization { get; set; }
    [Range(0, int.MaxValue)] public int MaxInternshipQuota { get; set; } = 15;
    [Range(0, int.MaxValue)] public int MaxThesisQuota { get; set; } = 8;
    [Required, StringLength(128, MinimumLength = 10), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password), ErrorMessage = "Hai mật khẩu chưa trùng nhau."), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
    [BindNever, ValidateNever] public IReadOnlyList<ManagementOption> Departments { get; set; } = [];
}
public sealed class AccountEditForm : AccountIdentityForm
{
    public string Version { get; set; } = "";
    public string[] Roles { get; set; } = [];
    [BindNever, ValidateNever] public int Id { get; set; }
    [BindNever, ValidateNever] public bool Active { get; set; }
    [BindNever, ValidateNever] public bool HasStudent { get; set; }
    [BindNever, ValidateNever] public bool HasLecturer { get; set; }
    [BindNever, ValidateNever] public bool HasEmployer { get; set; }
    [BindNever, ValidateNever] public bool RegistrationUnapproved { get; set; }
    [BindNever, ValidateNever] public IReadOnlyList<ManagementOption> Departments { get; set; } = [];
    [BindNever, ValidateNever] public IReadOnlyList<ManagementOption> Classes { get; set; } = [];
    [StringLength(20)] public string? StudentCode { get; set; }
    public int? ClassId { get; set; }
    [Range(typeof(decimal), "0", "4", ErrorMessage = "GPA phải nằm trong khoảng 0–4.")] public decimal? Gpa { get; set; }
    [Range(0, int.MaxValue)] public int AccumulatedCredits { get; set; }
    [StringLength(500)] public string? Skills { get; set; }
    [StringLength(20)] public string? LecturerCode { get; set; }
    public int? DepartmentId { get; set; }
    [StringLength(50)] public string? AcademicDegree { get; set; }
    [StringLength(300)] public string? Specialization { get; set; }
    [Range(0, int.MaxValue)] public int MaxInternshipQuota { get; set; } = 15;
    [Range(0, int.MaxValue)] public int MaxThesisQuota { get; set; } = 8;
    [StringLength(200)] public string? CompanyName { get; set; }
    [StringLength(50)] public string? TaxCode { get; set; }
    [StringLength(300)] public string? Address { get; set; }
    [StringLength(150)] public string? Industry { get; set; }
    [StringLength(100)] public string? ContactPerson { get; set; }
    public bool ConfirmNewEmployerVerified { get; set; }
}
public sealed class AccountStatusForm
{
    public string Version { get; set; } = "";
    public bool Activate { get; set; }
}
public sealed class CatalogRow
{
    public int Id { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Detail { get; init; } = "";
}
public sealed record CatalogListModel(string Kind, string Title, IReadOnlyList<CatalogRow> Rows, string? Search, int Page, int Total)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public sealed class CatalogForm
{
    public string? Version { get; set; }
    [BindNever, ValidateNever] public int Id { get; set; }
    [BindNever, ValidateNever] public string Kind { get; set; } = "";
    [BindNever, ValidateNever] public string Title { get; set; } = "";
    [Required(ErrorMessage = "Nhập tên danh mục."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(20)] public string? Code { get; set; }
    public int? ParentId { get; set; }
    [StringLength(500)] public string? Description { get; set; }
    [StringLength(20)] public string? CohortYear { get; set; }
    [StringLength(20)] public string? AcademicYear { get; set; }
    public int Semester { get; set; } = 1;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    [BindNever, ValidateNever] public IReadOnlyList<ManagementOption> Parents { get; set; } = [];
}

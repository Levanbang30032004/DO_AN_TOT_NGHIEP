using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed class CreateStudentForm : AccountIdentityForm
{
    [Required(ErrorMessage = "Nhập mã sinh viên."), StringLength(20)]
    [RegularExpression(@"[A-Za-z0-9._-]+", ErrorMessage = "Mã sinh viên chỉ gồm chữ không dấu, số, dấu chấm, gạch ngang hoặc gạch dưới.")]
    public string StudentCode { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Chọn lớp.")]
    public int ClassId { get; set; }
    [BindNever, ValidateNever] public IReadOnlyList<ManagementOption> Classes { get; set; } = [];
}

// Dòng nguồn được giữ ở máy chủ khi xem trước; POST xác nhận chỉ gửi mã phiên import.
public sealed record StudentImportInput(int RowNumber, string StudentCode, string FullName,
    string Email, string ClassName, string? PhoneNumber, bool HasFormula = false);
public sealed record StudentImportRow(StudentImportInput Input, int? ClassId, IReadOnlyList<string> Errors,
    int? UserId = null)
{
    public bool Valid => Errors.Count == 0;
}
public sealed record StudentImportModel(IReadOnlyList<StudentImportRow> Rows, string? PreviewId = null, bool Saved = false, string? HandoverId = null);
public sealed record StudentProvisionResult(IReadOnlyList<StudentImportRow> Rows, string? HandoverId);
public sealed record StudentCreatedModel(int UserId, string FullName, string Email, string HandoverId);
public sealed record StudentAccountRow(int Id, string Code, string FullName, string Email,
    string ClassName, string MajorName, string DepartmentName, bool Active, bool HasStudentRole, string PasswordVersion);
public sealed record StudentAccountListModel(IReadOnlyList<StudentAccountRow> Rows, string? Search,
    int? ClassId, IReadOnlyList<ManagementOption> Classes, int Page, int Total)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}

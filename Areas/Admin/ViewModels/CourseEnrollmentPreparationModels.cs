using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed class CourseEnrollmentPreparationForm
{
    [Required, Display(Name = "Học phần")] public string Module { get; set; } = "Internship";
    [Range(1, int.MaxValue), Display(Name = "Đợt")] public int RoundId { get; set; }
    [Display(Name = "Phạm vi chương trình đã duyệt")] public int ScopeId {get;set;}
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<TrainingChoice> Scopes {get;set;}=[];
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public bool OfficialMode {get;set;}
    [Required, Display(Name = "Cách cung cấp danh sách")] public string InputKind { get; set; } = "Excel";
    public ExistingStudentSelection Selection { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public ExistingStudentPage? Candidates { get; set; }
    [Required, StringLength(300), Display(Name = "Văn bản / nguồn danh sách cần đối chiếu")] public string SourceReference { get; set; } = "";
    [Display(Name = "Tệp .xlsx, tối đa 10 MB")] public IFormFile? File { get; set; }
    [StringLength(220000), Display(Name = "Mã sinh viên, mỗi dòng một mã")] public string? ManualCodes { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<CoursePreparationRound> Rounds { get; set; } = [];
}
public sealed record CoursePreparationRound(int Id, string Name, string Department, string Status);
public sealed record CoursePreparationRow(CourseEnrollmentPreviewRow Validation, string? Name, string? ClassName);
public sealed record CoursePreparationSnapshot(Guid Token, string Module, int RoundId, string RoundName, string Department,
    string SourceReference, string InputKind, DateTimeOffset PreparedAt, IReadOnlyList<CoursePreparationRow> Rows,
    IReadOnlyList<CourseEnrollmentIssue> Errors)
{
    public int ScopeId {get;init;}
    public string? ReferenceFingerprint {get;init;}
    public byte[] SourceHash {get;init;}=[];
    public IReadOnlyList<CourseEnrollmentInput> InputRows {get;init;}=[];
    public int[] SelectedStudentIds {get;init;}=[];
    public string? SelectionFingerprint {get;init;}
    public bool CanConfirm=>ScopeId>0&&Errors.Count==0&&Rows.Count>0&&Rows.All(r=>r.Validation.IsValidData);
}
public sealed record CoursePreparationPage(CoursePreparationSnapshot Snapshot, IReadOnlyList<CoursePreparationRow> Rows,
    string? Search, string? Filter, int Page, int Total)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}

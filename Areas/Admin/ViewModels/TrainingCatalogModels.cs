using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record TrainingChoice(int Id,string Name);
public sealed record TrainingRow(int Id,string Name,string Detail,string Status,string Version)
{public string? StudentCode {get;init;}}
public sealed record TrainingCatalogPage(string Category,string? Search,int Page,int Total,IReadOnlyList<TrainingRow> Rows)
{ public int Pages=>Math.Max(1,(Total+19)/20); }
public sealed class CohortForm
{
    public int Id {get;set;}
    public string? Version {get;set;}
    [Required,StringLength(20),Display(Name="Mã khóa đào tạo")] public string Code {get;set;}="";
    [Required,StringLength(100),Display(Name="Tên khóa đào tạo")] public string Name {get;set;}="";
    [Display(Name="Cho phép dùng cho chương trình mới")] public bool IsActive {get;set;}=true;
}
public sealed class TrainingProgramForm
{
    public int Id {get;set;}
    public string? Version {get;set;}
    [Required,StringLength(30),Display(Name="Mã chương trình")] public string Code {get;set;}="";
    [Required,StringLength(200),Display(Name="Tên chương trình")] public string Name {get;set;}="";
    [Range(1,int.MaxValue),Display(Name="Khóa đào tạo")] public int CohortId {get;set;}
    [Range(1,int.MaxValue),Display(Name="Ngành")] public int MajorId {get;set;}
    [Range(1,int.MaxValue),Display(Name="Phiên bản")] public int VersionNumber {get;set;}=1;
    [Display(Name="Tín chỉ thực tập"),Microsoft.AspNetCore.Mvc.ModelBinder(BinderType=typeof(DoAnTotNghiep.Features.Evaluation.Binding.GradingDecimalBinder))] public decimal? InternshipCredits {get;set;}
    [Display(Name="Tín chỉ đồ án"),Microsoft.AspNetCore.Mvc.ModelBinder(BinderType=typeof(DoAnTotNghiep.Features.Evaluation.Binding.GradingDecimalBinder))] public decimal? ThesisCredits {get;set;}
    [StringLength(300),Display(Name="Nguồn/văn bản chương trình")] public string? SourceReference {get;set;}
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<TrainingChoice> Cohorts {get;set;}=[];
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<TrainingChoice> Majors {get;set;}=[];
}
public sealed class TrainingScopeForm
{
    [Required,Display(Name="Học phần")] public string Module {get;set;}="Internship";
    [Range(1,int.MaxValue),Display(Name="Đợt")] public int RoundId {get;set;}
    [Range(1,int.MaxValue),Display(Name="Chương trình đã duyệt")] public int ProgramVersionId {get;set;}
    [Required,StringLength(300),Display(Name="Văn bản phê duyệt phạm vi")] public string SourceReference {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<TrainingChoice> Programs {get;set;}=[];
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<CoursePreparationRound> Rounds {get;set;}=[];
}
public sealed class TrainingMappingForm
{
    public int StudentId {get;set;}
    public string? Version {get;set;}
    [Display(Name="Mã sinh viên")] public string? StudentCode {get;set;}
    [Range(1,int.MaxValue),Display(Name="Chương trình đã duyệt")] public int ProgramVersionId {get;set;}
    [Required,StringLength(300),Display(Name="Văn bản xác nhận chương trình của sinh viên")] public string SourceReference {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public string? StudentName {get;set;}
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public string? CurrentProgram {get;set;}
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public IReadOnlyList<TrainingChoice> Programs {get;set;}=[];
}

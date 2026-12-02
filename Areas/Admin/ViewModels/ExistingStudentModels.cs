using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed class ExistingStudentFilter
{
    [StringLength(150)] public string? Search { get; set; }
    [StringLength(100)] public string? Cohort { get; set; }
    [Range(1,int.MaxValue)] public int? DepartmentId { get; set; }
    [Range(1,int.MaxValue)] public int? MajorId { get; set; }
    [Range(1,int.MaxValue)] public int? ClassId { get; set; }
    [StringLength(20)] public string? MappingStatus { get; set; }
}
public sealed class ExistingStudentSelection
{
    public ExistingStudentFilter Filter { get; set; } = new();
    public bool AllMatching { get; set; }
    public int[] StudentIds { get; set; } = [];
    public int[] ExcludedIds { get; set; } = [];
}
public sealed record ExistingStudentRow(int Id,string Code,string Name,int ClassId,string ClassName,string? Cohort,
    int MajorId,string Major,int DepartmentId,string Department,int? ProgramId,string? Program,decimal? Gpa,bool Active,bool StudentRole);
public sealed record ExistingStudentPage(ExistingStudentFilter Filter,int Page,int Total,IReadOnlyList<ExistingStudentRow> Rows,
    IReadOnlyList<string> Cohorts,IReadOnlyList<TrainingChoice> Departments,IReadOnlyList<TrainingChoice> Majors,IReadOnlyList<TrainingChoice> Classes)
{
    public int Pages => Math.Max(1,(Total+19)/20);
    public string Endpoint { get; init; } = "";
    public ExistingStudentSelection? SelectionState { get; init; }
}
public sealed class BulkTrainingMappingForm
{
    public ExistingStudentSelection Selection { get; set; } = new();
    [Range(1,int.MaxValue)] public int ProgramVersionId { get; set; }
    [Required,StringLength(300)] public string SourceReference { get; set; } = "";
    [BindNever] public IReadOnlyList<TrainingChoice> Programs { get; set; } = [];
    [BindNever] public ExistingStudentPage? Candidates { get; set; }
}
public sealed record BulkMappingRow(ExistingStudentRow Student,string? Error,bool KeepExisting);
public sealed record BulkMappingPreview(Guid Token,int Actor,int ProgramId,string Program,string SourceReference,
    DateTimeOffset CreatedAt,string Fingerprint,IReadOnlyList<BulkMappingRow> Rows)
{
    public bool CanConfirm => Rows.Count>0 && Rows.All(r=>r.Error is null) && Rows.Any(r=>!r.KeepExisting);
}

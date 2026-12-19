using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record SupervisionRound(int Id,string Name);
public sealed record SupervisorRow(int Id,string Code,string Name,string Department,string? Specialization,int? Limit,int Load,string Version)
{ public int? Remaining=>Limit-Load; }
public sealed record SupervisionStudent(int Id,int EnrollmentId,string Code,string Name,string ClassName,decimal? Gpa,
    int? LecturerId,string? LecturerName,string Status,string Reason,string Version,string? Source);
public sealed record SupervisionPage(string Module,int RoundId,string? Search,string? Filter,int? LecturerId,int Page,int Total,
    IReadOnlyList<SupervisionRound> Rounds,IReadOnlyList<SupervisorRow> Lecturers,IReadOnlyList<SupervisionStudent> Rows,
    int Assigned,int Eligible,int Unassigned,int DraftCount,string? DemoCourseReference=null)
{ public int Pages=>Math.Max(1,(Total+19)/20); public int OfficialStudents{get;init;} public int PdfStudents{get;init;} public string? RoundStatus{get;init;}
  public IReadOnlyList<SupervisorBalance> Balance {get;init;}=[]; }
public sealed record BalanceStudent(int Id,string Code,string Name,string ClassName,decimal? Gpa,bool Proposed,string? Explanation);
public sealed record SupervisionBalancePanel(IReadOnlyList<SupervisorBalance> Rows,bool Preview);
public sealed record SupervisorBalance(SupervisorRow Lecturer,IReadOnlyList<BalanceStudent> Students,decimal? Average,decimal? Minimum,decimal? Maximum,
    int Band2,int Band25,int Band3,int Band35,int Missing)
{
    public int Count=>Students.Count;
    public int Proposed=>Students.Count(s=>s.Proposed);
    public int? Remaining=>Lecturer.Limit-Count;
}
public sealed class SupervisorQuotaForm
{
    public string Module {get;set;}="Internship";
    public int RoundId {get;set;}
    public int LecturerId {get;set;}
    [Range(0,int.MaxValue)] public int StudentLimit {get;set;}
    public string Version {get;set;}="";
}
public sealed class SupervisionPreviewForm
{
    public string Module {get;set;}="Internship";
    public int RoundId {get;set;}
    public string Mode {get;set;}="Manual";
    public int LecturerId {get;set;}
    public int[] StudentIds {get;set;}=[];
    [Required,StringLength(500,MinimumLength=3)] public string Reason {get;set;}="";
    [Required,StringLength(300)] public string Reference {get;set;}="";
    public bool ReplaceExisting {get;set;}
    public bool ConfirmNameMappings {get;set;}
    public IFormFile? File {get;set;}
}
public sealed class SupervisionAdjustmentForm
{
    [Required,StringLength(500,MinimumLength=3)] public string Reason {get;set;}="";
    [MaxLength(10000)] public SupervisionOverride[] Changes {get;set;}=[];
}
public sealed record SupervisionOverride(int StudentId,int? LecturerId);
public sealed record SupervisionChoice(int StudentId,int EnrollmentId,int LecturerId,string StudentCode,string StudentName,string LecturerName,
    string Version,int? PreviousLecturerId,string? Error)
{ public decimal? Gpa {get;init;} public string ClassName {get;init;}=""; public string Explanation {get;init;}="";
  public bool CanAdjust {get;init;} public int? OriginalLecturerId {get;init;} public bool ManuallyAdjusted {get;init;} }
public sealed record SupervisionPreview(Guid Token,int Owner,string Module,int RoundId,string Mode,string Reason,string Reference,
    DateTimeOffset Expires,string Fingerprint,bool ReplaceExisting,IReadOnlyList<SupervisionChoice> Rows)
{
    public IReadOnlyList<SupervisorBalance> Balance {get;init;}=[];
    public int Preserved {get;init;}
    public string Policy {get;init;}="";
    public int AdjustmentCount {get;init;}

    [JsonIgnore] public bool IsThesisExcel => Module == "Thesis" && Mode == "School";
    [JsonIgnore] public bool CanSaveForFeedback => !ReplaceExisting &&
        (Mode == "Auto" && Rows.Any(row => row.Error == null) ||
         IsThesisExcel && Rows.Count > 0 && Rows.All(row => row.Error == null && row.PreviousLecturerId == null));
}
public sealed record MySupervisionRow(string Module,string Round,string StudentCode,string StudentName,string ClassName,
    string? LecturerName,string? Email,string? Phone,string Status,bool Official);

using System.ComponentModel.DataAnnotations;
using DoAnTotNghiep.Features.Evaluation.Binding;
using DoAnTotNghiep.Features.Evaluation.Services;
using Microsoft.AspNetCore.Mvc;
namespace DoAnTotNghiep.Features.Evaluation.ViewModels;

public sealed record DefenseChoice(int Id,string Name);
public sealed class CouncilMemberForm
{
    public int LecturerId {get;set;}
    [Required,StringLength(80)]public string RoleLabel {get;set;}="";
    public bool IsActive {get;set;}
    public bool RequiredToScore {get;set;}
    public bool CanConfirm {get;set;}
}
public sealed class CouncilForm
{
    public int Id {get;set;}
    public int RoundId {get;set;}
    [Required,StringLength(150)]public string Name {get;set;}="";
    [Required,RegularExpression("Draft|Active|Closed")]public string Status {get;set;}="Draft";
    [Required,RegularExpression("AllowSupervisor|ExcludeSupervisor")]public string ConflictRule {get;set;}="";
    [Required,StringLength(300)]public string Reference {get;set;}="";
    [Required]public string Version {get;set;}="new";
    public bool Confirm {get;set;}
    public List<CouncilMemberForm> Members {get;set;}=[];
}
public sealed record CouncilEditor(CouncilForm Form,IReadOnlyList<DefenseChoice> Rounds,IReadOnlyList<DefenseChoice> Lecturers,bool Frozen)
{public IReadOnlyList<DefenseHistory> History {get;init;}=[];}
public sealed record CouncilRow(int Id,string Name,int RoundId,string Round,string Status,int ActiveMembers,bool Frozen);
public sealed record CouncilPage(IReadOnlyList<CouncilRow> Rows,string? Search,int RoundId,int Page,int Total,IReadOnlyList<DefenseChoice> Rounds)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed class DefenseScheduleForm
{
    public int Id {get;set;}
    public int CouncilId {get;set;}
    public int GroupId {get;set;}
    [Required]public DateTime? Start {get;set;}
    [Required]public DateTime? End {get;set;}
    [Required,StringLength(60),RegularExpression(@"[\p{L}\p{N}._-]+") ]public string RoomCode {get;set;}="";
    [Required,StringLength(300)]public string Location {get;set;}="";
    [Required,StringLength(500)]public string Reason {get;set;}="";
    [Required]public string Version {get;set;}="new";
}
public sealed record DefenseScheduleEditor(DefenseScheduleForm Form,IReadOnlyList<DefenseChoice> Councils,IReadOnlyList<DefenseChoice> Groups);
public sealed record DefenseSchedulePreview(DefenseScheduleForm Form,string Group,string Council,string? Error,string Token,DateTime Expires);
public sealed class DefenseChangeForm
{[Required]public string Version {get;set;}="";[Required,StringLength(500)]public string Reason {get;set;}="";public bool Confirm {get;set;}}
public sealed class ThesisPolicyForm
{
    public int RoundId {get;set;}
    [Required]public string Version {get;set;}="";
    [Required,StringLength(300)]public string Reference {get;set;}="";
    [ModelBinder(BinderType=typeof(GradingDecimalBinder))]public decimal? SupervisorWeight {get;set;}
    [ModelBinder(BinderType=typeof(GradingDecimalBinder))]public decimal? EnterpriseWeight {get;set;}
    [ModelBinder(BinderType=typeof(GradingDecimalBinder))]public decimal? CouncilWeight {get;set;}
    public bool Confirm {get;set;}
}
public sealed class EnterpriseAssignmentForm
{
    public int GroupMemberId {get;set;}
    public int CompanyId {get;set;}
    public int EmployerUserId {get;set;}
    [Required,StringLength(300)]public string Reference {get;set;}="";
    [Required]public string Version {get;set;}="";
    public bool Confirm {get;set;}
}
public sealed record EnterpriseEditor(EnterpriseAssignmentForm Form,string Student,IReadOnlyList<DefenseChoice> Companies,IReadOnlyList<DefenseChoice> Employers);
public sealed record DefenseCard(int Id,int StudentId,string Type,int EvaluatorId,string Evaluator,decimal? Score,string? Comment,bool Own);
public sealed record DefenseStudent(int MemberId,int StudentId,string Code,string Name,string Class,string? Enterprise,int? AssignmentId,IReadOnlyList<string> GradingTypes)
{public bool CouncilConfirmed {get;init;}}
public sealed record DefenseReport(int Id,string Name,int Version,string Status,bool HasSource);
public sealed record DefenseHistory(DateTime At,string Actor,string Action,string Detail)
{public long LogId {get;init;}}
public sealed record DefenseDetails(int GroupId,int RoundId,string Group,string Round,string Topic,string? Supervisor,bool Eligible,string Reason,string Version,
    int? ScheduleId,int? CouncilId,string? Council,string? ScheduleStatus,DateTime? StartUtc,DateTime? EndUtc,string? Room,string? Location,
    IReadOnlyList<DefenseStudent> Students,IReadOnlyList<DefenseCard> Cards,IReadOnlyList<DefenseReport> Reports,IReadOnlyList<DefenseHistory> History,bool CanConfirmCouncil,
    IReadOnlyList<DefenseChoice> Templates)
{public string? ScheduleVersion {get;init;}}
public sealed record DefenseRow(int GroupId,int RoundId,string Group,string Round,string? Supervisor,string? Council,DateTime? StartUtc,DateTime? EndUtc,string? Room,string? Status);
public sealed record DefensePage(string Role,string? Search,int RoundId,int Page,int Total,IReadOnlyList<DefenseRow> Rows,IReadOnlyList<DefenseChoice> Rounds)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed class CouncilResultForm
{
    public int GroupId {get;set;}
    public int StudentId {get;set;}
    [Required]public string Version {get;set;}="";
    [Required,ModelBinder(BinderType=typeof(GradingDecimalBinder))]public decimal? Score {get;set;}
    [Required,StringLength(300)]public string Reference {get;set;}="";
    [Required,StringLength(2000)]public string Reason {get;set;}="";
    public IFormFile? Minutes {get;set;}
    public bool Confirm {get;set;}
}
public sealed record CouncilResultPage(CouncilResultForm Form,string Student,IReadOnlyList<DefenseCard> Cards,ConfirmedCouncilResult? Current,bool Complete)
{public bool RequiresWithdrawal {get;init;}public IReadOnlyList<string> RequiredMembers {get;init;}=[];}
public sealed record ThesisGradePage(int RoundId,string? Search,string? Status,int Page,int Total,IReadOnlyList<FinalResultCalculation> Rows,IReadOnlyList<DefenseChoice> Rounds)
{public int Pages=>Math.Max(1,(Total+19)/20);}

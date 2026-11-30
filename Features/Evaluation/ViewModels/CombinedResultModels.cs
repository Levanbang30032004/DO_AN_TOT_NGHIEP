using System.ComponentModel.DataAnnotations;
using DoAnTotNghiep.Features.Evaluation.Services;
namespace DoAnTotNghiep.Features.Evaluation.ViewModels;

public sealed record CombinedChoice(int Id,string Name);
public sealed class CombinedFilter
{
    public string? Search {get;set;}
    public int? ClassId {get;set;}
    public int? CohortId {get;set;}
    public int? MajorId {get;set;}
    public int? ProgramId {get;set;}
    public int? InternshipRoundId {get;set;}
    public int? ThesisRoundId {get;set;}
    public string? Status {get;set;}
    public int Page {get;set;}=1;
}
public sealed record CombinedSelection(int InternshipEnrollmentId,int PlacementId,int ThesisEnrollmentId,int GroupMemberId);
public sealed record CombinedProgram(int Id,string Code,string Name,int Version,int CohortId,string Cohort,int MajorId,string Major,decimal InternshipCredits,decimal ThesisCredits,string Reference,int ApprovedBy,DateTime ApprovedAt);
public sealed record CombinedEnrollment(int Id,int ScopeId,int BatchId,int RoundId,string Round,int ProgramId,string ScopeReference,string BatchReference,int ConfirmedBy,DateTime ConfirmedAt,string Version);
public sealed record CombinedSource(CombinedSelection Selection,CombinedProgram Program,CombinedEnrollment InternshipEnrollment,CombinedEnrollment ThesisEnrollment,VerifiedCoursePublication Internship,VerifiedCoursePublication Thesis,decimal Final);
public sealed record CombinedContext(CombinedProgram Program,CombinedEnrollment InternshipEnrollment,CombinedEnrollment ThesisEnrollment,VerifiedCoursePublication? Internship,VerifiedCoursePublication? Thesis);
public sealed record CombinedHistory(long Id,DateTime At,string Actor,string Action,decimal? Score,string? Reason);
public sealed record CombinedArchive(long Id,int StudentId,string Reference,string Actor,DateTime At,CombinedSource Source);
public sealed record CombinedCalculation(int StudentId,string Code,string Name,string Class,string CurrentProgram,CombinedSelection? Selection,CombinedSource? Source,string? Reason,string Version,long Revision,bool RequiresWithdrawal,decimal? PublishedScore,DateTime? PublishedAt)
{public CombinedContext? Context {get;init;} public bool Ready=>Source!=null&&Reason==null;public string Status=>PublishedScore.HasValue?"Published":RequiresWithdrawal?"Review":Ready?"Ready":"Incomplete";}
public sealed record CombinedDetails(CombinedCalculation Result,IReadOnlyList<CombinedChoice> InternshipEnrollments,IReadOnlyList<CombinedChoice> Placements,IReadOnlyList<CombinedChoice> ThesisEnrollments,IReadOnlyList<CombinedChoice> GroupMembers,IReadOnlyList<CombinedHistory> History);
public sealed class CombinedPreviewForm
{
    public int StudentId {get;set;}
    public int InternshipEnrollmentId {get;set;}
    public int PlacementId {get;set;}
    public int ThesisEnrollmentId {get;set;}
    public int GroupMemberId {get;set;}
    [Required,StringLength(300)]public string Reference {get;set;}="";
    public CombinedSelection Selection=>new(InternshipEnrollmentId,PlacementId,ThesisEnrollmentId,GroupMemberId);
}
public sealed record CombinedPreview(CombinedCalculation Result,string Reference,string Token,DateTime Expires);
public sealed record CombinedPage(CombinedFilter Filter,IReadOnlyList<CombinedCalculation> Rows,int Total,int Ready,int Incomplete,int Published,int Review,IReadOnlyList<CombinedChoice> Classes,IReadOnlyList<CombinedChoice> Cohorts,IReadOnlyList<CombinedChoice> Majors,IReadOnlyList<CombinedChoice> Programs,IReadOnlyList<CombinedChoice> InternshipRounds,IReadOnlyList<CombinedChoice> ThesisRounds)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed record CombinedBatch(Guid Id,int Owner,DateTimeOffset Expires,IReadOnlyList<CombinedPreview> Rows);
public sealed class CombinedWithdrawal
{[Required]public string Version {get;set;}="";[Required,StringLength(500)]public string Reason {get;set;}="";public bool Confirm {get;set;}}

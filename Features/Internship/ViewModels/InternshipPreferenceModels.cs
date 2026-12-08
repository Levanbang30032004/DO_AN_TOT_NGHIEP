using DoAnTotNghiep.Features.Shared.Services;

namespace DoAnTotNghiep.Features.Internship.ViewModels;

public sealed record PreferenceStudentContext(int Id,string Code,string Name,string ClassName,int RoundId,string Round,
    string RoundStatus,DateTime Start,DateTime End,int? SupervisorId,string? Supervisor,string? SupervisorEmail,
    CourseEligibilityAssessment Academic,string? BlockReason);
public sealed record PreferencePosition(int Id,int CompanyId,string Company,string? Industry,string? Address,string? Website,
    string Title,string Description,string Requirements,string? Location,int? MajorId,string? Major,int Quota,int Taken,int Waiting,
    int Accepted,int Remaining,DateTime Deadline,string Version,bool CanChoose=true);
public sealed record PreferenceCatalog(string Role,int? RoundId,string? Search,int? CompanyId,string? Industry,string? Capacity,int Page,
    int Total,int CompaniesCount,int PositionsCount,int Quota,int Taken,int Remaining,IReadOnlyList<InternshipChoice> Rounds,
    IReadOnlyList<InternshipChoice> Companies,IReadOnlyList<string> Industries,IReadOnlyList<PreferencePosition> Rows,
    PreferenceStudentContext? Student)
{public int Pages=>Math.Max(1,(Total+11)/12);}
public sealed record PreferencePositionDetails(string Role,int RoundId,string Round,PreferencePosition Position,
    PreferenceStudentContext? Student);
public sealed record PreferenceEnrollment(int Id,string Code,string Name,string ClassName,decimal? Gpa,string? Supervisor,
    string? SupervisorEmail,string Academic,string Placement,string? Company);
public sealed record PreferenceRoster(int RoundId,string Round,string? Search,string? State,int? LecturerId,int Page,int Total,
    int Enrolled,int Assigned,int GpaPassed,int Placed,IReadOnlyList<InternshipChoice> Rounds,
    IReadOnlyList<InternshipChoice> Lecturers,IReadOnlyList<PreferenceEnrollment> Rows)
{public int Pages=>Math.Max(1,(Total+19)/20);}

public sealed class PreferenceSaveForm
{
    public int RoundId{get;set;}
    public int ExpectedVersion{get;set;}
    public Guid RequestId{get;set;}
    public string SourceVersion{get;set;}="";
    public List<PreferenceSaveChoice> Choices{get;set;}=[];
}
public sealed class PreferenceSaveChoice{public int Priority{get;set;}public int PositionId{get;set;}}
// A single JSON form field avoids the MVC collection/form-key count becoming an
// accidental business limit. Reject oversized or malformed payloads in full.
public sealed class PreferenceSaveRequest
{
    public const int MaximumRequestBytes=2*1024*1024;
    public int RoundId{get;set;}
    public int ExpectedVersion{get;set;}
    public Guid RequestId{get;set;}
    public string SourceVersion{get;set;}="";
    public string? ChoicesJson{get;set;}
    public PreferenceSaveForm ToForm()=>new(){RoundId=RoundId,ExpectedVersion=ExpectedVersion,RequestId=RequestId,SourceVersion=SourceVersion};
}
public sealed record PreferenceEditor(PreferenceStudentContext Student,Services.PreferenceReadiness Readiness,
    PreferenceSaveForm Form,IReadOnlyList<PreferencePosition> Positions,Services.PreferenceRevision? Saved,
    IReadOnlyList<string> Issues,IReadOnlyList<Services.PreferenceRevision> History,int? IncomingPositionId=null)
{public int AvailableCompanies=>Positions.Where(p=>p.CanChoose).Select(p=>p.CompanyId).Distinct().Count();}
public sealed record PreferenceAdminStudent(int StudentId,string Code,string Name,string ClassName,string? Supervisor,decimal? Gpa,string RegistrationStatus,
    Services.PreferenceRevision? Saved,IReadOnlyList<string> Issues);
public sealed record PreferencePriorityDemand(int Priority,int Count);
public sealed record PreferenceDemand(int CompanyId,string Company,IReadOnlyList<PreferencePriorityDemand> ByPriority,int Quota,int Taken,int Remaining)
{public int Total=>ByPriority.Sum(p=>p.Count);}
public sealed record PreferenceRegistrations(int RoundId,string Round,string? Search,string? State,int? CompanyId,int? Priority,int Page,
    int Total,int Enrolled,int Registered,int NeedsReview,Services.PreferenceReadiness Readiness,IReadOnlyList<InternshipChoice> Rounds,
    IReadOnlyList<PreferenceAdminStudent> Rows,IReadOnlyList<PreferenceDemand> Demand,IReadOnlyList<int> PriorityOptions)
{
    public int Pages=>Math.Max(1,(Total+19)/20);
    public int TotalWishes=>Demand.Sum(d=>d.Total);
    public IReadOnlyList<PreferencePriorityDemand> PriorityTotals=>Demand.SelectMany(d=>d.ByPriority).GroupBy(p=>p.Priority).OrderBy(g=>g.Key).Select(g=>new PreferencePriorityDemand(g.Key,g.Sum(p=>p.Count))).ToArray();
}

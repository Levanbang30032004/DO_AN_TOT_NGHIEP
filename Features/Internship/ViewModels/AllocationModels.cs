using System.ComponentModel.DataAnnotations;
using DoAnTotNghiep.Models.Entities;

namespace DoAnTotNghiep.Features.Internship.ViewModels;

public sealed class PartnerForm
{
    public int Id {get;set;}
    public string Version {get;set;}="";
    [Required,StringLength(200)] public string Name {get;set;}="";
    [StringLength(50)] public string? TaxCode {get;set;}
    [StringLength(150)] public string? Industry {get;set;}
    [StringLength(300)] public string? Address {get;set;}
    [StringLength(200),Url] public string? Website {get;set;}
    [StringLength(100)] public string? Contact {get;set;}
    [StringLength(150),EmailAddress] public string? ContactEmail {get;set;}
    [StringLength(20),Phone] public string? ContactPhone {get;set;}
    public string Status {get;set;}="Active";
    [StringLength(500)] public string? Description {get;set;}
    public bool CreateAccount {get;set;}
    [EmailAddress,StringLength(150)] public string? LoginEmail {get;set;}
    public int? ExistingEmployerUserId {get;set;}
}
public sealed record PartnerRow(int Id,string Name,string? Industry,string? Address,string? Contact,string? Email,string? Phone,string Status,int? EmployerUserId,string Version,int Waiting,int Accepted);
public sealed record PartnerPage(IReadOnlyList<PartnerRow> Rows,string? Search,string? Status,int Page,int Total)
{ public int Pages=>Math.Max(1,(Total+19)/20); }
public sealed record PartnerSaved(int Id,string? HandoverId);
public sealed class PartnerPositionForm
{
    public int Id {get;set;}
    public string Version {get;set;}="";
    public int CompanyId {get;set;}
    [Range(1,int.MaxValue)] public int RoundId {get;set;}
    [Required,StringLength(250)] public string Title {get;set;}="";
    [Required,StringLength(4000)] public string Description {get;set;}="";
    [Required,StringLength(4000)] public string Requirements {get;set;}="";
    [StringLength(250)] public string? Location {get;set;}
    [Range(1,int.MaxValue)] public int Quota {get;set;}
    public int? TargetMajorId {get;set;}
    public bool AllocationEnabled {get;set;}=true;
    public DateTime Deadline {get;set;}
    public string ApprovalStatus {get;set;}="Approved";
}
public sealed record AllocationPosition(int Id,int CompanyId,string Company,string Title,string? Industry,string Requirements,string? Location,int Quota,int Waiting,int Accepted,int Taken,int? MajorId,bool CanConfirm,string Version,int RoundId=0,string Round="",string ApprovalStatus="Approved",bool AllocationEnabled=true,string RowVersion="")
{public int Remaining=>Math.Max(0,Quota-Taken);}
public sealed record PartnerDetails(PartnerForm Form,IReadOnlyList<AllocationPosition> Positions,IReadOnlyList<InternshipChoice> Rounds,IReadOnlyList<InternshipChoice> Majors,IReadOnlyList<AuditLog> History);
public sealed class AllocationForm
{
    public int RoundId {get;set;}
    public string Mode {get;set;}="Manual";
    public int? PositionId {get;set;}
    public int[] StudentIds {get;set;}=[];
    public bool Demo {get;set;}
    [Required,StringLength(500,MinimumLength=3)] public string Reason {get;set;}="";
    [Required,StringLength(300)] public string Reference {get;set;}="";
}
public sealed record AllocationStudent(int Id,string Code,string Name,string Class,int? SupervisorId,string? Supervisor,string AcademicReason,bool Eligible,int? PlacementId,string? Company,string? Position,string Status,string? Decision,string Version,string? AllocationReason=null,string? DecisionReason=null);
public sealed record AllocationPage(int RoundId,string? Search,string? Filter,int? CompanyId,int? ClassId,int? LecturerId,int Page,int Total,IReadOnlyList<InternshipChoice> Rounds,IReadOnlyList<InternshipChoice> Companies,IReadOnlyList<InternshipChoice> Classes,IReadOnlyList<InternshipChoice> Lecturers,IReadOnlyList<AllocationStudent> Rows,IReadOnlyList<AllocationPosition> Positions,int Students,int Eligible,int Unassigned,int Waiting,int Accepted,int Rejected,int Remaining,string? DemoCourse)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed record AllocationPreferenceChoice(int Priority,int PositionId,int CompanyId,string Company,string Position,string? Problem);
public sealed record AllocationChoice(int StudentId,string Code,string Name,string Class,int? SupervisorId,string? Supervisor,int? EnrollmentId,int? PositionId,string? Company,string? Position,string? Error,
    decimal? Gpa=null,int? Priority=null,int? PreferenceVersion=null,string? Explanation=null,string? State=null,IReadOnlyList<AllocationPreferenceChoice>? Wishes=null);
public sealed record AllocationPreferenceContext(string Policy,string Round,int Enrolled,int Registered,int Eligible,string? WindowError);
public sealed record AllocationPreview(Guid Token,int Actor,int RoundId,bool Demo,string Mode,string Reason,string Reference,string Fingerprint,DateTimeOffset Expires,IReadOnlyList<AllocationChoice> Rows,IReadOnlyList<AllocationPosition> Positions,AllocationPreferenceContext? Preferences=null);
public sealed record AllocationPreferenceOverview(int RoundId,IReadOnlyList<InternshipChoice> Rounds,Services.PreferenceReadiness Readiness,AllocationPreview? Source,string? Search,string? Filter,int? CompanyId,int? Priority,int Page,int Total,IReadOnlyList<AllocationChoice> Rows)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed record AllocationReviewPage(AllocationPreview Preview,string? Search,string? Filter,int? CompanyId,int? Priority,int Page,int Total,IReadOnlyList<AllocationChoice> Rows)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed class AllocationPreferenceAdjustForm{public string ChangesJson{get;set;}="[]";}
public static class AllocationPreferenceText
{
    public static string State(string? state)=>state switch{"Ready"=>"Đủ nguồn để xét","Assigned"=>"Đề xuất phân bổ","Unassigned"=>"Chưa phân bổ / cần xử lý","NoCapacity"=>"Hết nguyện vọng còn chỉ tiêu","Unregistered"=>"Chưa đăng ký nguyện vọng","MissingGpa"=>"GPA chưa hợp lệ","MissingSupervisor"=>"Chưa có GVHD","InvalidCourse"=>"Học phần / phạm vi chưa hợp lệ","InvalidPreferences"=>"Nguồn đăng ký cần đối chiếu","NoValidPreference"=>"Không còn nguyện vọng hợp lệ","Existing"=>"Đã có bố trí · giữ nguyên","Rejected"=>"Đã từ chối · cần xử lý riêng","Deferred"=>"Admin giữ lại xử lý",_=>state??"Chưa có kết quả"};
}
public sealed class AllocationOverride{public int StudentId {get;set;}public int? PositionId {get;set;}}
public sealed class AllocationDecisionForm
{
    [Required] public string Version {get;set;}="";
    [Required] public string Decision {get;set;}="";
    [StringLength(500)] public string? Reason {get;set;}
    [StringLength(100)] public string? SupervisorName {get;set;}
    [StringLength(150),EmailAddress] public string? SupervisorEmail {get;set;}
    [StringLength(20),Phone] public string? SupervisorPhone {get;set;}
}
public sealed record AllocationPlacementRow(int Id,int StudentId,string Code,string Student,string Class,decimal? Gpa,string? Skills,string Company,string? Address,string Position,string? Supervisor,string? EnterpriseSupervisor,string? EnterpriseEmail,string? EnterprisePhone,string Status,string? Decision,string? DecisionReason,string Source,DateOnly Start,DateOnly End,string Version,string? AllocationReason=null,int RoundId=0,string? Round=null);
public sealed record AllocationStudentNotice(int RoundId,string Round,string? Supervisor,string? Email,int WishCount,string Message);
public sealed record AllocationInbox(IReadOnlyList<AllocationPlacementRow> Rows,int Page,int Total,string? Search,string? Status,AllocationStudentNotice? Notice=null)
{public int Pages=>Math.Max(1,(Total+19)/20);}

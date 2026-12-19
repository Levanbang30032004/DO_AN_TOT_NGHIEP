using System.ComponentModel.DataAnnotations;
using DoAnTotNghiep.Features.Shared.Services;

namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public sealed record ThesisAgreementStudent(int StudentId,string Code,string Name,string ClassName,decimal? Gpa,
    int RoundId,string Round,string RoundStatus,int? SupervisorId,string? Supervisor,string? Email,string? Phone,
    int? GroupId,string? GroupName,string? GroupType,string? Topic,string State,string NextStep)
{public CourseEligibilityAssessment? Academic{get;init;}}
public sealed record ThesisAgreementPage(string Role,int? RoundId,string? Search,string? State,int? LecturerId,int Page,
    int Total,int Participants,int Assigned,int Official,int WithoutTopic,IReadOnlyList<ThesisChoice> Rounds,
    IReadOnlyList<ThesisChoice> Lecturers,IReadOnlyList<ThesisAgreementStudent> Rows)
{public int Pages=>Math.Max(1,(Total+19)/20);}
public sealed class ThesisAgreementForm
{
    [Required(ErrorMessage="Biểu mẫu thiếu phiên bản. Hãy tải lại trang.")] public string Version{get;set;}="";
    [Required(ErrorMessage="Nhập tên đề tài."),StringLength(300)] public string Title{get;set;}="";
    [Required(ErrorMessage="Nhập mô tả, mục tiêu và nội dung thực hiện."),StringLength(10000)] public string Description{get;set;}="";
    [StringLength(5000)] public string? Requirements{get;set;}
    [StringLength(300)] public string? Technologies{get;set;}
}
public sealed record ThesisAgreementDetails(string Role,int GroupId,int RoundId,string Round,string RoundStatus,
    string GroupName,string GroupType,string Version,int? SupervisorId,string? Supervisor,string? Email,string? Phone,
    IReadOnlyList<ThesisAgreementStudent> Members,int? TopicId,string? Title,string? Description,string? Requirements,
    string? Technologies,string? TopicStatus,string? Note,bool Official,bool CanRecord,bool CanReview,bool CanFinalize,
    string? BlockReason,string NextStep,int? RegistrationId,string? TopicVersion,string? GroupVersion,
    DateTime RegistrationStart,DateTime RegistrationEnd)
{
    public bool CanPropose { get; init; }
    public bool AwaitingSupervisorReview { get; init; }
}
public static class ThesisAgreementText
{
    public static readonly string[] States=["AwaitingSupervisor","NoGroup","NoTopic","AwaitingSupervisorReview","Pending","Approved","Rejected","RevisionRequired","Official","Conflict","LegacyPreferences"];
    public static string State(string state)=>state switch{
        "AwaitingSupervisor"=>"Chờ phân công GVHD","NoGroup"=>"Chưa có nhóm / cá nhân","NoTopic"=>"Chưa ghi nhận đề tài",
        "AwaitingSupervisorReview"=>"Đề xuất chờ GVHD xem xét","Pending"=>"Nội dung chờ Admin duyệt","Approved"=>"Nội dung đã duyệt · chờ chốt","Rejected"=>"Đề tài bị từ chối",
        "RevisionRequired"=>"Nội dung cần chỉnh sửa","Official"=>"Đề tài chính thức","Conflict"=>"Cần đối chiếu liên kết",
        "LegacyPreferences"=>"Có đăng ký theo luồng hiện có",_=>state};
}

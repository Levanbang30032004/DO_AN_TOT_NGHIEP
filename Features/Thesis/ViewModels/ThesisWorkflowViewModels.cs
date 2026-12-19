using DoAnTotNghiep.Features.Thesis.Services;
using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public class ThesisVersionForm
{
    [Required(ErrorMessage = "Hãy tải lại biểu mẫu."), StringLength(64, MinimumLength = 64)]
    public string Version { get; set; } = "";
}
public sealed class ThesisPreferenceForm : ThesisVersionForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Chọn nguyện vọng thứ nhất.")]
    public int FirstTopicId { get; set; }
    [Range(1, int.MaxValue)] public int? SecondTopicId { get; set; }
    [Range(1, int.MaxValue)] public int? ThirdTopicId { get; set; }
}
public sealed class ThesisAssignmentForm : ThesisVersionForm
{
    [Range(1, int.MaxValue)] public int? RegistrationId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn giảng viên hướng dẫn.")]
    public int SupervisorId { get; set; }
    [Range(1, int.MaxValue)] public int? ReviewerId { get; set; }
}
public sealed class ThesisMilestoneForm : ThesisVersionForm
{
    public int Id { get; set; }
    public int RoundId { get; set; }
    [Required(ErrorMessage = "Nhập tên mốc."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(4000)] public string? Description { get; set; }
    [Required(ErrorMessage = "Nhập hạn nộp theo giờ Việt Nam.")] public DateTime? DueDate { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Thứ tự phải là số nguyên dương.")] public int Order { get; set; } = 1;
}
public sealed class ThesisReportForm : ThesisVersionForm
{
    [Range(1, int.MaxValue)] public int MilestoneId { get; set; }
    [Required(ErrorMessage = "Nhập công việc đã hoàn thành."), StringLength(10000)] public string WorkCompleted { get; set; } = "";
    [Required(ErrorMessage = "Nhập khó khăn hoặc ghi rõ không có."), StringLength(10000)] public string Difficulties { get; set; } = "";
    [Required(ErrorMessage = "Nhập kế hoạch tiếp theo."), StringLength(10000)] public string NextPlan { get; set; } = "";
    [StringLength(500)] public string? ChangeLogNote { get; set; }
    [Required(ErrorMessage = "Chọn báo cáo PDF.")] public IFormFile? Report { get; set; }
    public IFormFile? Source { get; set; }
}
public sealed class ThesisFeedbackForm : ThesisVersionForm
{
    [Required, StringLength(30)] public string Decision { get; set; } = "Approved";
    [Required(ErrorMessage = "Nhập nội dung phản hồi."), StringLength(5000)] public string Content { get; set; } = "";
}
public sealed record ThesisChoice(int Id, string Label);
public sealed record ThesisWorkGroupRow(int Id, int RoundId, string Name, string Round, string Status, string? Topic, string? Supervisor, string? Reviewer);
public sealed record ThesisWorkPage(IReadOnlyList<ThesisWorkGroupRow> Rows, int Total, int Page, int? RoundId, IReadOnlyList<ThesisChoice> Rounds)
{
    public DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? Academic { get; init; }
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public sealed record ThesisTopicOption(int Id, string Title, int MaximumStudents, int MaximumGroups);
public sealed record ThesisPreferenceRow(int Id, int TopicId, string Title, int Priority, string Status);
public sealed record ThesisPreferenceDetails(ThesisWorkGroupRow Group, string Version, bool IsRepresentative, bool CanSave,
    string Eligibility, string? BlockReason, IReadOnlyList<ThesisTopicOption> Topics, IReadOnlyList<ThesisPreferenceRow> Wishes)
{
    public DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? Academic { get; init; }
    public bool UseDirectProposal { get; init; }
}
public sealed record ThesisAssignmentDetails(ThesisPreferenceDetails Preferences, IReadOnlyList<ThesisChoice> Lecturers, bool CanAssign, bool AlreadyApproved, string QuotaLabel, int? SupervisorId, int? ReviewerId);
public sealed record ThesisMilestoneRow(int Id, string Name, string? Description, DateTime Due, int Order, bool IsFinal, string Version, bool HasSubmissions);
public sealed record ThesisMilestonePage(int RoundId, string RoundName, string Version, IReadOnlyList<ThesisMilestoneRow> Rows, bool CanEdit);
public sealed record ThesisProgressCell(int GroupId, string GroupName, int MilestoneId, string MilestoneName, DateTime Due, DateTime? Submitted, int? Version, string? Status);
public sealed record ThesisProgressPage(int RoundId, string RoundName, IReadOnlyList<ThesisProgressCell> Rows, int Page, int TotalGroups,
    int OnTime, int Late, int Missing, int OverdueMissing)
{ public int Pages => Math.Max(1, (TotalGroups + 19) / 20); }
public sealed record ThesisFeedbackRow(string Author, string Content, bool Revision, DateTime At);
public sealed record ThesisReportRow(int Id, int MilestoneId, string Milestone, int Version, string Status, DateTime At, bool IsLate,
    bool HasSource, string? Note, string? WorkCompleted, string? Difficulties, string? NextPlan, string VersionToken, bool IsCurrent, IReadOnlyList<ThesisFeedbackRow> Feedback);
public sealed record ThesisReportPage(ThesisWorkGroupRow Group, string Version, bool CanSubmit, bool CanFeedback,
    IReadOnlyList<ThesisMilestoneRow> Milestones, IReadOnlyList<ThesisReportRow> Reports, int Page, int Total)
{ public int Pages => Math.Max(1, (Total + 19) / 20); public IReadOnlyList<int> SubmittableMilestoneIds {get;init;}=[]; }
public static class ThesisWorkText
{
    public static string Status(string status) => status switch {
        "Forming" => "Đang lập nhóm", "Registered" => "Đã đăng ký", "InProgress" => "Đang thực hiện", "DefenseAllowed" => "Được bảo vệ",
        "Completed" => "Hoàn thành", "Failed" => "Không hoàn thành", "Pending" => "Chờ xét", "Approved" => "Đã duyệt",
        "Rejected" => "Từ chối", "Cancelled" => "Đã hủy", "Submitted" => "Đã nộp", "NeedsRevision" => "Cần sửa", _ => status };
}

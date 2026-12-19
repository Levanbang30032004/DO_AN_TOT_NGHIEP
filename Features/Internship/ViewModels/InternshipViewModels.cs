using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DoAnTotNghiep.Features.Internship.ViewModels;

public record InternshipChoice(int Id, string Label);
public record InternshipPaging(int Page, int Pages, int Total, string? Search, int? RoundId);
public static class InternshipText
{
    public static string Local(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc).AddHours(7).ToString("dd/MM/yyyy HH:mm");
    public static string Status(string value) => value switch {
        "Draft" => "Bản nháp", "Open" => "Mở đăng ký", "InProgress" => "Đang thực tập", "Closed" => "Đã đóng",
        "Pending" => "Chờ xử lý", "Approved" => "Đã duyệt", "Rejected" => "Từ chối", "Confirmed" => "Đã tiếp nhận",
        "Withdrawn" => "Đã rút", "Active" => "Đang thực hiện", "Completed" => "Hoàn thành", "Dropped" => "Đã dừng",
        "PendingApproval" => "Chờ duyệt", "Submitted" => "Đã nộp", "RevisionRequired" => "Cần chỉnh sửa",
        "Outline" => "Đề cương", "Midterm" => "Giữa kỳ", "Final" => "Cuối kỳ", "Interview" => "Phỏng vấn", "Offered" => "Đã mời", _ => value
    };
}
public record InternshipPage<T>(IReadOnlyList<T> Rows, int Total, int Page, string? Search, int? RoundId = null)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
    public int PendingPositions { get; init; }
    public IReadOnlyList<InternshipRoundEligibility> AcademicRounds { get; init; } = [];
    public int? CompanyId {get;init;}
    public int? PositionId {get;init;}
    public string? Location {get;init;}
    public string? Filter {get;init;}
    public string? Capacity {get;init;}
    public IReadOnlyList<InternshipChoice> Companies {get;init;}=[];
    public IReadOnlyList<InternshipChoice> Rounds {get;init;}=[];
    public IReadOnlyList<InternshipChoice> Positions {get;init;}=[];
    public RecruitmentStatistics? Statistics {get;init;}
}
public record RecruitmentStatistics(int Total,int Pending,int Approved,int Rejected,int Accepting,int Applications,int Accepted,int Reserved);
public record InternshipRoundEligibility(int RoundId, string Round, DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment Academic)
{
    public DateTime? RegistrationStart { get; init; }
    public DateTime? RegistrationEnd { get; init; }
}
public record InternshipRoundRow(int Id, string Name, string Department, string Term, DateTime RegistrationStart,
    DateTime RegistrationEnd, DateOnly Start, DateOnly End, string Status, string Version, string Eligibility, bool EligibilityConfigured = true)
{
    public bool CanOpen { get; init; } = true;
}
public record InternshipPositionRow(int Id, int RoundId, string Title, string Company, string Round, string? Location,
    int Quota, int Taken, DateTime Deadline, string Status, string Version)
{
    public bool CanApply { get; init; }
    public string? ApplicationBlockReason { get; init; }
    public string? Industry {get;init;}
    public string? Requirements {get;init;}
    public int Applications {get;init;}
    public int Waiting {get;init;}
    public bool CanEdit {get;init;}
    public string? EditBlockReason {get;init;}
    public string? ApplicationStatus {get;init;}
}
public record InternshipApplicationRow(int Id, string Student, string StudentCode, decimal? Gpa, int Credits,
    string Title, string Company, string Round, string Status, string? Note, DateTime AppliedAt, string Version, string? CoverLetter)
{
    public DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? Academic { get; init; }
    public int PositionId {get;init;}
    public int? PlacementId {get;init;}
    public string? DecisionBlockReason {get;init;}
    public bool CanConfirm=>(Status is "Pending" or "Interview" or "Offered")&&DecisionBlockReason==null;
    public bool CanProcess {get;init;}=true;
}
public record InternshipPlacementRow(int Id, string Student, string StudentCode, string Company, string Round,
    string? Lecturer, string Status, string Version);
public record InternshipDiaryRow(int Id, int Week, DateOnly Start, DateOnly End, string Tasks, string? Results,
    string? Difficulties, bool Confirmed, string? EnterpriseComment, string? LecturerFeedback, string Version)
{
    public bool EnterpriseRevision {get;init;}
    public bool LecturerRevision {get;init;}
    public bool HasEvidence {get;init;}
}
public record InternshipFeedbackRow(string Author, string Content, bool Revision, DateTime At);
public record InternshipReportRow(int Id, string Type, int VersionNumber, string Status, string? Note,
    DateTime At, string Version, IReadOnlyList<InternshipFeedbackRow> Feedback);
public record InternshipPlacementDetails(InternshipPlacementRow Placement, DateOnly Start, DateOnly End,
    IReadOnlyList<InternshipDiaryRow> Diaries, IReadOnlyList<InternshipReportRow> Reports,
    IReadOnlyList<InternshipChoice> Lecturers, string RoundStatus)
{
    public int? SelfFoundRequestId { get; init; }
    public string? ExternalAddress { get; init; }
    public string? ExternalPosition { get; init; }
    public string? ExternalMentor { get; init; }
    public IReadOnlySet<int> VerifiedExternalDiaries { get; init; } = new HashSet<int>();
    public int Weeks => DoAnTotNghiep.Features.Internship.Services.InternshipCalendar.Weeks(Start,End).Count;
    public bool CanSubmit {get;init;}
    public bool CanReview {get;init;}
    public bool CanRevise {get;init;}
    public bool CanSubmitReports {get;init;}
    public int? NextDiaryWeek {get;init;}
    public string? SubmissionHint {get;init;}
    public IReadOnlyList<int> MissingWeeks => Enumerable.Range(1,Math.Max(0,Weeks)).Except(Diaries.Select(d=>d.Week)).ToArray();
}
public record InternshipPositionDetails(InternshipPositionRow Position, string Description, string Requirements,
    string? Benefits, string? ReviewNote, string Eligibility, bool EligibilityConfigured = true)
{
    public DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? Academic { get; init; }
    public string? ApplicationBlockReason { get; init; }
    public bool CanApply => Academic?.CanRegister == true && Position.Taken < Position.Quota && ApplicationBlockReason is null;
    public string? Industry {get;init;}
    public string? CompanyDescription {get;init;}
    public string? CompanyWebsite {get;init;}
    public string? CompanyContact {get;init;}
}
public record RecruitmentNoticePreview(int PositionId, string Title, string Company, DateTime Deadline,
    int Eligible, int AlreadyNotified, int NewRecipients, string? BlockReason, string Token, DateTime ExpiresAt);
public record RecruitmentNoticeResult(int Count, bool AlreadySent);
public class RecruitmentNoticeConfirmation
{
    [Required, StringLength(15000)] public string Token { get; set; } = "";
    public bool Confirmed { get; set; }
}

public class InternshipRoundForm
{
    public int Id { get; set; }
    public string? Version { get; set; }
    [Required, StringLength(150), Display(Name = "Tên đợt")] public string Name { get; set; } = "";
    [Range(1, int.MaxValue), Display(Name = "Học kỳ")] public int TermId { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Khoa")] public int DepartmentId { get; set; }
    [Display(Name = "Mở đăng ký (giờ Việt Nam)")] public DateTime RegistrationStart { get; set; }
    [Display(Name = "Hết hạn đăng ký (giờ Việt Nam)")] public DateTime RegistrationEnd { get; set; }
    [Display(Name = "Bắt đầu thực tập")] public DateOnly Start { get; set; }
    [Display(Name = "Kết thúc thực tập")] public DateOnly End { get; set; }
    public List<InternshipChoice> Terms { get; set; } = [];
    public List<InternshipChoice> Departments { get; set; } = [];
    public string Eligibility { get; set; } = "";
}
public class InternshipPositionForm
{
    public int Id { get; set; }
    public string? Version { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Đợt thực tập")] public int RoundId { get; set; }
    [Required, StringLength(250), Display(Name = "Tên vị trí")] public string Title { get; set; } = "";
    [Required, StringLength(10000), Display(Name = "Mô tả công việc")] public string Description { get; set; } = "";
    [Required, StringLength(10000), Display(Name = "Yêu cầu")] public string Requirements { get; set; } = "";
    [StringLength(5000), Display(Name = "Quyền lợi")] public string? Benefits { get; set; }
    [StringLength(250), Display(Name = "Địa điểm")] public string? Location { get; set; }
    [Range(1, 10000), Display(Name = "Chỉ tiêu")] public int Quota { get; set; } = 1;
    [Display(Name = "Hạn ứng tuyển (giờ Việt Nam)")] public DateTime Deadline { get; set; }
    public List<InternshipChoice> Rounds { get; set; } = [];
    [Display(Name="Ngành phù hợp (không chọn: toàn khoa của đợt)")] public int? TargetMajorId {get;set;}
    public List<InternshipChoice> Majors {get;set;}=[];
}
public class InternshipApplicationForm
{
    [StringLength(200)] public string? PositionVersion {get;set;}
    [Display(Name = "CV định dạng PDF, tối đa 5 MB")] public IFormFile? Cv { get; set; }
    [Display(Name = "Dùng CV mặc định trong hồ sơ")] public bool UseDefaultCv { get; set; }
    public bool HasDefaultCv { get; set; }
    public string? DefaultCvVersion { get; set; }
    [StringLength(5000), Display(Name = "Thư ứng tuyển")] public string? CoverLetter { get; set; }
    public InternshipPositionDetails? Position { get; set; }
}
public class InternshipDecisionForm
{
    [Required] public string Version { get; set; } = "";
    [Required] public string Decision { get; set; } = "";
    [StringLength(500), Display(Name = "Ghi chú / lý do")] public string? Note { get; set; }
}
public class InternshipAssignForm
{
    [Required] public string Version { get; set; } = "";
    [Range(1, int.MaxValue)] public int LecturerId { get; set; }
}
public class InternshipDiaryForm
{
    [Range(1, int.MaxValue), Display(Name = "Tuần số")] public int Week { get; set; } = 1;
    public int DiaryId {get;set;}
    public string? Version {get;set;}
    [Display(Name="Minh chứng PDF, tối đa 10 MiB (không bắt buộc)")] public IFormFile? Evidence {get;set;}
    [Display(Name = "Từ ngày")] public DateOnly Start { get; set; }
    [Display(Name = "Đến ngày")] public DateOnly End { get; set; }
    [Required, StringLength(10000), Display(Name = "Công việc đã thực hiện")] public string Tasks { get; set; } = "";
    [StringLength(10000), Display(Name = "Kết quả")] public string? Results { get; set; }
    [StringLength(10000), Display(Name = "Khó khăn")] public string? Difficulties { get; set; }
}
public class InternshipDiaryReviewForm
{
    [Required] public string Version { get; set; } = "";
    [Required, StringLength(500), Display(Name = "Nhận xét")] public string Note { get; set; } = "";
    public bool Confirm { get; set; }
    public bool RequireRevision {get;set;}
}
public class InternshipReportForm
{
    [Required, Display(Name = "Loại báo cáo")] public string Type { get; set; } = "Final";
    [Required, Display(Name = "Báo cáo PDF, tối đa 10 MB")] public IFormFile? File { get; set; }
    [StringLength(500), Display(Name = "Ghi chú")] public string? Note { get; set; }
}
public class InternshipReportReviewForm
{
    [Required] public string Version { get; set; } = "";
    [Required, StringLength(2000), Display(Name = "Nhận xét báo cáo")] public string Note { get; set; } = "";
    public bool RequireRevision { get; set; }
}

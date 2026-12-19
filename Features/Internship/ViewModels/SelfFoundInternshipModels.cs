using System.ComponentModel.DataAnnotations;
using DoAnTotNghiep.Features.Evaluation.ViewModels;

namespace DoAnTotNghiep.Features.Internship.ViewModels;

public class SelfFoundDetails
{
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(200)] public string CompanyName { get; set; } = "";
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(300)] public string Address { get; set; } = "";
    [StringLength(30)] public string? TaxCode { get; set; }
    [StringLength(300)] public string? Website { get; set; }
    [StringLength(200)] public string? Industry { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(200)] public string Position { get; set; } = "";
    [StringLength(200)] public string? Division { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(4000)] public string WorkDescription { get; set; } = "";
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(100)] public string MentorName { get; set; } = "";
    [StringLength(150)] public string? MentorTitle { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false), StringLength(20)] public string MentorPhone { get; set; } = "";
    [StringLength(150), EmailAddress(ErrorMessage = "Email người hướng dẫn không hợp lệ.")]
    public string? MentorEmail { get; set; }
    public bool Pledged { get; set; }
}

public sealed class SelfFoundForm : SelfFoundDetails
{
    public int RoundId { get; set; }
    public string? Version { get; set; }
    public IFormFile? Acceptance { get; set; }
    public IFormFile? Plan { get; set; }
    public IFormFile? Extra { get; set; }
}

public sealed class SelfFoundRequest : SelfFoundDetails
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int RoundId { get; set; }
    public int? PlacementId { get; set; }
    public string Status { get; set; } = "Draft";
    public string? AcceptanceKey { get; set; }
    public string? PlanKey { get; set; }
    public string? ExtraKey { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class SelfFoundEvent
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public int ActorId { get; set; }
    public DateTime OccurredAt { get; set; }
    public string Kind { get; set; } = "";
    public string? Reason { get; set; }
    public string? Snapshot { get; set; }
    public string? EvidenceKey { get; set; }
    public int? EvaluationId { get; set; }
}

public sealed record SelfFoundStudent(int Id, int RoundId, string Code, string Name, string ClassName,
    string Major, string Department, string Round, string? Lecturer, DateOnly RoundStart, DateOnly RoundEnd);
public sealed record SelfFoundRow(int Id, SelfFoundStudent Student, string Company, string Position, string Status, DateTime? SubmittedAt, int? PlacementId);
public sealed record SelfFoundHistory(int Id, string Actor, DateTime Time, string Kind, string? Reason, bool HasSnapshot, bool HasEvidence);
public sealed record SelfFoundPage(IReadOnlyList<SelfFoundRow> Rows, SelfFoundFilter Filter, int Page, int Total, int Matched,
    IReadOnlyDictionary<string, int> Counts, IReadOnlyList<InternshipChoice> Rounds, IReadOnlyList<InternshipChoice> Departments,
    IReadOnlyList<InternshipChoice> Majors, IReadOnlyList<InternshipChoice> Classes);
public sealed record SelfFoundEditor(SelfFoundStudent Student, SelfFoundForm Form, SelfFoundRequest? Request,
    IReadOnlyList<SelfFoundHistory> History, IReadOnlyList<string> Conflicts, SelfFoundDetails? Preview = null);
public sealed record SelfFoundAssessment(int RequestId, int PlacementId, string Student, string Company, string Mentor,
    IReadOnlyList<InternshipChoice> Templates, int? EntryId, string? State, string? Note, string? Template,
    IReadOnlyList<RubricCriterionRow> Criteria, SelfFoundAssessmentForm? Recording);
public sealed class SelfFoundAssessmentForm
{
    public int EntryId { get; set; }
    public int? PreviousId { get; set; }
    [StringLength(1000)] public string? Note { get; set; }
    public List<EvaluationScoreForm> Scores { get; set; } = [];
}
public sealed class SelfFoundFilter
{
    public string? Search { get; set; }
    public int? RoundId { get; set; }
    public int? DepartmentId { get; set; }
    public int? MajorId { get; set; }
    public int? ClassId { get; set; }
    public string? Status { get; set; }
}

public static class SelfFoundText
{
    public static IReadOnlyDictionary<string, string> States { get; } = new Dictionary<string, string>
    {
        ["Draft"] = "Bản nháp", ["PendingApproval"] = "Chờ xét duyệt", ["NeedRevision"] = "Yêu cầu bổ sung",
        ["Approved"] = "Đã phê duyệt", ["Rejected"] = "Đã từ chối", ["Withdrawn"] = "Đã thu hồi"
    };
    public static string Label(string kind) => States.GetValueOrDefault(kind) ?? kind switch
    {
        "Saved" => "Lưu nội dung", "AssessmentSubmitted" => "Đã nộp phiếu doanh nghiệp",
        "AssessmentReturned" => "Cần nộp lại phiếu", "AssessmentRecorded" => "Đã nhập điểm theo phiếu",
        "DiaryVerified" => "GVHD đối chiếu nhật ký có xác nhận", _ => kind
    };
}

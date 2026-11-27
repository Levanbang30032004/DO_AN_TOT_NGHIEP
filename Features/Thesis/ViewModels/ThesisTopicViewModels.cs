using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public sealed class ThesisTopicForm
{
    [BindNever] public int Id { get; set; }
    [Required(ErrorMessage = "Chọn đợt khóa luận."), Range(1, int.MaxValue)]
    public int ThesisRoundId { get; set; }
    [Required(ErrorMessage = "Nhập tên đề tài."), StringLength(300, ErrorMessage = "Tên đề tài tối đa 300 ký tự.")]
    public string Title { get; set; } = "";
    [Required(ErrorMessage = "Nhập mô tả đề tài."), StringLength(10000, ErrorMessage = "Mô tả tối đa 10.000 ký tự.")]
    public string Description { get; set; } = "";
    [StringLength(5000, ErrorMessage = "Yêu cầu tối đa 5.000 ký tự.")]
    public string? Requirements { get; set; }
    [StringLength(300, ErrorMessage = "Công nghệ tối đa 300 ký tự.")]
    public string? Technologies { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Số nhóm tối thiểu là 1.")]
    public int MaxGroupCount { get; set; } = 1;
    [Range(1, int.MaxValue, ErrorMessage = "Số thành viên tối thiểu là 1.")]
    public int MaxStudentsPerGroup { get; set; } = 1;
    public string? Version { get; set; }
    [BindNever] public IReadOnlyList<ThesisTopicRoundChoice> Rounds { get; set; } = [];
}

public sealed class ThesisTopicReviewForm : IValidatableObject
{
    [Required(ErrorMessage = "Biểu mẫu đã thiếu phiên bản. Vui lòng tải lại trang.")]
    public string Version { get; set; } = "";
    [Required(ErrorMessage = "Chọn kết quả xét duyệt."), RegularExpression("Approved|Rejected", ErrorMessage = "Kết quả xét duyệt không hợp lệ.")]
    public string Decision { get; set; } = "Approved";
    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Decision == "Rejected" && string.IsNullOrWhiteSpace(Note))
            yield return new("Nhập lý do từ chối để giảng viên biết cần điều chỉnh gì.", [nameof(Note)]);
    }
}

public sealed record ThesisTopicRoundChoice(int Id, string Name, int MaxGroupSize, DateTime ProposalEnd);
public sealed record ThesisTopicRow(int Id, string Title, string RoundName, string DepartmentName, string LecturerName,
    int MaxGroupCount, int MaxStudentsPerGroup, string Status, DateTime CreatedAt);
public sealed record ThesisTopicPage(IReadOnlyList<ThesisTopicRow> Rows, int Total, int Page, string? Search,
    string? Status, int? RoundId, IReadOnlyList<ThesisTopicRoundChoice> Rounds)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public sealed record ThesisTopicDetails(int Id, string Title, string Description, string? Requirements, string? Technologies,
    int MaxGroupCount, int MaxStudentsPerGroup, string Status, string? Note, DateTime CreatedAt, string LecturerName,
    string RoundName, string DepartmentName, string RoundStatus, DateTime ProposalEnd, DateTime RegistrationStart,
    bool CanEdit, bool CanReview, string Version);

public static class ThesisTopicText
{
    public static readonly string[] Statuses = ["Pending", "RevisionRequired", "Approved", "Rejected"];
    public static string Status(string value) => value switch { "Pending" => "Chờ duyệt", "Approved" => "Đã duyệt", "Rejected" => "Từ chối", "RevisionRequired" => "Cần chỉnh sửa", _ => value };
}

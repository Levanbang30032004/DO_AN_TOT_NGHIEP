using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public sealed class ThesisRoundForm
{
    public int Id { get; set; }
    public string? Version { get; set; }

    [Required(ErrorMessage = "Nhập tên đợt khóa luận."), StringLength(150, ErrorMessage = "Tên đợt tối đa 150 ký tự.")]
    [Display(Name = "Tên đợt khóa luận")]
    public string Name { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Chọn học kỳ."), Display(Name = "Học kỳ")]
    public int TermId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn khoa."), Display(Name = "Khoa")]
    public int DepartmentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số thành viên tối đa phải là số nguyên từ 1 trở lên.")]
    [Display(Name = "Số thành viên tối đa mỗi nhóm")]
    public int MaxGroupSize { get; set; } = 3;

    [Required(ErrorMessage = "Nhập hạn đề xuất đề tài."), Display(Name = "Hạn đề xuất đề tài")]
    public DateTime? TopicProposalEnd { get; set; }

    [Required(ErrorMessage = "Nhập thời điểm bắt đầu đăng ký."), Display(Name = "Bắt đầu đăng ký")]
    public DateTime? RegistrationStart { get; set; }

    [Required(ErrorMessage = "Nhập thời điểm kết thúc đăng ký."), Display(Name = "Kết thúc đăng ký")]
    public DateTime? RegistrationEnd { get; set; }

    [Display(Name = "Ngày bảo vệ"), DataType(DataType.Date)]
    public DateOnly? DefenseDate { get; set; }

    public IReadOnlyList<ThesisRoundChoice> Terms { get; set; } = [];
    public IReadOnlyList<ThesisRoundChoice> Departments { get; set; } = [];
}

public sealed class ThesisRoundStatusForm
{
    [Required(ErrorMessage = "Biểu mẫu thiếu phiên bản. Hãy tải lại trang."), StringLength(64)]
    public string Version { get; set; } = "";
    [Required(ErrorMessage = "Chọn trạng thái cần chuyển."), StringLength(30)]
    public string Decision { get; set; } = "";
}

public sealed record ThesisRoundChoice(int Id, string Label);
public sealed record ThesisRoundRow(int Id, string Name, string Department, string Term, int MaxGroupSize,
    DateTime TopicProposalEnd, DateTime RegistrationStart, DateTime RegistrationEnd, DateOnly? DefenseDate,
    string Status, string Version, bool CanOpen = false);
public sealed record ThesisRoundPage(IReadOnlyList<ThesisRoundRow> Rows, int Total, int Page, string? Search, string? Status)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}

public static class ThesisRoundText
{
    public static readonly string[] Statuses = ["Draft", "Open", "InProgress", "Defense", "Closed"];
    public static string Status(string value) => value switch
    {
        "Draft" => "Bản nháp", "Open" => "Mở đăng ký", "InProgress" => "Đang thực hiện",
        "Defense" => "Bảo vệ", "Closed" => "Đã đóng", _ => "Không xác định"
    };
    public static string? Next(string value) => value switch
    {
        "Draft" => "Open", "Open" => "InProgress", "InProgress" => "Defense", "Defense" => "Closed", _ => null
    };
    public static string Action(string value) => value switch
    {
        "Open" => "Mở đợt đăng ký", "InProgress" => "Chuyển sang thực hiện",
        "Defense" => "Chuyển sang bảo vệ", "Closed" => "Đóng đợt", _ => ""
    };
    public static string Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(7).ToString("dd/MM/yyyy HH:mm");
}

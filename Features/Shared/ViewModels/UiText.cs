using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Thesis.ViewModels;

namespace DoAnTotNghiep.Features.Shared.ViewModels;

public static class UiText
{
    public static string RoundStatus(string module, string status) => module == "Internship"
        ? InternshipText.Status(status) : ThesisRoundText.Status(status);

    public static string CouncilStatus(string status) => status switch
    {
        "Draft" => "Bản nháp", "Active" => "Hoạt động", "Closed" => "Đã đóng", _ => "Không xác định"
    };

    public static string ScheduleStatus(string? status) => status switch
    {
        "Confirmed" => "Đã xác nhận", "Published" => "Đã công bố", "Cancelled" => "Đã hủy",
        null or "" => "Chưa có lịch được công bố", _ => "Không xác định"
    };
}

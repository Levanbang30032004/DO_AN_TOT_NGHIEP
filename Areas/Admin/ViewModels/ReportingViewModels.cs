using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.WebUtilities;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed class ReportFilter
{
    public string Kind { get; set; } = "Placements";
    public string Module { get; set; } = "All";
    [Range(1, int.MaxValue)] public int? DepartmentId { get; set; }
    [Range(1, int.MaxValue)] public int? MajorId { get; set; }
    [Range(1, int.MaxValue)] public int? CompanyId { get; set; }
    [Range(1, int.MaxValue)] public int? InternshipRoundId { get; set; }
    [Range(1, int.MaxValue)] public int? ThesisRoundId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public string Url(string path, int? page = null, string? kind = null) => QueryHelpers.AddQueryString(path, new Dictionary<string,string?> {
        ["Kind"] = kind ?? Kind, ["Module"] = kind is null ? Module : "All", ["DepartmentId"] = DepartmentId?.ToString(),
        ["MajorId"] = MajorId?.ToString(), ["CompanyId"] = CompanyId?.ToString(),
        ["InternshipRoundId"] = InternshipRoundId?.ToString(), ["ThesisRoundId"] = ThesisRoundId?.ToString(),
        ["Status"] = kind is null ? Status : null, ["Page"] = (page ?? Page).ToString() });
}
public sealed class ReportDataRow
{
    public int Id { get; set; }
    public int DetailId { get; set; }
    public string Module { get; set; } = "";
    public int RoundId { get; set; }
    public string Round { get; set; } = "";
    public int DepartmentId { get; set; }
    public string Department { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Party { get; set; } = "";
    public string Supervisor { get; set; } = "";
    public string Reviewer { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? Due { get; set; }
    public DateTime? Submitted { get; set; }
    public decimal? Score { get; set; }
}
public sealed record ReportChoice(int Id, string Name);
public sealed record ReportMetric(string Label, int Value);
public sealed record ReportPage(ReportFilter Filter, IReadOnlyList<ReportChoice> Departments, IReadOnlyList<ReportChoice> InternshipRounds,
    IReadOnlyList<ReportChoice> ThesisRounds, IReadOnlyList<ReportMetric> Metrics, IReadOnlyList<ReportDataRow> Rows, int Total, DateTime AsOf)
{
    public IReadOnlyList<ReportChoice> Majors { get; init; } = [];
    public IReadOnlyList<ReportChoice> Companies { get; init; } = [];
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public static class ReportText
{
    public const string DataNotice = "Dữ liệu hiện có trong hệ thống, có thể bao gồm bản ghi kiểm thử. Chưa xác nhận là số liệu chính thức của nhà trường.";
    public const string ScopeNotice = "Thẻ tổng hợp theo khoa, ngành và đợt đã chọn; loại báo cáo, học phần và trạng thái lọc danh sách/Excel. Chọn doanh nghiệp giới hạn phạm vi về thực tập. Nhóm khóa luận có thành viên hoạt động thuộc ngành được tính một lần; phiếu cá nhân lọc đúng ngành của sinh viên được chấm. Danh mục đợt/đề tài và giảng viên chỉ có quan hệ khoa; doanh nghiệp không gắn khoa/ngành nên đếm toàn hệ thống nếu chưa chọn riêng doanh nghiệp.";
    public static readonly string[] Kinds = ["Placements", "Groups", "Progress", "Evaluations"];
    public static string Kind(string kind) => kind switch { "Placements" => "Phân công thực tập", "Groups" => "Nhóm và đề tài khóa luận", "Progress" => "Tiến độ khóa luận theo mốc", _ => "Điểm đánh giá thành phần" };
    public static string Status(string status) => status switch {
        "Matched" => "Đã ghép", "Unmatched" => "Chưa ghép", "OnTime" => "Đã nộp đúng hạn", "Late" => "Đã nộp trễ",
        "Missing" => "Chưa nộp, quá hạn", "Upcoming" => "Chưa nộp, còn hạn", "Recorded" => "Đã chấm", "Dropped" => "Dừng thực tập", _ => DashboardStatus(status) };
    private static string DashboardStatus(string status) => DoAnTotNghiep.Features.Shared.Services.DashboardService.StatusLabel(status);
    public static string[] Statuses(string kind) => kind switch {
        "Placements" => ["Active", "Completed", "Dropped"], "Groups" => ["Matched", "Unmatched"],
        "Progress" => ["OnTime", "Late", "Missing", "Upcoming"], _ => ["Recorded"] };
}

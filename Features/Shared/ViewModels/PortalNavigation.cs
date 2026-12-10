using System.Security.Claims;
using DoAnTotNghiep.Security;

namespace DoAnTotNghiep.Features.Shared.ViewModels;

// Presentation links only. Controllers/services remain responsible for authorization.
public sealed record PortalLink(string Label, string Url);
public sealed record PortalRoleNavigation(string Role, string Description, IReadOnlyList<PortalLink> Links);
public static class PortalNavigation
{
    public static IReadOnlyList<PortalRoleNavigation> ForUser(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? AppRoles.All.Where(user.IsInRole).Select(ForRole).ToArray() : [];

    public static PortalRoleNavigation ForRole(string role) => role switch
    {
        AppRoles.Student => new(role, "Theo dõi học phần, giảng viên hướng dẫn, tiếp nhận thực tập và khóa luận.", [
            new("Tìm vị trí thực tập", "/Student/Internships"),
            new("Hồ sơ ứng tuyển", "/Student/Internships/Applications"),
            new("Tiến độ, nhật ký và báo cáo", "/Student/Progress?Module=Internship"),
            new("Nhóm khóa luận", "/Student/ThesisGroups"),
            new("Đề tài và báo cáo nhóm", "/Student/Thesis"),
            new("Hồ sơ của tôi", "/Account/Profile")]),
        AppRoles.Lecturer => new(role, "Đề xuất đề tài, theo dõi và phản hồi công việc được phân công.", [
            new("Đề tài đề xuất", "/Lecturer/ThesisTopics"),
            new("Nhóm khóa luận được phân công", "/Lecturer/Thesis"),
            new("Sinh viên thực tập được hướng dẫn", "/Lecturer/Internships"),
            new("Hồ sơ của tôi", "/Account/Profile")]),
        AppRoles.Employer => new(role, "Quản lý tin tuyển, hồ sơ ứng tuyển và sinh viên của đơn vị.", [
            new("Tin tuyển thực tập của đơn vị", "/Employer/Internships"),
            new("Đăng tin thực tập", "/Employer/Internships/Create"),
            new("Hồ sơ ứng tuyển", "/Employer/Internships/Applications"),
            new("Sinh viên đang thực tập", "/Employer/Internships/Placements"),
            new("Hồ sơ doanh nghiệp", "/Account/Profile")]),
        AppRoles.Admin => new(role, "Cấp tài khoản, tổ chức các đợt và điều phối công việc của nhà trường.", [
            new("Quản lý tài khoản", "/Admin/Accounts"),
            new("Cấp tài khoản sinh viên", "/Admin/Students"),
            new("Duyệt doanh nghiệp", "/Admin/Registrations"),
            new("Đợt thực tập", "/Admin/InternshipRounds"),
            new("Duyệt tin tuyển thực tập", "/Admin/InternshipRounds/Positions"),
            new("Đợt khóa luận", "/Admin/ThesisRounds"),
            new("Danh mục đề tài", "/Admin/ThesisTopics"),
            new("Nhóm và mốc báo cáo", "/Admin/ThesisWorkflow")]),
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}

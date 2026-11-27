using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class StudentController(DashboardService dashboards) : Controller
{
    public async Task<IActionResult> Index() =>
        View("~/Views/Shared/RoleDashboard.cshtml", await dashboards.GetAsync(AppRoles.Student, User.UserId()));
}

using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Employer.Controllers;

[Authorize(Roles = AppRoles.Employer)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class EmployerController(DashboardService dashboards) : Controller
{
    public async Task<IActionResult> Index() =>
        View("~/Views/Shared/RoleDashboard.cshtml", await dashboards.GetAsync(AppRoles.Employer, User.UserId()));
}

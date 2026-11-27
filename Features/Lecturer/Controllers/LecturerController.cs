using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles = AppRoles.Lecturer)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class LecturerController(DashboardService dashboards) : Controller
{
    public async Task<IActionResult> Index() =>
        View("~/Views/Shared/RoleDashboard.cshtml", await dashboards.GetAsync(AppRoles.Lecturer, User.UserId()));
}

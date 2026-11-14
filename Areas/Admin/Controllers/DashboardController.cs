using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class DashboardController(DashboardService dashboards) : Controller
{
    public async Task<IActionResult> Index() => View(await dashboards.GetAsync(AppRoles.Admin, User.UserId()));
    public IActionResult Students() => RedirectToAction("Index", "Students");
    public async Task<IActionResult> Internships() => View("Table", await dashboards.InternshipsAsync());
    public async Task<IActionResult> Theses() => View("Table", await dashboards.ThesesAsync());
}

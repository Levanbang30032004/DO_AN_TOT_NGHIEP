using DoAnTotNghiep.Controllers;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class RoundReadinessController(RoundReadinessService readiness) : InternshipControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(string module, int id, string? academic = null, int page = 1) => View(await readiness.PreviewAsync(module, id, new(User.UserId(), AppRoles.Admin), academic, page));
}

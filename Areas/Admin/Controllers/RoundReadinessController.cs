using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class RoundReadinessController(RoundReadinessService readiness) : InternshipControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(string module, int id, string? academic = null, int page = 1, string? search = null) => View(await readiness.PreviewAsync(module, id, new(User.UserId(), AppRoles.Admin), academic, page, search));
}

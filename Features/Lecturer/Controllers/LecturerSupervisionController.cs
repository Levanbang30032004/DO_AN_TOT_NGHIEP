using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles=AppRoles.Lecturer),Route("Lecturer/Supervision")]
public sealed class LecturerSupervisionController(SupervisionService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(){ViewData["DashboardRole"]=AppRoles.Lecturer;return View("~/Features/Shared/Views/Supervision/Index.cshtml",await service.MineAsync(User.UserId(),AppRoles.Lecturer));}
}

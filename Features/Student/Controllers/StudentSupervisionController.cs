using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles=AppRoles.Student),Route("Student/Supervision")]
public sealed class StudentSupervisionController(SupervisionService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(){ViewData["DashboardRole"]=AppRoles.Student;return View("~/Features/Shared/Views/Supervision/Index.cshtml",await service.MineAsync(User.UserId(),AppRoles.Student));}
}

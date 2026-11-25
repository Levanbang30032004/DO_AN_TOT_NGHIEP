using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/Results")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentResultsController : Controller
{
    // No publication field/policy exists: never infer permission from scores, audits or round status.
    [HttpGet("")] public IActionResult Index()
    {
        ViewData["DashboardRole"] = AppRoles.Student;
        return View("~/Views/Evaluations/Student.cshtml");
    }
}

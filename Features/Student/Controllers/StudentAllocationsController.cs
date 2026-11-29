using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DoAnTotNghiep.Features.Student.Controllers;
[Authorize(Roles=AppRoles.Student),Route("Student/Allocations")]
public sealed class StudentAllocationsController(InternshipAllocationService service):InternshipControllerBase
{
    [HttpGet("")] public async Task<IActionResult> Index(string? search,string? status,int page=1){ViewData["DashboardRole"]=AppRoles.Student;return View("~/Features/Internship/Views/Allocations/Inbox.cshtml",await service.InboxAsync(User.UserId(),AppRoles.Student,search,status,page));}
}

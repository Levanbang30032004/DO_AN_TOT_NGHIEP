using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DoAnTotNghiep.Features.Lecturer.Controllers;
[Authorize(Roles=AppRoles.Lecturer),Route("Lecturer/Allocations")]
public sealed class LecturerAllocationsController(InternshipAllocationService service):InternshipControllerBase
{
    [HttpGet("")] public async Task<IActionResult> Index(string? search,string? status,int page=1){ViewData["DashboardRole"]=AppRoles.Lecturer;return View("~/Features/Internship/Views/Allocations/Inbox.cshtml",await service.InboxAsync(User.UserId(),AppRoles.Lecturer,search,status,page));}
}

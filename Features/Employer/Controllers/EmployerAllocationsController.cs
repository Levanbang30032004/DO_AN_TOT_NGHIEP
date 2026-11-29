using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DoAnTotNghiep.Features.Employer.Controllers;
[Authorize(Roles=AppRoles.Employer),Route("Employer/Allocations")]
public sealed class EmployerAllocationsController(InternshipAllocationService service):InternshipControllerBase
{
    [HttpGet("")] public async Task<IActionResult> Index(string? search,string? status,int page=1){ViewData["DashboardRole"]=AppRoles.Employer;return View("~/Features/Internship/Views/Allocations/Inbox.cshtml",await service.InboxAsync(User.UserId(),AppRoles.Employer,search,status,page));}
    [HttpPost("Decision/{id:int}")]
    public Task<IActionResult> Decision(int id,AllocationDecisionForm form)=>Commit(()=>service.DecideAsync(id,form,User.UserId(),AppRoles.Employer),()=>Index(null,null),_=>"/Employer/Allocations");
}

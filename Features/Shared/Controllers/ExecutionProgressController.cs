using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Shared.Controllers;

[Authorize,Route("{scope:regex(^(Admin|Student|Lecturer|Employer)$)}/Progress")]
public sealed class ExecutionProgressController(ExecutionProgressService progress,InternshipPlacementService placements):InternshipControllerBase
{
    private int Actor(string scope){InternshipSupport.Require(AppRoles.All.Contains(scope)&&User.IsInRole(scope),"Không có quyền sử dụng vai trò này.",403);ViewData["DashboardRole"]=scope;return User.UserId();}
    [HttpGet("")]
    public async Task<IActionResult> Index(string scope,ExecutionFilter filter)=>View("~/Features/Shared/Views/Progress/Index.cshtml",await progress.ListAsync(filter,Actor(scope),scope));
    [HttpGet("{module}/{id:int}")]
    public async Task<IActionResult> Details(string scope,string module,int id)=>View("~/Features/Shared/Views/Progress/Details.cshtml",await progress.DetailsAsync(module,id,Actor(scope),scope));
    [HttpPost("{module}/{id:int}/Appraise")]
    public Task<IActionResult> Appraise(string scope,string module,int id,ProgressAppraisalForm form){var actor=Actor(scope);return Commit(()=>progress.AppraiseAsync(module,id,form,actor,scope),()=>Details(scope,module,id),_=>$"/{scope}/Progress/{module}/{id}");}
    [HttpPost("{module}/{id:int}/Revoke")]
    public Task<IActionResult> Revoke(string scope,string module,int id,ProgressAppraisalForm form){var actor=Actor(scope);return Commit(()=>progress.AppraiseAsync(module,id,form,actor,scope,true),()=>Details(scope,module,id),_=>$"/{scope}/Progress/{module}/{id}");}
    [HttpGet("Export")]
    public async Task<IActionResult> Export(string scope,ExecutionFilter filter)=>File(await progress.ExportAsync(filter,Actor(scope),scope),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","tien-do-chinh-thuc.xlsx");
    [HttpGet("Diary/{id:int}/History")]
    public async Task<IActionResult> DiaryHistory(string scope,int id){ViewData["DiaryId"]=id;return View("~/Features/Shared/Views/Progress/DiaryHistory.cshtml",await placements.DiaryHistoryAsync(id,new(Actor(scope),scope)));}
}

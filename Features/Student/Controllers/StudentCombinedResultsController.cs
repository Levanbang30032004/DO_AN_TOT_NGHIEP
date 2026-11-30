using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DoAnTotNghiep.Features.Student.Controllers;
[Authorize(Roles = AppRoles.Student), Route("Student/CombinedResults"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentCombinedResultsController(CombinedResultService results) : Controller
{
    [HttpGet("")] public Task<IActionResult> Index() => Details(User.UserId());
    [HttpGet("{id:int}")] public async Task<IActionResult> Details(int id)
    {
        try { ViewData["DashboardRole"] = AppRoles.Student; return View("~/Features/Evaluation/Views/Evaluations/Combined.cshtml", await results.StudentAsync(User.UserId(), id)); }
        catch (GradingRuleException e) { return StatusCode(e.Status, e.Message); }
    }
    [HttpGet("{id:int}/Download")] public async Task<IActionResult> Download(int id)
    {
        try { return File(await results.StudentExportAsync(User.UserId(), id), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Ket-qua-tong-hop-tin-chi.xlsx"); }
        catch (GradingRuleException e) { return StatusCode(e.Status, e.Message); }
    }
}

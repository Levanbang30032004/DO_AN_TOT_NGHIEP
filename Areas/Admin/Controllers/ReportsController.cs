using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/Reports"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(AdminReportingService reports) : Controller
{
    private IActionResult Error(GradingRuleException e) => StatusCode(e.Status, e.Message);
    [HttpGet("")] public async Task<IActionResult> Index(ReportFilter filter)
    {
        if (!ModelState.IsValid) return UnprocessableEntity("Bộ lọc chưa đúng định dạng.");
        try { return View(await reports.PageAsync(User.UserId(), filter)); } catch (GradingRuleException e) { return Error(e); }
    }
    [HttpGet("Export")] public async Task<IActionResult> Export(ReportFilter filter)
    {
        if (!ModelState.IsValid) return UnprocessableEntity("Bộ lọc chưa đúng định dạng.");
        try { return File(await reports.ExportAsync(User.UserId(), filter), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Bao-cao-" + filter.Kind + ".xlsx"); }
        catch (GradingRuleException e) { return Error(e); }
    }
}

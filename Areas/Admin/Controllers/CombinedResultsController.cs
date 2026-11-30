using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/CombinedResults"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CombinedResultsController(CombinedResultService results) : Controller
{
    [HttpGet("")] public async Task<IActionResult> Index(CombinedFilter filter) => await Run(async () => View(await results.PageAsync(User.UserId(), filter)));
    [HttpGet("{id:int}")] public async Task<IActionResult> Details(int id) => await Run(async () => View(await results.DetailsAsync(User.UserId(), id)));
    [HttpGet("Receipt/{id:long}")] public async Task<IActionResult> Receipt(long id) => await Run(async () => View(await results.ArchiveAsync(User.UserId(), id)));
    [HttpPost("Preview")] public async Task<IActionResult> Preview(CombinedPreviewForm form) => await Run(async () => View(await results.PreviewAsync(User.UserId(), form)));
    [HttpPost("Publish/{id:int}")] public async Task<IActionResult> Publish(int id, string token, bool confirm) => await Run(async () => {
        GradingRules.Require(confirm, "Cần xác nhận công bố."); await results.PublishAsync(User.UserId(), id, token);
        TempData["CombinedSuccess"] = "Đã công bố kết quả tổng hợp theo tín chỉ."; return RedirectToAction(nameof(Details), new { id });
    });
    [HttpPost("Withdraw/{id:int}")] public async Task<IActionResult> Withdraw(int id, CombinedWithdrawal form) => await Run(async () => {
        await results.WithdrawAsync(User.UserId(), id, form); TempData["CombinedSuccess"] = "Đã thu hồi; các biên nhận lịch sử được giữ nguyên.";
        return RedirectToAction(nameof(Details), new { id });
    });
    [HttpPost("Batch")] public async Task<IActionResult> PreviewBatch(int[] ids, string reference) => await Run(async () => {
        var batch = await results.PreviewBatchAsync(User.UserId(), ids, reference); return RedirectToAction(nameof(Batch), new { id = batch.Id });
    });
    [HttpGet("Batch/{id:guid}")] public async Task<IActionResult> Batch(Guid id) => await Run(async () => View(await results.BatchAsync(User.UserId(), id)));
    [HttpPost("Batch/{id:guid}")] public async Task<IActionResult> PublishBatch(Guid id, bool confirm) => await Run(async () => {
        GradingRules.Require(confirm, "Cần xác nhận toàn bộ danh sách."); await results.PublishBatchAsync(User.UserId(), id);
        TempData["CombinedSuccess"] = "Đã công bố toàn bộ danh sách; không thay đổi điểm học phần."; return RedirectToAction(nameof(Index));
    });
    [HttpGet("Export")] public async Task<IActionResult> Export(CombinedFilter filter) => await Run(async () => File(await results.ExportAsync(User.UserId(), filter),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Tong-hop-theo-tin-chi.xlsx"));
    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        if (!ModelState.IsValid) return UnprocessableEntity("Dữ liệu hoặc bộ lọc không hợp lệ.");
        try { return await action(); } catch (GradingRuleException e) { return StatusCode(e.Status, e.Message); }
    }
}

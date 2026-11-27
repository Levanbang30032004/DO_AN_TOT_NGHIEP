using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class RegistrationsController(RegistrationService registration) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        if (!ModelState.IsValid) return BadRequest("Bộ lọc chưa đúng định dạng.");
        try { return View(await registration.PageAsync(User.UserId(), search, status, page)); }
        catch (GradingRuleException error) { return StatusCode(error.Status, error.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var request = await registration.RequestAsync(id);
        return request is null ? NotFound() : View(new RegistrationReviewViewModel { Request = request });
    }

    [HttpPost]
    public async Task<IActionResult> Approve([FromRoute] int id, RegistrationDecisionViewModel model)
    {
        if (!model.Verified) ModelState.AddModelError(nameof(model.Verified), "Bạn cần xác nhận đã đối chiếu hồ sơ trước khi kích hoạt.");
        if (!ModelState.IsValid) return await InvalidAsync(id, model);
        if (!await registration.ReviewAsync(id, User.UserId(), true, model.Verified, model.Note))
            return Conflict("Yêu cầu đã được xử lý hoặc không còn phù hợp để duyệt.");
        TempData["RegistrationSuccess"] = "Đã xác minh và kích hoạt tài khoản.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reject([FromRoute] int id, RegistrationDecisionViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Note)) ModelState.AddModelError(nameof(model.Note), "Bạn hãy ghi lý do từ chối để lưu hồ sơ.");
        if (!ModelState.IsValid) return await InvalidAsync(id, model);
        if (!await registration.ReviewAsync(id, User.UserId(), false, false, model.Note))
            return Conflict("Yêu cầu đã được xử lý hoặc không còn phù hợp để từ chối.");
        TempData["RegistrationSuccess"] = "Đã từ chối yêu cầu. Tài khoản vẫn chưa được phép đăng nhập.";
        return RedirectToAction(nameof(Review), new { id });
    }

    private async Task<IActionResult> InvalidAsync(int id, RegistrationDecisionViewModel model)
    {
        var request = await registration.RequestAsync(id);
        return request is null ? NotFound() : View("Review", new RegistrationReviewViewModel {
            Request = request, Verified = model.Verified, Note = model.Note });
    }
}

using DoAnTotNghiep.Features.Notifications.Controllers;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/Notifications"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class NotificationsController(NotificationBroadcastService broadcasts) : Controller
{
    [HttpGet("")] public async Task<IActionResult> Index(int page=1) => View(await broadcasts.HistoryAsync(User.UserId(),page));
    [HttpGet("Create")] public IActionResult Create() => View(new NotificationBroadcastForm());
    [HttpPost("Preview")] public async Task<IActionResult> Preview(NotificationBroadcastForm form)
    {
        if(!ModelState.IsValid) { Response.StatusCode=422; return View("Create",form); }
        try { return View(await broadcasts.PreviewAsync(User.UserId(),form)); }
        catch(GradingRuleException e) { Response.StatusCode=e.Status; ModelState.AddModelError("",e.Message); return View("Create",form); }
    }
    [HttpPost("Send")] public async Task<IActionResult> Send(NotificationBroadcastConfirmation form)
    {
        if(!ModelState.IsValid) return UnprocessableEntity("Bản xem trước không hợp lệ.");
        try { var sent=await broadcasts.SendAsync(User.UserId(),form.Token); TempData["BroadcastSuccess"]=sent.AlreadySent?"Đợt gửi này đã hoàn thành trước đó; không gửi lại.":$"Đã gửi tới {sent.Count} tài khoản."; return RedirectToAction(nameof(Index)); }
        catch(GradingRuleException e) { return StatusCode(e.Status,e.Message); }
    }
}

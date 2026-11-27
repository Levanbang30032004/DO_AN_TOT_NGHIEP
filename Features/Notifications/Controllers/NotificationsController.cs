using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Notifications.Controllers;

[Authorize, Route("Notifications"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(NotificationService notifications) : Controller
{
    private string[] Roles => AppRoles.All.Where(User.IsInRole).ToArray();
    [HttpGet("")] public async Task<IActionResult> Index(int page = 1, bool unreadOnly = false) =>
        View(await notifications.ListAsync(User.UserId(), AppRoles.All.Where(User.IsInRole).ToArray(), page, unreadOnly));
    [HttpPost("Read/{id:int}")] public async Task<IActionResult> Read(int id, int page = 1, bool unreadOnly = false)
    {
        if (!await notifications.ReadAsync(id, User.UserId())) return NotFound();
        TempData["NoticeSuccess"] = "Đã đánh dấu thông báo là đã đọc.";
        return RedirectToAction(nameof(Index), new { page, unreadOnly });
    }
    [HttpGet("Summary")] public async Task<IActionResult> Summary() => Json(await notifications.SummaryAsync(User.UserId(), Roles));
    [HttpPost("Unread/{id:int}")] public async Task<IActionResult> Unread(int id, int page = 1, bool unreadOnly = false)
    {
        if (!await notifications.UnreadAsync(id, User.UserId())) return NotFound();
        return RedirectToAction(nameof(Index),new {page,unreadOnly});
    }
    [HttpPost("ReadAll")] public async Task<IActionResult> ReadAll(int page = 1, bool unreadOnly = false)
    {
        await notifications.ReadAllAsync(User.UserId());
        return RedirectToAction(nameof(Index),new {page,unreadOnly});
    }
}

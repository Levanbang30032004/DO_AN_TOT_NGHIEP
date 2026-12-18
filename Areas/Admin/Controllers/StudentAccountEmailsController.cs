using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentAccountEmailsController(StudentAccountMailStore store, StudentAccountMailService mail,
    ILogger<StudentAccountEmailsController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index(int page = 1)
    {
        if (!store.Configured) return NotFound();
        try
        {
            var owner = User.UserId();
            var rows = store.BatchIds().Select(store.ReadBatch).Where(batch => batch?.Owner == owner)
                .Select(batch => new StudentMailHistoryRow(batch!.Id, batch.CreatedAt, batch.QueuedAt, batch.Recipients.Length))
                .OrderByDescending(row => row.CreatedAt).ToArray();
            var pages = Math.Max(1, (rows.Length + 19) / 20);
            page = Math.Clamp(page, 1, pages);
            return View(new StudentMailHistory(rows.Skip((page - 1) * 20).Take(20).ToArray(), page, pages));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            logger.LogWarning("Could not display student email history ({ErrorType}).", e.GetType().Name);
            return View("Unavailable");
        }
    }

    [HttpGet]
    public IActionResult Details(Guid id, string? search, StudentMailStatus? status, int page = 1)
    {
        if (!store.Configured) return NotFound();
        try
        {
            var batch = store.ReadBatch(id);
            if (batch?.Owner != User.UserId()) return NotFound();
            var rows = batch.Recipients.Select(recipient => new StudentMailRow(recipient, store.ReadDelivery(batch, recipient.UserId))).ToArray();
            search = search?.Trim();
            if (search?.Length > 254) search = search[..254];
            var filtered = rows.Where(row => (status is null || row.Delivery.Status == status) &&
                (string.IsNullOrWhiteSpace(search) ||
                 row.Recipient.Code.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                 row.Recipient.FullName.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                 row.Recipient.Email.Contains(search, StringComparison.OrdinalIgnoreCase))).ToArray();
            var pages = Math.Max(1, (filtered.Length + 24) / 25);
            page = Math.Clamp(page, 1, pages);
            return View(new StudentMailDetails(id, mail.Ready && store.IsCurrent(batch), batch.QueuedAt is not null,
                batch.Recipients.Count(mail.MaySendTo), rows.Length,
                rows.Count(r => r.Delivery.PasswordSetAt is not null),
                rows.GroupBy(r => r.Delivery.Status).ToDictionary(g => g.Key, g => g.Count()),
                filtered.Skip((page - 1) * 25).Take(25).ToArray(), filtered.Length, page, pages, search, status));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            logger.LogWarning("Could not display student email batch ({ErrorType}).", e.GetType().Name);
            return View("Unavailable");
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Queue(Guid id, bool confirm) => ChangeQueueAsync(id, confirm, retry: false);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Retry(Guid id, bool confirm, int? userId) => ChangeQueueAsync(id, confirm, retry: true, userId);

    private async Task<IActionResult> ChangeQueueAsync(Guid id, bool confirm, bool retry, int? userId = null)
    {
        try
        {
            if (!store.Configured || store.ReadBatch(id)?.Owner != User.UserId()) return NotFound();
            TempData["StudentEmailResult"] = confirm && await mail.QueueAsync(User.UserId(), id, retry, userId)
                ? "Đã ghi nhận yêu cầu gửi. Làm mới để xem trạng thái."
                : "Chưa thể ghi nhận yêu cầu. Kiểm tra xác nhận, cấu hình email và trạng thái của lượt gửi.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or JsonException or SqlException)
        {
            logger.LogWarning("Could not change student email queue ({ErrorType}).", e.GetType().Name);
            TempData["StudentEmailResult"] = "Chưa thể xác minh yêu cầu. Làm mới trạng thái trước khi thử lại.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

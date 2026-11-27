using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountsController(AdminAccountService service) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? search, int page = 1) => View(await service.ListAsync(search, page));
    [HttpGet] public async Task<IActionResult> CreateLecturer() { var m = new CreateLecturerForm(); await service.PopulateAsync(m); return View(m); }
    [HttpPost] public async Task<IActionResult> CreateLecturer(CreateLecturerForm m)
    {
        if (ModelState.IsValid)
        {
            var r = await TryAsync(() => service.CreateAsync(m, User.UserId()));
            if (r.Success) { TempData["ManagementSuccess"] = "Đã tạo tài khoản giảng viên. Bàn giao mật khẩu riêng cho giảng viên và hướng dẫn đổi mật khẩu."; return RedirectToAction(nameof(Edit), new { id = r.Id }); }
            ModelState.AddModelError("", r.Error!);
        }
        await service.PopulateAsync(m); return View(m);
    }
    [HttpGet] public async Task<IActionResult> Edit(int id) { var m = await service.EditAsync(id); return m is null ? NotFound() : View(m); }
    [HttpPost] public async Task<IActionResult> Edit([FromRoute] int id, AccountEditForm m)
    {
        if (!await service.PopulateAsync(m, id)) return NotFound();
        if (ModelState.IsValid)
        {
            var r = await TryAsync(() => service.SaveAsync(id, m, User.UserId()));
            if (r.Success) { TempData["ManagementSuccess"] = "Đã lưu hồ sơ và phân quyền. Phiên đăng nhập có quyền cũ sẽ được kiểm tra lại ở lần truy cập tiếp theo."; return RedirectToAction(nameof(Edit), new { id }); }
            ModelState.AddModelError("", r.Error!);
        }
        return View(m);
    }
    [HttpPost] public async Task<IActionResult> SetStatus([FromRoute] int id, AccountStatusForm m)
    {
        if (!ModelState.IsValid) TempData["ManagementError"] = "Dữ liệu thao tác không hợp lệ.";
        else
        {
            var r = await TryAsync(() => service.StatusAsync(id, m, User.UserId()));
            TempData[r.Success ? "ManagementSuccess" : "ManagementError"] = r.Success ? (m.Activate ? "Đã mở tài khoản." : "Đã khóa tài khoản. Phiên đăng nhập bị chặn ở lần truy cập tiếp theo.") : r.Error;
        }
        return RedirectToAction(nameof(Edit), new { id });
    }
    private static async Task<ManagementResult> TryAsync(Func<Task<ManagementResult>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (ex is DbUpdateException or SqlException) { return new(false, ManagementSupport.DatabaseError(ex)); }
    }
}

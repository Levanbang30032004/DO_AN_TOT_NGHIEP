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
public class CatalogsController(AdminCatalogService service) : Controller
{
    private static bool Valid(string? kind) => kind is not null && AdminCatalogService.Kinds.ContainsKey(kind);
    [HttpGet] public async Task<IActionResult> Index(string kind = "Departments", string? search = null, int page = 1) => !Valid(kind) ? NotFound() : View(await service.ListAsync(kind, search, page));
    [HttpGet] public async Task<IActionResult> Create(string kind)
    {
        if (!Valid(kind)) return NotFound(); var m = new CatalogForm(); await service.PopulateAsync(m, kind, 0); return View("Edit", m);
    }
    [HttpGet] public async Task<IActionResult> Edit(int id, string kind)
    {
        if (!Valid(kind)) return NotFound(); var m = await service.EditAsync(kind, id); return m is null ? NotFound() : View(m);
    }
    [HttpPost] public Task<IActionResult> Create([FromQuery] string kind, CatalogForm m) => SaveAsync(kind, 0, m);
    [HttpPost] public Task<IActionResult> Edit([FromRoute] int id, [FromQuery] string kind, CatalogForm m) => SaveAsync(kind, id, m);
    private async Task<IActionResult> SaveAsync(string kind, int id, CatalogForm m)
    {
        if (!Valid(kind)) return NotFound();
        if (ModelState.IsValid)
        {
            var r = await TryAsync(() => service.SaveAsync(kind, id, m, User.UserId()));
            if (r.Success) { TempData["ManagementSuccess"] = "Đã lưu danh mục."; return RedirectToAction(nameof(Index), new { kind }); }
            ModelState.AddModelError("", r.Error!);
        }
        await service.PopulateAsync(m, kind, id); return View("Edit", m);
    }
    [HttpGet] public async Task<IActionResult> Delete(int id, string kind)
    {
        if (!Valid(kind)) return NotFound(); var m = await service.EditAsync(kind, id); return m is null ? NotFound() : View(m);
    }
    [HttpPost] public async Task<IActionResult> Remove([FromRoute] int id, [FromQuery] string kind, string version)
    {
        if (!Valid(kind)) return NotFound();
        var r = await TryAsync(() => service.RemoveAsync(kind, id, version, User.UserId()));
        TempData[r.Success ? "ManagementSuccess" : "ManagementError"] = r.Success ? "Đã xóa danh mục chưa được sử dụng." : r.Error;
        return RedirectToAction(nameof(Index), new { kind });
    }
    private static async Task<ManagementResult> TryAsync(Func<Task<ManagementResult>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (ex is DbUpdateException or SqlException) { return new(false, ManagementSupport.DatabaseError(ex)); }
    }
}

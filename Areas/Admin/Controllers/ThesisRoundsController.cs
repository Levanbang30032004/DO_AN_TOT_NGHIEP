using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ThesisRoundsController(ThesisRoundService rounds, TimeProvider clock) : Controller
{
    private ThesisRoundActor Actor => new(User.UserId(), AppRoles.Admin);

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        try { return View(await rounds.ListAsync(Actor, search, status, page)); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var today = clock.GetUtcNow().UtcDateTime.AddHours(7).Date;
        return await Form(new ThesisRoundForm { TopicProposalEnd = today.AddDays(7).AddHours(17),
            RegistrationStart = today.AddDays(8).AddHours(8), RegistrationEnd = today.AddDays(22).AddHours(17) });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try { return View("Form", await rounds.EditAsync(id, Actor)); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }

    [HttpPost]
    public Task<IActionResult> Create(ThesisRoundForm form) => Save(0, form);

    [HttpPost]
    public Task<IActionResult> Edit(int id, ThesisRoundForm form) => id <= 0 ? Task.FromResult<IActionResult>(NotFound()) : Save(id, form);

    private async Task<IActionResult> Save(int id, ThesisRoundForm form)
    {
        form.Id = id;
        if (!ModelState.IsValid) { Response.StatusCode = 422; return await Form(form); }
        try
        {
            await rounds.SaveAsync(id, form, Actor);
            TempData["ThesisRoundSuccess"] = id == 0 ? "Đã tạo đợt khóa luận ở trạng thái Bản nháp." : "Đã lưu thay đổi bản nháp.";
            return RedirectToAction(nameof(Index));
        }
        catch (ThesisRoundRuleException e) when (e.Status is 409 or 422)
        { Response.StatusCode = e.Status; ModelState.AddModelError(e.Field ?? "", e.Message); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
        catch (Exception e) when (e is DbUpdateException or DbException)
        { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được đợt. Hãy tải lại trang và kiểm tra thông tin trước khi thử lại."); }
        return await Form(form);
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, ThesisRoundStatusForm form, string? search, string? status, int page = 1)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await rounds.SetStatusAsync(id, form, Actor);
                TempData["ThesisRoundSuccess"] = "Đã chuyển trạng thái đợt khóa luận.";
                return RedirectToAction(nameof(Index), new { search, status, page });
            }
            catch (ThesisRoundRuleException e) when (e.Status is 409 or 422)
            { Response.StatusCode = e.Status; ModelState.AddModelError("", e.Message); }
            catch (ThesisRoundRuleException e) { return RuleError(e); }
            catch (Exception e) when (e is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa đổi được trạng thái. Hãy tải lại danh sách trước khi thử lại."); }
        }
        else Response.StatusCode = 422;
        try { return View(nameof(Index), await rounds.ListAsync(Actor, search, status, page)); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }

    [HttpGet]
    public async Task<IActionResult> AdjustSchedule(int id)
    {
        if (id <= 0) return NotFound();
        try { return View(await rounds.ScheduleFormAsync(id, Actor)); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }

    [HttpPost]
    public async Task<IActionResult> AdjustSchedule(int id, ThesisRoundScheduleForm form)
    {
        if (id <= 0) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                await rounds.AdjustScheduleAsync(id, form, Actor);
                TempData["ThesisRoundSuccess"] = "Đã điều chỉnh thời gian và lưu lịch cũ, lịch mới cùng lý do. Trạng thái đợt được giữ nguyên.";
                return RedirectToAction(nameof(Index));
            }
            catch (ThesisRoundRuleException e) when (e.Status is 409 or 422)
            { Response.StatusCode = e.Status; ModelState.AddModelError(e.Field ?? "", e.Message); }
            catch (ThesisRoundRuleException e) { return RuleError(e); }
            catch (Exception e) when (e is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được lịch. Hãy tải lại biểu mẫu và đối chiếu trước khi thử lại."); }
        }
        else Response.StatusCode = 422;
        try { form.Current = (await rounds.ScheduleFormAsync(id, Actor)).Current; return View(form); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }

    private async Task<IActionResult> Form(ThesisRoundForm form)
    {
        try { await rounds.PopulateAsync(form, Actor); return View("Form", form); }
        catch (ThesisRoundRuleException e) { return RuleError(e); }
    }
    private ContentResult RuleError(ThesisRoundRuleException e) => new() { StatusCode = e.Status, ContentType = "text/plain; charset=utf-8", Content = e.Message };
}

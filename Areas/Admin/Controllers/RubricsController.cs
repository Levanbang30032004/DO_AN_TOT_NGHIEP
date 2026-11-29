using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/Rubrics")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RubricsController(RubricService rubrics) : Controller
{
    private GradingActor Actor => new(User.UserId(), AppRoles.Admin);
    private IActionResult Page(string view, object model) => View("~/Features/Evaluation/Views/Rubrics/" + view + ".cshtml", model);
    private IActionResult RuleError(GradingRuleException error) => new ContentResult { StatusCode = error.Status, ContentType = "text/plain; charset=utf-8", Content = error.Message };
    private async Task<IActionResult> Read<T>(string view, Func<Task<T>> read)
    {
        try { return Page(view, (await read())!); } catch (GradingRuleException error) { return RuleError(error); }
    }
    [HttpGet("")] public Task<IActionResult> Index(string? search, int page = 1) => Read("Index", () => rubrics.ListAsync(Actor, search, page));
    [HttpGet("Details/{id:int}")] public Task<IActionResult> Details(int id) => Read("Details", () => rubrics.DetailsAsync(id, Actor));
    [HttpGet("Create")] public IActionResult Create() => Page("Form", new RubricTemplateForm { Criteria = [new() { OrderIndex = 1 }, new() { OrderIndex = 2 }, new() { OrderIndex = 3 }] });
    [HttpGet("Edit/{id:int}")] public Task<IActionResult> Edit(int id) => Read("Form", () => rubrics.EditAsync(id, Actor));
    [HttpGet("Copy/{id:int}")] public Task<IActionResult> Copy(int id)=>Read("Form",()=>rubrics.CopyAsync(id,Actor));
    [HttpPost("Create")] public Task<IActionResult> Create(RubricTemplateForm form) => Save(0, form);
    [HttpPost("Edit/{id:int}")] public Task<IActionResult> Edit(int id, RubricTemplateForm form) => Save(id, form);
    private async Task<IActionResult> Save(int id, RubricTemplateForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            try { var saved = await rubrics.SaveAsync(id, form, Actor); TempData["GradingSuccess"] = "Đã lưu mẫu và tiêu chí đánh giá."; return Redirect("/Admin/Rubrics/Details/" + saved); }
            catch (GradingRuleException error) when (error.Status is 409 or 422) { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (GradingRuleException error) { return RuleError(error); }
            catch (Exception error) when (error is DbUpdateException or DbException) { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được mẫu đánh giá. Vui lòng tải lại và thử lại."); }
        }
        else Response.StatusCode = 422;
        foreach (var entry in ModelState.Values)
        {
            var errors = entry.Errors.Select(e => e.Exception != null || e.ErrorMessage.StartsWith("The ", StringComparison.Ordinal) ? "Dữ liệu nhập chưa đúng định dạng hoặc vượt giới hạn cho phép." : e.ErrorMessage).ToArray();
            entry.Errors.Clear(); foreach (var error in errors) entry.Errors.Add(error);
        }
        return Page("Form", form);
    }
    [HttpPost("SetActive/{id:int}")] public async Task<IActionResult> SetActive(int id, RubricActivationForm form)
    {
        if (ModelState.IsValid)
        {
            try { await rubrics.SetActiveAsync(id, form, Actor); TempData["GradingSuccess"] = form.IsActive ? "Đã bật mẫu đánh giá." : "Đã tắt mẫu; các phiếu đã lưu được giữ nguyên."; return Redirect("/Admin/Rubrics/Details/" + id); }
            catch (GradingRuleException error) when (error.Status is 409 or 422) { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (GradingRuleException error) { return RuleError(error); }
            catch (Exception error) when (error is DbUpdateException or DbException) { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa đổi được trạng thái mẫu. Vui lòng tải lại và thử lại."); }
        }
        else Response.StatusCode = 422;
        return await Read("Details", () => rubrics.DetailsAsync(id, Actor));
    }
}

using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ThesisTopicControllerBase(ThesisTopicService topics) : Controller
{
    protected ThesisTopicService Topics => topics;
    protected abstract ThesisTopicActor Actor { get; }
    protected string Root => Actor.Role == AppRoles.Admin ? "/Admin/ThesisTopics" : "/Lecturer/ThesisTopics";
    protected IActionResult Page(string view, object model)
    {
        ViewData["DashboardRole"] = Actor.Role; ViewData["TopicRoot"] = Root;
        return View("~/Features/Thesis/Views/ThesisTopics/" + view + ".cshtml", model);
    }
    protected IActionResult RuleError(ThesisTopicRuleException error) => new ContentResult {
        StatusCode = error.Status, ContentType = "text/plain; charset=utf-8", Content = error.Message };
    protected async Task<IActionResult> Read<T>(string view, Func<Task<T>> read)
    {
        try { return Page(view, (await read())!); }
        catch (ThesisTopicRuleException error) { return RuleError(error); }
    }
    protected async Task<IActionResult> Form(ThesisTopicForm form)
    {
        try { await topics.PopulateAsync(form, Actor); return Page("Form", form); }
        catch (ThesisTopicRuleException error) { return RuleError(error); }
    }
    protected async Task<IActionResult> Save(int id, ThesisTopicForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            try
            {
                var saved = await topics.SaveAsync(id, form, Actor);
                TempData["TopicSuccess"] = id == 0 ? "Đã gửi đề xuất đề tài để Admin xét duyệt." : "Đã cập nhật và gửi lại đề tài ở trạng thái chờ duyệt.";
                return Redirect(Root + "/Details/" + saved);
            }
            catch (ThesisTopicRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (ThesisTopicRuleException error) { return RuleError(error); }
            catch (Exception error) when (error is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được đề tài. Vui lòng tải lại trang và thử lại."); }
        }
        else Response.StatusCode = 422;
        return await Form(form);
    }
}

using DoAnTotNghiep.Features.Internship.Services;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class InternshipControllerBase : Controller
{
    protected ViewResult UnavailablePosition(int status, string role, string basePath)
    {
        Response.StatusCode = status;
        return Page("PositionUnavailable", status, role, basePath);
    }
    protected ViewResult Page(string view, object model, string role, string basePath)
    {
        ViewData["DashboardRole"] = role; ViewData["InternshipBase"] = basePath;
        return View("~/Features/Internship/Views/Internships/" + view + ".cshtml", model);
    }
    protected async Task<IActionResult> Commit(Func<Task<int>> operation, Func<Task<IActionResult>> render, Func<int, string> redirect)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await operation(); TempData["InternshipSuccess"] = "Đã lưu thay đổi.";
                return LocalRedirect(redirect(id));
            }
            catch (InternshipRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError("", error.Message); }
            catch (Exception error) when (error is DbUpdateException or DbException or IOException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được thay đổi. Hãy tải lại trang và thử lại."); }
        }
        else Response.StatusCode = 422;
        return await render();
    }
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var result = await next();
        if (result.Exception is InternshipRuleException error && !result.ExceptionHandled)
        {
            result.ExceptionHandled = true;
            result.Result = new ContentResult { StatusCode = error.Status, ContentType = "text/plain; charset=utf-8", Content = error.Message };
        }
    }
}

using DoAnTotNghiep.Features.Thesis.Services;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ThesisWorkflowControllerBase(ThesisRegistrationService registrations, ThesisReportService reports) : Controller
{
    protected abstract string Role { get; }
    protected ThesisActor Actor => new(User.UserId(), Role);
    protected string Root => Role == AppRoles.Admin ? "/Admin/ThesisWorkflow" : "/" + Role + "/Thesis";
    protected ThesisRegistrationService Registrations => registrations;
    protected ThesisReportService Reports => reports;
    protected IActionResult Page(string view, object model)
    {
        ViewData["DashboardRole"] = Role; ViewData["ThesisRoot"] = Root;
        return View("~/Features/Thesis/Views/ThesisWorkflow/" + view + ".cshtml", model);
    }
    protected IActionResult RuleError(ThesisWorkflowException error) => new ContentResult { StatusCode = error.Status, ContentType = "text/plain; charset=utf-8", Content = error.Message };
    protected async Task<IActionResult> Read<T>(string view, Func<Task<T>> load)
    {
        try { return Page(view, (await load())!); }
        catch (ThesisWorkflowException error) { return RuleError(error); }
    }
    protected async Task<IActionResult> Change(Func<Task<int>> operation, string destination, Func<Task<IActionResult>> redisplay, string success)
    {
        if (!ModelState.IsValid) Response.StatusCode = 422;
        else
        {
            try { var id = await operation(); TempData["ThesisSuccess"] = success; return Redirect(Root + "/" + destination + "/" + id); }
            catch (ThesisWorkflowException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (ThesisWorkflowException error) { return RuleError(error); }
            catch (Exception error) when (error is DbException or DbUpdateException or IOException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được thay đổi. Hãy tải lại, kiểm tra dữ liệu và chọn lại tệp nếu đang nộp bài."); }
        }
        ModelState.Remove("Version");
        return await redisplay();
    }
    [HttpGet("")]
    public Task<IActionResult> Index(int? roundId, int page = 1) => Read("Index", () => registrations.ListAsync(Actor, roundId, page));
    [HttpGet("Preferences/{id:int}")]
    public async Task<IActionResult> Preferences([FromRoute] int id)
    {
        try
        {
            var details=await registrations.DetailsAsync(id,Actor);
            if(details.UseDirectProposal && ModelState.IsValid) return Redirect($"/Student/ThesisAgreement/Group/{id}");
            return Page("Preferences",details);
        }
        catch(ThesisWorkflowException error){return RuleError(error);}
    }
    [HttpGet("Reports/{id:int}")]
    public Task<IActionResult> GroupReports([FromRoute] int id, int page = 1, int? milestoneId = null)
    {
        if(milestoneId>0&&!ViewData.ContainsKey("ReportForm"))ViewData["SelectedMilestone"]=milestoneId;
        return Read("Reports", () => reports.DetailsAsync(id, Actor, page));
    }
    [HttpGet("Files/{kind:regex(^(report|source)$)}/{id:int}")]
    public async Task<IActionResult> Download([FromRoute] string kind, [FromRoute] int id)
    {
        try
        {
            var file = await reports.DownloadAsync(id, kind == "source", Actor); Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(file.Stream, file.ContentType, file.Name, enableRangeProcessing: false);
        }
        catch (ThesisWorkflowException error) { return RuleError(error); }
    }
}

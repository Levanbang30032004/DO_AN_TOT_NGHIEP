using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class EvaluationControllerBase(EvaluationService evaluations) : Controller
{
    protected EvaluationService Evaluations => evaluations;
    protected abstract GradingActor Actor { get; }
    protected string Root => "/" + Actor.Role + "/Evaluations";
    protected IActionResult Page(string view, object model)
    {
        ViewData["DashboardRole"] = Actor.Role; ViewData["GradingRoot"] = Root;
        return View("~/Features/Evaluation/Views/Evaluations/" + view + ".cshtml", model);
    }
    protected IActionResult RuleError(GradingRuleException error) => new ContentResult { StatusCode = error.Status, ContentType = "text/plain; charset=utf-8", Content = error.Message };
    protected async Task<IActionResult> Read<T>(string view, Func<Task<T>> read)
    {
        try { return Page(view, (await read())!); }
        catch (GradingRuleException error) { return RuleError(error); }
    }
    protected void VietnameseBindingErrors()
    {
        foreach (var entry in ModelState.Values)
        {
            var messages = entry.Errors.Select(e => e.Exception is not null || e.ErrorMessage.StartsWith("The ", StringComparison.Ordinal) || e.ErrorMessage.StartsWith("A value", StringComparison.Ordinal)
                ? "Dữ liệu nhập chưa đúng định dạng hoặc vượt giới hạn cho phép." : e.ErrorMessage).ToArray();
            entry.Errors.Clear(); foreach (var message in messages) entry.Errors.Add(message);
        }
    }
    protected async Task<IActionResult> Save(EvaluationForm form)
    {
        VietnameseBindingErrors();
        if (ModelState.IsValid)
        {
            try
            {
                var id = await evaluations.SaveAsync(form, Actor);
                TempData["GradingSuccess"] = "Đã lưu phiếu đánh giá và điểm từng tiêu chí.";
                return Redirect(Root + "/Details/" + id);
            }
            catch (GradingRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (GradingRuleException error) { return RuleError(error); }
            catch (Exception error) when (error is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được phiếu. Dữ liệu chưa được thay đổi; hãy tải lại và thử lại."); }
        }
        else Response.StatusCode = 422;
        try
        {
            form.Context = await evaluations.ContextAsync(form.TemplateId, form.Target, form.TargetId, form.StudentId, Actor);
            var posted = form.Scores.GroupBy(s => s.CriteriaId).ToDictionary(g => g.Key, g => g.First());
            var idsMatch = form.Scores.Count == form.Context.Rubric.Criteria.Count && form.Context.Rubric.Criteria.Select(c => c.Id).SequenceEqual(form.Scores.Select(s => s.CriteriaId));
            if (!idsMatch)
            {
                foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Scores[", StringComparison.Ordinal)).ToArray()) ModelState.Remove(key);
                form.Scores = form.Context.Rubric.Criteria.Select(c => new EvaluationScoreForm { CriteriaId = c.Id,
                    Score = posted.GetValueOrDefault(c.Id)?.Score, Note = posted.GetValueOrDefault(c.Id)?.Note }).ToList();
            }
            return Page("Grade", form);
        }
        catch (GradingRuleException error) { return RuleError(error); }
    }
}

public abstract class StaffEvaluationController(EvaluationService evaluations) : EvaluationControllerBase(evaluations)
{
    [HttpGet("Revise/{id:int}")] public Task<IActionResult> Revise(int id)=>Read("Grade",()=>Evaluations.RevisionFormAsync(id,Actor));
    [HttpGet("")] public Task<IActionResult> Index(string? search, string? tab, int page = 1) => Read("Index", () => Evaluations.ListAsync(Actor, search, tab, page));
    [HttpGet("Details/{id:int}")] public Task<IActionResult> Details(int id) => Read("Details", () => Evaluations.DetailsAsync(id, Actor));
    [HttpGet("Select")] public Task<IActionResult> Select(string target, int targetId, int? studentId) => Read("Select", () => Evaluations.SelectAsync(target, targetId, studentId, Actor));
    [HttpGet("Grade")] public Task<IActionResult> Grade(int templateId, string target, int targetId, int? studentId) => Read("Grade", () => Evaluations.FormAsync(templateId, target, targetId, studentId, Actor));
    [HttpPost("Grade")] public Task<IActionResult> Grade(EvaluationForm form) => Save(form);
}

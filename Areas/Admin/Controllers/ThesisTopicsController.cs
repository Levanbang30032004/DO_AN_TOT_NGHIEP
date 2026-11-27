using DoAnTotNghiep.Features.Thesis.Controllers;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/ThesisTopics")]
public sealed class ThesisTopicsController(ThesisTopicService topics) : ThesisTopicControllerBase(topics)
{
    protected override ThesisTopicActor Actor => new(User.UserId(), AppRoles.Admin);
    [HttpGet("")]
    public Task<IActionResult> Index(string? search, string? status, int? roundId, int page = 1) =>
        Read("Index", () => Topics.ListAsync(Actor, search, status, roundId, page));
    [HttpGet("Details/{id:int}")] public Task<IActionResult> Details(int id) => Read("Details", () => Topics.DetailsAsync(id, Actor));
    [HttpPost("Review/{id:int}")]
    public async Task<IActionResult> Review(int id, ThesisTopicReviewForm form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await Topics.ReviewAsync(id, form, Actor);
                TempData["TopicSuccess"] = form.Decision == "Approved" ? "Đã duyệt đề tài." : "Đã từ chối đề tài và gửi ghi chú cho giảng viên.";
                return Redirect(Root + "/Details/" + id);
            }
            catch (ThesisTopicRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (ThesisTopicRuleException error) { return RuleError(error); }
            catch (Exception error) when (error is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được kết quả. Vui lòng tải lại đề tài và thử lại."); }
        }
        else Response.StatusCode = 422;
        ViewData["ReviewForm"] = form;
        return await Read("Details", () => Topics.DetailsAsync(id, Actor));
    }
}

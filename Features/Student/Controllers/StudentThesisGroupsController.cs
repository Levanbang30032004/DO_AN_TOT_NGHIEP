using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Data.Common;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student)]
[Route("Student/ThesisGroups")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentThesisGroupsController(ThesisGroupService groups) : Controller
{
    private IActionResult Page(string view, object model)
    {
        ViewData["DashboardRole"] = AppRoles.Student;
        return View("~/Features/Thesis/Views/ThesisGroups/" + view + ".cshtml", model);
    }
    private IActionResult Error(ThesisGroupRuleException error) => StatusCode(error.Status, error.Message);
    [HttpGet("")]
    public async Task<IActionResult> Index(int? roundId, int page = 1)
    {
        try { return Page("Index", await groups.ListAsync(User.UserId(), roundId, page)); }
        catch (ThesisGroupRuleException error) { return Error(error); }
    }
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        try { return Page("Details", await groups.DetailsAsync(id, User.UserId())); }
        catch (ThesisGroupRuleException error) { return Error(error); }
    }
    [HttpPost("Create")]
    public async Task<IActionResult> Create(ThesisGroupCreateForm form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await groups.CreateAsync(form, User.UserId());
                TempData["GroupSuccess"] = "Đã tạo nhóm. Bạn là đại diện đầu tiên của nhóm.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ThesisGroupRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (ThesisGroupRuleException error) { return Error(error); }
            catch (Exception error) when (error is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa tạo được nhóm. Hãy tải lại trang và thử lại."); }
        }
        else Response.StatusCode = 422;
        try { return Page("Index", await groups.ListAsync(User.UserId(), form.RoundId > 0 ? form.RoundId : null, 1, form)); }
        catch (ThesisGroupRuleException error) { return Error(error); }
    }
    private async Task<IActionResult> Change(int id, Func<Task<int>> change, string success, bool roundRedirect = false, bool invitation = false, int? roundId = null)
    {
        if (!ModelState.IsValid) Response.StatusCode = 422;
        else
        {
            try
            {
                var result = await change(); TempData["GroupSuccess"] = success;
                return roundRedirect ? RedirectToAction(nameof(Index), new { roundId = result }) : RedirectToAction(nameof(Details), new { id });
            }
            catch (ThesisGroupRuleException error) when (error.Status is 409 or 422)
            { Response.StatusCode = error.Status; ModelState.AddModelError(error.Field ?? "", error.Message); }
            catch (ThesisGroupRuleException error) { return Error(error); }
            catch (Exception error) when (error is DbUpdateException or DbException)
            { Response.StatusCode = 409; ModelState.AddModelError("", "Chưa lưu được thay đổi. Hãy tải lại trang và thử lại."); }
        }
        // Render a fresh form after a conflict, retaining the selected input but refreshing the version.
        ModelState.Remove("Version");
        try
        {
            if (invitation)
            {
                var page = await groups.ListAsync(User.UserId(), roundId, 1);
                return Page("Index", page);
            }
            return Page("Details", await groups.DetailsAsync(id, User.UserId()));
        }
        catch (ThesisGroupRuleException error) { return Error(error); }
    }
    [HttpPost("Invite/{id:int}")]
    public Task<IActionResult> Invite(int id, ThesisGroupInviteForm form) => Change(id,
        () => groups.InviteAsync(id, form, User.UserId()), "Đã gửi lời mời. Sinh viên cần chấp nhận để trở thành thành viên.");
    [HttpPost("Accept/{id:int}")]
    public Task<IActionResult> Accept(int id, ThesisGroupActionForm form, int? roundId) => Change(id,
        () => groups.RespondAsync(id, form, User.UserId(), true), "Bạn đã tham gia nhóm.", true, true, roundId);
    [HttpPost("Decline/{id:int}")]
    public Task<IActionResult> Decline(int id, ThesisGroupActionForm form, int? roundId) => Change(id,
        () => groups.RespondAsync(id, form, User.UserId(), false), "Đã từ chối lời mời.", true, true, roundId);
    [HttpPost("Leave/{id:int}")]
    public Task<IActionResult> Leave(int id, ThesisGroupActionForm form) => Change(id,
        () => groups.LeaveAsync(id, form, User.UserId()), "Bạn đã rời nhóm.", true);
    [HttpPost("Transfer/{id:int}")]
    public Task<IActionResult> Transfer(int id, ThesisGroupActionForm form) => Change(id,
        () => groups.TransferAsync(id, form, User.UserId()), "Đã chuyển đại diện cho thành viên được chọn.");
}

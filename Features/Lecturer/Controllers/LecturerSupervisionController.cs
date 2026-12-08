using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles=AppRoles.Lecturer),Route("Lecturer/Supervision"),TypeFilter(typeof(SupervisionWorkflowErrors))]
public sealed class LecturerSupervisionController(SupervisionService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(){ViewData["DashboardRole"]=AppRoles.Lecturer;return View("~/Features/Shared/Views/Supervision/Index.cshtml",await service.MineAsync(User.UserId(),AppRoles.Lecturer));}
    [HttpGet("Plans")]
    public async Task<IActionResult> Plans(){ViewData["DashboardRole"]=AppRoles.Lecturer;return View("~/Features/Lecturer/Views/Supervision/Plans.cshtml",await service.LecturerPlansAsync(User.UserId()));}
    [HttpGet("Plans/{id:guid}")]
    public async Task<IActionResult> Plan(Guid id){ViewData["DashboardRole"]=AppRoles.Lecturer;return View("~/Features/Lecturer/Views/Supervision/Plan.cshtml",await service.LecturerPlanAsync(id,User.UserId()));}
    [HttpPost("Plans/{id:guid}/Reply")]
    public async Task<IActionResult> Reply(Guid id,SupervisionReplyForm form)
    {
        if(ModelState.IsValid)try{await service.ReplyPlanAsync(id,form,User.UserId());TempData["InternshipSuccess"]="Đã lưu phản hồi cho đúng phiên bản. Admin sẽ xem xét trước khi chốt.";return RedirectToAction(nameof(Plan),new{id});}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        catch(IOException){Response.StatusCode=409;ModelState.AddModelError("","Chưa ghi được phản hồi. Tải lại để kiểm tra trước khi gửi lại.");}
        else Response.StatusCode=422;
        return await Plan(id);
    }
}

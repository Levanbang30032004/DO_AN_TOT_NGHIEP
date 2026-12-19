using System.Security.Cryptography;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/Supervision/Plans"),TypeFilter(typeof(SupervisionWorkflowErrors))]
public sealed class SupervisionPlansController(SupervisionService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index()=>View(await service.PlansAsync(User.UserId()));
    [HttpGet("Readiness")]
    public async Task<IActionResult> Readiness()=>View(await service.ReadinessAsync(User.UserId()));
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id)=>View(await service.PlanAsync(id,User.UserId()));
    [HttpPost("Create")]
    public async Task<IActionResult> Create(SupervisionPlanCreateForm form)
    {
        try {var id=await service.CreatePlanAsync(form.PreviewToken,User.UserId(),form.ConfirmExcelMapping);TempData["InternshipSuccess"]="Đã lưu phương án. Kiểm tra rồi gửi đến giảng viên.";return RedirectToAction(nameof(Details),new{id});}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){TempData["WorkflowError"]=e.Message;return RedirectToAction(nameof(Index));}
    }
    [HttpPost("{id:guid}/Send")]
    public Task<IActionResult> Send(Guid id,SupervisionPlanActionForm form)=>Run(id,()=>service.SendPlanAsync(id,form.Sequence,User.UserId()),"Đã gửi đúng phiên bản đến giảng viên. Sinh viên chưa nhận phân công.");
    [HttpPost("{id:guid}/Edit"),RequestFormLimits(ValueCountLimit=20010)]
    public Task<IActionResult> Edit(Guid id,SupervisionPlanEditForm form)=>Run(id,()=>service.EditPlanAsync(id,form,User.UserId()),"Đã lưu phiên bản mới. Gửi lại để giảng viên phản hồi trên phiên bản này.");
    [HttpPost("{id:guid}/Rebase")]
    public Task<IActionResult> Rebase(Guid id,SupervisionPlanActionForm form)=>Run(id,()=>service.RebasePlanAsync(id,form.Sequence,User.UserId()),"Đã tạo lại phương án theo nguồn hiện tại. Các phản hồi cũ được giữ trong lịch sử.");
    [HttpPost("{id:guid}/Commit")]
    public Task<IActionResult> Confirm(Guid id,SupervisionPlanActionForm form)=>Run(id,()=>service.CommitPlanAsync(id,form.Sequence,User.UserId()),"Đã chốt phân công chính thức và gửi thông báo kết quả.");
    [HttpPost("{id:guid}/Recover")]
    public Task<IActionResult> Recover(Guid id)=>Run(id,()=>service.RecoverPlanAsync(id,User.UserId()),"Đã đối chiếu kho tệp và SQL. Kiểm tra trạng thái kết quả bên dưới.");
    private async Task<IActionResult> Run(Guid id,Func<Task> action,string message)
    {
        if(!ModelState.IsValid){Response.StatusCode=422;return View("Details",await service.PlanAsync(id,User.UserId()));}
        try{await action();TempData["InternshipSuccess"]=message;return RedirectToAction(nameof(Details),new{id});}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        catch(Exception e)when(e is IOException or CryptographicException){Response.StatusCode=409;ModelState.AddModelError("","Chưa xác nhận được trạng thái ghi tệp/SQL. Không bấm chốt lặp; dùng kiểm tra/khôi phục hoặc liên hệ Admin để đối chiếu bản sao lưu.");}
        return View("Details",await service.PlanAsync(id,User.UserId()));
    }
}

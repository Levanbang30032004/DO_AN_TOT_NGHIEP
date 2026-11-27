using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/FinalResults"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class FinalResultsController(FinalResultService results) : Controller
{
    [HttpGet("")] public async Task<IActionResult> Index(FinalResultFilter filter)
    {
        if(!ModelState.IsValid) return UnprocessableEntity("Bộ lọc không hợp lệ.");
        try { return View(await results.PageAsync(User.UserId(),filter)); }
        catch(GradingRuleException e) { return StatusCode(e.Status,e.Message); }
    }
    [HttpGet("Preview/{module}/{id:int}")] public async Task<IActionResult> Preview(string module,int id)
    {
        try { return View(await results.PreviewAsync(User.UserId(),module,id)); }
        catch(GradingRuleException e) { return StatusCode(e.Status,e.Message); }
    }
    [HttpPost("Publish/{module}/{id:int}")] public async Task<IActionResult> Publish(string module,int id,ResultConfirmation form)
    {
        if(!ModelState.IsValid) return UnprocessableEntity("Bản xem trước không hợp lệ.");
        try {
            var changed=await results.PublishAsync(User.UserId(),module,id,form.Token);
            TempData["ResultSuccess"]=changed?"Đã xác nhận công bố kết quả cho đúng sinh viên.":"Yêu cầu này đã được xử lý trước đó; không công bố lặp.";
            return RedirectToAction(nameof(Preview),new {module,id});
        } catch(GradingRuleException e) { return StatusCode(e.Status,e.Message); }
    }
    [HttpPost("Withdraw/{module}/{id:int}")] public async Task<IActionResult> Withdraw(string module,int id,ResultWithdrawal form)
    {
        if(!ModelState.IsValid) return UnprocessableEntity("Cần phiên bản hiện tại và lý do thu hồi tối đa 500 ký tự.");
        try {
            await results.WithdrawAsync(User.UserId(),module,id,form);
            TempData["ResultSuccess"]="Đã thu hồi công bố; các phiếu và biên nhận trước được giữ trong lịch sử.";
            return RedirectToAction(nameof(Preview),new {module,id});
        } catch(GradingRuleException e) { return StatusCode(e.Status,e.Message); }
    }
}

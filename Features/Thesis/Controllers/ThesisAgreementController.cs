using System.Data.Common;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Controllers;

[Authorize(Roles="Admin,Student,Lecturer"),Route("{role:regex(^(Admin|Student|Lecturer)$)}/ThesisAgreement")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ThesisAgreementController(ThesisAgreementService agreements,ThesisTopicService topics,ThesisAssignmentService assignments):Controller
{
    private ThesisActor Actor(string role)=>new(User.UserId(),role);
    private IActionResult Page(string role,string view,object model){ViewData["DashboardRole"]=role;ViewData["AgreementRoot"]="/"+role+"/ThesisAgreement";return View("~/Features/Thesis/Views/ThesisAgreement/"+view+".cshtml",model);}
    private static IActionResult Error(ThesisWorkflowException e)=>new ContentResult{StatusCode=e.Status,ContentType="text/plain; charset=utf-8",Content=e.Message};
    [HttpGet("")]
    public async Task<IActionResult> Index(string role,int? roundId,string? search,string? state,int? lecturerId,int page=1)
    {try{return Page(role,"Index",await agreements.ListAsync(Actor(role),roundId,search,state,lecturerId,page));}catch(ThesisWorkflowException e){return Error(e);}}
    [HttpGet("Group/{id:int}")]
    public async Task<IActionResult> Group(string role,int id)
    {
        try{var page=await agreements.DetailsAsync(id,Actor(role));if(page.CanReview&&page.TopicId!=null){var topic=await topics.DetailsAsync(page.TopicId.Value,new(User.UserId(),role));page=page with{TopicVersion=topic.Version};}return Page(role,"Details",page);}
        catch(ThesisWorkflowException e){return Error(e);}
        catch(ThesisTopicRuleException e){return Error(new(e.Message,e.Status));}
    }
    private async Task<IActionResult> Change(string role,int id,Func<Task> save,string message)
    {
        if(ModelState.IsValid){
            try{await save();TempData["ThesisSuccess"]=message;return Redirect("/"+role+"/ThesisAgreement/Group/"+id);}
            catch(ThesisWorkflowException e){if(e.Status is 403 or 404)return Error(e);Response.StatusCode=e.Status;ModelState.AddModelError(e.Field??"",e.Message);}
            catch(ThesisTopicRuleException e){if(e.Status is 403 or 404)return Error(new(e.Message,e.Status));Response.StatusCode=e.Status;ModelState.AddModelError(e.Field??"",e.Message);}
            catch(Exception e)when(e is DbException or DbUpdateException){Response.StatusCode=409;ModelState.AddModelError("","Không lưu được thay đổi. Dữ liệu có thể đã thay đổi ở phiên khác; hãy tải lại và kiểm tra.");}
        }else Response.StatusCode=422;
        return await Group(role,id);
    }
    [HttpPost("Group/{id:int}/Record")]
    public Task<IActionResult> Record(string role,int id,ThesisAgreementForm form){ViewData["AgreementForm"]=form;return Change(role,id,async()=>{await topics.SaveForGroupAsync(id,form,Actor(role));},"Đã ghi nhận nội dung và gửi Admin duyệt. GVHD chính thức được giữ nguyên.");}
    [Authorize(Roles=AppRoles.Student),HttpPost("Group/{id:int}/Propose")]
    public async Task<IActionResult> Propose(string role,int id,ThesisAgreementForm form)
    {
        if(role!=AppRoles.Student)return Forbid();
        ViewData["AgreementForm"]=form;
        return await Change(role,id,async()=>{await topics.ProposeForGroupAsync(id,form,Actor(role));},"Đã gửi đề xuất cho giảng viên hướng dẫn.");
    }
    [HttpPost("Group/{id:int}/Review")]
    public Task<IActionResult> Review(string role,int id,ThesisTopicReviewForm form)=>Change(role,id,async()=>{
        var page=await agreements.DetailsAsync(id,Actor(role));ThesisWorkflowSupport.Require(page.CanReview&&page.TopicId!=null,"Không có đề tài chờ duyệt hợp lệ trong phạm vi này.",409);
        await topics.ReviewAsync(page.TopicId!.Value,form,new(User.UserId(),role));},"Đã lưu kết quả duyệt nội dung. Đề tài chỉ chính thức sau khi Admin chốt đúng thời hạn.");
    [HttpPost("Group/{id:int}/Finalize")]
    public Task<IActionResult> FinalizeTopic(string role,int id,ThesisVersionForm form)=>Change(role,id,async()=>{await agreements.FinalizeAsync(id,form,Actor(role),assignments);},"Đã chốt đề tài chính thức; giữ GVHD đã phân công. Nhóm có thể theo dõi mốc và báo cáo.");
}

using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/ThesisDefense"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ThesisDefenseController(ThesisDefenseService service,RoundGradingPolicyService policies,ThesisGradingService grading,FinalResultService results,GradeBatchStore batches,IDataProtectionProvider protection):Controller
{
    [HttpGet("")]public async Task<IActionResult> Index(string? search,int roundId=0,int page=1)=>View("Councils",await service.CouncilsAsync(User.UserId(),search,roundId,page));
    [HttpGet("Council/{id:int}")]public async Task<IActionResult> Council(int id)=>View(await service.CouncilFormAsync(id,User.UserId()));
    [HttpPost("Council")]public async Task<IActionResult> SaveCouncil(CouncilForm form){var id=await service.SaveCouncilAsync(form,User.UserId());return RedirectToAction(nameof(Council),new{id});}
    [HttpGet("Schedule")]public async Task<IActionResult> Schedule(int id=0,int groupId=0)=>View(await service.ScheduleFormAsync(id,groupId,User.UserId()));
    [HttpPost("Schedule/Preview")]public async Task<IActionResult> PreviewSchedule(DefenseScheduleForm form)=>View("SchedulePreview",await service.PreviewScheduleAsync(form,User.UserId(),protection));
    [HttpPost("Schedule/Confirm")]public async Task<IActionResult> ConfirmSchedule(string token,bool confirm){var group=await service.ConfirmScheduleAsync(token,confirm,User.UserId(),protection);return Redirect("/Admin/Defense/Group/"+group);}
    [HttpPost("Schedule/{id:int}/Publish")]public async Task<IActionResult> PublishSchedule(int id,DefenseChangeForm form){await service.ChangeScheduleAsync(id,form,User.UserId(),false);return Redirect("/Admin/Defense");}
    [HttpPost("Schedule/{id:int}/Cancel")]public async Task<IActionResult> CancelSchedule(int id,DefenseChangeForm form){await service.ChangeScheduleAsync(id,form,User.UserId(),true);return Redirect("/Admin/Defense");}
    [HttpGet("Enterprise/{member:int}")]public async Task<IActionResult> Enterprise(int member)=>View(await service.EnterpriseFormAsync(member,User.UserId()));
    [HttpPost("Enterprise")]public async Task<IActionResult> AssignEnterprise(EnterpriseAssignmentForm form){var group=await service.AssignEnterpriseAsync(form,User.UserId());return Redirect("/Admin/Defense/Group/"+group);}
    [HttpGet("Policy/{round:int}")]public async Task<IActionResult> Policy(int round)=>View(await policies.ThesisPageAsync(round,User.UserId()));
    [HttpPost("Policy/{round:int}")]public async Task<IActionResult> ApplyPolicy(int round,ThesisPolicyForm form){form.RoundId=round;await policies.ApplyThesisAsync(form,User.UserId());return RedirectToAction(nameof(Policy),new{round});}
    [HttpGet("Grading")]public async Task<IActionResult> Grading(int roundId=0,string? search=null,string? status=null,int page=1)=>View(await grading.PageAsync(User.UserId(),roundId,search,status,page));
    [HttpGet("Export")]public async Task<IActionResult> Export(int roundId=0,string? search=null,string? status=null)=>File(await grading.ExportAsync(User.UserId(),roundId,search,status),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","diem-do-an.xlsx");
    [HttpPost("Batch")]public async Task<IActionResult> PrepareBatch(int[] ids){var b=await results.PrepareThesisBatch(User.UserId(),ids,batches);return RedirectToAction(nameof(Batch),new{token=b.Token});}
    [HttpGet("Batch/{token:guid}")]public IActionResult Batch(Guid token){var b=batches.Read(token,User.UserId());return b?.Module=="Thesis"?View(b):NotFound();}
    [HttpPost("Batch/{token:guid}/Confirm")]public async Task<IActionResult> ConfirmBatch(Guid token,bool confirm){if(!confirm||batches.Read(token,User.UserId())?.Module!="Thesis")return BadRequest("Cần bản xem trước đồ án và xác nhận.");var count=await results.ConfirmBatch(User.UserId(),token,batches);TempData["GradingSuccess"]=$"Đã công bố {count} kết quả đồ án.";return RedirectToAction(nameof(Grading));}
    public override async Task OnActionExecutionAsync(ActionExecutingContext c,ActionExecutionDelegate next){var r=await next();if(r.Exception is GradingRuleException e){r.ExceptionHandled=true;r.Result=StatusCode(e.Status,e.Message);}else if(r.Exception is InternshipRuleException i){r.ExceptionHandled=true;r.Result=StatusCode(i.Status,i.Message);}else if(r.Exception is DbUpdateException or System.Data.Common.DbException){r.ExceptionHandled=true;r.Result=Conflict("Dữ liệu đã đổi hoặc xung đột ràng buộc. Chưa lưu thay đổi; tải lại để đối chiếu.");}}
}

using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoAnTotNghiep.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/InternshipGrading"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class InternshipGradingController(InternshipGradingService grading,RoundGradingPolicyService policies,FinalResultService results,GradeBatchStore batches):Controller
{
    [HttpGet("")]public async Task<IActionResult> Index(int roundId=0,string? search=null,string? status=null,int page=1)=>View(await grading.ListAsync(User.UserId(),roundId,search,status,page));
    [HttpGet("Policy/{roundId:int}")]public async Task<IActionResult> Policy(int roundId)=>View(await policies.PageAsync(roundId,User.UserId()));
    [HttpPost("Policy")]public async Task<IActionResult> ApplyPolicy(RoundPolicyForm form){await policies.ApplyAsync(form,User.UserId());return RedirectToAction(nameof(Policy),new{roundId=form.RoundId});}
    [HttpGet("Export")]public async Task<IActionResult> Export(int roundId=0,string? search=null,string? status=null)=>File(await grading.ExportAsync(User.UserId(),roundId,search,status),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","diem-thuc-tap.xlsx");
    [HttpPost("PreviewBatch")]public async Task<IActionResult> PreviewBatch(int[] ids){var b=await results.PrepareBatch(User.UserId(),ids,batches);return RedirectToAction(nameof(Batch),new{token=b.Token});}
    [HttpGet("Batch/{token:guid}")]public IActionResult Batch(Guid token){var b=batches.Read(token,User.UserId());return b?.Module!="Internship"?NotFound():View(b);}
    [HttpPost("Batch/{token:guid}/Confirm")]public async Task<IActionResult> ConfirmBatch(Guid token,bool confirm){if(!confirm||batches.Read(token,User.UserId())?.Module!="Internship")return UnprocessableEntity("Cần bản xem trước thực tập và xác nhận công bố các dòng đạt.");var count=await results.ConfirmBatch(User.UserId(),token,batches);TempData["GradingSuccess"]=$"Đã công bố {count} kết quả; các dòng lỗi được giữ nguyên.";return RedirectToAction(nameof(Index));}
    public override async Task OnActionExecutionAsync(ActionExecutingContext c,ActionExecutionDelegate next){var result=await next();if(result.Exception is GradingRuleException e&&!result.ExceptionHandled){result.ExceptionHandled=true;result.Result=StatusCode(e.Status,e.Message);}}
}

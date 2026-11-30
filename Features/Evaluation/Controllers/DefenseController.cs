using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Controllers;
[Authorize,Route("{role}/Defense"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class DefenseController(ThesisDefenseService defense,EvaluationService evaluations,FinalResultService results,PrivateThesisFiles reports,PrivateInternshipFiles files):Controller
{
    private GradingActor Actor{get{var role=RouteData.Values["role"]?.ToString()??"";GradingRules.Require(AppRoles.All.Contains(role)&&User.IsInRole(role),"Vai trò không thuộc tài khoản.",403);return new(User.UserId(),role);}}
    private IActionResult Page(string name,object model){ViewData["DashboardRole"]=Actor.Role;return View("~/Features/Evaluation/Views/Defense/"+name+".cshtml",model);}
    [HttpGet("")]public async Task<IActionResult> Index(int roundId=0,string? search=null,int page=1)=>Page("Index",await defense.ListAsync(Actor,roundId,search,page));
    [HttpGet("Group/{id:int}")]public async Task<IActionResult> Group(int id)=>Page("Group",await defense.DetailsAsync(id,Actor));
    [HttpGet("Export")]public async Task<IActionResult> Export(int roundId=0,string? search=null)=>File(await defense.ScheduleExportAsync(Actor,roundId,search),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","lich-bao-ve.xlsx");
    [HttpGet("Grade")]public async Task<IActionResult> Grade(int templateId,int groupId,int studentId){var f=await evaluations.FormAsync(templateId,"ThesisIndividual",groupId,studentId,Actor);ViewData["DashboardRole"]=Actor.Role;ViewData["GradingRoot"]="/"+Actor.Role+"/Evaluations";return View("~/Features/Evaluation/Views/Evaluations/Grade.cshtml",f);}
    [HttpGet("CouncilResult/{group:int}/{student:int}")]public async Task<IActionResult> CouncilResult(int group,int student)=>Page("CouncilResult",await defense.CouncilPageAsync(group,student,Actor));
    [HttpPost("CouncilResult")]public async Task<IActionResult> ConfirmCouncil(CouncilResultForm form){if(!ModelState.IsValid)return UnprocessableEntity("Nhập đủ điểm, nguồn, diễn giải và xác nhận.");await defense.ConfirmCouncilAsync(form,Actor);return RedirectToAction(nameof(CouncilResult),new{role=Actor.Role,group=form.GroupId,student=form.StudentId});}
    [HttpPost("CouncilResult/{group:int}/{student:int}/Withdraw")]public async Task<IActionResult> WithdrawCouncil(int group,int student,DefenseChangeForm form){await defense.WithdrawCouncilAsync(group,student,form,Actor);return RedirectToAction(nameof(CouncilResult),new{role=Actor.Role,group,student});}
    [HttpGet("Report/{id:int}")]public async Task<IActionResult> Report(int id,bool source=false){var f=await defense.DownloadReportAsync(id,source,Actor,reports);Response.Headers["X-Content-Type-Options"]="nosniff";return File(f.Stream,f.ContentType,f.Name);}
    [HttpGet("Minutes/{group:int}/{student:int}")]public async Task<IActionResult> Minutes(int group,int student){var key=await defense.MinutesAsync(group,student,Actor,results);var stream=files.Open(key);if(stream==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";return File(stream,"application/pdf","bien-ban-hoi-dong.pdf");}
    [HttpGet("MinutesReceipt/{id:long}")]public async Task<IActionResult> MinutesReceipt(long id){var key=await defense.ArchivedMinutesAsync(id,Actor,results);var stream=files.Open(key);if(stream==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";return File(stream,"application/pdf","bien-ban-hoi-dong-lich-su.pdf");}
    public override async Task OnActionExecutionAsync(ActionExecutingContext c,ActionExecutionDelegate next){var r=await next();if(r.Exception is GradingRuleException e){r.ExceptionHandled=true;r.Result=StatusCode(e.Status,e.Message);}else if(r.Exception is InternshipRuleException i){r.ExceptionHandled=true;r.Result=StatusCode(i.Status,i.Message);}else if(r.Exception is ThesisWorkflowException t){r.ExceptionHandled=true;r.Result=StatusCode(t.Status,t.Message);}else if(r.Exception is DbUpdateException or System.Data.Common.DbException){r.ExceptionHandled=true;r.Result=Conflict("Dữ liệu đã thay đổi hoặc chưa đủ điều kiện. Chưa lưu; tải lại để đối chiếu.");}}
}

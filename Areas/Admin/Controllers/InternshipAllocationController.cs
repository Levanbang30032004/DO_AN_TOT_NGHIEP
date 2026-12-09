using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/InternshipAllocation")]
public sealed class InternshipAllocationController(InternshipAllocationService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int roundId=0,string? search=null,string? filter=null,int? companyId=null,int? classId=null,int? lecturerId=null,int page=1,string? workflow=null,int? priority=null){
        if(workflow=="Preferences")return View("PreferenceIndex",await service.PreferenceOverviewAsync(roundId,User.UserId(),search,filter,companyId,priority,page));
        ViewData["PreferenceAllocationEnabled"]=service.PreferenceReadiness.Enabled;return View(await service.ListAsync(roundId,search,filter,companyId,classId,lecturerId,page,User.UserId()));}
    // A validation response can leave the browser at POST /Preview. Recover old
    // GET bookmarks without creating or confirming an allocation from a GET.
    [HttpGet("Preview")]
    public IActionResult PreviewPage(int roundId=0,string? search=null,string? filter=null,int? companyId=null,int? classId=null,int? lecturerId=null,int page=1)=>
        RedirectToAction(nameof(Index),new {roundId,search,filter,companyId,classId,lecturerId,page});
    [HttpPost("Preview")]
    public async Task<IActionResult> Preview(AllocationForm form){
        if(ModelState.IsValid)try{return RedirectToAction(nameof(Review),new{token=await service.PreviewAsync(form,User.UserId())});}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        else Response.StatusCode=422;
        if(form.Mode=="Preferences")return View("PreferenceIndex",await service.PreferenceOverviewAsync(form.RoundId,User.UserId()));
        return View("Index",await service.ListAsync(form.RoundId,null,null,null,null,null,1,User.UserId()));
    }
    [HttpGet("Review/{token:guid}")] public async Task<IActionResult> Review(Guid token,string? search=null,string? filter=null,int? companyId=null,int? priority=null,int page=1){var preview=await service.PreviewAsync(token,User.UserId());return preview.Mode=="Preferences"?View("PreferenceReview",await service.PreferenceReviewAsync(token,User.UserId(),search,filter,companyId,priority,page)):View(preview);}
    [HttpPost("Adjust/{token:guid}")]
    public async Task<IActionResult> Adjust(Guid token,AllocationOverride[] changes){var next=await service.AdjustAsync(token,changes,User.UserId());return RedirectToAction(nameof(Review),new{token=next});}
    [HttpPost("AdjustPreferences/{token:guid}"),RequestSizeLimit(2*1024*1024),RequestFormLimits(ValueLengthLimit=1024*1024)]
    public async Task<IActionResult> AdjustPreferences(Guid token,AllocationPreferenceAdjustForm form){
        try{if(!ModelState.IsValid)throw new InternshipRuleException("Danh sách điều chỉnh không hợp lệ hoặc vượt kích thước cho phép.",422);var changes=JsonSerializer.Deserialize<AllocationOverride[]>(form.ChangesJson)??throw new JsonException();if(changes.Any(c=>c==null))throw new JsonException();var next=await service.AdjustAsync(token,changes,User.UserId());return RedirectToAction(nameof(Review),new{token=next});}
        catch(JsonException){Response.StatusCode=422;ModelState.AddModelError("","Dữ liệu điều chỉnh sai định dạng; chưa áp dụng thay đổi.");}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        ViewData["PendingChanges"]=form.ChangesJson;return View("PreferenceReview",await service.PreferenceReviewAsync(token,User.UserId(),null,null,null,null,1));}
    [HttpPost("Confirm/{token:guid}")]
    public Task<IActionResult> Confirm(Guid token)=>Commit(()=>service.ConfirmAsync(token,User.UserId()),async()=>{var p=await service.PreviewAsync(token,User.UserId());return p.Mode=="Preferences"?View("PreferenceReview",await service.PreferenceReviewAsync(token,User.UserId(),null,null,null,null,1)):View("Review",p);},r=>"/Admin/InternshipAllocation?roundId="+r);
    [HttpPost("Cancel/{id:int}")]
    public Task<IActionResult> Cancel(int id,AllocationDecisionForm form)=>Commit(()=>service.DecideAsync(id,form,User.UserId(),AppRoles.Admin),async()=>View("History",await service.HistoryAsync(id,User.UserId())),r=>"/Admin/InternshipAllocation?roundId="+r);
    [HttpGet("History/{id:int}")] public async Task<IActionResult> History(int id)=>View(await service.HistoryAsync(id,User.UserId()));
    [HttpGet("Export")] public async Task<IActionResult> Export(int roundId,int? companyId,int? classId,int? lecturerId,string? search,string? filter)=>File(await service.ExportAsync(roundId,companyId,classId,lecturerId,User.UserId(),search,filter),Excel,"phan-bo-thuc-tap.xlsx");
    [HttpGet("ExportPreview/{token:guid}")] public async Task<IActionResult> ExportPreview(Guid token)=>File(await service.ExportPreviewAsync(token,User.UserId()),Excel,"phuong-an-phan-bo.xlsx");
    [HttpGet("ExportPreferences/{token:guid}")] public async Task<IActionResult> ExportPreferences(Guid token,string? search,string? filter,int? companyId,int? priority)=>File(await service.ExportPreferencePreviewAsync(token,User.UserId(),search,filter,companyId,priority),Excel,"phan-bo-theo-nguyen-vong.xlsx");
    private const string Excel="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}

using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoAnTotNghiep.Features.Internship.Controllers;

[Authorize(Roles="Admin,Student"),Route("{role:regex(^(Admin|Student)$)}/InternshipPreferences")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class InternshipPreferencesController(InternshipPreferenceService service):Controller
{
    private async Task<IActionResult> Read<T>(string role,string view,Func<Task<T>> load)
    {
        try{var model=await load();ViewData["DashboardRole"]=role;ViewData["PreferencesRoot"]="/"+role+"/InternshipPreferences";ViewData["PreferenceReadiness"]=service.Readiness;return View("~/Features/Internship/Views/Preferences/"+view+".cshtml",model);}
        catch(InternshipRuleException e){return new ContentResult{StatusCode=e.Status,ContentType="text/plain; charset=utf-8",Content=e.Message};}
    }
    [HttpGet("")]
    public Task<IActionResult> Index(string role,int? roundId,string? search,int? companyId,string? industry,string? capacity,int page=1)=>Read(role,"Index",()=>service.CatalogAsync(new(User.UserId(),role),roundId,search,companyId,industry,capacity,page));
    [HttpGet("Position/{id:int}")]
    public Task<IActionResult> Position(string role,int id)=>Read(role,"Position",()=>service.PositionAsync(new(User.UserId(),role),id));
    [HttpGet("Students")]
    public Task<IActionResult> Students(string role,int? roundId,string? search,string? state,int? lecturerId,int page=1)=>role!=AppRoles.Admin?Task.FromResult<IActionResult>(Forbid()):Read(role,"Students",()=>service.RosterAsync(roundId,search,state,lecturerId,page,User.UserId()));
    [HttpGet("ExportStudents")]
    public async Task<IActionResult> ExportStudents(string role,int? roundId,string? search,string? state,int? lecturerId)
    {
        if(role!=AppRoles.Admin)return Forbid();try{return File(await service.ExportRosterAsync(roundId,search,state,lecturerId,User.UserId()),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","HocPhanVaGVHD.xlsx");}
        catch(InternshipRuleException e){return StatusCode(e.Status,e.Message);}
    }
    [HttpGet("Mine"),Authorize(Roles="Student")]
    public Task<IActionResult> Mine(string role,int roundId,int? positionId)=>role!=AppRoles.Student?Task.FromResult<IActionResult>(Forbid()):Read(role,"Mine",()=>service.EditorAsync(roundId,positionId,User.UserId()));
    [HttpPost("Mine"),Authorize(Roles="Student"),ValidateAntiForgeryToken]
    [PreferenceRequestLimit]
    [RequestSizeLimit(PreferenceSaveRequest.MaximumRequestBytes),RequestFormLimits(ValueLengthLimit=PreferenceSaveRequest.MaximumRequestBytes)]
    public async Task<IActionResult> Save(string role,PreferenceSaveRequest request)
    {
        if(role!=AppRoles.Student)return Forbid();
        var form=request.ToForm();
        try{
            if(!ModelState.IsValid||string.IsNullOrWhiteSpace(request.ChoicesJson))throw new InternshipRuleException("Biểu mẫu chưa đầy đủ hoặc đã cũ. Tải lại trang đăng ký và kiểm tra danh sách trước khi gửi.",400);
            if(System.Text.Encoding.UTF8.GetByteCount(request.ChoicesJson)>InternshipPreferenceStore.MaximumEventBytes)throw new InternshipRuleException("Danh sách vượt giới hạn kỹ thuật 1 MiB của dữ liệu gửi. Toàn bộ danh sách chưa được lưu; không có nguyện vọng nào bị cắt. Giữ bản tạm và liên hệ quản trị.",413);
            try{form.Choices=JsonSerializer.Deserialize<List<PreferenceSaveChoice>>(request.ChoicesJson,new JsonSerializerOptions{PropertyNameCaseInsensitive=true,MaxDepth=4})??throw new JsonException();if(form.Choices.Any(c=>c==null))throw new JsonException();}
            catch(JsonException){form.Choices=[];throw new InternshipRuleException("Danh sách nguyện vọng không đúng định dạng. Toàn bộ yêu cầu bị từ chối; không có lựa chọn nào bị cắt hoặc lưu một phần.",400);}
            var saved=await service.SaveAsync(form,User.UserId());TempData["PreferenceSuccess"]=$"Đã lưu nguyện vọng phiên bản {saved.Version}. Đây chưa phải kết quả phân bổ.";TempData["PreferenceAcknowledgedRequest"]=saved.RequestId.ToString();return RedirectToAction(nameof(Mine),new{role,roundId=form.RoundId});}
        catch(InternshipRuleException e){Response.StatusCode=e.Status;ViewData["PreferenceError"]=e.Message;return await Read(role,"Mine",async()=>{var page=await service.EditorAsync(form.RoundId,null,User.UserId());ViewData["PreferenceCurrentSource"]=page.Form.SourceVersion;return page with{Form=form};});}
    }
    [HttpGet("Registrations"),Authorize(Roles="Admin")]
    public Task<IActionResult> Registrations(string role,int? roundId,string? search,string? state,int? companyId,int? priority,int page=1)=>role!=AppRoles.Admin?Task.FromResult<IActionResult>(Forbid()):Read(role,"Registrations",()=>service.RegistrationsAsync(roundId,search,state,companyId,priority,page,User.UserId()));
    [HttpGet("Student/{studentId:int}"),Authorize(Roles="Admin")]
    public Task<IActionResult> Student(string role,int roundId,int studentId)=>role!=AppRoles.Admin?Task.FromResult<IActionResult>(Forbid()):Read(role,"Student",()=>service.AdminDetailsAsync(roundId,studentId,User.UserId()));
    [HttpGet("Export"),Authorize(Roles="Admin")]
    public async Task<IActionResult> Export(string role,int? roundId,string? search,string? state,int? companyId,int? priority)
    {
        if(role!=AppRoles.Admin)return Forbid();try{return File(await service.ExportPreferencesAsync(roundId,search,state,companyId,priority,User.UserId()),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","NguyenVongThucTap.xlsx");}catch(InternshipRuleException e){return StatusCode(e.Status,e.Message);}
    }
    [HttpGet("AllocationInput"),Authorize(Roles="Admin")]
    public async Task<IActionResult> AllocationInput(string role,int roundId)
    {
        if(role!=AppRoles.Admin)return Forbid();try{return File(await service.ExportAllocationInputAsync(roundId,User.UserId()),"application/json","FIXLAB06-PreferenceInput.json");}catch(InternshipRuleException e){return StatusCode(e.Status,e.Message);}
    }
}

internal sealed class PreferenceRequestLimitAttribute:Attribute,IAuthorizationFilter,IOrderedFilter
{
    public int Order=>int.MinValue;
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if(context.HttpContext.Request.ContentLength>PreferenceSaveRequest.MaximumRequestBytes)
            context.Result=new ContentResult{StatusCode=413,ContentType="text/plain; charset=utf-8",Content="Yêu cầu vượt giới hạn kỹ thuật 2 MiB. Toàn bộ danh sách chưa được lưu; không có nguyện vọng nào bị cắt. Giữ bản tạm và liên hệ quản trị."};
    }
}

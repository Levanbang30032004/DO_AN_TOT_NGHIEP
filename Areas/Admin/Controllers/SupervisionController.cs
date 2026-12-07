using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/Supervision")]
public sealed class SupervisionController(SupervisionService service):InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string module="Internship",int roundId=0,string? search=null,string? filter=null,int? lecturerId=null,int page=1)=>
        View(await service.ListAsync(module,Request.Query.ContainsKey("roundId")?roundId:await service.DefaultRoundAsync(module,User.UserId()),search,filter,lecturerId,page,User.UserId()));
    [HttpPost("Quota")]
    public Task<IActionResult> Quota(SupervisorQuotaForm form)=>Commit(()=>service.SaveQuotaAsync(form,User.UserId()),
        async()=>View("Index",await service.ListAsync(form.Module,form.RoundId,null,null,null,1,User.UserId())),id=>$"/Admin/Supervision?module={form.Module}&roundId={id}");
    [HttpPost("Preview"),RequestSizeLimit(11*1024*1024)]
    public async Task<IActionResult> Preview(SupervisionPreviewForm form)
    {
        if(ModelState.IsValid)try{var token=await service.PreviewAsync(form,User.UserId());return RedirectToAction(nameof(Review),new{token});}
        catch(InternshipRuleException e) when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        catch(Exception e) when(e is InvalidDataException or IOException or FormatException or ArgumentException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException)
        {Response.StatusCode=422;ModelState.AddModelError("","Không đọc được Excel. Dùng mẫu, không chứa công thức và tối đa 10 MiB.");}
        Response.StatusCode=422;return View("Index",await service.ListAsync(form.Module,form.RoundId,null,null,null,1,User.UserId()));
    }
    [HttpGet("Review/{token:guid}")]
    public async Task<IActionResult> Review(Guid token)=>View(await service.GetPreviewAsync(token,User.UserId()));
    [HttpPost("Adjust/{token:guid}"),RequestFormLimits(ValueCountLimit=20010),RequestSizeLimit(2*1024*1024)]
    public async Task<IActionResult> Adjust(Guid token,SupervisionAdjustmentForm form)
    {
        if(ModelState.IsValid)try{return RedirectToAction(nameof(Review),new{token=await service.AdjustAsync(token,form,User.UserId())});}
        catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        else Response.StatusCode=422;
        return View("Review",await service.GetPreviewAsync(token,User.UserId()));
    }
    [HttpPost("Confirm/{token:guid}")]
    public async Task<IActionResult> Confirm(Guid token,bool confirmSchoolMapping)
    {
        var preview=await service.GetPreviewAsync(token,User.UserId());
        return await Commit(()=>service.ConfirmAsync(token,User.UserId(),confirmSchoolMapping),
            async()=>View("Review",await service.GetPreviewAsync(token,User.UserId())),id=>$"/Admin/Supervision?module={preview.Module}&roundId={id}");
    }
    [HttpGet("Template")]
    public IActionResult Template(string module,int roundId)=>File(SupervisionService.Template(module,roundId),Excel,"mau-phan-cong.xlsx");
    [HttpGet("Export")]
    public async Task<IActionResult> Export(string module="Internship",int roundId=0,int? lecturerId=null,string? search=null,string? filter=null)=>File(await service.ExportAsync(module,roundId,lecturerId,User.UserId(),search,filter),Excel,"phan-cong-giang-vien.xlsx");
    [HttpGet("History/{id:int}")]
    public async Task<IActionResult> History(int id)=>View(await service.HistoryAsync(id,User.UserId()));
    private const string Excel="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}

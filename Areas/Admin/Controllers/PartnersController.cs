using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/Partners")]
public sealed class PartnersController(InternshipPartnerService partners,StudentHandoverStore handovers):InternshipControllerBase
{
    [HttpGet("")] public async Task<IActionResult> Index(string? search,string? status,int page=1)=>View(await partners.ListAsync(search,status,page,User.UserId()));
    [HttpGet("Create")] public async Task<IActionResult> Create(){await partners.ListAsync(null,null,1,User.UserId());return View("Form",new PartnerForm());}
    [HttpGet("{id:int}")] public async Task<IActionResult> Details(int id)=>View(await partners.DetailsAsync(id,User.UserId()));
    [HttpPost("Save/{id:int?}")]
    public async Task<IActionResult> Save(int id,PartnerForm form)
    {
        form.Id=id;
        if(ModelState.IsValid)try{
            var saved=await partners.SaveAsync(id,form,User.UserId());TempData["InternshipSuccess"]="Đã lưu doanh nghiệp đối tác.";if(saved.HandoverId!=null)TempData["EmployerHandover"]=saved.HandoverId;
            return RedirectToAction(nameof(Details),new{id=saved.Id});
        }catch(InternshipRuleException e)when(e.Status is 409 or 422){Response.StatusCode=e.Status;ModelState.AddModelError("",e.Message);}
        catch(Exception e)when(e is Microsoft.EntityFrameworkCore.DbUpdateException or System.Data.Common.DbException or IOException){Response.StatusCode=409;ModelState.AddModelError("","Chưa lưu được; dữ liệu có thể đã đổi. Tải lại và đối chiếu hồ sơ hiện có.");}
        else Response.StatusCode=422;
        return View("Form",form);
    }
    [HttpGet("{id:int}/Position/{positionId:int?}")]
    public async Task<IActionResult> Position(int id,int positionId=0)=>await Editor(id,await partners.PositionAsync(id,positionId,User.UserId()));
    private async Task<IActionResult> Editor(int company,PartnerPositionForm form){var d=await partners.DetailsAsync(company,User.UserId());ViewData["PartnerName"]=d.Form.Name;ViewData["Rounds"]=d.Rounds;ViewData["Majors"]=d.Majors;return View("Position",form);}
    [HttpPost("{id:int}/Position/{positionId:int?}")]
    public Task<IActionResult> SavePosition([FromRoute] int id,[FromRoute] int positionId,PartnerPositionForm form){form.CompanyId=id;form.Id=positionId;return Commit(()=>partners.SavePositionAsync(id,positionId,form,User.UserId()),()=>Editor(id,form),_=>"/Admin/Partners/"+id);}
    [HttpGet("Handover/{token}")]
    public IActionResult Handover(string token){var file=handovers.Take(User.UserId(),token);return file==null?NotFound():File(file,"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","tai-khoan-doanh-nghiep.xlsx");}
}

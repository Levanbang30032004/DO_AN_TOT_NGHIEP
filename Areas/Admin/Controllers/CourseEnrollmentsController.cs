using System.Data.Common;
using System.Xml;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/CourseEnrollments")]
public sealed class CourseEnrollmentsController(CourseEnrollmentPreparationService preparation,CourseEnrollmentService official) : InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string module = "Internship", int roundId = 0) => await Form(new() { Module = module, RoundId = roundId });
    [HttpGet("Scopes")]
    public async Task<IActionResult> Scopes(string module,int roundId)=>Json(await preparation.ScopesAsync(module,roundId,User.UserId()));
    [HttpGet("Candidates")]
    public async Task<IActionResult> Candidates([Bind(Prefix="Selection.Filter")]ExistingStudentFilter filter,string module,int roundId,int scopeId,int page=1)=>
        PartialView("~/Areas/Admin/Views/Shared/_ExistingStudentRows.cshtml",await preparation.CandidatesAsync(filter,page,User.UserId(),module,roundId,scopeId));
    private async Task<IActionResult> Form(CourseEnrollmentPreparationForm form)
    { await preparation.PopulateAsync(form, User.UserId()); return View("Index", form); }
    [HttpPost("Preview"), RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> CreatePreview(CourseEnrollmentPreparationForm form)
    {
        if (ModelState.IsValid)
        {
            try { var token = await preparation.PreviewAsync(form, User.UserId()); return RedirectToAction(nameof(Preview), new { token }); }
            catch (InternshipRuleException e) when (e.Status is 409 or 422) { ModelState.AddModelError("", e.Message); }
            catch (Exception e) when (e is InvalidDataException or IOException or XmlException or FormatException or ArgumentException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException)
            { ModelState.AddModelError("", "Tệp hoặc danh sách chưa hợp lệ. Hãy dùng mẫu kỹ thuật, mã sinh viên dạng Text và không chứa công thức."); }
            catch (DbException) { Response.StatusCode = 503; ModelState.AddModelError("", "Chưa đọc được dữ liệu đối chiếu. Hãy thử lại sau."); return View("Index", form); }
        }
        Response.StatusCode = 422; return await Form(form);
    }
    [HttpGet("Preview/{token:guid}")]
    public async Task<IActionResult> Preview(Guid token, string? search, string? filter, int page = 1) =>
        View("Preview", await preparation.PageAsync(token, User.UserId(), search, filter, page));
    [HttpGet("Template")]
    public async Task<IActionResult> Template(string module, int roundId) => File(await preparation.TemplateAsync(module, roundId, User.UserId()),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "mau-ky-thuat-hoc-phan.xlsx");
    [HttpGet("Export/{token:guid}")]
    public async Task<IActionResult> Export(Guid token) => File(await preparation.ExportAsync(token, User.UserId()),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "danh-sach-xem-truoc.xlsx");
    [HttpPost("Confirm/{token:guid}")]
    public Task<IActionResult> Confirm(Guid token,bool confirm=false)
    {
        CourseEnrollmentReceipt? receipt=null;
        return Commit(async()=> {
            var preview=await preparation.PageAsync(token,User.UserId(),null,null,1);
            if(preview.Snapshot.InputKind=="Existing")InternshipSupport.Require(confirm,"Cần xác nhận nguồn và toàn bộ danh sách đã chọn trước khi tiếp nhận.");
            receipt=await official.ConfirmAsync(token,User.UserId());return receipt.BatchId;},
            async()=>View("Preview",await preparation.PageAsync(token,User.UserId(),null,null,1)),
            _=>"/Admin/CourseEnrollments/List?module="+receipt!.Module+"&roundId="+receipt.RoundId);
    }
    [HttpGet("List")]
    public async Task<IActionResult> List(string module="Internship",int roundId=0,string? search=null,string? status=null,int page=1)=>
        View("List",await official.ListAsync(module,roundId,search,status,page,User.UserId()));
    [HttpGet("OfficialExport")]
    public async Task<IActionResult> OfficialExport(string module,int roundId,string? search=null,string? status=null)=>
        File(await official.ExportAsync(module,roundId,search,status,User.UserId()),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","danh-sach-hoc-phan-chinh-thuc.xlsx");
}

using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Internship.Controllers;

[Authorize, Route("InternshipFiles")]
public sealed class InternshipFilesController(InternshipPlacementService placements, PrivateInternshipFiles files) : InternshipControllerBase
{
    [HttpGet("DiaryEvidence/{id:int}")]
    public async Task<IActionResult> DiaryEvidence(int id,long? history){
        foreach(var role in AppRoles.All.Where(User.IsInRole))try{
            var key=await placements.DiaryEvidenceAsync(id,history,new(User.UserId(),role));var stream=files.Open(key);if(stream==null)return NotFound();
            Response.Headers["X-Content-Type-Options"]="nosniff";return File(stream,"application/pdf","minh-chung-nhat-ky.pdf");
        }catch(InternshipRuleException e)when(e.Status is 403 or 404){}
        return NotFound();
    }
    [HttpGet("{kind:regex(^(cv|report)$)}/{id:int}")]
    public async Task<IActionResult> Download(string kind, int id)
    {
        var key = await placements.DownloadKeyAsync(kind, id, User.UserId(), AppRoles.All.Where(User.IsInRole).ToArray());
        var stream = files.Open(key);
        if (stream is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, "application/pdf", $"{kind}-{id}.pdf", enableRangeProcessing: false);
    }
}

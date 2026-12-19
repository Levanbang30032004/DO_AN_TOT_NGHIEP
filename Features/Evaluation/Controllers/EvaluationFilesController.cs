using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Controllers;
[Authorize,Route("EvaluationFiles"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class EvaluationFilesController(DoAnDbContext db,EvaluationService evaluations,FinalResultService results,PrivateInternshipFiles files):Controller
{
    [HttpGet("{id:int}")]public async Task<IActionResult> Download(int id)
    {
        if(!db.Stage3Enabled)return NotFound();
        string? key=null;
        foreach(var role in new[]{AppRoles.Admin,AppRoles.Lecturer,AppRoles.Employer}.Where(User.IsInRole))try{key=await evaluations.EvidenceAsync(id,new(User.UserId(),role));break;}catch(GradingRuleException e)when(e.Status is 403 or 404){}
        if(key==null&&User.IsInRole(AppRoles.Student)){
            var e=await db.Evaluations.AsNoTracking().Where(e=>e.EvaluationId==id&&e.InternshipPlacement!=null&&e.InternshipPlacement.StudentId==User.UserId()).Select(e=>new{e.InternshipPlacementId,e.EvidenceFileUrl}).SingleOrDefaultAsync();
            if(e!=null){var publication=await results.StudentAsync(User.UserId(),"Internship",e.InternshipPlacementId!.Value);if(publication?.Components.Any(c=>c.EvaluationId==id)==true)key=e.EvidenceFileUrl;}
            if(key==null){var thesis=await db.Evaluations.AsNoTracking().Where(e=>e.EvaluationId==id&&e.DefenseScheduleId!=null&&e.StudentId==User.UserId()).Select(e=>new{e.ThesisGroupId,e.EvidenceFileUrl}).SingleOrDefaultAsync();if(thesis!=null){var member=await db.ThesisGroupMembers.Where(m=>m.GroupId==thesis.ThesisGroupId&&m.StudentId==User.UserId()&&m.MemberStatus=="Active").Select(m=>m.GroupMemberId).SingleOrDefaultAsync();var publication=await results.StudentAsync(User.UserId(),"Thesis",member);if(publication?.Components.Any(c=>c.EvaluationId==id)==true)key=thesis.EvidenceFileUrl;}}
        }
        if(key==null)return NotFound();var stream=files.Open(key);if(stream==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";
        var extension = Path.GetExtension(key);
        return File(stream,extension==".pdf"?"application/pdf":"application/octet-stream","phieu-danh-gia"+extension);
    }
}

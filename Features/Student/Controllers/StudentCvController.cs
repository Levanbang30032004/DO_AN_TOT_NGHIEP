using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Student.Services;
using DoAnTotNghiep.Features.Student.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/Cv")]
public sealed class StudentCvController(StudentCvService cvs) : InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await cvs.LoadAsync(User.UserId()));
    [HttpPost(""), RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> Save(StudentCvForm form) => Commit(async () =>
    {
        await cvs.SaveAsync(User.UserId(), form); return User.UserId();
    }, async () => { form.HasCv = (await cvs.LoadAsync(User.UserId())).HasCv; return View("Index", form); }, _ => "/Student/Cv");
    [HttpGet("Download")]
    public async Task<IActionResult> Download()
    {
        var stream = await cvs.OpenAsync(User.UserId());
        Response.Headers.XContentTypeOptions = "nosniff";
        return stream is null ? NotFound() : File(stream, "application/pdf", "CV.pdf");
    }
}

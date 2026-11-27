using DoAnTotNghiep.Models.ViewModels;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Controllers;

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

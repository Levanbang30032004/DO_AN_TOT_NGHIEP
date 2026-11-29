using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Student.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/Internships")]
public sealed class StudentInternshipsController(InternshipRecruitmentService recruitment, InternshipPlacementService placements, StudentCvService cvs) : InternshipControllerBase
{
    private const string Root = "/Student/Internships";
    private InternshipActor Actor => new(User.UserId(), AppRoles.Student);
    [HttpGet("")] public async Task<IActionResult> Index(string? search, int? roundId, int page = 1) => Page("Positions", await recruitment.ListAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpGet("Position/{id:int}")] public async Task<IActionResult> Position(int id) => Page("Position", await recruitment.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpGet("Apply/{id:int}")] public Task<IActionResult> Apply(int id) => ApplicationForm(id, new());
    private async Task<IActionResult> ApplicationForm(int id, InternshipApplicationForm form)
    {
        form.Position = await recruitment.DetailsAsync(id, Actor);
        var cv = await cvs.LoadAsync(Actor.UserId);
        form.HasDefaultCv = cv.HasCv; form.DefaultCvVersion ??= cv.Version;
        return Page("ApplicationForm", form, Actor.Role, Root);
    }
    [HttpPost("Apply/{id:int}"), RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> Apply(int id, InternshipApplicationForm form) => Commit(() => recruitment.ApplyAsync(id, form, Actor), () => ApplicationForm(id, form), _ => Root + "/Applications");
    [HttpGet("Applications")] public async Task<IActionResult> Applications(string? search, int? roundId, int page = 1) => Page("Applications", await recruitment.ApplicationsAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpPost("Decide/{id:int}")] public Task<IActionResult> Decide(int id, InternshipDecisionForm form) => Commit(() => recruitment.DecideApplicationAsync(id, form, Actor), () => Applications(null, null), _ => Root + "/Applications");
    [HttpGet("Placements")] public async Task<IActionResult> Placements(string? search, int? roundId, int page = 1) => Page("Placements", await placements.ListAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpGet("Placement/{id:int}")] public async Task<IActionResult> Placement(int id) => Page("Placement", await placements.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpGet("Diary/{id:int}")] public async Task<IActionResult> Diary(int id)
    {
        var p = await placements.DetailsAsync(id, Actor);
        return DiaryForm(id, new() { Start = p.Start, End = p.Start.AddDays(6) });
    }
    private IActionResult DiaryForm(int id, InternshipDiaryForm form) { ViewData["PlacementId"] = id; return Page("DiaryForm", form, Actor.Role, Root); }
    [HttpPost("Diary/{id:int}")] public Task<IActionResult> Diary(int id, InternshipDiaryForm form) => Commit(() => placements.AddDiaryAsync(id, form, Actor), () => Task.FromResult(DiaryForm(id, form)), _ => Root + "/Placement/" + id);
    [HttpGet("EditDiary/{id:int}")]
    public async Task<IActionResult> EditDiary(int id)=>DiaryForm(id,await placements.EditDiaryFormAsync(id,Actor));
    [HttpPost("EditDiary/{id:int}"),RequestSizeLimit(11*1024*1024)]
    public Task<IActionResult> EditDiary(int id,InternshipDiaryForm form){form.DiaryId=id;return Commit(()=>placements.EditDiaryAsync(id,form,Actor),()=>Task.FromResult(DiaryForm(id,form)),p=>Root+"/Placement/"+p);}
    [HttpGet("Report/{id:int}")] public async Task<IActionResult> Report(int id) { await placements.DetailsAsync(id, Actor); return ReportForm(id, new()); }
    private IActionResult ReportForm(int id, InternshipReportForm form) { ViewData["PlacementId"] = id; return Page("ReportForm", form, Actor.Role, Root); }
    [HttpPost("Report/{id:int}"), RequestSizeLimit(11 * 1024 * 1024)]
    public Task<IActionResult> Report(int id, InternshipReportForm form) => Commit(() => placements.SubmitReportAsync(id, form, Actor), () => Task.FromResult(ReportForm(id, form)), _ => Root + "/Placement/" + id);
}

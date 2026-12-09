using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Employer.Controllers;

[Authorize(Roles = AppRoles.Employer), Route("Employer/Internships")]
public sealed class EmployerInternshipsController(InternshipRecruitmentService recruitment, InternshipPlacementService placements) : InternshipControllerBase
{
    private const string Root = "/Employer/Internships";
    private InternshipActor Actor => new(User.UserId(), AppRoles.Employer);
    [HttpGet("")] public async Task<IActionResult> Index(string? search, int? roundId, int page = 1,int? companyId=null,string? location=null,string? status=null,string? capacity=null) => Page("Positions", await recruitment.ListAsync(Actor, search, roundId, page,companyId,location,status,capacity), Actor.Role, Root);
    [HttpGet("Position/{id:int}")] public async Task<IActionResult> Position(int id) => Page("Position", await recruitment.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpGet("Create")] public Task<IActionResult> Create() => PositionForm(new() { Deadline = DateTime.UtcNow.AddHours(7).AddDays(7) });
    [HttpGet("Edit/{id:int}")] public async Task<IActionResult> Edit(int id) => Page("PositionForm", await recruitment.EditAsync(id, Actor), Actor.Role, Root);
    [HttpPost("Create")] public Task<IActionResult> Create(InternshipPositionForm form) => Commit(() => recruitment.SaveAsync(0, form, Actor), () => PositionForm(form), _ => Root);
    [HttpPost("Edit/{id:int}")] public Task<IActionResult> Edit(int id, InternshipPositionForm form) => Commit(() => recruitment.SaveAsync(id, form, Actor), () => PositionForm(form), _ => Root);
    private async Task<IActionResult> PositionForm(InternshipPositionForm form) { await recruitment.PopulateAsync(form); return Page("PositionForm", form, Actor.Role, Root); }
    [HttpGet("Applications")] public async Task<IActionResult> Applications(string? search, int? roundId, int page = 1,int? companyId=null,int? positionId=null,string? status=null) => Page("Applications", await recruitment.ApplicationsAsync(Actor, search, roundId, page,companyId,positionId,status), Actor.Role, Root);
    [HttpPost("Decide/{id:int}")] public Task<IActionResult> Decide(int id, InternshipDecisionForm form) => Commit(() => recruitment.DecideApplicationAsync(id, form, Actor), () => Applications(null, null), _ => Root + "/Applications");
    [HttpGet("Placements")] public async Task<IActionResult> Placements(string? search, int? roundId, int page = 1) => Page("Placements", await placements.ListAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpGet("Placement/{id:int}")] public async Task<IActionResult> Placement(int id) => Page("Placement", await placements.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpPost("ReviewDiary/{id:int}")] public Task<IActionResult> ReviewDiary(int id, int placementId, InternshipDiaryReviewForm form) => Commit(() => placements.ReviewDiaryAsync(id, form, Actor), () => Placement(placementId), p => Root + "/Placement/" + p);
    [HttpPost("ReviewReport/{id:int}")] public Task<IActionResult> ReviewReport(int id, int placementId, InternshipReportReviewForm form) => Commit(() => placements.ReviewReportAsync(id, form, Actor), () => Placement(placementId), p => Root + "/Placement/" + p);
}

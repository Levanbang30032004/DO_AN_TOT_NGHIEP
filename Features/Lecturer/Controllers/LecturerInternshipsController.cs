using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles = AppRoles.Lecturer), Route("Lecturer/Internships")]
public sealed class LecturerInternshipsController(InternshipPlacementService placements) : InternshipControllerBase
{
    private const string Root = "/Lecturer/Internships";
    private InternshipActor Actor => new(User.UserId(), AppRoles.Lecturer);
    [HttpGet("")] public Task<IActionResult> Index(string? search, int? roundId, int page = 1) => Placements(search, roundId, page);
    [HttpGet("Placements")] public async Task<IActionResult> Placements(string? search, int? roundId, int page = 1) => Page("Placements", await placements.ListAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpGet("Placement/{id:int}")] public async Task<IActionResult> Placement(int id) => Page("Placement", await placements.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpPost("ReviewDiary/{id:int}")] public Task<IActionResult> ReviewDiary(int id, int placementId, InternshipDiaryReviewForm form) => Commit(() => placements.ReviewDiaryAsync(id, form, Actor), () => Placement(placementId), p => Root + "/Placement/" + p);
    [HttpPost("ReviewReport/{id:int}")] public Task<IActionResult> ReviewReport(int id, int placementId, InternshipReportReviewForm form) => Commit(() => placements.ReviewReportAsync(id, form, Actor), () => Placement(placementId), p => Root + "/Placement/" + p);
}

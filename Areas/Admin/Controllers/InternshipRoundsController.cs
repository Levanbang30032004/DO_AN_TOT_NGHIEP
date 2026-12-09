using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Features.Notifications.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class InternshipRoundsController(InternshipRoundService rounds, InternshipRecruitmentService recruitment, InternshipPlacementService placements, RecruitmentAnnouncementService announcements) : InternshipControllerBase
{
    private const string Root = "/Admin/InternshipRounds";
    private InternshipActor Actor => new(User.UserId(), AppRoles.Admin);
    public async Task<IActionResult> Index(string? search, int page = 1) => Page("Rounds", await rounds.ListAsync(Actor, search, page), Actor.Role, Root);
    [HttpGet] public async Task<IActionResult> Create()
    {
        var now = DateTime.UtcNow.AddHours(7);
        return await RoundForm(new() { RegistrationStart = now, RegistrationEnd = now.AddDays(14), Start = DateOnly.FromDateTime(now.AddDays(15)), End = DateOnly.FromDateTime(now.AddDays(75)) });
    }
    [HttpGet] public async Task<IActionResult> Edit(int id) => Page("RoundForm", await rounds.EditAsync(id, Actor), Actor.Role, Root);
    [HttpPost] public Task<IActionResult> Create(InternshipRoundForm form) => Commit(() => rounds.SaveAsync(0, form, Actor), () => RoundForm(form), _ => Root);
    [HttpPost] public Task<IActionResult> Edit(int id, InternshipRoundForm form) => Commit(() => rounds.SaveAsync(id, form, Actor), () => RoundForm(form), _ => Root);
    [HttpGet] public async Task<IActionResult> AdjustSchedule(int id)=>Page("RoundSchedule",await rounds.ScheduleAsync(id,Actor),Actor.Role,Root);
    [HttpPost] public Task<IActionResult> AdjustSchedule(int id,InternshipRoundScheduleForm form)=>Commit(()=>rounds.AdjustScheduleAsync(id,form,Actor),async()=>{
        form.Current=(await rounds.ScheduleAsync(id,Actor)).Current;return Page("RoundSchedule",form,Actor.Role,Root);
    },_=>Root);
    private async Task<IActionResult> RoundForm(InternshipRoundForm form) { await rounds.PopulateAsync(form); return Page("RoundForm", form, Actor.Role, Root); }
    [HttpPost] public Task<IActionResult> SetStatus(int id, InternshipDecisionForm form) => Commit(() => rounds.SetStatusAsync(id, form, Actor), () => Index(null), _ => Root);
    [HttpGet] public async Task<IActionResult> Positions(string? search, int? roundId, int page = 1,int? companyId=null,string? location=null,string? status=null,string? capacity=null) => Page("Positions", await recruitment.ListAsync(Actor, search, roundId, page,companyId,location,status,capacity), Actor.Role, Root);
    [HttpGet] public async Task<IActionResult> Position(int id) => Page("Position", await recruitment.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpGet] public async Task<IActionResult> PositionAnnouncements(int id) => Page("PositionAnnouncements",await announcements.PreviewAsync(Actor.UserId,id),Actor.Role,Root);
    [HttpPost] public Task<IActionResult> SendPositionAnnouncements(int id,RecruitmentNoticeConfirmation form) => Commit(async()=>{
        var result=await announcements.SendAsync(Actor.UserId,id,form.Token,form.Confirmed);
        TempData["RecruitmentNoticeResult"]=(result.AlreadySent?"Lần gửi này đã được lưu trước đó. ":"Đã gửi thông báo bổ sung. ")+result.Count+" người nhận; không gửi trùng.";
        return id;
    },()=>PositionAnnouncements(id),_=>Root+"/Positions");
    [HttpPost] public Task<IActionResult> ReviewPosition(int id, InternshipDecisionForm form) => Commit(() => recruitment.ReviewAsync(id, form, Actor), () => Positions(null, null), _ => Root + "/Positions");
    [HttpGet] public async Task<IActionResult> Applications(string? search, int? roundId, int page = 1,int? companyId=null,int? positionId=null,string? status=null) => Page("Applications", await recruitment.ApplicationsAsync(Actor, search, roundId, page,companyId,positionId,status), Actor.Role, Root);
    [HttpGet] public async Task<IActionResult> Placements(string? search, int? roundId, int page = 1) => Page("Placements", await placements.ListAsync(Actor, search, roundId, page), Actor.Role, Root);
    [HttpGet] public async Task<IActionResult> Placement(int id) => Page("Placement", await placements.DetailsAsync(id, Actor), Actor.Role, Root);
    [HttpPost] public Task<IActionResult> Assign(int id, InternshipAssignForm form) => Commit(() => placements.AssignAsync(id, form, Actor), () => Placement(id), _ => Root + "/Placement/" + id);
}

using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Internship.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Student + "," + AppRoles.Lecturer)]
[Route("{role:regex(^(Admin|Student|Lecturer)$)}/SelfFoundInternships")]
public sealed partial class SelfFoundInternshipsController(SelfFoundInternshipService service) : InternshipControllerBase
{
    private InternshipActor Actor
    {
        get
        {
            var role = AppRoles.All.Single(r => r.Equals(RouteData.Values["role"]?.ToString(), StringComparison.OrdinalIgnoreCase));
            if (!User.IsInRole(role)) throw new InternshipRuleException("Bạn không có quyền thực hiện thao tác này.", 403);
            return new(User.UserId(), role);
        }
    }

    private string Root => $"/{Actor.Role}/SelfFoundInternships";
    private ViewResult Screen(string view, object model)
    {
        ViewData["DashboardRole"] = Actor.Role;
        ViewData["SelfFoundRoot"] = Root;
        return View($"~/Features/Internship/Views/SelfFound/{view}.cshtml", model);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(SelfFoundFilter filter, int page = 1)
    {
        var actor = Actor;
        var data = await service.ListAsync(actor, filter, page);
        if (actor.Role == AppRoles.Student) ViewData["StudyRounds"] = await service.RoundsAsync(actor);
        return Screen("Index", data);
    }

    [Authorize(Roles = AppRoles.Student), HttpGet("New")]
    public async Task<IActionResult> New(int roundId) => Screen("Details", await service.EditorAsync(Actor, null, roundId));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) => Screen("Details", await service.EditorAsync(Actor, id, null));

    [Authorize(Roles = AppRoles.Student), HttpPost("Save"), RequestSizeLimit(16 * 1024 * 1024)]
    public Task<IActionResult> Save(int? id, SelfFoundForm form, string operation)
    {
        if (operation == "preview")
            return RenderEditor(id, form, true);
        if (operation is not ("save" or "submit")) return Task.FromResult<IActionResult>(BadRequest());
        return Commit(() => service.SaveAsync(Actor, id, form, operation == "submit"), () => RenderEditor(id, form), request => Root + "/" + request);
    }

    private async Task<IActionResult> RenderEditor(int? id, SelfFoundForm form, bool preview = false) =>
        Screen("Details", await service.EditorAsync(Actor, id, form.RoundId, form, preview));

    [Authorize(Roles = AppRoles.Student), HttpPost("{id:int}/Withdraw")]
    public Task<IActionResult> Withdraw(int id, string? version) =>
        Commit(() => service.WithdrawAsync(Actor, id, version), () => Details(id), request => Root + "/" + request);

    [Authorize(Roles = AppRoles.Admin), HttpPost("{id:int}/Decision")]
    public Task<IActionResult> Decision(int id, string? version, string decision, string? reason, bool confirmed)
    {
        ViewData["DecisionReason"] = reason;
        return Commit(() => service.DecideAsync(Actor, id, version, decision, reason, confirmed), () => Details(id), request => Root + "/" + request);
    }

    [Authorize(Roles = AppRoles.Admin), HttpGet("Export")]
    public async Task<IActionResult> Export(SelfFoundFilter filter) =>
        File(await service.ExportAsync(Actor, filter), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "NoiThucTapTuTim.xlsx");

    [HttpGet("{id:int}/File/{document}")]
    public async Task<IActionResult> Evidence(int id, string document, int? eventId)
    {
        var file = await service.DownloadAsync(Actor, id, document, eventId);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Stream, "application/octet-stream", file.Name);
    }

    [HttpGet("{id:int}/History/{eventId:int}")]
    public async Task<IActionResult> History(int id, int eventId)
    {
        ViewData["EventId"] = eventId;
        return Screen("History", await service.RevisionAsync(Actor, id, eventId));
    }
}

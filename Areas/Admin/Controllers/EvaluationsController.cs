using DoAnTotNghiep.Controllers;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/Evaluations")]
public sealed class EvaluationsController(EvaluationService evaluations) : EvaluationControllerBase(evaluations)
{
    protected override GradingActor Actor => new(User.UserId(), AppRoles.Admin);
    [HttpGet("")] public Task<IActionResult> Index(string? search, int page = 1) => Read("Index", () => Evaluations.ListAsync(Actor, search, "History", page));
    [HttpGet("Details/{id:int}")] public Task<IActionResult> Details(int id) => Read("Details", () => Evaluations.DetailsAsync(id, Actor));
}

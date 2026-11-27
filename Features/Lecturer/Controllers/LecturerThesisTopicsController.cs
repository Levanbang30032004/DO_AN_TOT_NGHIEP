using DoAnTotNghiep.Features.Thesis.Controllers;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles = AppRoles.Lecturer), Route("Lecturer/ThesisTopics")]
public sealed class LecturerThesisTopicsController(ThesisTopicService topics) : ThesisTopicControllerBase(topics)
{
    protected override ThesisTopicActor Actor => new(User.UserId(), AppRoles.Lecturer);
    [HttpGet("")]
    public Task<IActionResult> Index(string? search, string? status, int? roundId, int page = 1) =>
        Read("Index", () => Topics.ListAsync(Actor, search, status, roundId, page));
    [HttpGet("Details/{id:int}")] public Task<IActionResult> Details(int id) => Read("Details", () => Topics.DetailsAsync(id, Actor));
    [HttpGet("Create")] public Task<IActionResult> Create() => Form(new());
    [HttpGet("Edit/{id:int}")] public Task<IActionResult> Edit(int id) => Read("Form", () => Topics.EditAsync(id, Actor));
    [HttpPost("Create")] public Task<IActionResult> Create(ThesisTopicForm form) => Save(0, form);
    [HttpPost("Edit/{id:int}")] public Task<IActionResult> Edit(int id, ThesisTopicForm form) => Save(id, form);
}

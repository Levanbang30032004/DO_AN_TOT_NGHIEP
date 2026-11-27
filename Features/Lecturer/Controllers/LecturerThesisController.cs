using DoAnTotNghiep.Features.Thesis.Controllers;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles = AppRoles.Lecturer), Route("Lecturer/Thesis")]
public sealed class LecturerThesisController(ThesisRegistrationService registrations, ThesisReportService reports) : ThesisWorkflowControllerBase(registrations, reports)
{
    protected override string Role => AppRoles.Lecturer;
    [HttpPost("Reports/{groupId:int}/Feedback/{id:int}")]
    public Task<IActionResult> Feedback([FromRoute] int groupId, [FromRoute] int id, ThesisFeedbackForm form) =>
        Change(() => Reports.FeedbackAsync(groupId, id, form, Actor), "Reports", () => GroupReports(groupId), "Đã lưu phản hồi cho phiên bản hiện hành.");
}

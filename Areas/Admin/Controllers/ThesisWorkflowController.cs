using DoAnTotNghiep.Features.Thesis.Controllers;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), Route("Admin/ThesisWorkflow")]
public sealed class ThesisWorkflowController(ThesisRegistrationService registrations, ThesisReportService reports, ThesisAssignmentService assignments,
    ThesisMilestoneService milestones, ThesisMatchingService matching) : ThesisWorkflowControllerBase(registrations, reports)
{
    protected override string Role => AppRoles.Admin;
    [HttpGet("Matching/{roundId:int}")]
    public Task<IActionResult> Matching([FromRoute] int roundId) => Read("Matching", () => matching.PreviewAsync(roundId, Actor));
    [HttpPost("Matching/{roundId:int}/Confirm")]
    public Task<IActionResult> ConfirmMatching([FromRoute] int roundId, ThesisVersionForm form) =>
        Change(() => matching.ConfirmAsync(roundId, form, Actor), "Matching", () => Matching(roundId), "Đã chốt kết quả ghép tự động. Có thể tiếp tục phân công phản biện cho từng nhóm.");
    [HttpGet("Assignment/{id:int}")]
    public Task<IActionResult> Assignment([FromRoute] int id) => Read("Assignment", () => assignments.DetailsAsync(id, Actor));
    [HttpPost("Approve/{id:int}")]
    public Task<IActionResult> Approve([FromRoute] int id, ThesisAssignmentForm form) => Change(() => assignments.ApproveAsync(id, form, Actor), "Assignment", () => Assignment(id), "Đã chốt đề tài và phân công cho nhóm.");
    [HttpPost("Assign/{id:int}")]
    public Task<IActionResult> Assign([FromRoute] int id, ThesisAssignmentForm form) => Change(() => assignments.AssignAsync(id, form, Actor), "Assignment", () => Assignment(id), "Đã cập nhật giảng viên hướng dẫn/phản biện.");
    [HttpGet("Milestones/{roundId:int}")]
    public Task<IActionResult> Milestones([FromRoute] int roundId) => Read("Milestones", () => milestones.ListAsync(roundId, Actor));
    [HttpPost("Milestones/{roundId:int}/Save/{id:int}")]
    public Task<IActionResult> SaveMilestone([FromRoute] int roundId, [FromRoute] int id, ThesisMilestoneForm form) => Change(() => milestones.SaveAsync(roundId, id, form, Actor), "Milestones", () => Milestones(roundId), "Đã lưu mốc báo cáo.");
    [HttpPost("Milestones/{roundId:int}/Delete/{id:int}")]
    public Task<IActionResult> DeleteMilestone([FromRoute] int roundId, [FromRoute] int id, ThesisVersionForm form) => Change(() => milestones.DeleteAsync(roundId, id, form, Actor), "Milestones", () => Milestones(roundId), "Đã xóa mốc chưa có bài nộp.");
    [HttpGet("Progress/{roundId:int}")]
    public Task<IActionResult> Progress([FromRoute] int roundId, int page = 1) => Read("Progress", () => milestones.ProgressAsync(roundId, page, Actor));
}

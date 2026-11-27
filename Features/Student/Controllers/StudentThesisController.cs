using DoAnTotNghiep.Features.Thesis.Controllers;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/Thesis")]
public sealed class StudentThesisController(ThesisRegistrationService registrations, ThesisReportService reports) : ThesisWorkflowControllerBase(registrations, reports)
{
    protected override string Role => AppRoles.Student;
    [HttpPost("Preferences/{id:int}")]
    public Task<IActionResult> SavePreferences([FromRoute] int id, ThesisPreferenceForm form)
    {
        ViewData["PreferenceForm"] = form;
        return Change(() => Registrations.SaveAsync(id, form, Actor), "Preferences", () => Preferences(id), "Đã lưu thứ tự nguyện vọng của nhóm.");
    }
    [HttpPost("Reports/{id:int}"), RequestSizeLimit(48 * 1024 * 1024)]
    public Task<IActionResult> Submit([FromRoute] int id, ThesisReportForm form)
    {
        ViewData["ReportForm"] = form;
        return Change(() => Reports.SubmitAsync(id, form, Actor), "Reports", () => GroupReports(id), "Đã lưu phiên bản báo cáo mới; các phiên bản trước được giữ nguyên.");
    }
}

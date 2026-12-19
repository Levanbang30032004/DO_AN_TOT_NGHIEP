using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Internship.Controllers;

public sealed partial class SelfFoundInternshipsController
{
    [Authorize(Roles = AppRoles.Student + "," + AppRoles.Admin), HttpGet("{id:int}/Assessment")]
    public async Task<IActionResult> Assessment(int id) => Screen("Assessment", await service.AssessmentAsync(Actor, id));

    [Authorize(Roles = AppRoles.Student), HttpGet("{id:int}/Assessment/Template")]
    public async Task<IActionResult> AssessmentTemplate(int id, int templateId) =>
        File(await service.AssessmentTemplateAsync(Actor, id, templateId),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "PhieuDanhGiaDoanhNghiep.xlsx");

    [Authorize(Roles = AppRoles.Student), HttpPost("{id:int}/Assessment/Submit"), RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> SubmitAssessment(int id, int templateId, int? previousEventId, IFormFile? evidence) =>
        Commit(() => service.SubmitAssessmentAsync(Actor, id, templateId, previousEventId, evidence),
            () => Assessment(id), request => Root + "/" + request + "/Assessment");

    [Authorize(Roles = AppRoles.Admin), HttpPost("{id:int}/Assessment/Return")]
    public Task<IActionResult> ReturnAssessment(int id, int entryId, string? reason) =>
        Commit(() => service.ReturnAssessmentAsync(Actor, id, entryId, reason),
            () => Assessment(id), request => Root + "/" + request + "/Assessment");

    [Authorize(Roles = AppRoles.Admin), HttpPost("{id:int}/Assessment/Record")]
    public Task<IActionResult> RecordAssessment(int id, SelfFoundAssessmentForm recording) =>
        Commit(async () =>
        {
            try { return await service.RecordAssessmentAsync(Actor, id, recording); }
            catch (GradingRuleException error) { throw new InternshipRuleException(error.Message, error.Status); }
        }, () => Assessment(id), request => Root + "/" + request + "/Assessment");

    [Authorize(Roles = AppRoles.Lecturer), HttpPost("{id:int}/VerifyDiary/{diaryId:int}")]
    public Task<IActionResult> VerifyDiary(int id, int diaryId, string? version, string? reason) =>
        Commit(() => service.VerifyDiaryAsync(Actor, id, diaryId, version, reason), () => Details(id),
            placement => $"/Lecturer/Internships/Placement/{placement}#diary-{diaryId}");
}

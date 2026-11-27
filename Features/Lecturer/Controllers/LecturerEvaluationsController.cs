using DoAnTotNghiep.Features.Evaluation.Controllers;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Lecturer.Controllers;

[Authorize(Roles = AppRoles.Lecturer), Route("Lecturer/Evaluations")]
public sealed class LecturerEvaluationsController(EvaluationService evaluations) : StaffEvaluationController(evaluations)
{
    protected override GradingActor Actor => new(User.UserId(), AppRoles.Lecturer);
}

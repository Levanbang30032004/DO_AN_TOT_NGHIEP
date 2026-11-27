using DoAnTotNghiep.Features.Evaluation.Controllers;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Employer.Controllers;

[Authorize(Roles = AppRoles.Employer), Route("Employer/Evaluations")]
public sealed class EmployerEvaluationsController(EvaluationService evaluations) : StaffEvaluationController(evaluations)
{
    protected override GradingActor Actor => new(User.UserId(), AppRoles.Employer);
}

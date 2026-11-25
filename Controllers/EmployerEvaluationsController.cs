using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Controllers;

[Authorize(Roles = AppRoles.Employer), Route("Employer/Evaluations")]
public sealed class EmployerEvaluationsController(EvaluationService evaluations) : StaffEvaluationController(evaluations)
{
    protected override GradingActor Actor => new(User.UserId(), AppRoles.Employer);
}

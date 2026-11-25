using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Controllers;

[Authorize(Roles = AppRoles.Lecturer), Route("Lecturer/Evaluations")]
public sealed class LecturerEvaluationsController(EvaluationService evaluations) : StaffEvaluationController(evaluations)
{
    protected override GradingActor Actor => new(User.UserId(), AppRoles.Lecturer);
}

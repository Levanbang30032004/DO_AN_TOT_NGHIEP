using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Features.Student.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/AcademicEligibility")]
public sealed class AcademicEligibilityController(AcademicEligibilityService eligibility) : InternshipControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string module = "Internship", int? roundId = null) =>
        View(await eligibility.LoadAsync(User.UserId(), module, roundId));
}

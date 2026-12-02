using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gv08Checks;

// Test-host assembly only. Use the normal cookie middleware and role policy,
// without loading dashboard statistics to authorize clock control.
[ApiController]
[Authorize(Roles=AppRoles.Admin)]
public sealed class DemoAccessController:ControllerBase
{
    [HttpGet("/_demo/admin-access")]
    public IActionResult Get()=>NoContent();
}

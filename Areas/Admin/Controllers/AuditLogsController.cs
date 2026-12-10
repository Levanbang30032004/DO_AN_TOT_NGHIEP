using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class AuditLogsController(AdminAuditService audits):Controller
{
    [HttpGet]public async Task<IActionResult> Index(string? search,string? actionType,int page=1)=>View(await audits.ListAsync(search,actionType,page,User.UserId()));
}

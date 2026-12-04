using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Shared.ViewComponents;

public sealed class ExecutionProgressViewComponent(ExecutionProgressService progress):ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string role){
        if(!AppRoles.All.Contains(role)||!User.IsInRole(role))return Content("");
        return View("~/Views/Shared/Components/ExecutionProgress/Default.cshtml",await progress.ListAsync(new(),HttpContext.User.UserId(),role,summaryOnly:true));
    }
}

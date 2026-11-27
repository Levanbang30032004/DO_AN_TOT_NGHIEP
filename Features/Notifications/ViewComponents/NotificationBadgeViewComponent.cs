using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Notifications.ViewComponents;

public sealed class NotificationBadgeViewComponent(NotificationService notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() => View(await notifications.UnreadAsync(UserClaimsPrincipal.UserId()));
}

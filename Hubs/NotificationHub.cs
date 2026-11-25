using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DoAnTotNghiep.Hubs;

[Authorize]
public sealed class NotificationHub(NotificationRecipientResolver recipients) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User is null || !await recipients.IsActiveAsync(Context.User.UserId())) { Context.Abort(); return; }
        await base.OnConnectedAsync();
    }
    // No client-supplied user ID, group subscription or method to send messages to other accounts.
    public async Task CheckSession()
    {
        if (Context.User is null || !await recipients.IsActiveAsync(Context.User.UserId())) Context.Abort();
    }
}

using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DoAnTotNghiep.Hubs;

[Authorize]
public sealed class NotificationHub(AccountCookieEvents sessions) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (!await ValidSessionAsync()) { Context.Abort(); return; }
        await base.OnConnectedAsync();
    }
    // No client-supplied user ID, group subscription or method to send messages to other accounts.
    public async Task CheckSession()
    {
        if (!await ValidSessionAsync()) Context.Abort();
    }
    private async Task<bool> ValidSessionAsync()
    {
        var roles = await sessions.SessionRolesAsync(Context.User);
        return roles is not null && roles.Order().SequenceEqual(Context.User!.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).Order());
    }
}

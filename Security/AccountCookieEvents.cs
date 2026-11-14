using System.Security.Claims;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Security;

public sealed class AccountCookieEvents(DoAnDbContext db) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var path = context.HttpContext.Request.Path;
        // CSS/JS/template đã công khai không cần đọc tài khoản và audit cho mỗi file.
        // Các trang và thao tác nghiệp vụ vẫn kiểm tra cookie đầy đủ.
        if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null &&
            (path.StartsWithSegments("/css") || path.StartsWithSegments("/js") || path.StartsWithSegments("/template") ||
             path.StartsWithSegments("/admin-template") || path == "/favicon.svg")) return;
        var valid = false;
        if (int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            try
            {
                var user = await db.Users.AsNoTracking().Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                    .SingleOrDefaultAsync(u => u.UserId == userId);
                var currentRoles = user is null ? [] : AccountService.Roles(user);
                var cookieRoles = context.Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray();
                valid = user is { IsActive: true } && currentRoles.Length > 0 &&
                    AccountClaims.Version(user.PasswordHash) == context.Principal.FindFirstValue(AccountClaims.PasswordVersion) &&
                    currentRoles.Order().SequenceEqual(cookieRoles);
                // Phiên cũ không được sống lại khi Admin khóa rồi mở tài khoản,
                // hoặc đổi quyền rồi khôi phục quyền trước lần truy cập tiếp theo.
                if (valid)
                {
                    valid = long.TryParse(context.Principal.FindFirstValue(AccountClaims.SessionStartedAt), out var started) &&
                        started >= DateTime.MinValue.Ticks && started <= DateTime.MaxValue.Ticks;
                    if (valid)
                    {
                        var issuedAt = new DateTime(started, DateTimeKind.Utc);
                        var id = userId.ToString();
                        valid = !await db.AuditLogs.AnyAsync(l => l.EntityName == "Users" && l.EntityId == id &&
                            (l.ActionType == "Account.Lock" || l.ActionType == "Account.Update") && l.CreatedAt >= issuedAt);
                    }
                }
            }
            catch (SqlException) { valid = false; }
        }
        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}

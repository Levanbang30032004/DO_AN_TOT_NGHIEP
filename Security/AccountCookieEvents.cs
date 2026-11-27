using DoAnTotNghiep.Features.Account.Services;
using System.Security.Claims;
using DoAnTotNghiep.Data;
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
        var accessRoles = await SessionRolesAsync(context.Principal);
        if (accessRoles is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        var cookieRoles = context.Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray();
        if (!accessRoles.Order().SequenceEqual(cookieRoles))
        {
            var principal = new ClaimsPrincipal(context.Principal.Identities.Select(identity => new ClaimsIdentity(identity)));
            foreach (var identity in principal.Identities)
                foreach (var claim in identity.FindAll(ClaimTypes.Role).ToArray()) identity.RemoveClaim(claim);
            ((ClaimsIdentity)principal.Identity!).AddClaims(accessRoles.Select(role => new Claim(ClaimTypes.Role, role)));
            context.ReplacePrincipal(principal);
        }
    }

    // WebSocket invocations do not run cookie middleware again. Reuse the same revocation checks in the hub.
    public async Task<string[]?> SessionRolesAsync(ClaimsPrincipal? principal)
    {
        if (int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            try
            {
                var user = await db.Users.AsNoTracking().Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                    .Include(u => u.Student).Include(u => u.Lecturer)
                    .Include(u => u.CompanyCompanyNavigation)
                    .SingleOrDefaultAsync(u => u.UserId == userId);
                var accessRoles = user is null ? [] : AccountService.AccessRoles(user);
                var cookieRoles = principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray();
                var valid = user is { IsActive: true } && accessRoles.Length > 0 &&
                    AccountClaims.Version(user.PasswordHash) == principal.FindFirstValue(AccountClaims.PasswordVersion) &&
                    accessRoles.Where(role => role != AppRoles.Employer).Order()
                        .SequenceEqual(cookieRoles.Where(role => role != AppRoles.Employer));
                // Phiên cũ không được sống lại khi Admin khóa rồi mở tài khoản,
                // hoặc đổi quyền rồi khôi phục quyền trước lần truy cập tiếp theo.
                if (valid)
                {
                    valid = long.TryParse(principal.FindFirstValue(AccountClaims.SessionStartedAt), out var started) &&
                        started >= DateTime.MinValue.Ticks && started <= DateTime.MaxValue.Ticks;
                    if (valid)
                    {
                        var issuedAt = new DateTime(started, DateTimeKind.Utc);
                        var id = userId.ToString();
                        valid = !await db.AuditLogs.AnyAsync(l => l.EntityName == "Users" && l.EntityId == id &&
                            (l.ActionType == "Account.Lock" || l.ActionType == "Account.Update") && l.CreatedAt >= issuedAt);
                    }
                }
                return valid ? accessRoles : null;
            }
            catch (SqlException) { return null; }
        }
        return null;
    }
}

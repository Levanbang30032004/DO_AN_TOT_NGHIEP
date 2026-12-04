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
        // Only endpoints actually registered as public static assets may skip
        // database validation. A path prefix alone must never exempt a controller.
        var endpoint = context.HttpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<PublicStaticAssetEndpoint>() is not null &&
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null) return;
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
            if (!long.TryParse(principal!.FindFirstValue(AccountClaims.SessionStartedAt), out var started) ||
                started < DateTime.MinValue.Ticks || started > DateTime.MaxValue.Ticks) return null;
            var issuedAt = new DateTime(started, DateTimeKind.Utc);
            var id = userId.ToString();
            try
            {
                var user = await db.Users.AsNoTracking().Where(u => u.UserId == userId)
                    .Select(u => new {
                        u.IsActive, u.PasswordHash,
                        HasStudent = u.Student != null, HasLecturer = u.Lecturer != null,
                        EmployerApproved = u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved",
                        AdminRole = u.UserRoles.Any(ur => ur.Role.RoleCode == AppRoles.Admin),
                        StudentRole = u.UserRoles.Any(ur => ur.Role.RoleCode == AppRoles.Student),
                        LecturerRole = u.UserRoles.Any(ur => ur.Role.RoleCode == AppRoles.Lecturer),
                        EmployerRole = u.UserRoles.Any(ur => ur.Role.RoleCode == AppRoles.Employer),
                        Revoked = db.AuditLogs.Any(l => l.EntityName == "Users" && l.EntityId == id &&
                            (l.ActionType == "Account.Lock" || l.ActionType == "Account.Update") && l.CreatedAt >= issuedAt)
                    }).SingleOrDefaultAsync();
                // One narrow scalar read validates both identity and revocation.
                // No role collection join/sort and no second audit round-trip per request.
                var accessRoles = user is not { IsActive: true } ? [] : AppRoles.All.Where(role => role switch {
                    AppRoles.Admin => user.AdminRole,
                    AppRoles.Student => user.StudentRole && user.HasStudent,
                    AppRoles.Lecturer => user.LecturerRole && user.HasLecturer,
                    AppRoles.Employer => user.EmployerRole && user.EmployerApproved,
                    _ => false }).ToArray();
                var cookieRoles = principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray();
                var valid = user is { IsActive: true } && accessRoles.Length > 0 &&
                    AccountClaims.Version(user.PasswordHash) == principal.FindFirstValue(AccountClaims.PasswordVersion) &&
                    accessRoles.Where(role => role != AppRoles.Employer).Order()
                        .SequenceEqual(cookieRoles.Where(role => role != AppRoles.Employer));
                // Phiên cũ không được sống lại khi Admin khóa rồi mở tài khoản,
                // hoặc đổi quyền rồi khôi phục quyền trước lần truy cập tiếp theo.
                if (valid) valid = !user!.Revoked;
                return valid ? accessRoles : null;
            }
            catch (SqlException) { return null; }
        }
        return null;
    }
}

using System.Security.Claims;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Account.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class AccountService(DoAnDbContext db, IPasswordHasher<User> hasher)
{
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    public async Task<User?> FindByEmailAsync(string email) =>
        await db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.Student).Include(u => u.Lecturer)
            .Include(u => u.CompanyCompanyNavigation)
            .SingleOrDefaultAsync(u => u.Email == email.Trim());

    public static string[] Roles(User user) => AppRoles.All
        .Where(role => user.UserRoles.Any(ur => ur.Role.RoleCode == role)).ToArray();

    // Roles giữ nguyên quyền được gán để Admin quản lý; AccessRoles chỉ cấp quyền đang đủ điều kiện.
    // Tải đủ ba hồ sơ cùng User; role tác nghiệp chỉ có hiệu lực khi có hồ sơ tương ứng.
    public static string[] AccessRoles(User user) => !user.IsActive ? [] : Roles(user)
        .Where(role => role switch
        {
            AppRoles.Student => user.Student is not null,
            AppRoles.Lecturer => user.Lecturer is not null,
            AppRoles.Employer => user.CompanyCompanyNavigation is { VerificationStatus: "Approved" },
            _ => true
        }).ToArray();

    public PasswordVerificationResult Verify(User? user, string password)
    {
        try { return hasher.VerifyHashedPassword(user ?? DummyUser, user?.PasswordHash ?? DummyHash, password); }
        catch (FormatException) { return PasswordVerificationResult.Failed; }
        catch (ArgumentException) { return PasswordVerificationResult.Failed; }
    }

    public ClaimsPrincipal Principal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(AccountClaims.SessionStartedAt, DateTime.UtcNow.Ticks.ToString()),
            new(AccountClaims.PasswordVersion, AccountClaims.Version(user.PasswordHash))
        };
        claims.AddRange(AccessRoles(user).Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    // So sánh hash cũ trong cùng lệnh UPDATE để một token không được dùng hai lần đồng thời.
    public async Task<bool> ReplacePasswordAsync(User user, string password)
    {
        var previousHash = user.PasswordHash;
        var newHash = hasher.HashPassword(user, password);
        var changed = await db.Users.Where(u => u.UserId == user.UserId && u.IsActive &&
                EF.Functions.Collate(u.PasswordHash, "Latin1_General_100_BIN2") == previousHash)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.PasswordHash, newHash));
        if (changed != 1) return false;
        user.PasswordHash = newHash;
        // Tránh ghi đè hash bằng entity cũ trong các thao tác tiếp theo.
        db.Entry(user).State = EntityState.Detached;
        return true;
    }
}

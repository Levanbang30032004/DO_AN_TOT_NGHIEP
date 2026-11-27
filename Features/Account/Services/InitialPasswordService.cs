using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Account.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed class InitialPasswordService(IDataProtectionProvider protection, DoAnDbContext db,
    AccountService accounts, IPasswordHasher<User> hasher, IConfiguration configuration)
{
    private readonly ITimeLimitedDataProtector protector = protection
        .CreateProtector("DoAnTotNghiep.InitialPassword.v1").ToTimeLimitedDataProtector();
    private sealed record Payload(int UserId, string PasswordVersion);

    // Không có mật khẩu mặc định hoặc mật khẩu chung theo mã sinh viên.
    // Giá trị ngẫu nhiên không được bàn giao/lưu dạng rõ; chỉ dùng để tạo hash ban đầu.
    public void AssignUnknownPassword(User user) => user.PasswordHash = hasher.HashPassword(user,
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));

    public string CreateLink(User user)
    {
        var publicUrl = configuration["Account:PublicBaseUrl"] ?? "http://localhost:5107";
        if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(baseUri.UserInfo))
            throw new InvalidOperationException("Account:PublicBaseUrl chưa hợp lệ.");
        var payload = JsonSerializer.SerializeToUtf8Bytes(new Payload(user.UserId, AccountClaims.Version(user.PasswordHash)));
        var token = WebEncoders.Base64UrlEncode(protector.Protect(payload, TimeSpan.FromHours(24)));
        return QueryHelpers.AddQueryString(new Uri(baseUri, "/Account/SetInitialPassword").AbsoluteUri, "token", token);
    }

    public async Task<User?> ValidateAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096) return null;
        try
        {
            var payload = JsonSerializer.Deserialize<Payload>(protector.Unprotect(WebEncoders.Base64UrlDecode(token), out _));
            if (payload is null) return null;
            var user = await db.Users.SingleOrDefaultAsync(u => u.UserId == payload.UserId && u.IsActive &&
                u.Student != null && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student));
            return user is not null && AccountClaims.Version(user.PasswordHash) == payload.PasswordVersion ? user : null;
        }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
        catch (JsonException) { return null; }
    }

    public async Task<bool> SetAsync(string token, string password)
    {
        var user = await ValidateAsync(token);
        return user is not null && await accounts.ReplacePasswordAsync(user, password);
    }
}

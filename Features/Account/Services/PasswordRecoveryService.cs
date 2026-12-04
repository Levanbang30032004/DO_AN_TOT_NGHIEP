using DoAnTotNghiep.Features.Notifications.Services;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Account.Services;

public sealed class PasswordRecoveryService
{
    private readonly ITimeLimitedDataProtector _protector;
    private readonly DoAnDbContext _db;
    private readonly AccountService _accounts;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IEmailSender _sender;
    private sealed record ResetPayload(int UserId, string PasswordVersion);

    public PasswordRecoveryService(IDataProtectionProvider protection, DoAnDbContext db,
        AccountService accounts, IWebHostEnvironment environment, IConfiguration configuration, IEmailSender sender)
    {
        _protector = protection.CreateProtector("DoAnTotNghiep.PasswordReset.v1").ToTimeLimitedDataProtector();
        _db = db; _accounts = accounts; _environment = environment; _configuration = configuration;
        _sender = sender;
    }

    public bool DeliveryAvailable => _sender.Available && BaseUri() is not null;
    private Uri? BaseUri()
    {
        var url = _configuration["Account:PublicBaseUrl"] ?? (_environment.IsDevelopment() ? "http://localhost:5107" : null);
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == "https" || _environment.IsDevelopment() && uri.Scheme == "http") &&
            string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) ? uri : null;
    }

    public async Task SendAsync(User user)
    {
        if (!DeliveryAvailable) throw new InvalidOperationException("Chưa cấu hình dịch vụ email.");
        var baseUri = BaseUri()!;

        var payload = JsonSerializer.SerializeToUtf8Bytes(new ResetPayload(user.UserId, AccountClaims.Version(user.PasswordHash)));
        var token = WebEncoders.Base64UrlEncode(_protector.Protect(payload, DateTimeOffset.UtcNow.AddMinutes(30)));
        // Dùng URL từ cấu hình, không tin Host header do người gửi yêu cầu cung cấp.
        var link = QueryHelpers.AddQueryString(new Uri(baseUri, "/Account/ResetPassword").AbsoluteUri, "token", token);
        var encoder = HtmlEncoder.Default;
        var html = $"<!doctype html><html lang=\"vi\"><meta charset=\"utf-8\"><title>Đặt lại mật khẩu</title>" +
            $"<body><h1>Đặt lại mật khẩu</h1><p>Gửi đến: {encoder.Encode(user.Email)}</p>" +
            $"<p>Liên kết có hiệu lực 30 phút và chỉ sử dụng được một lần.</p><p><a href=\"{encoder.Encode(link)}\">Đặt mật khẩu mới</a></p>" +
            "<p>Nếu bạn không yêu cầu, hãy bỏ qua thư này.</p></body></html>";
        await _sender.SendAsync(new(user.Email, "Đặt lại mật khẩu — Đồ án tốt nghiệp", html));
    }

    public async Task<User?> ValidateAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096) return null;
        try
        {
            var bytes = _protector.Unprotect(WebEncoders.Base64UrlDecode(token), out var expiresAt);
            var payload = JsonSerializer.Deserialize<ResetPayload>(bytes);
            if (payload is null) return null;
            var user = await _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.UserId == payload.UserId && u.IsActive);
            if (user is null || AccountClaims.Version(user.PasswordHash) != payload.PasswordVersion) return null;
            // Links delivered before an email/account change must not regain control of the account.
            // Tokens are issued for exactly 30 minutes, including tokens created before this check existed.
            var issuedAt = expiresAt.UtcDateTime.AddMinutes(-30);
            var id = user.UserId.ToString();
            return await _db.AuditLogs.AnyAsync(l => l.EntityName == "Users" && l.EntityId == id &&
                l.ActionType == "Account.Update" && l.CreatedAt >= issuedAt) ? null : user;
        }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
        catch (JsonException) { return null; }
    }

    public async Task<bool> ResetAsync(string token, string password)
    {
        // Keep token validation and replacement atomic with self-profile email changes.
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var user = await ValidateAsync(token);
        if (user is null || !await _accounts.ReplacePasswordAsync(user, password)) return false;
        await transaction.CommitAsync();
        return true;
    }
}

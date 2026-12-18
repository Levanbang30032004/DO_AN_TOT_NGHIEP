using System.Data;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class StudentAccountMailService(StudentAccountMailStore store, DoAnDbContext db,
    IEmailSender sender, AccountService accounts, IDataProtectionProvider protection,
    IConfiguration configuration, IWebHostEnvironment environment, TimeProvider clock,
    ILogger<StudentAccountMailService> logger)
{
    private sealed record LinkPayload(Guid BatchId, int UserId, Guid Version, DateTimeOffset ExpiresAt);
    private readonly IDataProtector links = protection.CreateProtector("DoAnTotNghiep.NewStudentMail.SetPassword.v1", environment.EnvironmentName);

    private bool Simulated => environment.IsDevelopment() || environment.IsEnvironment("Testing");
    private bool SafeDevelopmentTransport => !Simulated ||
        (configuration["Email:Provider"] ?? "DevMail") == "DevMail" && environment.IsDevelopment() ||
        configuration["Email:Provider"] == "Smtp" &&
        IPAddress.TryParse(configuration["Email:Smtp:Host"], out var host) && IPAddress.IsLoopback(host);

    private Uri? BaseUri => Uri.TryCreate(configuration["Account:PublicBaseUrl"], UriKind.Absolute, out var value) &&
        !string.IsNullOrEmpty(value.Host) && string.IsNullOrEmpty(value.UserInfo) &&
        string.IsNullOrEmpty(value.Query) && string.IsNullOrEmpty(value.Fragment) &&
        (Simulated ? value.IsLoopback && value.Scheme is ("https" or "http") :
            !value.IsLoopback && value.Scheme == "https") ? value : null;

    public bool Ready => store.Configured && SafeDevelopmentTransport && sender.Available && BaseUri is not null;
    public bool MaySendTo(StudentMailRecipient recipient) => !Simulated ||
        MailAddress.TryCreate(recipient.Email, out var address) &&
        (address.Host.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) ||
         address.Host.EndsWith(".test", StringComparison.OrdinalIgnoreCase));

    // Only the creation actions call this after their SQL transaction commits.
    public Guid? Offer(int actor, StudentMailRecipient[]? recipients)
    {
        if (!store.Configured || recipients is not { Length: > 0 }) return null;
        return store.Create(actor, recipients);
    }

    public async Task<bool> QueueAsync(int actor, Guid id, bool retry, int? onlyUserId = null)
    {
        if (!Ready || !await ManagementSupport.IsAdminAsync(db, actor)) return false;
        using var gate = await store.LockAsync();
        var batch = store.ReadBatch(id);
        if (batch?.Owner != actor || !store.IsCurrent(batch)) return false;
        if (!retry)
        {
            if (batch.QueuedAt is null && batch.Recipients.Any(MaySendTo))
                store.SaveBatch(batch with { QueuedAt = clock.GetUtcNow() });
            return batch.Recipients.Any(MaySendTo);
        }
        if (batch.QueuedAt is null) return false;
        var queued = false;
        foreach (var recipient in batch.Recipients.Where(r => onlyUserId is null || r.UserId == onlyUserId))
        {
            var state = store.ReadDelivery(batch, recipient.UserId);
            if (state.Status != StudentMailStatus.Failed || !MaySendTo(recipient)) continue;
            store.SaveDelivery(id, recipient.UserId, new(StudentMailStatus.Pending, state.Attempts, clock.GetUtcNow()));
            queued = true;
        }
        return queued;
    }

    public static bool PasswordChanged(StudentMailRecipient recipient, User? user) =>
        user is not null && AccountClaims.Version(user.PasswordHash) != recipient.PasswordVersion;

    private Task<User?> GetRecipientAsync(int id, CancellationToken cancellation = default) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.UserId == id && u.IsActive &&
            u.Student != null && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student), cancellation);

    private static bool StillEligible(StudentMailRecipient recipient, User? user) =>
        user is not null && !PasswordChanged(recipient, user) &&
        string.Equals(user.Email, recipient.Email, StringComparison.OrdinalIgnoreCase);

    // Called by the single background sender. State transitions are flushed before SMTP.
    internal async Task<bool> DeliverAsync(StudentMailBatch batch, StudentMailRecipient recipient, CancellationToken cancellation)
    {
        if (batch.QueuedAt is null) return false;
        var id = batch.Id;
        StudentMailDelivery sending;
        Uri baseUri;
        using (await store.LockAsync(cancellation))
        {
            var progress = store.ReadDelivery(batch, recipient.UserId);
            if (progress.Status == StudentMailStatus.Sending)
            {
                // The prior process may have stopped after SMTP accepted DATA. Never resend blindly.
                store.SaveDelivery(id, recipient.UserId, progress with { Status = StudentMailStatus.Uncertain });
                return false;
            }
            if (progress.Status != StudentMailStatus.Pending || progress.DueAt > clock.GetUtcNow()) return false;
            if (!Ready || BaseUri is not { } url) return false;
            if (!store.IsCurrent(batch) || !MaySendTo(recipient) ||
                !await ManagementSupport.IsAdminAsync(db, batch.Owner) ||
                !StillEligible(recipient, await GetRecipientAsync(recipient.UserId, cancellation)))
            {
                store.SaveDelivery(id, recipient.UserId, progress with { Status = StudentMailStatus.Skipped });
                return false;
            }
            baseUri = url;
            sending = new(StudentMailStatus.Sending, progress.Attempts + 1, LinkVersion: Guid.NewGuid(),
                CycleAttempts: progress.CycleAttempts + 1);
            store.SaveDelivery(id, recipient.UserId, sending);
        }

        var final = sending;
        try
        {
            var token = WebEncoders.Base64UrlEncode(links.Protect(JsonSerializer.SerializeToUtf8Bytes(
                new LinkPayload(id, recipient.UserId, sending.LinkVersion!.Value, clock.GetUtcNow().AddMinutes(30)))));
            var link = new UriBuilder(new Uri(baseUri, "/Account/SetStudentAccountPassword")) { Fragment = token }.Uri.AbsoluteUri;
            await sender.SendAsync(Message(recipient, link, new Uri(baseUri, "/Account/Login").AbsoluteUri), cancellation);
            final = sending with { Status = StudentMailStatus.Accepted, AcceptedAt = clock.GetUtcNow() };
        }
        catch (Exception error) when (error is SmtpException or IOException or InvalidOperationException or UnauthorizedAccessException or OperationCanceledException or CryptographicException)
        {
            var status = FailureStatus(error);
            final = sending with {
                Status = status == StudentMailStatus.Pending && sending.CycleAttempts >= 3 ? StudentMailStatus.Failed : status,
                DueAt = status == StudentMailStatus.Pending ? clock.GetUtcNow().AddSeconds(30 * sending.CycleAttempts) : null,
                LinkVersion = status == StudentMailStatus.Uncertain ? sending.LinkVersion : null
            };
            logger.LogWarning("Student account email attempt ended with {Status} ({ErrorType}).",
                final.Status, error.GetType().Name);
        }
        // Persist even when the hosted service has been asked to stop.
        using (await store.LockAsync())
        {
            var latest = store.ReadDelivery(batch, recipient.UserId);
            store.SaveDelivery(id, recipient.UserId, final with { PasswordSetAt = latest.PasswordSetAt });
        }
        return true;
    }

    private static StudentMailStatus FailureStatus(Exception error)
    {
        if (error is InvalidOperationException or UnauthorizedAccessException or CryptographicException)
            return StudentMailStatus.Failed;
        if (error is SmtpException smtp)
        {
            var code = (int)smtp.StatusCode;
            if (code is >= 400 and < 500 || smtp.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionRefused })
                return StudentMailStatus.Pending;
            if (code is >= 500 and < 600) return StudentMailStatus.Failed;
        }
        return StudentMailStatus.Uncertain;
    }

    public async Task<bool> SetPasswordAsync(string? token, string password)
    {
        if (!store.Configured || string.IsNullOrWhiteSpace(token) || token.Length > 4096) return false;
        LinkPayload? payload;
        try { payload = JsonSerializer.Deserialize<LinkPayload>(links.Unprotect(WebEncoders.Base64UrlDecode(token))); }
        catch (Exception e) when (e is FormatException or CryptographicException or JsonException) { return false; }
        if (payload is null || payload.ExpiresAt <= clock.GetUtcNow()) return false;

        using var gate = await store.LockAsync();
        var batch = store.ReadBatch(payload.BatchId);
        var recipient = batch?.Recipients.SingleOrDefault(r => r.UserId == payload.UserId);
        if (batch is null || recipient is null || payload.ExpiresAt <= clock.GetUtcNow()) return false;
        var state = store.ReadDelivery(batch, recipient.UserId);
        if (state.LinkVersion != payload.Version ||
            state.Status is not (StudentMailStatus.Sending or StudentMailStatus.Accepted or StudentMailStatus.Uncertain)) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await GetRecipientAsync(recipient.UserId);
        if (!StillEligible(recipient, user) || !await accounts.ReplacePasswordAsync(user!, password)) return false;
        await transaction.CommitAsync();
        try { store.SaveDelivery(batch.Id, recipient.UserId, state with { PasswordSetAt = clock.GetUtcNow() }); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException)
        {
            // SQL has committed. Password version already invalidates the link even if the receipt cannot be written.
            logger.LogWarning("Could not record student password setup status ({ErrorType}).", e.GetType().Name);
        }
        return true;
    }

    private static OutgoingEmail Message(StudentMailRecipient recipient, string link, string login)
    {
        var encoder = HtmlEncoder.Default;
        var name = encoder.Encode(recipient.FullName);
        var code = encoder.Encode(recipient.Code);
        var group = encoder.Encode(recipient.ClassName);
        var address = encoder.Encode(recipient.Email);
        return new(recipient.Email, "[Đại học Vinh] Thông tin tài khoản hệ thống quản lý thực tập và khóa luận tốt nghiệp",
            $"""
            <!doctype html><html lang="vi"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
            <body style="margin:0;background:#edf5f4;color:#183148;font-family:Arial,sans-serif">
            <table role="presentation" style="width:100%;max-width:600px;margin:auto;background:white"><tr>
            <td style="padding:24px;background:#17344b;color:#fff"><strong>TRƯỜNG ĐẠI HỌC VINH</strong>
            <h1 style="font-size:22px">Tài khoản thực tập và khóa luận</h1></td></tr><tr><td style="padding:24px">
            <p>Kính gửi sinh viên {name},</p><p>Nhà trường đã cấp tài khoản truy cập hệ thống.</p>
            <p><strong>Họ và tên</strong> · {name}<br><strong>Mã sinh viên</strong> · {code}<br>
            <strong>Lớp</strong> · {group}<br><strong>Email đăng nhập</strong> · {address}</p>
            <p><a style="display:inline-block;background:#b9f0d9;color:#17344b;padding:14px;text-decoration:none" href="{encoder.Encode(link)}"><strong>Thiết lập mật khẩu</strong></a></p>
            <p>Liên kết có hiệu lực 30 phút và dùng một lần. Sau khi lưu mật khẩu, hãy <a href="{encoder.Encode(login)}">đăng nhập</a> bằng email được cấp và mật khẩu bạn vừa chọn.</p>
            <p>Nếu liên kết hết hạn, sử dụng chức năng Quên mật khẩu hoặc liên hệ quản trị viên. Không chia sẻ thông tin tài khoản.</p>
            <p>Trân trọng,<br>Khoa Công nghệ thông tin<br>Trường Kỹ thuật và Công nghệ · Trường Đại học Vinh</p>
            </td></tr></table></body></html>
            """,
            $"""
            Kính gửi sinh viên {recipient.FullName},

            Nhà trường đã cấp tài khoản truy cập hệ thống.
            Họ và tên: {recipient.FullName}
            Mã sinh viên: {recipient.Code}
            Lớp: {recipient.ClassName}
            Email đăng nhập: {recipient.Email}

            Thiết lập mật khẩu: {link}
            Liên kết có hiệu lực 30 phút và chỉ dùng một lần.
            Sau khi lưu, đăng nhập bằng email được cấp và mật khẩu vừa thiết lập tại {login}
            Nếu liên kết hết hạn, sử dụng Quên mật khẩu hoặc liên hệ quản trị viên.

            Khoa Công nghệ thông tin · Trường Đại học Vinh
            """);
    }
}

using System.Net;
using System.Net.Mail;
using System.Text;

namespace DoAnTotNghiep.Features.Notifications.Services;

public sealed record OutgoingEmail(string Recipient, string Subject, string Html, string? PlainText = null);
public interface IEmailSender
{
    bool Available { get; }
    Task SendAsync(OutgoingEmail message, CancellationToken cancellation = default);
}
public sealed record SmtpSettings(string Host, int Port, string From, string? Username, string? Password, bool StartTls,
    string? FromName = null);
public interface ISmtpTransport
{
    Task SendAsync(SmtpSettings settings, OutgoingEmail message, CancellationToken cancellation);
}
public sealed class SystemSmtpTransport : ISmtpTransport
{
    public async Task SendAsync(SmtpSettings settings, OutgoingEmail message, CancellationToken cancellation)
    {
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.StartTls, UseDefaultCredentials = false,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Credentials = settings.Username is null ? null : new NetworkCredential(settings.Username, settings.Password)
        };
        using var mail = new MailMessage(new MailAddress(settings.From, settings.FromName, Encoding.UTF8), new MailAddress(message.Recipient))
        { Subject = message.Subject, SubjectEncoding = Encoding.UTF8, Body = message.Html, BodyEncoding = Encoding.UTF8, IsBodyHtml = true };
        if (message.PlainText is { } text)
        {
            mail.Body = "";
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(text, Encoding.UTF8, "text/plain"));
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.Html, Encoding.UTF8, "text/html"));
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        await client.SendMailAsync(mail, timeout.Token);
    }
}
public sealed class ConfiguredEmailSender(IWebHostEnvironment environment, IConfiguration configuration, ISmtpTransport smtp) : IEmailSender
{
    private string Provider => configuration["Email:Provider"] ?? (environment.IsDevelopment() ? "DevMail" : "Disabled");
    public bool Available => Provider == "DevMail" && environment.IsDevelopment() || Provider == "Smtp" && Settings() is not null;
    private SmtpSettings? Settings()
    {
        var host = configuration["Email:Smtp:Host"];
        var from = configuration["Email:Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || host.IndexOfAny(['\r', '\n', '/', ':', ' ']) >= 0 ||
            !int.TryParse(configuration["Email:Smtp:Port"], out var port) || port is < 1 or > 65535 ||
            !MailAddress.TryCreate(from, out var address) || address.Address != from) return null;
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        if (string.IsNullOrWhiteSpace(username) != string.IsNullOrEmpty(password)) return null;
        var tlsValue = configuration["Email:Smtp:StartTls"];
        if (tlsValue is not null && !bool.TryParse(tlsValue, out _)) return null;
        var startTls = tlsValue is null || bool.Parse(tlsValue);
        // Plain SMTP is possible only against a numeric loopback in a dedicated test environment.
        if (!startTls && !(environment.IsEnvironment("Testing") && IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip))) return null;
        if (port == 465) return null; // SmtpClient supports STARTTLS, not implicit TLS.
        var fromName = configuration["Email:Smtp:FromName"];
        if (fromName?.IndexOfAny(['\r', '\n']) >= 0) return null;
        return new(host, port, from!, string.IsNullOrWhiteSpace(username) ? null : username, password, startTls, fromName);
    }
    public async Task SendAsync(OutgoingEmail message, CancellationToken cancellation = default)
    {
        if (!Available) throw new InvalidOperationException("Email delivery is not configured.");
        if (Provider == "Smtp") { await smtp.SendAsync(Settings()!, message, cancellation); return; }
        var folder = Path.GetFullPath(configuration["Account:DevMailDirectory"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "DevMail"));
        var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot")).TrimEnd(Path.DirectorySeparatorChar);
        if (folder.Equals(web, StringComparison.OrdinalIgnoreCase) || folder.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("DevMail must remain outside wwwroot.");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, Guid.NewGuid().ToString("N") + ".html"), message.Html, cancellation);
    }
}

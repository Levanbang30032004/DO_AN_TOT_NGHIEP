using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task ErrorStates(TestApp app, Checks c)
    {
        using var guest = app.Client();
        var retired = await guest.GetAsync("/Account/RegisterStudent");
        c.That(retired.StatusCode == HttpStatusCode.Gone && Checks.Decode(await retired.Content.ReadAsStringAsync()).Contains("Admin"),
            "Retired student registration returns an explanatory 410, preserving Admin-issued accounts");
        c.That((await guest.GetAsync("/Account/AccessDenied")).StatusCode == HttpStatusCode.Forbidden,
            "Access-denied page preserves the actual 403 status");
        c.That(Checks.Denied(await guest.GetAsync("/unknown-usability-route")),
            "Fallback authorization continues to challenge unknown anonymous URLs");
        using var authorized = await c.Login("student");
        var unknown = await authorized.GetAsync("/unknown-usability-route");
        c.That(unknown.StatusCode == HttpStatusCode.NotFound && Checks.Decode(await unknown.Content.ReadAsStringAsync()).Contains("Về trang chủ"),
            "Unknown route returns a friendly 404 with recovery navigation");
        using var production = app.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        });
        var unavailable = await Checks.Post(client, "/Account/ForgotPassword", "/Account/ForgotPassword", new() { ["Email"] = "student@example.invalid" });
        c.That(unavailable.StatusCode == HttpStatusCode.ServiceUnavailable && Checks.Decode(await unavailable.Content.ReadAsStringAsync()).Contains("Dịch vụ email chưa được cấu hình"),
            "Actual Production password-recovery form returns explained 503 because delivery is unimplemented");
        c.That(!Directory.Exists(app.MailDirectory), "Production recovery creates no local message or reset token file");
    }
}

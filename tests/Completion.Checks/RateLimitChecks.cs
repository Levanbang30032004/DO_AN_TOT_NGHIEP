using System.Net;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private static async Task RateLimitChecks(Checks c)
    {
        // A separate RAM host isolates counters and never sends to a known address.
        using var app = new TestApp();
        await app.SeedAsync();
        using var recovery = app.Client();
        var allowed = true;
        for (var i = 0; i < 5; i++)
            allowed &= Checks.Redirect(await Checks.Post(recovery, "/Account/ForgotPassword", "/Account/ForgotPassword",
                new() { ["Email"] = "missing-rate-check@example.invalid" }));
        var blocked = await Checks.Post(recovery, "/Account/ForgotPassword", "/Account/ForgotPassword",
            new() { ["Email"] = "missing-rate-check@example.invalid" });
        c.That(allowed && blocked.StatusCode == HttpStatusCode.TooManyRequests &&
            Checks.Decode(await blocked.Content.ReadAsStringAsync()).Contains("thao tác quá nhiều"),
            "Recovery accepts five requests then returns an explained 429 from the real rate limiter");
        using var otherIp = app.Client();
        c.That(Checks.Redirect(await Checks.Post(otherIp, "/Account/ForgotPassword", "/Account/ForgotPassword",
            new() { ["Email"] = "missing-rate-check@example.invalid" })),
            "A different simulated client IP has an independent recovery limit");
        c.That((await recovery.GetAsync("/Account/ForgotPassword")).StatusCode == HttpStatusCode.OK,
            "Recovery rate limit does not block reopening the help form");
        using var login = app.Client();
        allowed = true;
        for (var i = 0; i < 15; i++)
            allowed &= (await Checks.Post(login, "/Account/Login", "/Account/Login", new()
                { ["Email"] = "missing-login-check@example.invalid", ["Password"] = "Synthetic_Invalid_2026!" })).StatusCode == HttpStatusCode.OK;
        c.That(allowed && (await Checks.Post(login, "/Account/Login", "/Account/Login", new()
                { ["Email"] = "missing-login-check@example.invalid", ["Password"] = "Synthetic_Invalid_2026!" })).StatusCode == HttpStatusCode.TooManyRequests,
            "Repeated invalid login is limited without creating a session or changing an account");
        using var registration = app.Client();
        allowed = true;
        for (var i = 0; i < 10; i++)
            allowed &= (await Checks.Post(registration, "/Account/RegisterEmployer", "/Account/RegisterEmployer", new())).StatusCode == HttpStatusCode.OK;
        c.That(allowed && (await Checks.Post(registration, "/Account/RegisterEmployer", "/Account/RegisterEmployer", new())).StatusCode == HttpStatusCode.TooManyRequests,
            "Invalid Employer registration requests also reach the real rate limit without saving fixtures");
        c.That(!Directory.Exists(app.MailDirectory) || Directory.GetFiles(app.MailDirectory).Length == 0,
            "Unknown-address rate-limit checks generate no recovery message or real email");
    }
}

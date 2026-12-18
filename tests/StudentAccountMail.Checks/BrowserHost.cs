using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StudentAccountMailChecks;

// Loopback-only bridge to the same TestServer and SQLite RAM fixture used by the console checks.
internal static class BrowserHost
{
    public static async Task RunAsync(WebApplicationFactory<global::Program> fixture, FakeSmtp smtp)
    {
        using var client = fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, HandleCookies = false
        });
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:5127");
        await using var host = builder.Build();
        host.Run(async context =>
        {
            if (context.Request.Path == "/__synthetic-mailbox")
            {
                context.Response.Headers.CacheControl = "no-store";
                var recipient = context.Request.Query["to"].ToString();
                var message = smtp.Accepted.LastOrDefault(m => string.IsNullOrEmpty(recipient) ||
                    string.Equals(m.Recipient, recipient, StringComparison.OrdinalIgnoreCase));
                context.Response.StatusCode = message is null ? StatusCodes.Status404NotFound : StatusCodes.Status200OK;
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.WriteAsync(message?.Html ?? "Chưa có thư thử nghiệm.");
                return;
            }
            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method),
                context.Request.Path + context.Request.QueryString);
            if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
                request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                if (header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
                if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                    request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers.Concat(response.Content.Headers))
                if (header.Key is not ("Transfer-Encoding" or "Connection"))
                    context.Response.Headers[header.Key] = header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });
        await host.StartAsync();
        Console.WriteLine("STUDENT_ACCOUNT_MAIL_BROWSER_READY " + host.Urls.Single());
        await host.WaitForShutdownAsync();
    }
}

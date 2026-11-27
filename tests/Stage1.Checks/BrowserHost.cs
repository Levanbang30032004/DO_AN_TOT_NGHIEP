using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Stage1Checks;

// Loopback-only browser bridge to the isolated TestServer; never hosts the production database.
internal static class BrowserHost
{
    public static async Task Run(TestApp app)
    {
        using var client = app.Client(cookies: false);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var proxy = builder.Build();
        proxy.Run(async context => {
            if (context.Request.Path == "/__checks/fixture.xlsx")
            {
                context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                await context.Response.Body.WriteAsync(Students.Workbook([
                    ["BROW_IMPORT", "Browser import", "browser-import@example.invalid", "TEST_B", "0900000040"],
                    ["BROW_DUP", "Duplicate browser 1", "browser-dupe1@example.invalid", "TEST_A", ""],
                    ["BROW_DUP", "Duplicate browser 2", "browser-dupe2@example.invalid", "TEST_A", ""],
                    ["BROW_BAD", "Unknown class browser", "browser-invalid@example.invalid", "UNKNOWN", ""]]));
                return;
            }
            if (context.Request.Path == "/__checks/advance" && context.Request.Method == "POST")
            {
                app.Clock.Advance(TimeSpan.FromMinutes(16));
                await context.Response.WriteAsJsonAsync(new { advancedMinutes = 16 }); return;
            }
            if (context.Request.Path == "/__checks/inspect-workbook" && context.Request.Method == "POST")
            {
                using var bytes = new MemoryStream(); await context.Request.Body.CopyToAsync(bytes);
                await context.Response.WriteAsJsonAsync(Students.Credentials(bytes.ToArray()).Select(row => new { row.Email, row.Password })); return;
            }
            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), context.Request.Path + context.Request.QueryString);
            if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
                request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                if (header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
                if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()) && request.Content is not null)
                    request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers.Concat(response.Content.Headers))
                if (!header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && !header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                    context.Response.Headers[header.Key] = header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body);
        });
        await proxy.StartAsync();
        Console.WriteLine("STAGE1_BROWSER_READY " + proxy.Urls.Single());
        try { await Console.In.ReadLineAsync(); }
        finally { await proxy.StopAsync(); }
    }
}

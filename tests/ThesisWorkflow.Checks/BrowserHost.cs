using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stage1Checks;

namespace ThesisWorkflowChecks;

// Manual review of the same RAM fixtures through a loopback-only TestServer bridge.
internal static class BrowserHost
{
    private static async Task AdvanceRegistrationAsync(TestApp app)
    {
        var end = await app.ReadAsync(db => db.ThesisRounds.MaxAsync(r => r.RegistrationEnd));
        var remaining = end.AddSeconds(1) - app.Clock.GetUtcNow().UtcDateTime;
        if (remaining > TimeSpan.Zero) app.Clock.Advance(remaining);
    }
    public static async Task Run(TestApp app)
    {
        await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? Task.FromResult(0) : throw new InvalidOperationException("RAM only."));
        using var client = app.Client(cookies: false); var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders(); builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 48 * 1024 * 1024);
        await using var proxy = builder.Build();
        proxy.Run(async context => {
            if (context.Request.Path == "/__checks" && context.Request.Method == "GET")
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.WriteAsync("<!doctype html><html lang='vi'><meta charset='utf-8'><title>Kiểm tra khóa luận trong RAM</title><h1>Phiên kiểm tra khóa luận trong RAM</h1><p>Dùng tài khoản fixture trong TestApp.cs và ThesisWorkflow.Checks/Program.cs. Dữ liệu được dọn khi dừng runner.</p><p><a href='/Account/Login'>Đăng nhập</a> · <a href='/Student/Thesis'>Sinh viên</a> · <a href='/Admin/ThesisWorkflow'>Điều phối</a> · <a href='/Lecturer/Thesis'>Giảng viên</a></p><form method='post' action='/__checks/advance-registration'><button>Chuyển clock RAM qua hạn đăng ký để kiểm tra chốt đề tài</button></form></html>");
                return;
            }
            if (context.Request.Path == "/__checks/advance-registration" && context.Request.Method == "POST")
            {
                await AdvanceRegistrationAsync(app);
                context.Response.Redirect("/__checks"); return;
            }
            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), context.Request.Path + context.Request.QueryString);
            if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding")) request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                if (header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
                if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()) && request.Content is not null)
                    request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers.Concat(response.Content.Headers))
                if (!header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && !header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                    context.Response.Headers[header.Key] = header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });
        await proxy.StartAsync(); Console.WriteLine("THESIS_WORKFLOW_BROWSER_READY " + proxy.Urls.Single());
        try { await Console.In.ReadLineAsync(); }
        finally { await proxy.StopAsync(); }
    }
}

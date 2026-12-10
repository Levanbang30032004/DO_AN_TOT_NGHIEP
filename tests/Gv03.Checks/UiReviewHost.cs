using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task UiReviewHost()
    {
        await UiReviewPrepare();await UiReviewVerify();var f=ProgressFixtureRead();using var app=new UiReviewFactory(AgreementConnection(),f.BusinessUtc);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        var privateDir=Path.GetFullPath("../../.qa/fixlab09");if(!Directory.Exists(privateDir))throw new InvalidOperationException("Start script must create protected handover directory");
        var logins=File.ReadAllText(Path.GetFullPath("../../.qa/fixlab08/logins.json"));using(var json=JsonDocument.Parse(logins)){using var scope=app.Services.CreateScope();var account=scope.ServiceProvider.GetRequiredService<AccountService>();foreach(var entry in json.RootElement.EnumerateArray()){var user=await account.FindByEmailAsync(entry.GetProperty("Email").GetString()!);if(account.Verify(user,entry.GetProperty("Password").GetString()!)!=Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success)throw new InvalidOperationException("Existing verified password required; never reset");}}
        await File.WriteAllTextAsync(Path.Combine(privateDir,"logins.json"),logins);
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-09",ReadOnly=true,MainWorkflowEnabled=false,BusinessUtc=f.BusinessUtc,Round=f.Round});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            if(context.Request.Method is not("GET" or "HEAD")&&!auth){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu giao diện chỉ đọc. Các dữ liệu và kết quả đã lưu được bảo toàn.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(UiFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(UiFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5127},StopFile=stop,ReadOnly=true,Main5107OwnedByTask=false,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB09_READY http://localhost:5127");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();}await UiReviewVerify();File.WriteAllText(Path.Combine(UiFolder,"host-stopped.json"),"{\"Stopped\":true,\"SqlAndPrivateFilesUnchanged\":true}");
    }
}

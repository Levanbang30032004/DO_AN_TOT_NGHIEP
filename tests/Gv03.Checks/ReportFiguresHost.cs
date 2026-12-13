using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReportFiguresHost()
    {
        var folder=Path.GetFullPath(".qa/test-results/report-figures-20261212");Directory.CreateDirectory(folder);
        var run=Guid.NewGuid().ToString("N");var f=ReleaseRead();var connection=AgreementConnection();
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        var beforeShared=await CaptureExistingAsync(connection);var beforeMain=await CaptureExistingAsync(main.Connection);var beforeFiles=ProgressFiles();
        using var app=new ReleaseTrialFactory(connection,f.BaseUtc.AddDays(4));
        using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        // Only read-model previews: they populate temporary cache, never confirm
        // SQL, save a workflow, alter quotas or append private journal events.
        var previewPaths=new[]{"/Admin/Supervision/Preview","/Admin/CourseEnrollments/Preview","/Admin/InternshipAllocation/Preview"};
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="REPORT-FIGURES",ReadOnly=true,TemporaryPreviewsAllowed=previewPaths,Database="DO_AN_STAGE1_TEST_STAGE3_20261128",BusinessUtc=f.BaseUtc.AddDays(4),MainActivated=false});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            if(context.Request.Method is not("GET" or "HEAD")&&!auth&&!(context.Request.Method=="POST"&&previewPaths.Contains(path))){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên chụp báo cáo chỉ đọc; xem trước không ghi SQL, không xác nhận hoặc thay đổi dữ liệu.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;
            foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(folder,run+".stop");await bridge.StartAsync();
        await File.WriteAllTextAsync(Path.Combine(folder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5127},StopFile=stop,ReadOnly=true,Main5107OwnedByTask=false,Run=run,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("REPORT_FIGURES_READY http://localhost:5127 · real MVC/SQL · read-only");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();}
        var afterShared=await CaptureExistingAsync(connection);var afterMain=await CaptureExistingAsync(main.Connection);var afterFiles=ProgressFiles();
        bool Same(PreservedTable[] before,PreservedTable[] after)=>before.Length==after.Length&&before.All(a=>after.Any(b=>a.Name==b.Name&&a.Digest==b.Digest&&a.KeyJson==b.KeyJson&&a.Columns==b.Columns));
        var preserved=Same(beforeShared,afterShared)&&Same(beforeMain,afterMain)&&beforeFiles.Count==afterFiles.Count&&beforeFiles.All(a=>afterFiles.TryGetValue(a.Key,out var hash)&&hash==a.Value);
        await File.WriteAllTextAsync(Path.Combine(folder,"preservation-"+run+".json"),JsonSerializer.Serialize(new{Run=run,SqlWrites=0,MainTables=beforeMain.Length,SharedTables=beforeShared.Length,PrivateFiles=beforeFiles.Count,AllDataAndPrivateFilesUnchanged=preserved,MainActivated=false,Stopped=true,CheckedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));
        if(!preserved)throw new InvalidOperationException("Report screenshot session changed SQL/private files; investigate before handover");
        Console.WriteLine("REPORT_FIGURES_STOPPED · exact main/shared SQL and private event/key/report hashes unchanged");
    }
}

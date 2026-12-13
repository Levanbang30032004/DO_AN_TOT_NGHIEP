using System.Net.WebSockets;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string RealtimeFolder=>Path.GetFullPath(".qa/test-results/recruitment-realtime-20261213");
    private const string RealtimeTitle="[TEST RECRUITMENT REALTIME 20261213] Kỹ sư phần mềm";
    private static async Task RecruitmentRealtimeHost()
    {
        Directory.CreateDirectory(RealtimeFolder);var f=RecruitmentFixtureRead();var sql=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(sql);
        var baseline=Path.Combine(RealtimeFolder,"shared-before.json");if(!File.Exists(baseline))await File.WriteAllTextAsync(baseline,JsonSerializer.Serialize(await CaptureExistingAsync(sql)));
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var mainBefore=await CaptureExistingAsync(main.Connection);var filesBefore=ProgressFiles();
        var now=await ReadRealtimeClock(sql,f.Round);
        using var app=new ReleaseTrialFactory(sql,now,true);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5127");await using var bridge=builder.Build();bridge.UseWebSockets();
        async Task<bool> JobAllowed(int id)=>await ReleaseDb(app,db=>db.InternshipPositions.AnyAsync(p=>p.PositionId==id&&p.InternshipRoundId==f.Round&&p.Title==RealtimeTitle));
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";
            if(path=="/_recruitment/status"){await context.Response.WriteAsJsonAsync(new{Stage="RECRUITMENT-REALTIME",Database="DO_AN_STAGE1_TEST_STAGE3_20261128",Round=f.Round,Title=RealtimeTitle,Now=now,MainActivated=false});return;}
            if(path=="/_recruitment/evidence"){
                var evidence=await ReleaseDb(app,async db=>{
                    var jobs=await db.InternshipPositions.AsNoTracking().Where(p=>p.InternshipRoundId==f.Round&&p.Title==RealtimeTitle).Select(p=>new{p.PositionId,p.Title,p.ApprovalStatus,p.Quota,p.Deadline}).ToArrayAsync();var ids=jobs.Select(p=>p.PositionId).ToArray();
                    var urls=ids.Select(id=>"/Student/Internships/Position/"+id).Concat(ids.Select(id=>"/Admin/InternshipRounds/Position/"+id)).Concat(ids.Select(id=>"/Employer/Internships/Position/"+id)).ToArray();
                    var notices=await db.Notifications.AsNoTracking().Where(n=>urls.Contains(n.TargetUrl!)).OrderBy(n=>n.NotificationId).Select(n=>new{n.NotificationId,n.RecipientUserId,n.Title,n.TargetUrl,n.CreatedAt,n.IsRead}).ToArrayAsync();
                    var applications=await db.InternshipApplications.AsNoTracking().Where(a=>ids.Contains(a.PositionId)).Select(a=>new{a.ApplicationId,a.StudentId,a.PositionId,a.Status,a.CvFileUrl,a.AppliedAt}).ToArrayAsync();
                    var seats=await InternshipCapacity.Seats(db).Where(s=>s.PositionId!=null&&ids.Contains(s.PositionId.Value)).CountAsync();return new{Jobs=jobs,Notices=notices,Applications=applications,Seats=seats};});
                await context.Response.WriteAsJsonAsync(evidence);return;
            }
            if(context.WebSockets.IsWebSocketRequest&&path=="/hubs/notifications"){
                var upstream=app.Server.CreateWebSocketClient();upstream.ConfigureRequest=request=>{
                    foreach(var header in context.Request.Headers)if(!header.Key.StartsWith("Sec-WebSocket",StringComparison.OrdinalIgnoreCase)&&header.Key is not("Connection" or "Upgrade" or "Host"))request.Headers[header.Key]=header.Value;
                    request.Host=context.Request.Host;
                };
                using var remote=await upstream.ConnectAsync(new Uri("ws://localhost:5127"+context.Request.Path+context.Request.QueryString),context.RequestAborted);
                using var local=await context.WebSockets.AcceptWebSocketAsync();using var cancellation=CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
                async Task Copy(WebSocket from,WebSocket to){var bytes=new byte[16384];try{while(from.State==WebSocketState.Open){var read=await from.ReceiveAsync(bytes.AsMemory(),cancellation.Token);if(read.MessageType==WebSocketMessageType.Close)break;await to.SendAsync(bytes.AsMemory(0,read.Count),read.MessageType,read.EndOfMessage,cancellation.Token);}}catch(Exception e)when(e is OperationCanceledException or WebSocketException){} }
                await Task.WhenAny(Copy(local,remote),Copy(remote,local));await cancellation.CancelAsync();local.Abort();remote.Abort();return;
            }
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/notifications",StringComparison.Ordinal);
            if(context.Request.Method is not("GET" or "HEAD")&&!auth){
                var allowed=false;
                if(context.Request.Method=="POST"&&path=="/Employer/Internships/Create"){
                    context.Request.EnableBuffering();var form=await context.Request.ReadFormAsync();allowed=form["RoundId"]==f.Round.ToString()&&form["Title"]==RealtimeTitle;context.Request.Body.Position=0;
                }else if(context.Request.Method=="POST"&&(path.StartsWith("/Admin/InternshipRounds/ReviewPosition/",StringComparison.Ordinal)||path.StartsWith("/Student/Internships/Apply/",StringComparison.Ordinal))&&int.TryParse(path.Split('/').Last(),out var id))allowed=await JobAllowed(id);
                if(!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên kiểm chỉ cho đăng/duyệt/ứng tuyển tin tổng hợp riêng; dữ liệu cũ và main được bảo vệ.");return;}
            }
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;
            foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var run=Guid.NewGuid().ToString("N");var stop=Path.Combine(RealtimeFolder,run+".stop");await bridge.StartAsync();
        await File.WriteAllTextAsync(Path.Combine(RealtimeFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Port=5127,StopFile=stop,Run=run,Now=now,MainOwned=false,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("RECRUITMENT_REALTIME_READY http://localhost:5127");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();}
        await VerifyExistingAsync(sql,JsonSerializer.Deserialize<PreservedTable[]>(await File.ReadAllTextAsync(baseline))!);
        var after=ProgressFiles();var privatePreserved=filesBefore.All(k=>after.TryGetValue(k.Key,out var value)&&value==k.Value);
        var mainAfter=await CaptureExistingAsync(main.Connection);var mainPreserved=mainBefore.Length==mainAfter.Length&&mainBefore.All(a=>mainAfter.Any(b=>a.Name==b.Name&&a.Digest==b.Digest&&a.KeyJson==b.KeyJson&&a.Columns==b.Columns));
        await File.WriteAllTextAsync(Path.Combine(RealtimeFolder,"preservation-"+run+".json"),JsonSerializer.Serialize(new{Stopped=true,PreexistingSharedPreserved=true,MainPreserved=mainPreserved,PrivatePreserved=privatePreserved,OriginalPrivateFiles=filesBefore.Count,NewFiles=after.Keys.Except(filesBefore.Keys).ToArray(),MainWritten=false},new JsonSerializerOptions{WriteIndented=true}));
        if(!privatePreserved||!mainPreserved)throw new InvalidOperationException("Historical data/file preservation changed; investigate before handover");
    }
    private static async Task<DateTimeOffset> ReadRealtimeClock(string connection,int round)
    {
        using var app=new ReleaseTrialFactory(connection,DateTimeOffset.UtcNow);
        var end=await ReleaseDb(app,db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==round).Select(r=>r.RegistrationEnd).SingleAsync());
        return new DateTimeOffset(DateTime.SpecifyKind(end,DateTimeKind.Utc)).AddDays(-2);
    }
}

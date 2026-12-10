using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReleaseHost()
    {
        await ReleaseVerify();var f=ReleaseRead();var now=f.BaseUtc.AddDays(4);
        using var readApp=new ReleaseTrialFactory(AgreementConnection(),now,false,true);
        using var writeApp=new ReleaseTrialFactory(AgreementConnection(),now,true,true);
        using var readClient=readApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        using var writeClient=writeApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        var privateRoot=Path.GetFullPath("../../.qa/fixlab10");
        if(!Directory.Exists(privateRoot))throw new InvalidOperationException("Launcher must prepare protected handover directory first");
        using(var scope=readApp.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();
            using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();
            var teacher=await db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.SupervisorLecturerId!.Value).SingleAsync();var logins=new List<object>();
            foreach(var actor in new[]{(f.Admin,"Admin"),(f.Student,"Student"),(teacher,"Lecturer"),(f.Employer,"Employer"),(f.Owner,"StudentWrite"),(f.Missing,"MissingStudent")}){
                var email=await db.Users.Where(u=>u.UserId==actor.Item1).Select(u=>u.Email).SingleAsync();var candidates=new List<string>();
                var fromBook=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString();if(fromBook!=null)candidates.Add(fromBook);
                foreach(var name in new[]{"fixlab08","fixlab09","fixlab07","fixlab04"}){var path=Path.GetFullPath("../../.qa/"+name+"/logins.json");if(!File.Exists(path))continue;using var json=JsonDocument.Parse(File.ReadAllText(path));foreach(var login in json.RootElement.EnumerateArray())if(login.GetProperty("Email").GetString()==email)candidates.Add(login.GetProperty("Password").GetString()!);}
                var user=await accounts.FindByEmailAsync(email);var password=candidates.Distinct().FirstOrDefault(p=>accounts.Verify(user,p)==PasswordVerificationResult.Success);
                if(password==null)throw new InvalidOperationException("Existing verified credentials missing; no reset permitted: "+actor.Item2);
                logins.Add(new{Role=actor.Item2,Email=email,Password=password});
            }
            await File.WriteAllTextAsync(Path.Combine(privateRoot,"logins.json"),JsonSerializer.Serialize(logins,new JsonSerializerOptions{WriteIndented=true}));
        }
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";var write=context.Request.Method is not("GET" or "HEAD");
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-10",MainWorkflowEnabled=false,BusinessUtc=now,Round=f.Round,ThesisRound=f.ThesisRound,Placement=f.Placement,WritePlacement=f.OwnerPlacement,Group=f.Group,ReadOnlyExcept="new diary/report on WritePlacement only"});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            var allowed=write&&context.Request.Method=="POST"&&(path==$"/Student/Internships/Diary/{f.OwnerPlacement}"||path==$"/Student/Internships/Report/{f.OwnerPlacement}");
            if(write&&!auth&&!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu chỉ cho lưu nhật ký và báo cáo mới trong phạm vi đã công bố. Các kết quả cũ, điểm, phân công và main được bảo vệ.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await (allowed?writeClient:readClient).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);
            context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(ReleaseFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();
        await File.WriteAllTextAsync(Path.Combine(ReleaseFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5127},StopFile=stop,Main5107OwnedByTask=false,StartedUtc=DateTimeOffset.UtcNow,WritePlacement=f.OwnerPlacement},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB10_READY http://localhost:5127");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();}await ReleaseVerify();File.WriteAllText(Path.Combine(ReleaseFolder,"host-stopped.json"),"{\"Stopped\":true,\"HistoricalDataPreserved\":true}");
    }
}

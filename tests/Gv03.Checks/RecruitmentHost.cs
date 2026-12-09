using System.Text.Json;
using System.Security.Claims;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Data.SqlClient;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task RecruitmentProtectCv()
    {
        var target=Path.Combine(RecruitmentFolder,"existing-protected.json");if(File.Exists(target))return;
        var connection=AgreementConnection();var snapshot=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(RecruitmentFolder,"existing-before.json")))!;
        await VerifyExistingAsync(connection,snapshot);var f=RecruitmentFixtureRead();var students=snapshot.Single(t=>t.Name=="Students");using var keys=JsonDocument.Parse(students.KeyJson);
        var rest=students with{KeyJson=JsonSerializer.Serialize(keys.RootElement.EnumerateArray().Where(k=>k.GetProperty("StudentId").GetInt32()!=f.Student).ToArray())};
        var own=students with{KeyJson=JsonSerializer.Serialize(new[]{new{StudentId=f.Student}}),Columns=string.Join(',',students.Columns.Split(',').Where(c=>c!="[DefaultCvUrl]"&&c!="[RowVersion]"))};
        using var sql=new SqlConnection(connection);await sql.OpenAsync();rest=rest with{Digest=await ExistingDigest(sql,rest)};own=own with{Digest=await ExistingDigest(sql,own)};
        File.WriteAllText(target,JsonSerializer.Serialize(snapshot.Where(t=>t.Name!="Students").Concat(new[]{rest,own})));File.WriteAllText(Path.Combine(RecruitmentFolder,"cv-update-scope.json"),JsonSerializer.Serialize(new{Student=f.Student,AllowedColumn="DefaultCvUrl",OtherFieldsProtected=true,OtherStudentsProtected=true,Source="Owner FIXLAB07 CV UI test"}));
    }
    private static async Task RecruitmentHost()
    {
        var f=RecruitmentFixtureRead();var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);await RecruitmentProtectCv();using var app=RecruitmentApp(connection,f.BusinessUtc);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});using var main=new MainLoginFactory(Directory.GetCurrentDirectory());using var mainApp=new AcceptanceFactory(main.Connection,false);var mainClient=new Lazy<HttpClient>(()=>mainApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        var privateDir=Path.GetFullPath("../../.qa/fixlab07");Directory.CreateDirectory(privateDir);var json=File.ReadAllText(Path.GetFullPath("../../.qa/fixlab06/logins.json"));
        using(var data=JsonDocument.Parse(json)){using var scope=app.Services.CreateScope();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();foreach(var actor in data.RootElement.EnumerateArray()){var user=await accounts.FindByEmailAsync(actor.GetProperty("Email").GetString()!);if(user==null||accounts.Verify(user,actor.GetProperty("Password").GetString()!)!=Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success)throw new InvalidOperationException("Existing verified credentials required; never reset an account");}}
        await File.WriteAllTextAsync(Path.Combine(privateDir,"logins.json"),json);
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";var trial=context.Connection.LocalPort==5127;
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-07",MainReadOnly=true,PreferenceAllocationEnabled=false,MainWorkflowEnabled=false,Round=f.Round});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);var write=context.Request.Method is not("GET" or "HEAD");
            if(write&&!auth){bool allowed=false;
                if(trial&&context.Request.Method=="POST"){
                    if(path=="/Employer/Internships/Create"){context.Request.EnableBuffering();var form=await context.Request.ReadFormAsync();allowed=form["RoundId"].ToString()==f.Round.ToString();context.Request.Body.Position=0;}
                    else if((path.StartsWith("/Employer/Internships/Edit/",StringComparison.Ordinal)||path.StartsWith("/Admin/InternshipRounds/ReviewPosition/",StringComparison.Ordinal)||path.StartsWith("/Student/Internships/Apply/",StringComparison.Ordinal))&&int.TryParse(path.Split('/').Last(),out var position)){
                        using var scope=app.Services.CreateScope();allowed=await scope.ServiceProvider.GetRequiredService<DoAnDbContext>().InternshipPositions.AnyAsync(p=>p.PositionId==position&&p.InternshipRoundId==f.Round);
                        if(allowed&&path.StartsWith("/Employer/Internships/Edit/",StringComparison.Ordinal)){context.Request.EnableBuffering();var form=await context.Request.ReadFormAsync();allowed=form["RoundId"].ToString()==f.Round.ToString();context.Request.Body.Position=0;}
                    }else if((path.StartsWith("/Employer/Internships/Decide/",StringComparison.Ordinal)||path.StartsWith("/Student/Internships/Decide/",StringComparison.Ordinal))&&int.TryParse(path.Split('/').Last(),out var application)){using var scope=app.Services.CreateScope();allowed=await scope.ServiceProvider.GetRequiredService<DoAnDbContext>().InternshipApplications.AnyAsync(a=>a.ApplicationId==application&&a.Position.InternshipRoundId==f.Round);}
                    else if(path=="/Student/Cv"){
                        var schemes=await app.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync();
                        foreach(var scheme in schemes.Where(s=>s.HandlerType==typeof(CookieAuthenticationHandler))){var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme.Name);var cookie=options.CookieManager.GetRequestCookie(context,options.Cookie.Name!);var ticket=cookie==null?null:options.TicketDataFormat.Unprotect(cookie);if(int.TryParse(ticket?.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,out var actor)&&actor==f.Student&&ticket!.Principal.IsInRole("Student"))allowed=true;}
                    }
                }
                if(!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu FIXLAB07 chỉ ghi tuyển dụng đợt mới được duyệt và CV của Student kiểm thử; main/đợt216 được bảo vệ.");return;}
            }
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await (trial?client:mainClient.Value).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(RecruitmentFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(RecruitmentFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5107,5127},StopFile=stop,Round=f.Round,MainReadOnly=true,RecruitmentRound=f.Round,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB07_READY http://localhost:5127/Admin/InternshipRounds/Positions?roundId="+f.Round);
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();if(mainClient.IsValueCreated)mainClient.Value.Dispose();}await VerifyExistingAsync(connection,JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(RecruitmentFolder,"existing-protected.json")))!);File.WriteAllText(Path.Combine(RecruitmentFolder,"host-stopped.json"),"{\"Stopped\":true,\"OriginalSqlRowsPreserved\":true}");
    }
}

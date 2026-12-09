using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task AllocationPreferenceHost()
    {
        var f=AllocationFixture();var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);using var app=AllocationApp(connection,f.AllocationUtc);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});using var main=new MainLoginFactory(Directory.GetCurrentDirectory());using var mainApp=new AcceptanceFactory(main.Connection,false);var mainClient=new Lazy<HttpClient>(()=>mainApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        using(var scope=app.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var allocation=scope.ServiceProvider.GetRequiredService<InternshipAllocationService>();if(!allocation.PreferenceReadiness.Enabled)throw new InvalidOperationException("Trial preference allocation not ready");
            var prepared=Path.Combine(AllocationPreferenceFolder,"browser-actors.json");List<(int Id,string Role)> actors;
            var reuse=false;if(File.Exists(prepared)){using var current=JsonDocument.Parse(File.ReadAllText(prepared));reuse=current.RootElement.TryGetProperty("Format",out var format)&&format.GetString()=="FIXLAB06.BrowserActors.v2";}
            if(reuse){using var data=JsonDocument.Parse(File.ReadAllText(prepared));actors=data.RootElement.GetProperty("Actors").EnumerateArray().Select(r=>(r.GetProperty("Id").GetInt32(),r.GetProperty("Role").GetString()!)).ToList();}
            else{
                var token=await allocation.PreviewAsync(new AllocationForm{RoundId=f.Round,Mode="Preferences",Reason="FIXLAB06 browser actor selection",Reference="Synthetic acceptance scope"},f.Admin);var plan=await allocation.PreviewAsync(token,f.Admin);var assigned=plan.Rows.Where(r=>r.Error==null).OrderBy(r=>r.Priority).ThenBy(r=>r.Code,StringComparer.Ordinal).ToArray();if(assigned.Length<2)throw new InvalidOperationException("Need at least two proposed students for acceptance/rejection UI checks");var accepted=assigned[0];var rejected=assigned.FirstOrDefault(r=>r.StudentId!=accepted.StudentId&&r.PositionId==accepted.PositionId)??assigned.Last(r=>r.PositionId!=accepted.PositionId);
                var acceptCompany=await db.InternshipPositions.Where(p=>p.PositionId==accepted.PositionId).Select(p=>p.CompanyId).SingleAsync();var rejectCompany=await db.InternshipPositions.Where(p=>p.PositionId==rejected.PositionId).Select(p=>p.CompanyId).SingleAsync();var employer=await db.Companies.Where(c=>c.CompanyId==acceptCompany).Select(c=>c.EmployerUserId!.Value).SingleAsync();var rejectEmployer=await db.Companies.Where(c=>c.CompanyId==rejectCompany).Select(c=>c.EmployerUserId!.Value).SingleAsync();var otherPosition=f.Positions.First(id=>id!=accepted.PositionId);var otherEmployer=await db.InternshipPositions.Where(p=>p.PositionId==otherPosition).Select(p=>p.Company.EmployerUserId!.Value).SingleAsync();
                actors=[(f.Admin,"Admin"),(accepted.StudentId,"Student"),(rejected.StudentId,"RejectedStudent"),(f.Missing[0],"MissingStudent"),(f.NoSupervisor,"NoSupervisorStudent"),(employer,"Employer"),(rejectEmployer,"RejectEmployer"),(otherEmployer,"OtherEmployer"),(accepted.SupervisorId!.Value,"Lecturer")];File.WriteAllText(prepared,JsonSerializer.Serialize(new{Format="FIXLAB06.BrowserActors.v2",Round=f.Round,AcceptedStudent=accepted.StudentId,AcceptedCode=accepted.Code,RejectedStudent=rejected.StudentId,RejectedCode=rejected.Code,AcceptedPosition=accepted.PositionId,RejectedPosition=rejected.PositionId,Proposed=assigned.Length,Actors=actors.Select(a=>new{a.Id,a.Role})},new JsonSerializerOptions{WriteIndented=true}));
            }
            var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();var credentials=new List<object>();using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();
            foreach(var actor in actors){var email=await db.Users.Where(u=>u.UserId==actor.Id).Select(u=>u.Email).SingleAsync();var candidates=new List<string>{Stage1Checks.TestApp.Password};var old=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString();if(old!=null)candidates.Add(old);
                var privateSource=Path.GetFullPath("../../.qa/fixlab05");foreach(var file in Directory.EnumerateFiles(privateSource,"*.xlsx")){using var handover=new XLWorkbook(file);foreach(var sheet in handover.Worksheets)foreach(var row in sheet.RowsUsed().Skip(1))if(row.Cell(2).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))candidates.Add(row.Cell(3).GetString());}
                foreach(var folder in new[]{"fixlab04","fixlab05","fixlab03-workflow-20261208"}){var file=Path.GetFullPath("../../.qa/"+folder+"/logins.json");if(!File.Exists(file))continue;using var saved=JsonDocument.Parse(File.ReadAllText(file));foreach(var item in saved.RootElement.EnumerateArray())if(item.TryGetProperty("Email",out var e)&&e.GetString()==email&&item.TryGetProperty("Password",out var pw)&&pw.GetString() is string p)candidates.Add(p);}
                var user=await accounts.FindByEmailAsync(email);var password=candidates.Distinct().FirstOrDefault(p=>accounts.Verify(user,p)==Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success);if(password==null)throw new InvalidOperationException("No existing verified password for "+actor.Role+"; account is not reset");credentials.Add(new{actor.Role,Email=email,Password=password});
            }
            await File.WriteAllTextAsync(Path.GetFullPath("../../.qa/fixlab06/logins.json"),JsonSerializer.Serialize(credentials,new JsonSerializerOptions{WriteIndented=true}));
        }
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";var trial=context.Connection.LocalPort==5127;
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-06",MainReadOnly=true,PreferenceAllocationEnabled=trial,MainWorkflowEnabled=false,Round=f.Round});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);var write=context.Request.Method is not("GET" or "HEAD");
            if(write&&!auth){bool allowed=false;
                if(trial&&context.Request.Method=="POST"){
                    if(path=="/Admin/InternshipAllocation/Preview"){context.Request.EnableBuffering();var form=await context.Request.ReadFormAsync();allowed=form["RoundId"].ToString()==f.Round.ToString()&&form["Mode"]=="Preferences";context.Request.Body.Position=0;}
                    else if(path.StartsWith("/Admin/InternshipAllocation/AdjustPreferences/",StringComparison.Ordinal)||path.StartsWith("/Admin/InternshipAllocation/Confirm/",StringComparison.Ordinal)){
                        if(Guid.TryParse(path.Split('/').Last(),out var token)){try{using var scope=app.Services.CreateScope();var preview=await scope.ServiceProvider.GetRequiredService<InternshipAllocationService>().PreviewAsync(token,f.Admin);allowed=preview.RoundId==f.Round&&preview.Mode=="Preferences";}catch(InternshipRuleException){}}
                    }else if(path.StartsWith("/Employer/Allocations/Decision/",StringComparison.Ordinal)&&int.TryParse(path.Split('/').Last(),out var id)){using var scope=app.Services.CreateScope();allowed=await scope.ServiceProvider.GetRequiredService<DoAnDbContext>().InternshipPlacements.AnyAsync(p=>p.PlacementId==id&&p.InternshipRoundId==f.Round&&p.PlacementSource=="School");}
                }
                if(!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu chỉ ghi phân bổ/tiếp nhận của đợt FIXLAB-06 đã được phê duyệt; main và các dữ liệu khác được bảo vệ.");return;}
            }
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await (trial?client:mainClient.Value).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(AllocationPreferenceFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(AllocationPreferenceFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5107,5127},StopFile=stop,Round=f.Round,MainReadOnly=true,PreferenceAllocationEnabled=true,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB06_READY http://localhost:5127/Admin/InternshipAllocation?workflow=Preferences&roundId="+f.Round);
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();if(mainClient.IsValueCreated)mainClient.Value.Dispose();}await VerifyExistingAsync(connection,JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(AllocationPreferenceFolder,"existing-before.json")))!);File.WriteAllText(Path.Combine(AllocationPreferenceFolder,"host-stopped.json"),"{\"Stopped\":true,\"OriginalSqlRowsPreserved\":true}");
    }
}

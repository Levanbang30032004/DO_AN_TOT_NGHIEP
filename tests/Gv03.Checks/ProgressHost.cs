using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ProgressHost()
    {
        var f=ProgressFixtureRead();var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);await ProgressVerify();
        using var app=ProgressApp(connection,f.BusinessUtc);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        var privateFolder=Path.GetFullPath("../../.qa/fixlab08");if(!Directory.Exists(privateFolder))throw new InvalidOperationException("Launcher must prepare protected handover folder first");
        using(var scope=app.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();
            using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();var logins=new List<object>();
            var internshipLecturer=await db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.SupervisorLecturerId!.Value).SingleAsync();
            var thesisLecturer=await db.ThesisGroups.Where(g=>g.GroupId==f.Group).Select(g=>g.SupervisorLecturerId!.Value).SingleAsync();
            foreach(var actor in new[]{(f.Admin,"Admin"),(f.Student,"Student"),(internshipLecturer,"Lecturer"),(thesisLecturer,"ThesisLecturer"),(f.Employer,"Employer"),(f.Leader,"ThesisLeader"),(f.MultiLeader,"TeamLeader"),(f.Member,"TeamMember"),(684,"IndividualStudent"),(f.OtherLecturer,"OtherLecturer"),(f.OtherEmployer,"OtherEmployer"),(976,"MissingStudent"),(await db.InternshipPlacements.Where(p=>p.PlacementId==f.Pending).Select(p=>p.StudentId).SingleAsync(),"PendingStudent")}){
                var email=await db.Users.Where(u=>u.UserId==actor.Item1).Select(u=>u.Email).SingleAsync();var passwords=new List<string>{Stage1Checks.TestApp.Password};var fromBook=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString();if(fromBook!=null)passwords.Add(fromBook);
                foreach(var stage in new[]{"fixlab07","fixlab06","fixlab05","fixlab04","fixlab03-workflow-20261208"}){var path=Path.GetFullPath("../../.qa/"+stage+"/logins.json");if(!File.Exists(path))continue;using var old=JsonDocument.Parse(File.ReadAllText(path));foreach(var a in old.RootElement.EnumerateArray())if(a.GetProperty("Email").GetString()==email)passwords.Add(a.GetProperty("Password").GetString()!);}
                var user=await accounts.FindByEmailAsync(email);var password=passwords.Distinct().FirstOrDefault(p=>accounts.Verify(user,p)==Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success);if(password==null)throw new InvalidOperationException("Existing verified synthetic credential unavailable; no reset permitted: "+actor.Item2);
                logins.Add(new{Role=actor.Item2,Email=email,Password=password});
            }
            await File.WriteAllTextAsync(Path.Combine(privateFolder,"logins.json"),JsonSerializer.Serialize(logins,new JsonSerializerOptions{WriteIndented=true}));
        }
        var baseline=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(ProgressFolder,"existing-before.json")))!;
        bool Original(string table,string key,int id){using var keys=JsonDocument.Parse(baseline.Single(t=>t.Name==table).KeyJson);return keys.RootElement.EnumerateArray().Any(x=>x.GetProperty(key).GetInt32()==id);}
        // Main5107 may belong to the owner. This task owns5127 only.
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            var path=context.Request.Path.Value??"/";var trial=context.Connection.LocalPort==5127;
            if(path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-08",MainReadOnly=true,MainWorkflowEnabled=false,Round=f.Round,Group=f.Group,MultiGroup=f.MultiGroup,BusinessUtc=f.BusinessUtc});return;}
            var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);var write=context.Request.Method is not("GET" or "HEAD");
            if(write&&!auth){bool allowed=false;
                if(trial&&context.Request.Method=="POST"){
                    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
                    var match=Regex.Match(path,@"\A/Student/Internships/(Diary|Report)/([1-9][0-9]*)\z");if(match.Success)allowed=int.Parse(match.Groups[2].Value)==f.Placement;
                    match=Regex.Match(path,@"\A/(Student/Internships/EditDiary|Employer/Internships/ReviewDiary|Lecturer/Internships/ReviewDiary)/([1-9][0-9]*)\z");if(match.Success){var id=int.Parse(match.Groups[2].Value);allowed=!Original("InternshipDiaries","DiaryId",id)&&await db.InternshipDiaries.AnyAsync(d=>d.DiaryId==id&&d.PlacementId==f.Placement);}
                    match=Regex.Match(path,@"\A/(Employer|Lecturer)/Internships/ReviewReport/([1-9][0-9]*)\z");if(match.Success){var id=int.Parse(match.Groups[2].Value);allowed=!Original("InternshipReports","ReportId",id)&&await db.InternshipReports.AnyAsync(r=>r.ReportId==id&&r.PlacementId==f.Placement);}
                    if(path==$"/Student/Thesis/Reports/{f.Group}")allowed=true;
                    match=Regex.Match(path,@"\A/Lecturer/Thesis/Reports/([1-9][0-9]*)/Feedback/([1-9][0-9]*)\z");if(match.Success){var id=int.Parse(match.Groups[2].Value);allowed=int.Parse(match.Groups[1].Value)==f.Group&&!Original("ThesisSubmissions","SubmissionId",id)&&await db.ThesisSubmissions.AnyAsync(s=>s.SubmissionId==id&&s.GroupId==f.Group);}
                    if(path==$"/Lecturer/Progress/Thesis/{f.Group}/Appraise"||path==$"/Lecturer/Progress/Thesis/{f.Group}/Revoke")allowed=true;
                }
                if(!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên FIXLAB08 chỉ ghi nhật ký/báo cáo mới của sinh viên kiểm thử và nhóm kiểm thử đã công bố; dữ liệu cũ và main chỉ đọc.");return;}
            }
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(ProgressFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(ProgressFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5127},StopFile=stop,Round=f.Round,Group=f.Group,MainReadOnly=true,Main5107OwnedByTask=false,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB08_READY http://localhost:5127/Admin/Progress?Module=Internship&RoundId="+f.Round);
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();}
        await ProgressVerify();File.WriteAllText(Path.Combine(ProgressFolder,"host-stopped.json"),"{\"Stopped\":true,\"OriginalSqlRowsPreserved\":true}");
    }
}

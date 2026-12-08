using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task AgreementHost()
    {
        var fixture=ReadAgreementFixture();var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);using var app=AgreementApp(connection,fixture.BusinessUtc);
        using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        using var mainApp=new AcceptanceFactory(main.Connection,false);var mainClient=new Lazy<HttpClient>(()=>mainApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        using(var scope=app.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();var logins=new List<object>();
            foreach(var item in new[]{(fixture.Admin,"Admin"),(fixture.Lecturer,"Lecturer"),(fixture.OtherLecturer,"OtherLecturer"),(fixture.Student,"Student"),(fixture.MissingStudent,"MissingStudent")}){
                var email=await db.Users.Where(u=>u.UserId==item.Item1).Select(u=>u.Email).SingleAsync();var password=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString()??Stage1Checks.TestApp.Password;var user=await accounts.FindByEmailAsync(email);
                if(accounts.Verify(user,password)!=Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success)throw new InvalidOperationException("Existing synthetic password differs; never reset it");logins.Add(new{Role=item.Item2,Email=email,Password=password});
            }
            var privateFolder=Path.GetFullPath("../../.qa/fixlab04");Directory.CreateDirectory(privateFolder);await File.WriteAllTextAsync(Path.Combine(privateFolder,"logins.json"),JsonSerializer.Serialize(logins,new JsonSerializerOptions{WriteIndented=true}));
        }
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            if(context.Request.Path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-04",MainReadOnly=true,MainWorkflowEnabled=false,SharedRound=fixture.Round,BusinessUtc=fixture.BusinessUtc});return;}
            var path=context.Request.Path.Value??"/";var safe=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            var shared=context.Connection.LocalPort==5127;var allowed=false;
            if(shared&&!HttpMethods.IsGet(context.Request.Method)&&!HttpMethods.IsHead(context.Request.Method)&&!safe){
                int? groupId=null;var match=System.Text.RegularExpressions.Regex.Match(path,@"\A/(Admin|Student|Lecturer)/ThesisAgreement/Group/([1-9][0-9]*)/(Record|Review|Finalize)\z");
                if(match.Success)groupId=int.Parse(match.Groups[2].Value);
                else{match=System.Text.RegularExpressions.Regex.Match(path,@"\A/Student/Thesis/Reports/([1-9][0-9]*)\z");if(match.Success)groupId=int.Parse(match.Groups[1].Value);}
                if(groupId!=null){using var scope=app.Services.CreateScope();allowed=await scope.ServiceProvider.GetRequiredService<DoAnDbContext>().ThesisGroups.AnyAsync(g=>g.GroupId==groupId&&(g.ThesisRoundId==fixture.Round||fixture.OwnerRound!=null&&g.ThesisRoundId==fixture.OwnerRound));}
                if(path=="/Student/ThesisGroups/Create"&&context.Request.HasFormContentType){context.Request.EnableBuffering();var form=await context.Request.ReadFormAsync();allowed=form["RoundId"]==fixture.Round.ToString()||fixture.OwnerRound!=null&&form["RoundId"]==fixture.OwnerRound.ToString();context.Request.Body.Position=0;}
                if(path=="/Admin/ThesisRounds/SetStatus/"+fixture.Round||fixture.OwnerRound!=null&&path=="/Admin/ThesisRounds/SetStatus/"+fixture.OwnerRound)allowed=true;
            }
            if(!HttpMethods.IsGet(context.Request.Method)&&!HttpMethods.IsHead(context.Request.Method)&&!safe&&!allowed){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu chỉ ghi nghiệp vụ FIXLAB-04 trong đúng đợt tổng hợp đã duyệt. Main và các đợt cũ được bảo vệ.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            using var response=await (shared?client:mainClient.Value).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;
            foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(AgreementFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(AgreementFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5107,5127},StopFile=stop,MainWorkflowEnabled=false,Round=fixture.Round,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("FIXLAB04_READY http://localhost:5127/Student/ThesisAgreement");try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();if(mainClient.IsValueCreated)mainClient.Value.Dispose();}
    }
    private static Task AgreementAdvance()
    {
        var fixture=ReadAgreementFixture();if(File.Exists(Path.Combine(AgreementFolder,"advanced.json")))throw new InvalidOperationException("Already advanced; do not repeat");
        SaveAgreementFixture(fixture with{BusinessUtc=fixture.BusinessUtc.AddDays(3)});File.WriteAllText(Path.Combine(AgreementFolder,"advanced.json"),"{\"TestClockOnly\":true,\"SystemClockChanged\":false}");return Task.CompletedTask;
    }
    private static async Task AgreementVerify()
    {
        var fixture=ReadAgreementFixture();using var app=AgreementApp(AgreementConnection(),fixture.BusinessUtc);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        using var browser=JsonDocument.Parse(File.ReadAllText(Path.Combine(AgreementFolder,"browser-group.json")));var groupId=browser.RootElement.GetProperty("Group").GetInt32();var service=scope.ServiceProvider.GetRequiredService<ThesisAgreementService>();var page=await service.DetailsAsync(groupId,new(fixture.Admin,"Admin"));
        if(!page.Official||page.SupervisorId!=fixture.Lecturer||await db.ThesisRegistrations.CountAsync(r=>r.GroupId==groupId)!=1||await db.ThesisRegistrations.CountAsync(r=>r.GroupId==groupId&&r.Status=="Approved")!=1)throw new InvalidOperationException("SQL official topic/teacher/registration mismatch");
        var enrolled=await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId==fixture.Round).ToArrayAsync();if(enrolled.Count(e=>e.SupervisorLecturerId!=null)!=24||enrolled.Count(e=>e.SupervisorLecturerId==null)!=3)throw new InvalidOperationException("Official guidance changed");
        var submission=await db.ThesisSubmissions.AsNoTracking().Where(s=>s.GroupId==groupId).SingleAsync();var reports=scope.ServiceProvider.GetRequiredService<ThesisReportService>();var file=await reports.DownloadAsync(submission.SubmissionId,false,new(fixture.Student,"Student"));await file.Stream.DisposeAsync();
        await VerifyExistingAsync(AgreementConnection(),JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(AgreementFolder,"existing-before.json")))!);
        File.WriteAllText(Path.Combine(AgreementFolder,"sql-after.json"),JsonSerializer.Serialize(new{Round=fixture.Round,Group=groupId,Topic=page.TopicId,Official=true,SupervisorPreserved=true,RegistrationCount=1,Assigned=24,MissingGpaUnassigned=3,Submission=submission.SubmissionId,ReportDownload=true,MainWrites=0,SchemaChanged=false},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB04 SQL: topic official; teacher preserved; one registration; actual report and private download persist");
    }
    private static async Task AgreementMainReadOnly()
    {
        using var app=new MainLoginFactory(Directory.GetCurrentDirectory());await Stage3SchemaVerifier.VerifyAsync(app.Connection);var snapshot=await CaptureExistingAsync(app.Connection);
        var safe=snapshot.Select(t=>new{Name=t.Name,t.Digest,Rows=JsonDocument.Parse(t.KeyJson).RootElement.GetArrayLength()}).ToArray();
        var json=JsonSerializer.Serialize(safe,new JsonSerializerOptions{WriteIndented=true});
        if(json!=File.ReadAllText(".qa/test-results/fixlab03/main-before.json"))throw new InvalidOperationException("Main differs from the existing owner baseline; reconcile without writing");
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var enrolled=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==5&&e.RegistrationStatus=="Enrolled").ToArrayAsync();
        if(enrolled.Count(e=>e.SupervisorLecturerId!=null)!=318||enrolled.Count(e=>e.SupervisorLecturerId==null)!=3||enrolled.Count(e=>e.AssignmentSource=="School")!=158||enrolled.Count(e=>e.AssignmentSource=="Auto")!=160||await db.ThesisRounds.Where(r=>r.ThesisRoundId==2).Select(r=>r.Status).SingleAsync()!="Draft")throw new InvalidOperationException("Main official guidance changed");
        File.WriteAllText(Path.Combine(AgreementFolder,"main-read-only.json"),JsonSerializer.Serialize(new{Tables=safe.Length,BusinessTables=safe.Count(t=>t.Name!="sysdiagrams"),Official=318,MissingGpaUnassigned=3,Thesis2="Draft",AllDigestsMatch=true,DatabaseWrites=0}));Console.WriteLine("PASS FIXLAB04 main SELECT-only: all 41 table digests match; 40 business tables, 318 official, 3 missing GPA, thesis #2 Draft");
    }
}

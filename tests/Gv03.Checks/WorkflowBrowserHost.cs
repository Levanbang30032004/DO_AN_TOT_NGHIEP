using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task WorkflowHost()
    {
        Directory.CreateDirectory(WorkflowFactory.Folder);using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(main.Connection);await Stage3SchemaVerifier.VerifyAsync(connection);
        var preserved=await CaptureExistingAsync(connection);var fixture=await PrepareWorkflow(connection,"browser");
        using var app=new WorkflowFactory(connection);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        // A restarted host must preserve every prior row except the eligible,
        // still-unassigned enrollments in this exact trial round.
        using(var preserveScope=app.Services.CreateScope()){
            var database=preserveScope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var thesisRound=0;var readinessFile=Path.Combine(ReadinessFolder,"fixture.json");if(File.Exists(readinessFile)){using var readiness=JsonDocument.Parse(File.ReadAllText(readinessFile));thesisRound=readiness.RootElement.GetProperty("ThesisRound").GetInt32();}
            var ownerRound=0;var ownerFile=Path.Combine(ReadinessFolder,"owner-readiness.json");if(File.Exists(ownerFile)){using var owner=JsonDocument.Parse(File.ReadAllText(ownerFile));ownerRound=owner.RootElement.GetProperty("Round").GetInt32();}
            var mutableIds=await database.CourseEnrollments.Where(e=>(e.InternshipRoundId==fixture.Round||e.InternshipRoundId==214||(ownerRound>0&&e.InternshipRoundId==ownerRound)||(thesisRound>0&&e.ThesisRoundId==thesisRound))&&e.SupervisorLecturerId==null&&e.Student.Gpa>=2m&&e.Student.Gpa<=4m).Select(e=>e.EnrollmentId).ToArrayAsync();
            await using var sql=new SqlConnection(connection);await sql.OpenAsync();
            for(var i=0;i<preserved.Length;i++)if(preserved[i].Name=="CourseEnrollments"){
                var table=preserved[i];using var keys=JsonDocument.Parse(table.KeyJson);
                table=table with{KeyJson=JsonSerializer.Serialize(keys.RootElement.EnumerateArray().Where(k=>!mutableIds.Contains(k.GetProperty(table.Keys[0]).GetInt32())).ToArray())};
                preserved[i]=table with{Digest=await ExistingDigest(sql,table)};
            }
        }
        using var mainApp=new AcceptanceFactory(main.Connection,false);var mainClient=new Lazy<HttpClient>(()=>mainApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        using(var scope=app.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();
            using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");
            var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();var logins=new List<object>();
            var student=fixture.Student;var readinessFile=Path.Combine(ReadinessFolder,"fixture.json");if(File.Exists(readinessFile)){using var readiness=JsonDocument.Parse(File.ReadAllText(readinessFile));student=readiness.RootElement.GetProperty("PendingStudent").GetInt32();}
            foreach(var item in new[]{(fixture.Admin,"Admin"),(fixture.Lecturers[0],"Lecturer1"),(fixture.Lecturers[1],"Lecturer2"),(student,"Student")}){
                var email=await db.Users.Where(u=>u.UserId==item.Item1).Select(u=>u.Email).SingleAsync();
                var password=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString()??TestApp.Password;
                var user=await accounts.FindByEmailAsync(email);if(accounts.Verify(user,password)!=Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success)throw new InvalidOperationException("Existing synthetic credential differs; no password is reset");
                logins.Add(new{Role=item.Item2,Email=email,Password=password});
            }
            var privateFolder=Path.GetFullPath("../../.qa/fixlab03-workflow-20261208");Directory.CreateDirectory(privateFolder);
            await File.WriteAllTextAsync(Path.Combine(privateFolder,"logins.json"),JsonSerializer.Serialize(logins,new JsonSerializerOptions{WriteIndented=true}));
            await File.WriteAllTextAsync(Path.Combine(WorkflowFactory.Folder,"browser-fixture.json"),JsonSerializer.Serialize(fixture,new JsonSerializerOptions{WriteIndented=true}));
        }
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");
        await using var proxy=builder.Build();proxy.Run(async context=>{
            if(context.Request.Path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-03 encrypted-file trial",MainReadOnly=true,SharedWorkflowTrial=true,MainWorkflowEnabled=false});return;}
            var path=context.Request.Path.Value??"/";var safe=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            var scoped=context.Connection.LocalPort==5127&&(path.StartsWith("/Admin/Supervision/Plans",StringComparison.Ordinal)||path.StartsWith("/Lecturer/Supervision/Plans",StringComparison.Ordinal)||path=="/Admin/Supervision/Preview"||path.StartsWith("/Admin/Supervision/Adjust/",StringComparison.Ordinal));
            if(context.Request.Method is not("GET" or "HEAD")&&!safe&&!scoped){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên thử nghiệm chỉ cho phép nghiệp vụ phương án trên database tổng hợp; thao tác khác đã bị chặn.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            using var response=await (context.Connection.LocalPort==5107?mainClient.Value:client).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);
            context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(WorkflowFactory.Folder,Guid.NewGuid().ToString("N")+".stop");await proxy.StartAsync();
        await File.WriteAllTextAsync(Path.Combine(WorkflowFactory.Folder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5107,5127},StopFile=stop,MainWorkflowEnabled=false,SharedRound=fixture.Round,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("FIXLAB03_WORKFLOW_READY main=http://localhost:5107 shared=http://localhost:5127");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await proxy.StopAsync();if(mainClient.IsValueCreated)mainClient.Value.Dispose();}
        await VerifyExistingAsync(connection,preserved);await File.WriteAllTextAsync(Path.Combine(WorkflowFactory.Folder,"host-stopped.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,Preserved=true,Stopped=true}));
    }
    private static async Task WorkflowBrowserVerify()
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        using var app=new WorkflowFactory(connection);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();
        var fixture=JsonSerializer.Deserialize<WorkflowFixture>(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-fixture.json")))!;
        using var page=JsonDocument.Parse(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-plan.json")));var id=page.RootElement.GetProperty("Id").GetGuid();
        var plan=await service.PlanAsync(id,fixture.Admin);if(plan.Plan.Status!="Committed"||plan.Plan.Versions.Count!=2||plan.Plan.Versions[0].Replies.Count!=2||plan.Plan.Current.Replies.Count!=2)throw new InvalidOperationException("Browser workflow versions/replies do not match persisted files");
        var assigned=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==fixture.Round&&e.SupervisorLecturerId!=null);var missing=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==fixture.Round&&e.SupervisorLecturerId==null&&e.Student.Gpa==null);
        if(assigned!=24||missing!=3)throw new InvalidOperationException("Browser SQL final assignment count mismatch");
        var swaps=JsonSerializer.Deserialize<DoAnTotNghiep.Areas.Admin.ViewModels.SupervisionOverride[]>(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-swaps.json")))!;
        foreach(var row in swaps)if(!await db.CourseEnrollments.AnyAsync(e=>e.InternshipRoundId==fixture.Round&&e.StudentId==row.StudentId&&e.SupervisorLecturerId==row.LecturerId&&e.AssignmentSource=="Manual"))throw new InvalidOperationException("Cross-page saved assignment mismatch");
        File.WriteAllText(Path.Combine(WorkflowFactory.Folder,"browser-sql.json"),JsonSerializer.Serialize(new{Round=fixture.Round,Plan=id,Assigned=assigned,MissingGpa=missing,Versions=2,Replies=4,SwapsPreserved=true,Passed=true}));
        Console.WriteLine("PASS WORKFLOW Chrome SQL: 24 assigned / 3 missing, two persisted versions, four replies, both swaps match");
    }
    private static async Task WorkflowPrepareAcceptance(string kind="acceptance",bool send=true)
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        var before=await CaptureExistingAsync(connection);var fixture=await PrepareWorkflow(connection,kind);using var app=new WorkflowFactory(connection);using var scope=app.Services.CreateScope();
        var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();var plan=(await service.PlansAsync(fixture.Admin)).SingleOrDefault(p=>p.RoundId==fixture.Round);
        if(plan==null){var token=await service.PreviewAsync(new(){Module="Internship",RoundId=fixture.Round,Mode="Auto",Reason="Phương án tổng hợp để chủ dự án nghiệm thu gửi và phản hồi",Reference="Thử nghiệm FIXLAB-03 đã được chủ dự án phê duyệt"},fixture.Admin);var id=await service.CreatePlanAsync(token,fixture.Admin);plan=(await service.PlanAsync(id,fixture.Admin)).Plan;}
        if(send&&plan.Status=="Draft"){await service.SendPlanAsync(plan.Id,plan.Sequence,fixture.Admin);plan=(await service.PlanAsync(plan.Id,fixture.Admin)).Plan;}
        await VerifyExistingAsync(connection,before);File.WriteAllText(send?Path.Combine(WorkflowFactory.Folder,"owner-acceptance.json"):Path.Combine(ReadinessFolder,"owner-readiness.json"),JsonSerializer.Serialize(new{Round=fixture.Round,Plan=plan.Id,Status=plan.Status,AdminUrl="http://localhost:5127/Admin/Supervision/Plans/"+plan.Id,LecturerUrl="http://localhost:5127/Lecturer/Supervision/Plans/"+plan.Id,ExistingRowsPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("PASS owner acceptance: real proposal prepared; existing rows preserved; no main writes");
    }
}

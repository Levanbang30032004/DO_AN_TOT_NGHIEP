using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Stage1Checks;

namespace Gv03Checks;

// Acceptance tools only: current UI/Excel refinements, GPA-01 unchanged.
internal static class Fixlab02Acceptance
{
    public const string Commit="455ba50e14ab43bee72b81189e307e37b9bd96fc";
    public const string Revision="FIXLAB02-R2-20261206";
    public static string Folder=>Path.GetFullPath(".qa/test-results/fixlab02-refinement-20261206");
    public static async Task Run()
    {
        Directory.CreateDirectory(Folder);
        using var configuration=new MainLoginFactory(Directory.GetCurrentDirectory());
        var main=configuration.Connection;
        var shared=new SqlConnectionStringBuilder(main){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(main);await Stage3SchemaVerifier.VerifyAsync(shared);
        using var mainFactory=new AcceptanceFactory(main,false);
        using var sharedFactory=new AcceptanceFactory(shared,true);
        // Keep main protected, but initialize its MVC host only when an owner
        // actually requests a main page. Shared desktop checks need one host.
        var mainClient=new Lazy<HttpClient>(()=>mainFactory.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        using var sharedClient=sharedFactory.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
        using(var scope=sharedFactory.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();
            var emails=await db.Users.Where(u=>u.IsActive&&u.Email.StartsWith("GV3")&&u.Email.EndsWith("admin@example.invalid")&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin"))
                .OrderBy(u=>u.UserId).Select(u=>u.Email).ToArrayAsync();
            string? login=null;
            foreach(var email in emails){var user=await accounts.FindByEmailAsync(email);if(user!=null&&accounts.Verify(user,TestApp.Password)==Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success){login=email;break;}}
            if(login==null)throw new InvalidOperationException("No existing synthetic Admin with matching current test credential; no password is changed.");
            if(await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==209)!=103||await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==209&&e.SupervisorLecturerId!=null)!=100)
                throw new InvalidOperationException("Existing FIXLAB-02 fixture differs; do not reset or reconstruct it.");
            var privateFolder=Path.GetFullPath("../../.qa/fixlab02-acceptance-20261206");Directory.CreateDirectory(privateFolder);
            await File.WriteAllTextAsync(Path.Combine(privateFolder,"shared-login.txt"),
                $"Chỉ dùng DB tổng hợp tại http://localhost:5127/Account/Login\nEmail: {login}\nMật khẩu thử đã có: {TestApp.Password}\nKhông phải tài khoản main; không tạo/reset tài khoản.\n",Encoding.UTF8);
            await File.WriteAllTextAsync(Path.Combine(Folder,"browser-input.json"),JsonSerializer.Serialize(new{SharedEmail=login,SharedRound=209,MainRound=5}));
        }
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=Directory.GetCurrentDirectory(),EnvironmentName="Development"});
        builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");
        await using var proxy=builder.Build();
        proxy.Run(async context=>{
            if(context.Request.Path=="/_acceptance/status"){
                await context.Response.WriteAsJsonAsync(new{BaseCommit=Commit,SourceRevision=Revision,WorkingTreeIncludesRefinements=true,ReadOnly=true,PendingOwnerAcceptance=true,Main="http://localhost:5107",Shared="http://localhost:5127"});return;
            }
            var path=context.Request.Path.Value??"/";
            var cookieOnly=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole";
            var preview=path=="/Admin/Supervision/Preview";
            var inspect=context.Connection.LocalPort==5127&&path=="/Acceptance/Fixlab02/InspectPayload";
            var hub=path.StartsWith("/hubs/",StringComparison.OrdinalIgnoreCase);
            if(context.Request.Method is not ("GET" or "HEAD")&&!cookieOnly&&!preview&&!hub&&!inspect){
                context.Response.StatusCode=409;context.Response.ContentType="text/plain; charset=utf-8";
                await context.Response.WriteAsync("Phiên nghiệm thu chỉ đọc: thao tác lưu/chốt/điều chỉnh dữ liệu đang bị chặn. Không có dữ liệu được thay đổi. Quay lại trang phân công để tiếp tục xem trước.");return;
            }
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
            if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){
                if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;
                if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());
            }
            var client=context.Connection.LocalPort==5107?mainClient.Value:sharedClient;
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);
            context.Response.StatusCode=(int)response.StatusCode;context.Response.Headers["X-Fixlab-Acceptance"]="ReadOnly; owner-confirmation-pending";
            foreach(var header in response.Headers.Concat(response.Content.Headers))
                if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var run=Guid.NewGuid().ToString("N");var stop=Path.Combine(Folder,run+".stop");var manifest=Path.Combine(Folder,"host-manifest.json");
        await proxy.StartAsync();
        await File.WriteAllTextAsync(manifest,JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,BaseCommit=Commit,SourceRevision=Revision,ReadOnly=true,StartedUtc=DateTimeOffset.UtcNow,Main="http://localhost:5107",Shared="http://localhost:5127",StopFile=stop,KeptRunningForOwner=true,Stopped=false},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("FIXLAB02_ACCEPTANCE_READY main=http://localhost:5107 shared=http://localhost:5127 readOnly=true");
        try{while(!File.Exists(stop))await Task.Delay(1000);}
        finally{await proxy.StopAsync();await File.WriteAllTextAsync(Path.Combine(Folder,"host-stopped-"+run+".json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,StoppedUtc=DateTimeOffset.UtcNow,Stopped=true}));}
    }
}

internal sealed class AcceptanceFactory(string connection,bool shared):WebApplicationFactory<global::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development").UseContentRoot(Directory.GetCurrentDirectory());
        var settings=new Dictionary<string,string?>{["ConnectionStrings:DefaultConnection"]=connection,["Stage3:Enabled"]="true",["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail"};
        if(shared){settings["Supervision:DraftDirectory"]=Path.Combine(Fixlab02Acceptance.Folder,"unused-private-source");settings["Account:DataProtectionKeyDirectory"]=null;}
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(settings));builder.ConfigureLogging(l=>{l.ClearProviders();l.AddProvider(new FixlabSqlFailureLogger());});
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.RemoveAll<Stage3SchemaState>();services.AddSingleton(new Stage3SchemaState(true));
            services.RemoveAll<TimeProvider>();services.AddSingleton(TimeProvider.System);
            services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(connection).AddInterceptors(new MainReadOnlySql()));
            if(shared){
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
                services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme,o=>{o.Cookie.Name="DoAn.Fixlab02Acceptance.Session";o.TimeProvider=TimeProvider.System;});
                services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o=>o.Cookie.Name="DoAn.Fixlab02Acceptance.Antiforgery");
                // Acceptance sites expose production MVC endpoints only.
            }
        });
    }
}

[Authorize(Roles=AppRoles.Admin),Route("Acceptance/Fixlab02")]
public sealed class Fixlab02AcceptanceController:Controller
{
    [HttpGet("Simulation")]
    public async Task<IActionResult> Simulation(string scenario="100",bool editor=false)
    {
        var model=Sample(scenario,editor);ViewData.Model=model;
        RouteData.Values["area"]="Admin";RouteData.Values["controller"]="Supervision";
        var engine=HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
        var result=engine.GetView(null,"/Areas/Admin/Views/Supervision/Review.cshtml",true);
        if(!result.Success)throw new InvalidOperationException("Compiled production Review view unavailable.");
        using var output=new StringWriter(CultureInfo.InvariantCulture);
        await result.View.RenderAsync(new ViewContext(ControllerContext,result.View,ViewData,TempData,output,new HtmlHelperOptions()));
        var html=output.ToString();
        var banner="""
            <section class="supervision-context" aria-label="Mẫu nghiệm thu trong bộ nhớ"><div><strong>MẪU TỔNG HỢP TRONG BỘ NHỚ · KHÔNG PHẢI PHÂN CÔNG DATABASE</strong><p>Dùng GPA-01 không đổi và giao diện FIXLAB02-R2. Tính lại mẫu không xóa hoặc thay phân công đã lưu. Phiên này chặn lưu/chốt database; điều chuyển trên mẫu chỉ để kiểm giao diện, không lưu preview.</p><p><a href="/Admin/Supervision?module=Internship&amp;roundId=209">Xem hồ sơ tổng hợp #209 đã lưu</a></p><p><a class="btn btn-default" href="?scenario=100">100 SV / 12 GV</a> <a class="btn btn-default" href="?scenario=100&amp;editor=true">Thử tìm kiếm và điều chuyển chưa lưu</a> <a class="btn btn-default" href="?scenario=capacity">Khác quota / thiếu chỗ</a> <a class="btn btn-default" href="?scenario=missing">GPA thiếu</a> <a class="btn btn-default" href="?scenario=existing">Giữ phân công cũ</a> <a class="btn btn-default" href="?scenario=expertise">Chuyên môn</a></p><a class="btn btn-default" href="/Acceptance/Fixlab02/SimulationExport?scenario=SCENARIO">Xuất Excel mẫu tổng hợp</a></div></section>
            """.Replace("SCENARIO",Uri.EscapeDataString(scenario));
        html=Regex.Replace(html,@"(<main\b[^>]*>)",m=>m.Value+banner,RegexOptions.IgnoreCase);
        if(!editor)html=Regex.Replace(html,@"<form\b[^>]*data-supervision-commit\b[\s\S]*?</form>","<p class=\"supervision-notice\">Mẫu tính trong bộ nhớ không có thao tác chốt hoặc lưu database.</p>",RegexOptions.IgnoreCase);
        html=Regex.Replace(html,@"<p>Hết hạn lúc[\s\S]*?</p>","<p>Mẫu được tính lại khi tải trang; không lưu token hay tạo hồ sơ phân công.</p>");
        html=Regex.Replace(html,@"<p>[^<]*đợt #0[^<]*</p>","<p>Trình diễn tổng hợp độc lập · không gắn vào đợt học phần thật.</p>");
        html=html.Replace("<h1>Phương án phân công giảng viên</h1>","<h1>Trình diễn thuật toán GPA-01</h1>").Replace("Giữ phân công chính thức","Giữ phân công cố định của mẫu");
        return Content(html,"text/html; charset=utf-8");
    }
    [HttpGet("SimulationExport")]
    public IActionResult Export(string scenario="100")
    {
        var model=Sample(scenario);using var book=new XLWorkbook();var sheet=book.AddWorksheet("MauTrongBoNho");
        var headers=new[]{"MaSV","SinhVienMau","GPA","GiangVienMau","KetQua","GiaiThich"};for(var i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
        var line=2;foreach(var row in model.Rows){sheet.Cell(line,1).Value=row.StudentCode;sheet.Cell(line,2).Value=row.StudentName;if(row.Gpa.HasValue)sheet.Cell(line,3).Value=row.Gpa.Value;sheet.Cell(line,4).Value=row.LecturerName;sheet.Cell(line,5).Value=row.Error??"Mẫu dự kiến";sheet.Cell(line,6).Value=row.Explanation;line++;}
        var summary=book.AddWorksheet("SoSanhGPA");summary.Cell(1,1).Value="DỮ LIỆU MẪU TRONG BỘ NHỚ, KHÔNG PHẢI KẾT QUẢ CHÍNH THỨC";
        line=2;foreach(var row in model.Balance){summary.Cell(line,1).Value=row.Lecturer.Code;summary.Cell(line,2).Value=row.Count;if(row.Average.HasValue)summary.Cell(line,3).Value=row.Average.Value;line++;}
        using var stream=new MemoryStream();book.SaveAs(stream);return File(stream.ToArray(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","mau-thuat-toan-"+scenario+".xlsx");
    }
    [HttpPost("InspectPayload")]
    public IActionResult InspectPayload(SupervisionAdjustmentForm form)=>Json(new{Valid=ModelState.IsValid,Count=form.Changes.Length,Changes=form.Changes});
    internal static SupervisionPreview Sample(string scenario,bool editor=false)
    {
        SupervisorRow Teacher(int id,int? quota,int load=0,string? skill=null)=>new(id,$"MH-GV{id:00}",$"Giảng viên mẫu {id:00}","Mẫu tổng hợp",skill,quota,load,"");
        var teachers=Enumerable.Range(1,12).Select(i=>Teacher(i,10)).ToArray();
        var students=Enumerable.Range(1,100).Select(i=>new SupervisionBalancer.Student(i,$"MH-SV{i:000}",2m+2m*(i-1)/99m,null)).ToArray();
        if(scenario=="capacity"){teachers=[Teacher(1,2),Teacher(2,5),Teacher(3,7),Teacher(4,null),Teacher(5,0)];students=students.Take(20).ToArray();}
        else if(scenario=="missing")students=[new(1,"MH-NULL",null,null),new(2,"MH-LOW",1.99m,null),new(3,"MH-HIGH",4.01m,null),new(4,"MH-OK",2m,null),new(5,"MH-BLOCK",3m,null,null,"Mẫu không đủ điều kiện học phần")];
        else if(scenario=="existing"){teachers=[Teacher(1,5,2),Teacher(2,5)];students=[new(101,"MH-OLD1",null,null,1),new(102,"MH-OLD2",4m,null,1),..students.Take(8)];}
        else if(scenario=="expertise"){teachers=[Teacher(1,2,0,"Java"),Teacher(2,2,0,"Python")];students=[new(1,"MH-PY",3.5m,"Python"),new(2,"MH-JAVA",3m,"Java")];}
        else if(scenario!="100")throw new ArgumentException("Unknown acceptance scenario");
        var decisions=SupervisionBalancer.Allocate(teachers,students);var existing=students.Where(s=>s.ExistingLecturerId.HasValue).ToArray();
        var official=existing.Select(s=>new SupervisionStudent(s.Id,0,s.Code,"Sinh viên mẫu "+s.Code,"Mẫu tổng hợp",s.Gpa,s.ExistingLecturerId,"GV mẫu","Official","Cố định trong mẫu","","Mẫu")).ToArray();
        var rows=decisions.Where(d=>!existing.Any(s=>s.Id==d.StudentId)).Select(d=>{var s=students.Single(s=>s.Id==d.StudentId);return new SupervisionChoice(s.Id,0,d.LecturerId??0,s.Code,"Sinh viên mẫu "+s.Code,d.LecturerId.HasValue?teachers.Single(l=>l.Id==d.LecturerId).Name:"Chưa phân công","",null,d.Error){Gpa=s.Gpa,ClassName="Mẫu tổng hợp",Explanation=d.Explanation,CanAdjust=editor&&d.Error==null,OriginalLecturerId=d.LecturerId};}).ToArray();
        return new(Guid.NewGuid(),0,"Internship",0,"Auto","Mẫu tổng hợp độc lập để nghiệm thu thuật toán; không phải đăng ký học phần hoặc phân công đã lưu.","MẪU TRONG BỘ NHỚ · "+Fixlab02Acceptance.Revision,DateTimeOffset.UtcNow.AddMinutes(15),"acceptance-memory-only",false,rows){Balance=SupervisionBalancer.Summarize(teachers,official,rows),Preserved=existing.Length,Policy=SupervisionBalancer.Policy};
    }
}

internal static partial class Entry
{
    private static async Task FixlabAcceptanceSharedRead(string phase)
    {
        using var config=new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection=new SqlConnectionStringBuilder(config.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(connection);
        var snapshot=await CaptureExistingAsync(connection);
        var safe=snapshot.Select(t=>new{Name=t.Name,t.Digest,Rows=JsonDocument.Parse(t.KeyJson).RootElement.GetArrayLength()}).ToArray();
        await using var db=new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(connection).AddInterceptors(new MainReadOnlySql()).Options,new(true));
        var total=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==209);
        var assigned=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==209&&e.SupervisorLecturerId!=null);
        if(total!=103||assigned!=100)throw new InvalidOperationException("Existing shared fixture changed; no reconstruction/reset permitted.");
        Directory.CreateDirectory(Fixlab02Acceptance.Folder);var file=Path.Combine(Fixlab02Acceptance.Folder,"shared-before.json");
        var json=JsonSerializer.Serialize(safe,new JsonSerializerOptions{WriteIndented=true});
        if(phase=="before"){if(File.Exists(file)&&File.ReadAllText(file)!=json)throw new InvalidOperationException("Shared baseline differs; reconcile first");await File.WriteAllTextAsync(file,json);}
        else if(!File.Exists(file)||File.ReadAllText(file)!=json)throw new InvalidOperationException("Shared data changed during read-only acceptance");
        await File.WriteAllTextAsync(Path.Combine(Fixlab02Acceptance.Folder,"shared-"+phase+"-receipt.json"),JsonSerializer.Serialize(new{Phase=phase,Tables=safe.Length,Round=209,Enrollments=total,Assigned=assigned,Unassigned=total-assigned,Preserved=true,DatabaseWrites=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"PASS acceptance shared {phase}: {safe.Length} tables; #209 has {total} enrollments / {assigned} fixed assignments; no database writes");
    }
}

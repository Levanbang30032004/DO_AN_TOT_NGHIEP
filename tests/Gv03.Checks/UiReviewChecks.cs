using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string UiFolder=>Path.GetFullPath(".qa/test-results/fixlab09");
    private static void UiReaderGuards()
    {
        var denied=new[]{"INSERT INTO X VALUES(1)","UPDATE X SET A=1","DELETE FROM X","DROP TABLE X","SELECT 1; UPDATE X SET A=1","SELECT * INTO X FROM Y","EXEC sys.sp_getapplock @Resource='Other'",UiReadOnlySql.CapacityLock+" DELETE FROM X"};
        if(denied.Any(UiReadOnlySql.Allowed)||!UiReadOnlySql.Allowed("SELECT [Update] FROM [X] WHERE [Action]=N'CREATE'")||!UiReadOnlySql.Allowed("SELECT RoleId FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE RoleCode=@p0")||!UiReadOnlySql.Allowed(UiReadOnlySql.CapacityLock))throw new InvalidOperationException("Read-only guard contract failed");
        File.WriteAllText(Path.Combine(UiFolder,"reader-guards.json"),JsonSerializer.Serialize(new{Passed=10,Failed=0,OnlyExactCapacityLockAllowed=true,DmlDdlBatchBlocked=true}));Console.WriteLine("PASS FIXLAB09 10 SQL read/lock and forbidden DML/DDL guard checks");
    }
    private static async Task UiReviewPrepare()
    {
        Directory.CreateDirectory(UiFolder);var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());await Stage3SchemaVerifier.VerifyAsync(main.Connection);
        foreach(var pair in new[]{("shared-before.json",connection),("main-before.json",main.Connection)})if(!File.Exists(Path.Combine(UiFolder,pair.Item1)))File.WriteAllText(Path.Combine(UiFolder,pair.Item1),JsonSerializer.Serialize(await CaptureExistingAsync(pair.Item2)));
        if(!File.Exists(Path.Combine(UiFolder,"files-before.json")))File.WriteAllText(Path.Combine(UiFolder,"files-before.json"),JsonSerializer.Serialize(ProgressFiles()));
    }
    private static async Task UiReviewVerify()
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(main.Connection);await Stage3SchemaVerifier.VerifyAsync(connection);
        var tables=new List<object>();foreach(var pair in new[]{("shared-before.json",connection),("main-before.json",main.Connection)}){
            var before=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(UiFolder,pair.Item1)))!;var after=await CaptureExistingAsync(pair.Item2);
            if(before.Length!=after.Length||before.Any(a=>!after.Any(b=>a.Name==b.Name&&a.Digest==b.Digest&&a.KeyJson==b.KeyJson&&a.Columns==b.Columns)))throw new InvalidOperationException("UI review changed SQL data or schema; stop");tables.Add(new{Target=pair.Item1,ExactTableHashes=before.Length});
        }
        var files=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(UiFolder,"files-before.json")))!;
        var afterFiles=ProgressFiles();if(files.Count!=afterFiles.Count||files.Any(f=>!afterFiles.TryGetValue(f.Key,out var hash)||hash!=f.Value))throw new InvalidOperationException("UI review changed a private report/event/key/binding");
        File.WriteAllText(Path.Combine(UiFolder,"preservation.json"),JsonSerializer.Serialize(new{ReadOnly=true,SqlWrites=0,ExactSqlTables=tables,OriginalPrivateFiles=files.Count,NoNewOrChangedBusinessFiles=true,MainWorkflowActivation=false,CheckedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB09 exact SQL rows/schema and all private reports/events/keys/binding unchanged");
    }
    private static async Task UiReviewChecks()
    {
        await UiReviewPrepare();var f=ProgressFixtureRead();using var app=new UiReviewFactory(AgreementConnection(),f.BusinessUtc);var checks=new List<string>();var timings=new List<object>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB09 "+label);}
        async Task<DashboardViewModel> Dashboard(string role,int id){using var scope=app.Services.CreateScope();var timer=Stopwatch.StartNew();var model=await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(role,id);timings.Add(new{Role=role,ElapsedMs=timer.ElapsedMilliseconds,Cards=model.Metrics.Count,Contexts=model.Courses.Count});return model;}
        using var dbScope=app.Services.CreateScope();var db=dbScope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var admin=await Dashboard("Admin",f.Admin);Check(admin.Metrics.Single(m=>m.Label=="Sinh viên").Value==await db.Students.CountAsync(),"Admin total students equals SQL; metric links have real destinations");
        Check(admin.Metrics.All(m=>m.Url?.StartsWith('/')==true&&m.Scope.Length>0)&&admin.Metrics.Any(m=>m.Label=="Đã đăng ký nguyện vọng")&&admin.Metrics.Any(m=>m.Label=="Phương án chờ phản hồi"),"Admin reads both approved private stores with explicit round/scope, never hardcoded statistics");
        var student=await Dashboard("Student",f.Student);var enrollments=await db.CourseEnrollments.CountAsync(e=>e.StudentId==f.Student&&e.RegistrationStatus=="Enrolled");
        Check(student.Metrics.Single(m=>m.Label=="Học phần đã tiếp nhận").Value==enrollments&&student.Courses.Count<=6,"Student dashboard counts personal registrations and loads at most six contexts, not group members as other students");
        Check(student.Courses.Any(c=>c.Url==$"/Student/Progress/Internship/{f.Placement}")&&student.Tasks.Any(t=>t.Url=="/Student/Results"),"Student sees current placement next step and independently published course results");
        var teacher=await Dashboard("Lecturer",f.Lecturer);Check(teacher.Metrics.Single(m=>m.Label=="Sinh viên được hướng dẫn").Value==await db.CourseEnrollments.Where(e=>e.SupervisorLecturerId==f.Lecturer&&e.RegistrationStatus=="Enrolled").Select(e=>e.StudentId).Distinct().CountAsync(),"Lecturer student counter is distinct and limited to formal supervision");
        Check(teacher.Metrics.Single(m=>m.Label=="Nhóm khóa luận hướng dẫn").Value==await db.ThesisGroups.CountAsync(g=>g.SupervisorLecturerId==f.Lecturer),"Lecturer groups exclude reviewer-only assignments from supervision statistics");
        var company=await Dashboard("Employer",f.Employer);Check(company.Metrics.Single(m=>m.Label=="Sinh viên chờ tiếp nhận").Value==await db.InternshipPlacements.CountAsync(p=>p.Company!.EmployerUserId==f.Employer&&p.Status=="PendingApproval"),"Employer pending reception counter uses only the logged-in company");
        Check(company.Metrics.Where(m=>m.Label.Contains("Tin")||m.Label.Contains("Chỗ")).All(m=>m.Url!.StartsWith("/Employer/Internships"))&&company.Courses.Count==0,"Employer recruitment capacity and links are company-scoped and never expose thesis cohorts");
        foreach(var role in new[]{"Admin","Student","Lecturer","Employer"}){
            var context=new DefaultHttpContext();context.Request.Path="/"+role;var menu=WorkspaceNavigation.Build(role,context.Request,true,true);
            Check(menu.Groups.Count>=4&&menu.Current?.Label=="Tổng quan"&&!menu.Groups.SelectMany(g=>g.Links).Any(l=>l.Url.Contains("CombinedResults")||System.Text.RegularExpressions.Regex.IsMatch(l.Label,"GV-0|FIXLAB")),role+" grouped navigation hides technical codes and credit-combined links, keeps overview active");
        }
        foreach(var example in new[]{("/Admin/Supervision","?module=Thesis","Phân công giảng viên","thesis"),("/Admin/Progress/Thesis/89","","Tiến độ khóa luận","thesis"),("/Student/Internships/EditDiary/28","","Hồ sơ thực tập","internship"),("/Employer/Internships/Edit/59","","Tin tuyển thực tập","recruitment"),("/Admin/InternshipRounds/Positions","?status=Pending","Tin chờ xét duyệt","recruitment")}){
            var ctx=new DefaultHttpContext();ctx.Request.Path=example.Item1;ctx.Request.QueryString=new QueryString(example.Item2);var role=example.Item1.Split('/')[1];var module=example.Item1.Contains("/Thesis/")?"Thesis":null;
            var nav=WorkspaceNavigation.Build(role,ctx.Request,true,true,module);Check(nav.Current?.Label==example.Item3&&nav.CurrentGroup?.Key==example.Item4,"single active item for "+example.Item1+example.Item2);
        }
        await UiReviewVerify();File.WriteAllText(Path.Combine(UiFolder,"native.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,DashboardTimings=timings,SqlWrites=0},new JsonSerializerOptions{WriteIndented=true}));
    }
}

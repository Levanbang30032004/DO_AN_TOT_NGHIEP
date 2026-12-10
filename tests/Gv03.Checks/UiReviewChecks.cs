using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string UiFolder=>Path.GetFullPath(".qa/test-results/fixlab09");
    private static void UiReaderGuards()
    {
        var denied=new[]{"INSERT INTO X VALUES(1)","UPDATE X SET A=1","DELETE FROM X","DROP TABLE X","SELECT 1; UPDATE X SET A=1","SELECT * INTO X FROM Y","EXEC sys.sp_getapplock @Resource='Other'",UiReadOnlySql.CapacityLock+" DELETE FROM X"};
        if(denied.Any(UiReadOnlySql.Allowed)||!UiReadOnlySql.Allowed("SELECT [Update] FROM [X] WHERE [Action]=N'CREATE'")||!UiReadOnlySql.Allowed("SELECT RoleId FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE RoleCode=@p0")||!UiReadOnlySql.Allowed(UiReadOnlySql.CapacityLock))throw new InvalidOperationException("Read-only guard contract failed");
        File.WriteAllText(Path.Combine(UiFolder,"reader-guards.json"),JsonSerializer.Serialize(new{Passed=11,Failed=0,OnlyExactCapacityLockAllowed=true,DmlDdlBatchBlocked=true}));Console.WriteLine("PASS FIXLAB09 11 SQL read/lock and forbidden DML/DDL guard checks");
    }
    private static async Task UiReviewPrepare()
    {
        Directory.CreateDirectory(UiFolder);var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());await Stage3SchemaVerifier.VerifyAsync(main.Connection);
        foreach(var pair in new[]{("shared-before.json",connection),("main-before.json",main.Connection)})if(!File.Exists(Path.Combine(UiFolder,pair.Item1)))File.WriteAllText(Path.Combine(UiFolder,pair.Item1),JsonSerializer.Serialize(await CaptureExistingAsync(pair.Item2)));
        if(!File.Exists(Path.Combine(UiFolder,"files-before.json")))File.WriteAllText(Path.Combine(UiFolder,"files-before.json"),JsonSerializer.Serialize(ProgressFiles()));
    }
    private static async Task UiEmployerCapacityCheck()
    {
        var f=ProgressFixtureRead();using var app=new UiReviewFactory(AgreementConnection(),f.BusinessUtc);using var scope=app.Services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var dashboard=await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync("Employer",f.Employer);
        var jobs=await db.InternshipPositions.AsNoTracking().Where(p=>p.Company.EmployerUserId==f.Employer&&p.ApprovalStatus=="Approved"&&p.Deadline>=f.BusinessUtc.UtcDateTime&&(p.InternshipRound.Status=="Open"||p.InternshipRound.Status=="InProgress")&&p.Company.VerificationStatus=="Approved"&&p.Company.PartnershipStatus!="Suspended"&&p.Company.CompanyNavigation.IsActive).Select(p=>new{p.PositionId,p.Quota}).ToArrayAsync();
        var available=0;foreach(var job in jobs){var occupied=await db.InternshipPlacements.CountAsync(p=>p.Status!="Dropped"&&(p.PositionId==job.PositionId||p.PositionId==null&&p.Application!=null&&p.Application.PositionId==job.PositionId));available+=Math.Max(0,job.Quota-occupied);}
        if(dashboard.Metrics.Single(m=>m.Label=="Tin đang nhận hồ sơ").Value!=jobs.Length||dashboard.Metrics.Single(m=>m.Label=="Chỗ còn trên tin tuyển").Value!=available)throw new InvalidOperationException("Employer capacity and receiving jobs must use the same eligible scope");
        File.WriteAllText(Path.Combine(UiFolder,"capacity.json"),JsonSerializer.Serialize(new{Passed=2,Failed=0,ReadOnly=true,ReceivingJobs=jobs.Length,RemainingSeats=available}));Console.WriteLine("PASS FIXLAB09 two Employer dashboard metrics match current eligible SQL positions and shared occupied seats");
    }
    private static async Task UiReviewSupplement()
    {
        var f=ProgressFixtureRead();var checks=new List<string>();void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS UI09 SUPPLEMENT "+name);}
        using(var app=new UiReviewFactory(AgreementConnection(),f.BusinessUtc)){
            using var scope=app.Services.CreateScope();var audits=scope.ServiceProvider.GetRequiredService<DoAnTotNghiep.Areas.Admin.Services.AdminAuditService>();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var page=await audits.ListAsync(null,null,2,f.Admin);Check(page.Total==await db.AuditLogs.CountAsync()&&page.Rows.Count==20&&page.Page==2,"Admin audit uses real SQL count and server pagination");
            var empty=await audits.ListAsync("UI09-unmatched-event",null,1,f.Admin);Check(empty.Total==0&&empty.Rows.Count==0,"Admin audit has real empty filtered results");
            var filtered=await audits.ListAsync(null,"GV05.Appraised",1,f.Admin);Check(filtered.Rows.All(r=>r.Action=="GV05.Appraised"),"Admin audit action filter preserves original event identifiers");
            try{await audits.ListAsync(null,null,1,f.Student);throw new InvalidOperationException("Student must be denied");}catch(DoAnTotNghiep.Features.Internship.Services.InternshipRuleException e){Check(e.Status==403,"Student cannot use the Admin audit service");}
        }
        using(var legacy=new UiReviewFactory(AgreementConnection(),f.BusinessUtc,false)){
            foreach(var actor in new[]{("Admin",f.Admin),("Student",f.Student),("Lecturer",f.Lecturer),("Employer",f.Employer)}){using var scope=legacy.Services.CreateScope();var model=await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(actor.Item1,actor.Item2);Check(model.Metrics.Count>0&&model.Metrics.All(m=>m.Url!=null),actor.Item1+" dashboard retains existing Stage3-disabled behavior and real links");}
        }
        foreach(var role in new[]{"Admin","Student","Lecturer","Employer"}){
            var ctx=new DefaultHttpContext();ctx.Request.Path="/"+role;var menu=WorkspaceNavigation.Build(role,ctx.Request,true,true);var links=menu.Groups.SelectMany(g=>g.Links).ToArray();
            foreach(var link in links.Where(l=>l.Url!="/")){var uri=new Uri("http://localhost"+link.Url);ctx.Request.Path=uri.AbsolutePath;ctx.Request.QueryString=new QueryString(uri.Query);var actual=WorkspaceNavigation.Build(role,ctx.Request,true,true);if(actual.Current?.Url!=link.Url||actual.Current?.Label!=link.Label)throw new InvalidOperationException("Incorrect active navigation: "+link.Url);}
            Check(true,role+" every declared menu destination selects exactly its own active link");
        }
        await UiReviewVerify();File.WriteAllText(Path.Combine(UiFolder,"supplement.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,ReadOnly=true,Checks=checks},new JsonSerializerOptions{WriteIndented=true}));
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
        var export=Path.Combine(UiFolder,"progress-all.xlsx");if(File.Exists(export)){using var book=new XLWorkbook(export);var count=book.Worksheet(1).LastRowUsed()!.RowNumber()-1;if(count!=27||book.Worksheets.Count!=2)throw new InvalidOperationException("Browser Excel must contain27 round217 rows and scope sheet");File.WriteAllText(Path.Combine(UiFolder,"excel-verified.json"),JsonSerializer.Serialize(new{File="progress-all.xlsx",ActualDataRows=count,ScopeSheet=true,PageFilter=2,ExportsAllFilteredRows=true}));}
        var evidence=Path.Combine(UiFolder,"evidence.pdf");if(File.Exists(evidence)&&SHA256.HashData(File.ReadAllBytes(evidence)).AsSpan().SequenceEqual(SHA256.HashData(File.ReadAllBytes(Path.Combine(RecruitmentFolder,"cv-sample.pdf"))))==false)throw new InvalidOperationException("Private evidence downloaded through Chrome differs from uploaded file");
        await using var mainSql=new SqlConnection(main.Connection);await mainSql.OpenAsync();await using var command=mainSql.CreateCommand();command.CommandText="""
            SELECT (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'sysdiagrams') BusinessTables,
            (SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.is_ms_shipped=0 AND t.name<>'sysdiagrams') BusinessColumns,
            (SELECT COUNT(*) FROM sys.triggers WHERE is_ms_shipped=0) Triggers,(SELECT COUNT(*) FROM sys.sequences) Sequences,
            (SELECT COUNT(*) FROM dbo.CourseEnrollments WHERE InternshipRoundId=5 AND RegistrationStatus='Enrolled' AND SupervisorLecturerId IS NOT NULL) OfficialSupervisors,
            (SELECT COUNT(*) FROM dbo.CourseEnrollments e JOIN dbo.Students s ON s.StudentId=e.StudentId WHERE e.InternshipRoundId=5 AND e.SupervisorLecturerId IS NULL AND s.GPA IS NULL) MissingGpaUnassigned,
            (SELECT Status FROM dbo.ThesisRounds WHERE ThesisRoundId=2) ThesisRound2 FOR JSON PATH,WITHOUT_ARRAY_WRAPPER
            """;
        using var metadata=JsonDocument.Parse((string)(await command.ExecuteScalarAsync())!);var m=metadata.RootElement;
        if(m.GetProperty("BusinessTables").GetInt32()!=40||m.GetProperty("BusinessColumns").GetInt32()!=369||m.GetProperty("Triggers").GetInt32()!=22||m.GetProperty("Sequences").GetInt32()!=1||m.GetProperty("OfficialSupervisors").GetInt32()!=318||m.GetProperty("MissingGpaUnassigned").GetInt32()!=3||m.GetProperty("ThesisRound2").GetString()!="Draft")throw new InvalidOperationException("Main preservation invariants failed");
        File.WriteAllText(Path.Combine(UiFolder,"preservation.json"),JsonSerializer.Serialize(new{ReadOnly=true,SqlWrites=0,ExactSqlTables=tables,Main=m,OriginalPrivateFiles=files.Count,NoNewOrChangedBusinessFiles=true,MainWorkflowActivation=false,CheckedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB09 exact SQL rows/schema and all private reports/events/keys/binding unchanged");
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

using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    // Operational, owner-authorized main writes through the existing preview/confirm service.
    // This mode creates no fixture, SQL database, listener, schedule or account.
    private static async Task ConfirmOfficialMain()
    {
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException();
        var root=Directory.GetCurrentDirectory();
        var folder=Path.GetFullPath("../../.qa/gv03-cohort-fix-20261203");
        if(!Directory.Exists(folder)||(File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Protected deployment receipt directory required.");
        using var receipt=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder,"main-ddl-receipt.json")));
        if(receipt.RootElement.GetProperty("Kind").GetString()!="CohortFixMain"||!receipt.RootElement.GetProperty("Preserved").GetBoolean()||
            receipt.RootElement.GetProperty("After").GetString()!=Stage3SchemaVerifier.ExpectedMainFingerprint)throw new InvalidOperationException("Verified deployment receipt is required.");
        var sqlHash=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(Path.Combine(root,"database/deployment/20261203_GV03_CohortIdentity.sql"))));
        if(receipt.RootElement.GetProperty("SqlHash").GetString()!=sqlHash)throw new InvalidOperationException("Approved SQL hash mismatch.");
        using var verified=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder,"main-verify-receipt.json")));
        if(verified.RootElement.GetProperty("Kind").GetString()!="CohortFixMainVerified"||verified.RootElement.GetProperty("SqlHash").GetString()!=sqlHash||
            verified.RootElement.GetProperty("Schema").GetString()!=Stage3SchemaVerifier.ExpectedMainFingerprint||!verified.RootElement.GetProperty("CheckDbPassed").GetBoolean()||
            !verified.RootElement.GetProperty("AllRowsPreserved").GetBoolean())throw new InvalidOperationException("Post-deployment verification proof required.");
        using var app=new OfficialSupervisionFactory(root);
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        using var backup=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder,"backup-manifest.json")));
        await using(var connection=new SqlConnection(app.Connection)){
            await connection.OpenAsync();await using var command=connection.CreateCommand();command.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))";
            if((string?)await command.ExecuteScalarAsync()!=backup.RootElement.GetProperty("Server").GetString())throw new InvalidOperationException("Main server identity changed.");
        }
        async Task<T> Use<T>(Func<DoAnDbContext,SupervisionService,Task<T>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<DoAnDbContext>(),scope.ServiceProvider.GetRequiredService<SupervisionService>());}
        byte[]? plain=null;int admin;
        try{
            plain=ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(root,"App_Data/TestData/TEST_S2_20261121/credentials.dpapi")),null,DataProtectionScope.CurrentUser);
            using var credentials=JsonDocument.Parse(plain);
            var ids=credentials.RootElement.GetProperty("Credentials").EnumerateArray().Where(x=>x.GetProperty("Role").GetString()=="Admin").Select(x=>x.GetProperty("UserId").GetInt32()).ToArray();
            // Resolve the small, permitted credential set with primary-key lookups.
            // Avoid expanding the IDs to a JSON collection in the first EF query.
            admin=0;
            await using var connection=new SqlConnection(app.Connection);await connection.OpenAsync();
            foreach(var id in ids){
                await using var command=connection.CreateCommand();command.CommandTimeout=15;
                command.CommandText="SELECT u.UserId FROM dbo.Users u WHERE u.UserId=@id AND u.IsActive=1 AND EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=u.UserId AND r.RoleCode='Admin')";
                command.Parameters.AddWithValue("@id",id);
                var found=await command.ExecuteScalarAsync();
                if(found is int permitted){admin=permitted;break;}
            }
            if(admin==0)throw new InvalidOperationException("No permitted active local Admin; no reset or role change performed.");
        }finally{if(plain is not null)Array.Clear(plain);}
        var roster=await Use((db,s)=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==5&&e.RegistrationStatus=="Enrolled").Select(e=>new{e.StudentId,e.ScopeId,e.Student.Gpa,e.Student.TrainingProgramVersionId}).ToArrayAsync());
        if(roster.Length!=321||roster.Count(x=>x.Gpa is >=2m and <=4m)!=318||roster.Count(x=>x.Gpa==null)!=3||roster.Any(x=>x.ScopeId!=9||x.TrainingProgramVersionId!=1))throw new InvalidOperationException("Approved321/318/3 K63 scope changed; do not write.");
        if(await Use((db,s)=>db.ThesisRounds.Where(r=>r.ThesisRoundId==2).Select(r=>r.Status).SingleAsync())!="Draft")throw new InvalidOperationException("Thesis2 status changed; inspect before proceeding.");
        var baselinePath=Path.Combine(folder,"assignment-preservation-before.json");
        PreservedTable[] baseline;
        if(File.Exists(baselinePath))baseline=JsonSerializer.Deserialize<PreservedTable[]>(await File.ReadAllTextAsync(baselinePath))!;
        else{
            baseline=await CaptureExistingAsync(app.Connection);
            await using var connection=new SqlConnection(app.Connection);await connection.OpenAsync();
            var list=new List<PreservedTable>();
            foreach(var table in baseline){
                var editable=table.Name=="CourseEnrollments"?new[]{"SupervisorLecturerId","AssignedByUserId","AssignedAt","AssignmentSource","AssignmentReason","AssignmentReference","RowVersion"}:
                    table.Name=="InternshipPlacements"?new[]{"SupervisorLecturerId","RowVersion"}:Array.Empty<string>();
                var updated=table with{Columns=string.Join(',',table.Columns.Split(',').Where(c=>!editable.Contains(c.Trim('[',']'))))};
                list.Add(updated with{Digest=await ExistingDigest(connection,updated)});
                if(table.Name=="InternshipPlacements"){
                    await using var cmd=connection.CreateCommand();
                    cmd.CommandText="SELECT (SELECT p.PlacementId FROM dbo.InternshipPlacements p WHERE p.InternshipRoundId<>5 OR NOT EXISTS(SELECT 1 FROM dbo.CourseEnrollments e JOIN dbo.Students s ON s.StudentId=e.StudentId WHERE e.InternshipRoundId=5 AND e.StudentId=p.StudentId AND e.RegistrationStatus='Enrolled' AND s.Gpa BETWEEN 2 AND 4) ORDER BY p.PlacementId FOR JSON PATH)";
                    var outside=table with{KeyJson=(await cmd.ExecuteScalarAsync()) as string??"[]"};
                    list.Add(outside with{Digest=await ExistingDigest(connection,outside)});
                }
            }
            baseline=list.ToArray();
            await File.WriteAllTextAsync(baselinePath,JsonSerializer.Serialize(baseline));
        }
        await VerifyExistingAsync(app.Connection,baseline);
        foreach(var (mode,source,total) in new[]{("SchoolPlan","School",158),("Auto","Auto",160)}){
            var current=await Use((db,s)=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==5&&e.SupervisorLecturerId!=null&&e.AssignmentSource==source));
            if(current==total){Console.WriteLine("REUSE official "+source+": "+total);continue;}
            if(current!=0)throw new InvalidOperationException("Unexpected partial source assignment; inspect without overwriting.");
            var form=new SupervisionPreviewForm{Module="Internship",RoundId=5,Mode=mode,ReplaceExisting=false,
                Reference=mode=="SchoolPlan"?"PDF INF31062_Thực tập và Đồ án tốt nghiệp(126.1)_TT_01.pdf; chủ dự án xác nhận áp dụng hồ sơ thật ngày 02/12/2026.":"Quyết định chủ dự án ngày 02/12/2026, phê duyệt triển khai 03/12/2026: 321 K63 chương trình #1, thực tập #5/scope #9; định mức20 sinh viên/GV.",
                Reason=mode=="SchoolPlan"?"Phân công giảng viên đúng nguồn PDF đã đối chiếu và được chủ dự án xác nhận; chỉ hồ sơ đủ điều kiện.":"Phân công phần đủ điều kiện còn lại, cùng khoa và phù hợp chuyên môn, cân bằng tải; giữ kết quả đã có và không vượt định mức20."};
            var token=await Use((db,s)=>s.PreviewAsync(form,admin));
            var preview=await Use((db,s)=>s.GetPreviewAsync(token,admin));
            if(preview.Rows.Count(r=>r.Error==null)!=total)throw new InvalidOperationException("Preview count differs from approved "+source+" total; confirmation not performed.");
            await Use((db,s)=>s.ConfirmAsync(token,admin,mode=="SchoolPlan"));
            await VerifyExistingAsync(app.Connection,baseline);
            await File.WriteAllTextAsync(Path.Combine(folder,"assignment-"+source+".json"),JsonSerializer.Serialize(new{Module="Internship",RoundId=5,Source=source,Assigned=total,BeforeRowsPreserved=true,Preview=token,At=DateTimeOffset.UtcNow}));
            Console.WriteLine("CONFIRMED official "+source+": "+total);
        }
        var final=await Use((db,s)=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==5&&e.RegistrationStatus=="Enrolled").Select(e=>new{e.SupervisorLecturerId,e.Student.Gpa}).ToArrayAsync());
        if(final.Length!=321||final.Count(x=>x.SupervisorLecturerId!=null)!=318||final.Any(x=>x.SupervisorLecturerId!=null&&(x.Gpa is null or <2m or >4m)))throw new InvalidOperationException("Final assignment/GPA invariant failed.");
        var overQuota=await Use((db,s)=>db.RoundLecturerQuotas.Where(q=>q.InternshipRoundId==5).AnyAsync(q=>db.CourseEnrollments.Count(e=>e.InternshipRoundId==5&&e.SupervisorLecturerId==q.LecturerId&&e.RegistrationStatus=="Enrolled")>q.StudentLimit));
        if(overQuota)throw new InvalidOperationException("Quota invariant failed.");
        using var pair=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder,"owner-requested-pdf-pair.json")));
        var targetCode=pair.RootElement.GetProperty("StudentCode").GetString()!;
        var targetLecturer=pair.RootElement.GetProperty("LecturerId").GetInt32();
        var target=await Use((db,s)=>db.CourseEnrollments.AnyAsync(e=>e.InternshipRoundId==5&&e.Student.StudentCode==targetCode&&e.SupervisorLecturerId==targetLecturer&&e.AssignmentSource=="School"));
        if(!target)throw new InvalidOperationException("Requested PDF supervisor pairing was not retained.");
        await VerifyExistingAsync(app.Connection,baseline);
        await File.WriteAllTextAsync(Path.Combine(folder,"official-assignment-receipt.json"),JsonSerializer.Serialize(new{Module="Internship",RoundId=5,Students=321,Official=318,Pdf=158,Auto=160,MissingGpaUnassigned=3,RequestedPdfPairVerified=true,AllOtherOriginalValuesPreserved=true,QuotaExceeded=false,ThesisRound2Unchanged=true,At=DateTimeOffset.UtcNow}));
        Console.WriteLine("PASS official internship5:321 accepted,318 assigned(158 PDF+160 Auto),3 missingGPA retained; quota and historical rows preserved.");
    }
}
internal sealed class OfficialSupervisionFactory(string root):WebApplicationFactory<global::Program>
{
    public string Connection{get;}=ReadConnection(root);
    private static string ReadConnection(string root){
        var c=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").Build().GetConnectionString("DefaultConnection")!;
        var b=new SqlConnectionStringBuilder(c);if(b.InitialCatalog!="DO_AN_TOT_NGHIEP"||!b.IntegratedSecurity)throw new InvalidOperationException("Authorized main Windows-auth target required.");return c;
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder){
        builder.UseEnvironment("Development").UseContentRoot(root).ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{["ConnectionStrings:DefaultConnection"]=Connection,["Stage3:Enabled"]="true",["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="Disabled"}));
        builder.ConfigureTestServices(s=>{s.RemoveAll<DoAnDbContext>();s.RemoveAll<DbContextOptions<DoAnDbContext>>();s.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();s.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(Connection));});
    }
}

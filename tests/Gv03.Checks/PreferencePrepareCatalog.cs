using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task PreferencePrepareCatalog()
    {
        Directory.CreateDirectory(PreferenceFolder);var file=Path.Combine(PreferenceFolder,"catalog-prepared.json");if(File.Exists(file))throw new InvalidOperationException("Preparation already completed; reuse it without duplication");
        var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);var before=await CaptureExistingAsync(connection);using var app=AgreementApp(connection);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var partners=scope.ServiceProvider.GetRequiredService<InternshipPartnerService>();
        // Reuse the accepted FIXLAB-02 desktop fixture; only append clearly named
        // position rows. Do not touch its 100 official assignments or old rows.
        const int round=211;var source=await db.InternshipRounds.AsNoTracking().Where(r=>r.InternshipRoundId==round).Select(r=>new{r.RoundName,r.RegistrationEnd,r.DepartmentId}).SingleAsync();
        if(!source.RoundName.StartsWith("[TEST",StringComparison.Ordinal))throw new InvalidOperationException("Expected explicitly synthetic round #211");
        var major=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==round&&e.SupervisorLecturerId!=null).Select(e=>e.Student.Class.MajorId).FirstAsync();
        var companies=await db.Companies.AsNoTracking().Where(c=>c.PartnershipStatus=="Active"&&c.VerificationStatus=="Approved"&&c.CompanyNavigation.IsActive&&c.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Employer")).OrderBy(c=>c.CompanyId).Select(c=>c.CompanyId).Take(3).ToArrayAsync();
        var roles=new[]{"Backend ASP.NET Core","Frontend ứng dụng web","Kiểm thử phần mềm","Phân tích nghiệp vụ","SQL Server và báo cáo","Vận hành hệ thống","Thiết kế giao diện","Tích hợp API","Bảo đảm chất lượng","Ứng dụng quản lý","Dữ liệu và thống kê","Phát triển công cụ","Kiểm thử tích hợp"};var created=new List<int>();
        if(companies.Length<2)throw new InvalidOperationException("Need at least two existing approved synthetic companies");
        for(var i=0;i<=roles.Length;i++){var company=companies[i%companies.Length];
            var title="[TEST FIXLAB-05] "+(i==roles.Length?"Vị trí chưa tham gia phân bổ":roles[i]);var id=await db.InternshipPositions.Where(p=>p.InternshipRoundId==round&&p.Title==title).Select(p=>(int?)p.PositionId).SingleOrDefaultAsync();
            id??=await partners.SavePositionAsync(company,0,new(){CompanyId=company,RoundId=round,Title=title,Description="Vị trí tổng hợp để kiểm tra cứu nguyện vọng, chỉ tiêu, lọc và phân trang; không áp dụng main.",Requirements="Sinh viên cùng ngành, kiến thức C#, SQL, HTML và tinh thần hợp tác.",Location="Cơ sở kiểm thử tổng hợp",Quota=5+i,TargetMajorId=major,Deadline=DateTime.SpecifyKind(source.RegistrationEnd,DateTimeKind.Utc).AddHours(7),AllocationEnabled=i<roles.Length,ApprovalStatus="Approved"},ReadAgreementFixture().Admin);created.Add(id.Value);
        }
        await VerifyExistingAsync(connection,before);File.WriteAllText(file,JsonSerializer.Serialize(new{Round=round,NewPositions=created,VisiblePositions=13,HiddenPositions=1,ExistingRowsPreserved=true,OfficialGuidanceUnchanged=true,NewAccounts=0,NewDatabase=false,PreferenceStorageCreated=false},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB05 append-only catalog fixture: 13 visible / 1 hidden positions; old rows and guidance preserved");
    }
}

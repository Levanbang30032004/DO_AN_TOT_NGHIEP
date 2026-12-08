using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task PreferencePrepareThirdCompany()
    {
        var f=JsonSerializer.Deserialize<PreferenceFixture>(File.ReadAllText(Path.Combine(PreferenceFolder,"fixture.json")))!;var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);var before=await CaptureExistingAsync(connection);using var app=AgreementApp(connection,f.BusinessUtc);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var partners=scope.ServiceProvider.GetRequiredService<InternshipPartnerService>();
        const string name="[TEST FIXLAB-05] Cơ sở phát triển phần mềm số 3";var company=await db.Companies.Where(c=>c.CompanyName==name).Select(c=>(int?)c.CompanyId).SingleOrDefaultAsync();
        if(company==null){var saved=await partners.SaveAsync(0,new(){Name=name,Industry="Công nghệ phần mềm",Address="Địa chỉ cơ sở kiểm thử tổng hợp",Website="https://example.invalid",Contact="Đại diện cơ sở tổng hợp",ContactEmail="fixlab05-partner3@example.invalid",Status="Active",Description="Hồ sơ tổng hợp được phép bổ sung để kiểm 3 nguyện vọng khác doanh nghiệp. Không dùng main.",CreateAccount=true,LoginEmail="fixlab05-partner3@example.invalid"},f.Admin);company=saved.Id;
            var bytes=scope.ServiceProvider.GetRequiredService<StudentHandoverStore>().Take(f.Admin,saved.HandoverId);if(bytes==null)throw new InvalidOperationException("Missing private account handover");var privateFolder=Path.GetFullPath("../../.qa/fixlab05");if(!Directory.Exists(privateFolder))throw new InvalidOperationException("Prepare ACL private handover directory first");File.WriteAllBytes(Path.Combine(privateFolder,"partner3-account.xlsx"),bytes);
        }
        var major=await db.Students.Where(s=>s.StudentId==f.Student).Select(s=>s.Class.MajorId).SingleAsync();var r=await db.InternshipRounds.AsNoTracking().SingleAsync(r=>r.InternshipRoundId==f.Round);var ids=new List<int>();
        foreach(var expired in new[]{false,true}){var title="[TEST FIXLAB-05] "+(expired?"Vị trí hết hạn để kiểm điều kiện":"Vị trí cơ sở thứ ba");var id=await db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.CompanyId==company&&p.Title==title).Select(p=>(int?)p.PositionId).SingleOrDefaultAsync();id??=await partners.SavePositionAsync(company.Value,0,new(){CompanyId=company.Value,RoundId=f.Round,Title=title,Description="Nội dung tổng hợp phục vụ thử nghiệm 3 doanh nghiệp và thời hạn.",Requirements="Kiến thức lập trình, SQL và kiểm thử phần mềm.",Location="Cơ sở tổng hợp số 3",Quota=10,TargetMajorId=major,Deadline=DateTime.SpecifyKind(expired?r.RegistrationStart:r.RegistrationEnd,DateTimeKind.Utc).AddHours(7),AllocationEnabled=true,ApprovalStatus="Approved"},f.Admin);ids.Add(id.Value);}
        await VerifyExistingAsync(connection,before);File.WriteAllText(Path.Combine(PreferenceFolder,"third-company-prepared.json"),JsonSerializer.Serialize(new{Company=company,Positions=ids,ExistingRowsPreserved=true,OfficialGuidanceUnchanged=true,NoMainWrites=true}));Console.WriteLine("PASS FIXLAB05 append-only third synthetic partner and two positions; old SQL rows preserved");
    }
}

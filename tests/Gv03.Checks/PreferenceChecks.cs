using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string PreferenceFolder=>Path.GetFullPath(".qa/test-results/fixlab05");
    private sealed record PreferenceFixture(int Round,int Student,int Admin,int Employer,int Lecturer,int MissingStudent,int Position,int Company,int? HiddenPosition,DateTimeOffset BusinessUtc);
    private static async Task PreferenceChecks()
    {
        Directory.CreateDirectory(PreferenceFolder);var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);var snapshot=await CaptureExistingAsync(connection);
        using var app=AgreementApp(connection);async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var candidates=await db.InternshipPositions.AsNoTracking().Where(p=>p.AllocationEnabled&&p.ApprovalStatus=="Approved"&&p.Company.VerificationStatus=="Approved"&&p.Company.PartnershipStatus=="Active"&&p.Company.CompanyNavigation.IsActive&&p.Company.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Employer")&&db.CourseEnrollments.Any(e=>e.InternshipRoundId==p.InternshipRoundId&&e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId!=null&&(p.TargetMajorId==null||p.TargetMajorId==e.Student.Class.MajorId)))
            .GroupBy(p=>p.InternshipRoundId).Select(g=>new{Round=g.Key,Count=g.Count()}).OrderByDescending(g=>g.Count).ToArrayAsync();
        if(candidates.Length==0)throw new InvalidOperationException("No existing synthetic round has positions and official enrollments; prepare via approved services without changing old fixtures");
        var prepared=Path.Combine(PreferenceFolder,"catalog-prepared.json");var preferredRound=File.Exists(prepared)?JsonDocument.Parse(File.ReadAllText(prepared)).RootElement.GetProperty("Round").GetInt32():0;
        var round=candidates.Any(r=>r.Round==preferredRound)?preferredRound:candidates[0].Round;var admin=ReadAgreementFixture().Admin;
        var schedule=await db.InternshipRounds.Where(r=>r.InternshipRoundId==round).Select(r=>new{r.RegistrationStart,r.RegistrationEnd}).SingleAsync();var confirmed=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==round).MaxAsync(e=>e.Batch.ConfirmedAt);var instant=schedule.RegistrationStart>confirmed?schedule.RegistrationStart:confirmed;var businessUtc=new DateTimeOffset(DateTime.SpecifyKind(instant,DateTimeKind.Utc)).AddMinutes(5);if(businessUtc.UtcDateTime>=schedule.RegistrationEnd)throw new InvalidOperationException("Existing fixture has no valid time after course acceptance and before registration end");app.Clock.Advance(businessUtc-app.Clock.GetUtcNow());
        var catalog=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(admin,"Admin"),round,null,null,null,null,1));
        var position=catalog.Rows.First();var enrollment=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round&&e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId!=null&&e.Student.Gpa>=2&&e.Student.Gpa<=4&&(position.MajorId==null||e.Student.Class.MajorId==position.MajorId)).Select(e=>new{e.StudentId,e.SupervisorLecturerId}).FirstAsync();
        var employer=await db.Companies.Where(c=>c.CompanyId==position.CompanyId).Select(c=>c.CompanyNavigation.UserId).SingleAsync();var missing=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==round&&e.Student.Gpa==null).Select(e=>(int?)e.StudentId).FirstOrDefaultAsync();
        var hidden=await db.InternshipPositions.Where(p=>p.InternshipRoundId==round&&(!p.AllocationEnabled||p.ApprovalStatus!="Approved"||p.Company.VerificationStatus!="Approved"||p.Company.PartnershipStatus!="Active")).Select(p=>(int?)p.PositionId).FirstOrDefaultAsync();
        var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB05 "+label);}
        Check(catalog.Rows.Count>0&&catalog.PositionsCount>0,"Admin catalog reads actual approved allocation positions");
        var student=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.StudentId,"Student"),round,null,null,null,null,1));Check(student.Student?.Academic.CanRegister==true&&student.Student.SupervisorId==enrollment.SupervisorLecturerId,"Student context uses accepted course, valid GPA and fixed official supervisor");
        var positions=await db.InternshipPositions.AsNoTracking().Where(p=>p.InternshipRoundId==round).Select(p=>new{p.PositionId,p.TargetMajorId}).ToArrayAsync();var major=await db.Students.Where(s=>s.StudentId==enrollment.StudentId).Select(s=>s.Class.MajorId).SingleAsync();Check(student.Rows.All(p=>p.MajorId==null||p.MajorId==major),"Student catalog does not expose a position targeting another major");
        foreach(var row in catalog.Rows){var taken=await InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==row.Id);Check(row.Taken==taken&&row.Remaining==Math.Max(0,row.Quota-taken),"position "+row.Id+" capacity matches both placement channels without counting applications alone");}
        var detail=await Use<InternshipPreferenceService,PreferencePositionDetails>(s=>s.PositionAsync(new(enrollment.StudentId,"Student"),position.Id));Check(detail.Position.CompanyId==position.CompanyId&&!string.IsNullOrWhiteSpace(detail.Position.Requirements),"real company/position detail retains requirements and source identity");
        var empty=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.StudentId,"Student"),round,"NO_MATCH_FIXLAB05",null,null,null,1));Check(empty.Total==0&&empty.Rows.Count==0,"search returns a real empty result without fabricated cards");
        var filtered=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.StudentId,"Student"),round,position.Title,position.CompanyId,position.Industry,null,1));Check(filtered.Rows.Any(p=>p.Id==position.Id)&&filtered.Rows.All(p=>p.CompanyId==position.CompanyId),"search, company and industry filters combine consistently");
        var roster=await Use<InternshipPreferenceService,PreferenceRoster>(s=>s.RosterAsync(round,null,null,null,1,admin));Check(roster.Enrolled==await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==round&&e.RegistrationStatus=="Enrolled"),"Admin roster is based on the accepted course, not all accounts");
        var code=await db.Students.Where(s=>s.StudentId==enrollment.StudentId).Select(s=>s.StudentCode).SingleAsync();
        foreach(var test in new[]{(Search:(string?)null,State:(string?)null),(Search:code,State:(string?)null),(Search:(string?)null,State:(string?)"Unassigned"),(Search:"NO_MATCH_FIXLAB05",State:(string?)null)}){
            var expected=await Use<InternshipPreferenceService,PreferenceRoster>(s=>s.RosterAsync(round,test.Search,test.State,null,1,admin));var bytes=await Use<InternshipPreferenceService,byte[]>(s=>s.ExportRosterAsync(round,test.Search,test.State,null,admin));using var book=new XLWorkbook(new MemoryStream(bytes));var sheet=book.Worksheet("HocPhanVaGVHD");Check((sheet.LastRowUsed()?.RowNumber()??1)-1==expected.Total,"actual Excel worksheet matches all filtered records: "+(test.Search??test.State??"all"));}
        async Task Denied(Func<Task> action,int status,string label){try{await action();throw new InvalidOperationException("Expected denied: "+label);}catch(InternshipRuleException e){Check(e.Status==status,label);}}
        await Denied(()=>Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(employer,"Employer"),round,null,null,null,null,1)),403,"Employer cannot read Student/Admin preference preparation");
        await Denied(()=>Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.SupervisorLecturerId!.Value,"Lecturer"),round,null,null,null,null,1)),403,"Lecturer is not granted all-student preference access");
        await Denied(()=>Use<InternshipPreferenceService,PreferenceRoster>(s=>s.RosterAsync(round,null,null,null,1,enrollment.StudentId)),403,"Student cannot read the Admin enrollment roster");
        await Denied(()=>Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.StudentId,"Student"),int.MaxValue,null,null,null,null,1)),404,"wrong round is rejected in Student scope");
        if(hidden!=null)await Denied(()=>Use<InternshipPreferenceService,PreferencePositionDetails>(s=>s.PositionAsync(new(enrollment.StudentId,"Student"),hidden.Value)),404,"disabled or invalid position stays hidden even by direct URL");
        if(missing!=null){var blocked=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(missing.Value,"Student"),round,null,null,null,null,1));Check(blocked.Student?.Academic.CanRegister==false&&blocked.Student.BlockReason!=null,"missing GPA remains visible as a block, without modifying academic data");}
        var r=await db.InternshipRounds.AsNoTracking().SingleAsync(r=>r.InternshipRoundId==round);app.Clock.Advance(new DateTimeOffset(DateTime.SpecifyKind(r.RegistrationEnd,DateTimeKind.Utc)).AddMinutes(1)-app.Clock.GetUtcNow());var expired=await Use<InternshipPreferenceService,PreferenceCatalog>(s=>s.CatalogAsync(new(enrollment.StudentId,"Student"),round,null,null,null,null,1));Check(expired.Student?.BlockReason!=null,"outside registration time is explicitly blocked while catalog remains readable");
        var fixture=new PreferenceFixture(round,enrollment.StudentId,admin,employer,enrollment.SupervisorLecturerId!.Value,missing??0,position.Id,position.CompanyId,hidden,businessUtc);File.WriteAllText(Path.Combine(PreferenceFolder,"fixture.json"),JsonSerializer.Serialize(fixture,new JsonSerializerOptions{WriteIndented=true}));
        await VerifyExistingAsync(connection,snapshot);File.WriteAllText(Path.Combine(PreferenceFolder,"native-read-only.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,SqlBusinessWrites=0,ExistingRowsPreserved=true,PreferenceStorageCreated=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}

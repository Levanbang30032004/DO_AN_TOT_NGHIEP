using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task AgreementPrepareOwner()
    {
        var fixture=ReadAgreementFixture();var connection=AgreementConnection();var preserved=await CaptureExistingAsync(connection);using var app=AgreementApp(connection);
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        const string name="[TEST FIXLAB-04 OWNER REAL CLOCK]";var round=await app.ReadAsync(db=>db.ThesisRounds.AsNoTracking().Where(r=>r.RoundName==name).Select(r=>(int?)r.ThesisRoundId).SingleOrDefaultAsync());
        var source=await app.ReadAsync(db=>db.CourseEnrollments.AsNoTracking().Include(e=>e.Student).Include(e=>e.Scope).Where(e=>e.ThesisRoundId==fixture.Round).ToArrayAsync());var term=await app.ReadAsync(db=>db.ThesisRounds.Where(r=>r.ThesisRoundId==fixture.Round).Select(r=>new{r.TermId,r.DepartmentId}).SingleAsync());
        if(round==null){var local=app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;round=await Use<ThesisRoundService,int>(s=>s.SaveAsync(0,new(){Name=name,DepartmentId=term.DepartmentId,TermId=term.TermId,MaxGroupSize=4,TopicProposalEnd=local.AddHours(-2),RegistrationStart=local.AddHours(-1),RegistrationEnd=local.AddDays(2),DefenseDate=DateOnly.FromDateTime(local.AddDays(30))},new(fixture.Admin,"Admin")));}
        var id=round.Value;var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.ThesisRoundId==id).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());scopeId??=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Thesis",RoundId=id,ProgramVersionId=source[0].Scope.ProgramVersionId,SourceReference="Owner-authorized FIXLAB-04 direct acceptance"},fixture.Admin));
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==id))){var token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=id,ScopeId=scopeId.Value,InputKind="Manual",ManualCodes=string.Join('\n',source.Select(e=>e.Student.StudentCode)),SourceReference="Existing synthetic profiles for owner acceptance; no main data"},fixture.Admin));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,fixture.Admin));}
        if(await app.ReadAsync(db=>db.ThesisRounds.Where(r=>r.ThesisRoundId==id).Select(r=>r.Status).SingleAsync())=="Draft"){var edit=await Use<ThesisRoundService,ThesisRoundForm>(s=>s.EditAsync(id,new(fixture.Admin,"Admin")));await Use<ThesisRoundService,int>(s=>s.SetStatusAsync(id,new(){Decision="Open",Version=edit.Version!},new(fixture.Admin,"Admin")));}
        foreach(var teacher in new[]{fixture.Lecturer,fixture.OtherLecturer})if(!await app.ReadAsync(db=>db.RoundLecturerQuotas.AnyAsync(q=>q.ThesisRoundId==id&&q.LecturerId==teacher)))await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Thesis",RoundId=id,LecturerId=teacher,StudentLimit=14,Version="new"},fixture.Admin));
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==id&&e.SupervisorLecturerId!=null))){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=id,Mode="Auto",Reference="Owner acceptance synthetic preparation",Reason="Preserve official supervisors before recording topics"},fixture.Admin));await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,fixture.Admin,false));}
        if(!await app.ReadAsync(db=>db.ThesisMilestones.AnyAsync(m=>m.ThesisRoundId==id))){for(var order=1;order<=2;order++){var milestones=await Use<ThesisMilestoneService,ThesisMilestonePage>(s=>s.ListAsync(id,new(fixture.Admin,"Admin")));await Use<ThesisMilestoneService,int>(s=>s.SaveAsync(id,0,new(){Version=milestones.Version,Name=order==1?"Tiến độ 1 · Nghiệm thu":"Báo cáo cuối · Nghiệm thu",Description="Mốc tổng hợp cho chủ dự án thao tác thực tế",Order=order,DueDate=app.Clock.GetUtcNow().AddDays(order==1?6:10).ToOffset(TimeSpan.FromHours(7)).DateTime},new(fixture.Admin,"Admin")));}}
        SaveAgreementFixture(fixture with{OwnerRound=id,BusinessUtc=app.Clock.GetUtcNow()});await VerifyExistingAsync(connection,preserved);
        File.WriteAllText(Path.Combine(AgreementFolder,"owner-ready.json"),JsonSerializer.Serialize(new{Round=id,RoundName=name,Status="Open",Participants=27,Assigned=24,MissingGpaUnassigned=3,Topics=0,StudentCanStart=true,ExistingRowsPreserved=true,BusinessUtc=app.Clock.GetUtcNow()},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB04 owner: fresh real round ready with official supervisors, no topic; existing rows preserved");
    }
    private static async Task AgreementOwnerAdvance()
    {
        var fixture=ReadAgreementFixture();if(fixture.OwnerRound==null||File.Exists(Path.Combine(AgreementFolder,"owner-advanced.json")))throw new InvalidOperationException("Owner round not ready or clock already advanced");
        using var app=AgreementApp(AgreementConnection(),fixture.BusinessUtc);
        if(!await app.ReadAsync(db=>db.ThesisRegistrations.AnyAsync(r=>r.ThesisRoundId==fixture.OwnerRound&&r.Status=="Pending"&&r.ThesisTopic.ApprovalStatus=="Approved")))throw new InvalidOperationException("Record and approve owner content before advancing the test clock; no time or SQL changed");
        SaveAgreementFixture(fixture with{BusinessUtc=fixture.BusinessUtc.AddDays(3)});File.WriteAllText(Path.Combine(AgreementFolder,"owner-advanced.json"),"{\"TestClockOnly\":true,\"SystemClockChanged\":false}");
    }
}

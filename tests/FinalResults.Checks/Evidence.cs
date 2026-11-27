using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task EvidenceSafety(TestApp app, Checks c, Fixture f)
    {
        using var scope=app.Services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        FinalResultService Policy(string first,string? second) => new(db,app.Clock,new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["FinalResults:Internship:FirstWeight"]=first,["FinalResults:Internship:SecondWeight"]=second }).Build()),scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>());
        foreach(var (first,second) in new (string,string?)[] {("80",null),("60.001","39.999"),("100","0"),("-10","110"),(decimal.MaxValue.ToString(),decimal.MaxValue.ToString()),("NaN","40")})
            c.That(!(await Policy(first,second).CalculateAsync(f.Admin,"Internship",f.Placement)).Ready,"Invalid policy configuration fails closed without overflow: "+first);
        var custom=await Policy("40","60").CalculateAsync(f.Admin,"Internship",f.Placement);
        c.That(custom.Final==6.40m,"Configured 40/60 weights remain supported");
        var oldPreview=await Preview(app,f);
        await Rule(c,async()=>{await Policy("40","60").PublishAsync(f.Admin,"Internship",f.Placement,oldPreview.Token);},409,"Policy change invalidates existing confirmation");
        foreach(var user in new[] {f.Student,f.Teacher,f.Employer}) {
            await app.ReadAsync(async data=>{(await data.Users.FindAsync(user))!.IsActive=false;await data.SaveChangesAsync();return 0;});
            c.That(!(await Preview(app,f)).Result.Ready,"Inactive student or required evaluator blocks calculation");
            await app.ReadAsync(async data=>{(await data.Users.FindAsync(user))!.IsActive=true;await data.SaveChangesAsync();return 0;});
        }
        foreach(var (user,role) in new[] {(f.Student,AppRoles.Student),(f.Teacher,AppRoles.Lecturer),(f.Employer,AppRoles.Employer)}) {
            var roleId=await app.ReadAsync(data=>data.Roles.Where(r=>r.RoleCode==role).Select(r=>r.RoleId).SingleAsync());
            await app.ReadAsync(async data=>{data.UserRoles.Remove(await data.UserRoles.SingleAsync(r=>r.UserId==user && r.RoleId==roleId));await data.SaveChangesAsync();return 0;});
            c.That(!(await Preview(app,f)).Result.Ready,"Missing Student/Lecturer/Employer role blocks aggregation");
            await app.ReadAsync(async data=>{data.UserRoles.Add(new() {UserId=user,RoleId=roleId,AssignedAt=app.Clock.GetUtcNow().UtcDateTime});await data.SaveChangesAsync();return 0;});
        }
        await app.ReadAsync(async data=>{(await data.Companies.FindAsync(f.Employer))!.VerificationStatus="Pending";await data.SaveChangesAsync();return 0;});
        c.That(!(await Preview(app,f)).Result.Ready,"Unapproved company cannot supply a valid required component");
        await app.ReadAsync(async data=>{(await data.Companies.FindAsync(f.Employer))!.VerificationStatus="Approved";await data.SaveChangesAsync();return 0;});
        var invalidTotal=await app.ReadAsync(data=>data.Evaluations.Where(e=>e.InternshipPlacementId==f.Placement && e.EvaluatorUserId==f.Teacher).Select(e=>e.EvaluationId).SingleAsync());
        await app.ReadAsync(async data=>{(await data.Evaluations.FindAsync(invalidTotal))!.TotalScore=9;await data.SaveChangesAsync();return 0;});
        c.That(!(await Preview(app,f)).Result.Ready,"Stored total inconsistent with criterion values is rejected");
        await app.ReadAsync(async data=>{(await data.Evaluations.FindAsync(invalidTotal))!.TotalScore=6;await data.SaveChangesAsync();return 0;});
        var ownIndividual=await app.ReadAsync(data=>data.Evaluations.Where(e=>e.ThesisGroupId==f.Group && e.StudentId==f.Student && e.EvaluatorUserId==f.Teacher).Select(e=>e.EvaluationId).SingleAsync());
        await app.ReadAsync(async data=>{(await data.Evaluations.FindAsync(ownIndividual))!.TotalScore=10;await data.SaveChangesAsync();return 0;});
        var fallback=await Preview(app,f,"Thesis",f.Member);
        c.That(fallback.Result.Final==7 && fallback.Result.Components[0].Target=="ThesisGroup","Invalid personal sheet falls back to valid group sheet from the same grader");
        c.That((await Preview(app,f,"Thesis",f.PeerMember)).Result.Final==6,"Another member's individual score remains separate");
        await app.ReadAsync(async data=>{(await data.Evaluations.FindAsync(ownIndividual))!.TotalScore=9;await data.SaveChangesAsync();return 0;});
        var stale=await Preview(app,f);
        await app.ReadAsync(async data=>{(await data.InternshipPlacements.FindAsync(f.Placement))!.SupervisorLecturerId=f.Reviewer;await data.SaveChangesAsync();return 0;});
        c.That(!(await Preview(app,f)).Result.Ready,"Changed assignment rejects previous lecturer's sheet");
        await Rule(c,async()=>{await Publish(app,f,stale.Token);},409,"Changed assignment invalidates old publication form");
        var template=await app.ReadAsync(data=>data.RubricTemplates.Where(t=>t.EvaluatorType=="InternshipLecturer").Select(t=>t.TemplateId).SingleAsync());
        var newForm=await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(template,"InternshipStudent",f.Placement,null,new(f.Reviewer,AppRoles.Lecturer)));
        newForm.Scores.ForEach(s=>s.Score=3);
        var newId=await Use<EvaluationService,int>(app,s=>s.SaveAsync(newForm,new(f.Reviewer,AppRoles.Lecturer)));
        var reassigned=await Preview(app,f);
        c.That(reassigned.Result.Final==5.40m && reassigned.Result.Components[1].EvaluatorId==f.Reviewer,"Replacement lecturer can submit a new sheet and only that lecturer contributes");
        c.That(await app.ReadAsync(data=>data.Evaluations.AnyAsync(e=>e.EvaluationId==invalidTotal && e.TotalScore==6)),"Reassignment preserves old lecturer's original sheet and history");
        await Rule(c,async()=>{await Use<EvaluationService,int>(app,s=>s.SaveAsync(newForm,new(f.Reviewer,AppRoles.Lecturer)));},409,"Same replacement lecturer cannot submit a duplicate sheet");
        await Publish(app,f,reassigned.Token);
        await app.ReadAsync(async data=>{data.AuditLogs.Add(new() {ActorUserId=f.Admin,EntityName="InternshipPlacement",EntityId=f.Placement.ToString(),ActionType="Internship.LecturerAssigned",CreatedAt=app.Clock.GetUtcNow().UtcDateTime});await data.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Assignment revision invalidates publication even if assignment values return to the same IDs");
        await Withdraw(app,f);
        await app.ReadAsync(async data=>{(await data.InternshipPlacements.FindAsync(f.Placement))!.SupervisorLecturerId=f.Teacher;await data.SaveChangesAsync();return 0;});
        var duplicate=await app.ReadAsync(async data=>{
            var t=new RubricTemplate {TemplateName="Duplicate corruption fixture",ModuleType="Internship",EvaluatorType="Enterprise",IsActive=true};
            var criterion=new RubricCriterion {CriteriaName="Duplicate",MaxScore=10,WeightPercent=100,OrderIndex=1};t.RubricCriteria.Add(criterion);data.RubricTemplates.Add(t);await data.SaveChangesAsync();
            var e=new Evaluation {TemplateId=t.TemplateId,EvaluatorUserId=f.Employer,EvaluationTarget="InternshipStudent",InternshipPlacementId=f.Placement,TotalScore=4,EvaluatedAt=app.Clock.GetUtcNow().UtcDateTime};
            e.EvaluationScores.Add(new() {CriteriaId=criterion.CriteriaId,TemplateId=t.TemplateId,Score=4});data.Evaluations.Add(e);await data.SaveChangesAsync();return e.EvaluationId;
        });
        c.That(!(await Preview(app,f)).Result.Ready,"Multiple valid sheets for the same grader/component require review instead of double counting");
        // Remove only the deliberately injected duplicate in isolated RAM; production code never deletes grading sheets.
        await app.ReadAsync(async data=>{data.EvaluationScores.RemoveRange(await data.EvaluationScores.Where(s=>s.EvaluationId==duplicate).ToArrayAsync());data.Evaluations.Remove((await data.Evaluations.FindAsync(duplicate))!);await data.SaveChangesAsync();return 0;});
        await Rule(c,async()=>{await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Student,"Internship",f.Placement));},403,"Service enforces Admin role independently of HTTP");
        await app.ReadAsync(async data=>{(await data.Users.FindAsync(f.Admin2))!.IsActive=false;await data.SaveChangesAsync();return 0;});
        await Rule(c,async()=>{await Preview(app,f,actor:f.Admin2);},403,"Locked Admin cannot preview or confirm results");
        await app.ReadAsync(async data=>{(await data.Users.FindAsync(f.Admin2))!.IsActive=true;await data.SaveChangesAsync();return 0;});
    }

    private static async Task SqlTranslation(TestApp app, Checks c)
    {
        using var scope=app.Services.CreateScope();
        using var sql=new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer("Server=localhost;Database=DO_AN_STAGE4_TEST_TRANSLATION_ONLY;Integrated Security=True;TrustServerCertificate=True").Options);
        var service=new FinalResultService(sql,app.Clock,new(new ConfigurationBuilder().Build()),scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>());
        var method=typeof(FinalResultService).GetMethod("Slots",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
        foreach(var module in new[] {"Internship","Thesis"}) {
            var query=(IQueryable<FinalResultSlot>)method.Invoke(service,[module])!;
            var text=query.Where(s=>s.DepartmentId==1).OrderByDescending(s=>s.Id).Skip(20).Take(20).ToQueryString();
            c.That(text.Contains("OFFSET") && text.Contains("FETCH") && text.Contains("RoundId"),"SQL Server translates filtered paged slot query with round identity: "+module);
        }
        c.That(sql.Model.FindEntityType(typeof(InternshipPlacement))!.FindProperty("FinalScore")!.GetColumnType()!.Replace(" ","")=="decimal(4,2)" &&
            sql.Model.FindEntityType(typeof(ThesisGroupMember))!.FindProperty("FinalIndividualScore")!.GetColumnType()!.Replace(" ","")=="decimal(4,2)","SQL model retains decimal(4,2) final-score precision");
        c.That(sql.Database.GetDbConnection().State==System.Data.ConnectionState.Closed,"SQL translation check never opens a native connection");
    }
}

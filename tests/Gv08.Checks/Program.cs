using System.Net;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;
namespace Gv08Checks;
internal static partial class Entry
{
    private static int passed;
    private const string Folder=".qa/test-results/gv08-20261130";
    private sealed record Fixture(string Tag,int Admin,int Teacher,int Employer,int First,int Second,int Outside,int FirstMember,int SecondMember);
    private static void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;Console.WriteLine("PASS GV08: "+name);}
    private static async Task Reject(Func<Task> action,string name){try{await action();}catch(GradingRuleException){Check(true,name);return;}throw new Exception(name);}
    private static async Task<T> Use<T>(TestApp app,Func<CombinedResultService,Task<T>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<CombinedResultService>());}
    private static async Task Act(TestApp app,Func<CombinedResultService,Task> action){using var scope=app.Services.CreateScope();await action(scope.ServiceProvider.GetRequiredService<CombinedResultService>());}
    private static Fixture FixtureData()=>JsonSerializer.Deserialize<Fixture>(File.ReadAllText(".qa/test-results/gv07-20261130/fixture.json"))!;
    private static CombinedPreviewForm Form(int student,CombinedSelection s)=>new(){StudentId=student,InternshipEnrollmentId=s.InternshipEnrollmentId,PlacementId=s.PlacementId,ThesisEnrollmentId=s.ThesisEnrollmentId,GroupMemberId=s.GroupMemberId,Reference="GV08 synthetic authority: explicitly selected official enrollment and published course attempts"};
    public static async Task<int> Main(string[] args)
    {
        try{
            if(args.SequenceEqual(new[]{"--allocation-navigation-read-only"})) { await AllocationNavigationReadOnly();return 0; }
            if(args.SequenceEqual(new[]{"--recruitment-native"}) || args.SequenceEqual(new[]{"--recruitment-browser"})) { await RecruitmentChecks(args[0]=="--recruitment-browser");return 0; }
            if(args.SequenceEqual(new[]{"--recruitment-main-read-only"})) { await RecruitmentMainReadOnly();return 0; }
            if(args.SequenceEqual(new[]{"--contracts"})){Contracts08();return 0;}
            if(args.SequenceEqual(new[]{"--demo-cache-contracts"})){DemoCacheContracts();return 0;}
            if(args.SequenceEqual(new[]{"--main-read-only"})){await MainReadOnly08();return 0;}
            if(args.Length==1&&args[0] is "--demo-prepare" or "--demo-host" or "--demo-stage"){
                await AcceptanceDemo.Run(args[0]);return 0;
            }
            if(args.Length!=1||args[0] is not ("--native" or "--continue" or "--browser" or "--bulk-students" or "--course-scopes" or "--course-picker" or "--source-diff"))throw new Exception("Explicit GV08 mode required");
            var connection=Environment.GetEnvironmentVariable("GV08_SQL_TEST_CONNECTION")??throw new Exception("Guarded shared connection required");
            if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new Exception("Only approved shared database allowed");
            Directory.CreateDirectory(Folder);await Stage3SchemaVerifier.VerifyAsync(connection);
            using var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
            app.AdditionalConfiguration["Internship:FileDirectory"]=Path.GetFullPath(".qa/test-results/gv07-20261130/files");
            app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.GetFullPath(".qa/test-results/gv07-20261130/thesis");
            app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.GetFullPath(".qa/test-results/gv07-20261130/drafts");
            var f=FixtureData();
            if(args[0]=="--source-diff"){await SourceDifference(app,f);return 0;}
            if(args[0]=="--course-picker"){await CoursePicker(app,f);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;}
            if(args[0]=="--course-scopes"){await CourseScopes(app,f);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;}
            if(args[0]=="--bulk-students"){await BulkStudents(app,f);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;}
            if(args[0]=="--browser"){
                var logins=await app.ReadAsync(db=>db.Users.Where(u=>new[]{f.Admin,f.Teacher,f.Employer,f.First}.Contains(u.UserId)).ToDictionaryAsync(u=>u.UserId,u=>u.Email));
                Console.WriteLine("GV08_BROWSER_FIXTURE "+JsonSerializer.Serialize(new{f.First,f.Second,AdminLogin=logins[f.Admin],StudentLogin=logins[f.First],TeacherLogin=logins[f.Teacher],EmployerLogin=logins[f.Employer]}));
                await GradingChecks.BrowserHost.Run(app);return 0;
            }
            await Native(app,f,args[0]=="--continue");Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;
        }catch(Exception e){Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0\n{e}");return 1;}
    }
    private static async Task<CombinedSelection> Selection(TestApp app,int student,int member)
    {
        return await app.ReadAsync(async db=>{
            var placement=await db.InternshipPlacements.Where(p=>p.StudentId==student&&p.FinalScore!=null&&db.AuditLogs.Any(l=>l.EntityName=="FinalResultPublication"&&l.EntityId=="Internship:"+p.PlacementId&&l.ActionType=="Result.Published.v1"))
                .OrderByDescending(p=>p.PlacementId).FirstAsync(); // Test fixture discovery, explicitly confirmed by Form.Reference.
            var round=await db.ThesisGroupMembers.Where(m=>m.GroupMemberId==member).Select(m=>m.ThesisRoundId).SingleAsync();
            var i=await db.CourseEnrollments.Where(e=>e.StudentId==student&&e.InternshipRoundId==placement.InternshipRoundId).Select(e=>e.EnrollmentId).SingleAsync();
            var t=await db.CourseEnrollments.Where(e=>e.StudentId==student&&e.ThesisRoundId==round).Select(e=>e.EnrollmentId).SingleAsync();return new CombinedSelection(i,placement.PlacementId,t,member);
        });
    }
    private static async Task<string> OriginalDigest(TestApp app)=>await app.ReadAsync(async db=>{
        var logs=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName!=CombinedResultService.Entity&&l.EntityName!="UserSession").OrderBy(l=>l.LogId).Select(l=>new{l.LogId,l.EntityName,l.EntityId,l.ActionType,l.DetailDescription}).ToArrayAsync();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(logs))));
    });
    private static async Task Native(TestApp app,Fixture f,bool resume)
    {
        string checkpoint=Path.Combine(Folder,"checkpoint.txt");
        var first=await Selection(app,f.First,f.FirstMember);var second=await Selection(app,f.Second,f.SecondMember);
        File.WriteAllText(Path.Combine(Folder,"selection.json"),JsonSerializer.Serialize(new[]{Form(f.First,first),Form(f.Second,second)}));
        if(!resume||!File.Exists(checkpoint)||File.ReadAllText(checkpoint)!="publication-complete"){
            var original=await OriginalDigest(app);
            Check(CombinedResultService.Calculate(8,6,3,7)==6.60m,"different credits use the weighted formula");
            Check(CombinedResultService.Calculate(8,6,5,5)==7m,"equal credits yield the arithmetic mean");
            Check(CombinedResultService.Calculate(0,0,3,7)==0,"zero is a valid score");
            Check(CombinedResultService.Calculate(0,10,3.25m,6.75m)==6.75m,"fractional credits retain decimal precision");
            Check(CombinedResultService.Calculate(7.20m,7.21m,1,1)==7.21m,"7.205 rounds away from zero only at the final step");
            foreach(var credits in new decimal?[]{null,0,-1,1.234m,1000})await Reject(()=>Task.FromResult(CombinedResultService.Calculate(8,6,credits,7)),"missing or invalid credits rejected: "+credits);
            var detail=await Use(app,s=>s.DetailsAsync(f.Admin,f.First));
            if(detail.Result.RequiresWithdrawal)await Withdraw(app,f.Admin,f.First);
            detail=await Use(app,s=>s.DetailsAsync(f.Admin,f.Second));if(detail.Result.RequiresWithdrawal)await Withdraw(app,f.Admin,f.Second);
            // There are multiple real synthetic attempts; initial selection is never inferred from score order.
            detail=await Use(app,s=>s.DetailsAsync(f.Admin,f.First));
            Check(detail.InternshipEnrollments.Count>1,"fixture retains multiple official internship attempts");
            if(detail.Result.Selection==null)Check(!detail.Result.Ready&&detail.Result.Reason!.Contains("nhiều"),"multiple attempts require an explicit selection");
            var preview=await Use(app,s=>s.PreviewAsync(f.Admin,Form(f.First,first)));
            Check(preview.Result.Source!.Internship.Score==9.01m&&preview.Result.Source.Thesis.Score==7.21m,"GV06 and GV07 remain independent published source scores");
            Check(preview.Result.Source.Final==CombinedResultService.Calculate(9.01m,7.21m,preview.Result.Source.Program.InternshipCredits,preview.Result.Source.Program.ThesisCredits),"credits come from confirmed enrollment program");
            await Reject(()=>Use(app,s=>s.PreviewAsync(f.Teacher,Form(f.First,first))),"Lecturer cannot preview combined publications");
            await Reject(()=>Use(app,s=>s.PreviewAsync(f.Employer,Form(f.First,first))),"Employer cannot preview combined publications");
            await Reject(()=>Use(app,s=>s.PreviewAsync(f.First,Form(f.First,first))),"Student cannot publish their own aggregate");
            await Reject(()=>Use(app,s=>s.PreviewAsync(f.Admin,Form(f.First,first with{GroupMemberId=f.SecondMember}))),"another student's source is rejected");
            await Reject(()=>Use(app,s=>s.PreviewAsync(f.Admin,Form(f.First,first with{InternshipEnrollmentId=second.InternshipEnrollmentId}))),"another student's enrollment is rejected");
            var missing=Form(f.First,first);missing.Reference="";await Reject(()=>Use(app,s=>s.PreviewAsync(f.Admin,missing)),"source selection requires authority reference");
            var expired=await Use(app,s=>s.PreviewAsync(f.Admin,Form(f.First,first)));app.Clock.Advance(TimeSpan.FromMinutes(21));
            await Reject(()=>Act(app,s=>s.PublishAsync(f.Admin,f.First,expired.Token)),"expired preview cannot publish");
            preview=await Use(app,s=>s.PreviewAsync(f.Admin,Form(f.First,first)));
            await Act(app,s=>s.PublishAsync(f.Admin,f.First,preview.Token));
            Check((await Use(app,s=>s.StudentAsync(f.First,f.First))).PublishedScore==preview.Result.Source!.Final,"single confirmation creates own published aggregate");
            await Reject(()=>Act(app,s=>s.PublishAsync(f.Admin,f.First,preview.Token)),"replay cannot duplicate publication");
            await Reject(()=>Use(app,s=>s.StudentAsync(f.First,f.Second)),"Student IDOR is rejected by service");
            await Mutations(app,f,first,preview);
            await Withdraw(app,f.Admin,f.First);
            Check((await Use(app,s=>s.StudentAsync(f.First,f.First))).PublishedScore==null,"withdrawn combined result is hidden immediately");
            await Reject(()=>Use(app,s=>s.StudentExportAsync(f.First,f.First)),"withdrawn combined workbook cannot download");
            await Reject(()=>Act(app,s=>s.PublishAsync(f.Admin,f.First,preview.Token)),"old token stays invalid after withdrawal");
            var p2=await Use(app,s=>s.PreviewAsync(f.Admin,Form(f.Second,second)));await Act(app,s=>s.PublishAsync(f.Admin,f.Second,p2.Token));await Withdraw(app,f.Admin,f.Second);
            var batch=await Use(app,s=>s.PreviewBatchAsync(f.Admin,[f.First,f.Second],"GV08 synthetic batch authority: retained explicit selections"));
            Check(batch.Rows.Count==2&&batch.Rows.All(r=>r.Result.Source!=null),"batch preview binds both individual source snapshots");
            await BatchStale(app,f,second,batch);
            batch=await Use(app,s=>s.PreviewBatchAsync(f.Admin,[f.First,f.Second],"GV08 synthetic batch authority: retained explicit selections"));
            await Act(app,s=>s.PublishBatchAsync(f.Admin,batch.Id));
            Check((await Use(app,s=>s.StudentAsync(f.First,f.First))).PublishedScore!=null&&(await Use(app,s=>s.StudentAsync(f.Second,f.Second))).PublishedScore!=null,"batch confirmation publishes both students atomically");
            await Reject(()=>Act(app,s=>s.PublishBatchAsync(f.Admin,batch.Id)),"batch token cannot replay");
            detail=await Use(app,s=>s.DetailsAsync(f.Admin,f.First));Check(detail.History.Count(h=>h.Action=="Công bố")>=2&&detail.History.Any(h=>h.Action=="Thu hồi"),"append-only history retains old publications and withdrawal");
            Check(await OriginalDigest(app)==original,"all source publication, appraisal and council audit history remains unchanged");
            File.WriteAllText(checkpoint,"publication-complete");
        }
        await HttpAndExport(app,f);await Boundaries(app,f);File.WriteAllText(checkpoint,"publication-complete");
    }
    private static async Task Withdraw(TestApp app,int admin,int student){var d=await Use(app,s=>s.DetailsAsync(admin,student));await Act(app,s=>s.WithdrawAsync(admin,student,new(){Version=d.Result.Version,Reason="GV08 synthetic withdrawal for reviewed replacement",Confirm=true}));}
}

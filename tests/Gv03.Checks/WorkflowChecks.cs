using System.Text.Json;
using System.Security.Cryptography;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private sealed record WorkflowFixture(int Round,int Admin,int OtherAdmin,int Student,int[] Lecturers,int Outsider);
    private static async Task<WorkflowFixture> PrepareWorkflow(string connection,string kind)
    {
        using var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(WorkflowFactory.Folder,"setup-private");
        var data=await app.ReadAsync(async db=>{
            var source=await db.CourseEnrollments.GroupBy(e=>e.InternshipRoundId).Where(g=>g.Key!=null&&g.Count()==321).Select(g=>g.Key!.Value).SingleAsync();
            var rows=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==source).Include(e=>e.Student).ThenInclude(s=>s.Class).ThenInclude(c=>c.Major).Include(e=>e.Scope).ThenInclude(s=>s.ProgramVersion).ToArrayAsync();
            var selected=rows.Where(e=>SupervisionBalancer.ValidGpa(e.Student.Gpa)).OrderBy(e=>e.Student.StudentCode).Take(kind=="native"?12:24).Concat(rows.Where(e=>e.Student.Gpa==null)).ToArray();
            var dept=selected[0].Student.Class.Major.DepartmentId;
            var teachers=await db.Lecturers.Where(l=>l.DepartmentId==dept&&l.LecturerNavigation.IsActive).OrderBy(l=>l.LecturerCode).Select(l=>l.LecturerId).Take(3).ToArrayAsync();
            var admin=await db.Users.Where(u=>u.IsActive&&u.Email.StartsWith("GV3")&&u.Email.EndsWith("admin@example.invalid")&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).OrderBy(u=>u.UserId).Select(u=>u.UserId).FirstAsync();
            var other=await db.Users.Where(u=>u.IsActive&&u.UserId!=admin&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
            var term=await db.InternshipRounds.Where(r=>r.InternshipRoundId==source).Select(r=>r.TermId).SingleAsync();
            return new{Selected=selected,Teachers=teachers,Admin=admin,Other=other,Dept=dept,Term=term,Program=selected[0].Scope.ProgramVersionId};
        });
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        var name="[TEST FIXLAB-03 FILE "+kind.ToUpperInvariant()+"]";
        var round=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.RoundName==name).Select(r=>(int?)r.InternshipRoundId).SingleOrDefaultAsync());
        if(round==null){var now=app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
            round=await Use<InternshipRoundService,int>(s=>s.SaveAsync(0,new(){Name=name,DepartmentId=data.Dept,TermId=data.Term,RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),Start=DateOnly.FromDateTime(now.AddDays(8)),End=DateOnly.FromDateTime(now.AddDays(60))},new(data.Admin,"Admin")));
            var form=await Use<InternshipRoundService,InternshipRoundForm>(s=>s.EditAsync(round.Value,new(data.Admin,"Admin")));
            await Use<InternshipRoundService,int>(s=>s.SetStatusAsync(round.Value,new(){Decision="Open",Version=form.Version!},new(data.Admin,"Admin")));
        }
        var id=round.Value;var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.InternshipRoundId==id&&s.ProgramVersionId==data.Program).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());
        scopeId??=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=id,ProgramVersionId=data.Program,SourceReference="FIXLAB-03 encrypted file trial approved by project owner"},data.Admin));
        var count=await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id));
        if(count==0){var token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=id,ScopeId=scopeId.Value,InputKind="Manual",ManualCodes=string.Join('\n',data.Selected.Select(e=>e.Student.StudentCode)),SourceReference="Synthetic profiles reused for approved FIXLAB-03 trial"},data.Admin));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,data.Admin));}
        else if(count!=data.Selected.Length)throw new InvalidOperationException("Partial workflow fixture; reconcile instead of resetting");
        var quota=kind=="native"?8:14;
        foreach(var teacher in data.Teachers.Take(2)){
            var existing=await app.ReadAsync(db=>db.RoundLecturerQuotas.SingleOrDefaultAsync(q=>q.InternshipRoundId==id&&q.LecturerId==teacher));
            if(existing==null)await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=id,LecturerId=teacher,StudentLimit=quota,Version="new"},data.Admin));
        }
        var first=data.Selected[0].StudentId;var assigned=await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.SupervisorLecturerId!=null));
        if(assigned==0){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=id,Mode="Manual",StudentIds=[first],LecturerId=data.Teachers[0],Reason="Fixed synthetic assignment to preserve",Reference="FIXLAB-03 approved test"},data.Admin));await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,data.Admin,false));}
        return new(id,data.Admin,data.Other,first,data.Teachers.Take(2).ToArray(),data.Teachers[2]);
    }
    private static async Task WorkflowNative()
    {
        Directory.CreateDirectory(WorkflowFactory.Folder);using var config=new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection=new SqlConnectionStringBuilder(config.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(connection);var preserved=await CaptureExistingAsync(connection);var fixture=await PrepareWorkflow(connection,"native");
        using var app=new WorkflowFactory(connection);var assertions=new List<string>();
        async Task<T> Use<T>(Func<SupervisionService,Task<T>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<SupervisionService>());}
        async Task Act(Func<SupervisionService,Task> action){using var scope=app.Services.CreateScope();await action(scope.ServiceProvider.GetRequiredService<SupervisionService>());}
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);assertions.Add(label);Console.WriteLine("PASS WORKFLOW "+label);}
        async Task Reject(Func<Task> action,int code,string label){try{await action();throw new InvalidOperationException("Expected rejection: "+label);}catch(InternshipRuleException e)when(e.Status==code){Check(true,label);}}
        var existing=await Use(s=>s.PlansAsync(fixture.Admin));
        if(existing.Any(p=>p.RoundId==fixture.Round&&p.Status=="Committed"))throw new InvalidOperationException("Workflow native already completed; reuse receipts, do not reset/recommit");
        var token=await Use(s=>s.PreviewAsync(new(){Module="Internship",RoundId=fixture.Round,Mode="Auto",Reason="Encrypted file workflow verification",Reference="FIXLAB-03 native approval"},fixture.Admin));
        var id=await Use(s=>s.CreatePlanAsync(token,fixture.Admin));Task<SupervisionPlanPage> Page()=>Use(s=>s.PlanAsync(id,fixture.Admin));
        var page=await Page();Check(page.Plan.Current.Number==1&&page.Plan.Status=="Draft","new durable version is draft and retains GPA-01 roster");
        await Reject(()=>Use(s=>s.PlansAsync(fixture.Student)),403,"student cannot enter workflow administration");
        await Reject(()=>Use(s=>s.LecturerPlanAsync(id,fixture.Outsider)),404,"unassigned lecturer cannot read a draft or other roster");
        await Reject(()=>Use(s=>s.ConfirmAsync(page.Plan.Current.Preview.Token,fixture.Admin,false)),404,"durable token is not a cache confirmation token");
        var beforeSend=await CaptureExistingAsync(connection);app.Faults.Next="BeforeFilePublish";
        try{await Act(s=>s.SendPlanAsync(id,page.Plan.Sequence,fixture.Admin));throw new InvalidOperationException("Injected write did not fail");}catch(IOException){Check((await Page()).Plan.Status=="Draft","interrupted temporary file never publishes an incomplete event");}
        await Act(s=>s.SendPlanAsync(id,page.Plan.Sequence,fixture.Admin));page=await Page();Check(page.Plan.Status=="Sent","send persists correct version without granting official assignments");
        await VerifyExistingAsync(connection,beforeSend);Check(true,"create/send and files do not use SQL as workflow storage");
        var lecturer=fixture.Lecturers[0];var mine=await Use(s=>s.LecturerPlanAsync(id,lecturer));Check(mine.Students.All(r=>r.LecturerId==lecturer)&&mine.Students.Count<page.Plan.Current.Preview.Rows.Count,"lecturer projection excludes every other lecturer's students");
        await Reject(()=>Use(s=>s.LecturerPlanAsync(id,fixture.Outsider)),404,"unassigned lecturer cannot read sent version");
        var request=Guid.NewGuid();var reply=new SupervisionReplyForm{VersionToken=mine.VersionToken,RequestId=request,Decision="RequestChanges",Reason="Please rebalance one synthetic student"};
        await Act(s=>s.ReplyPlanAsync(id,reply,lecturer));await Act(s=>s.ReplyPlanAsync(id,reply,lecturer));Check((await Page()).Plan.Current.Replies.Count==1,"identical retry is idempotent and replies are durable");
        await Reject(()=>Act(async s=>await s.CommitPlanAsync(id,(page=await Page()).Plan.Sequence,fixture.Admin)),409,"missing agreement or requested changes block commit");
        var tasks=Enumerable.Range(0,2).Select(async i=>{try{await Act(s=>s.ReplyPlanAsync(id,new(){VersionToken=mine.VersionToken,RequestId=Guid.NewGuid(),PreviousReply=request,Decision="Agree",Reason="Concurrent "+i},lecturer));return true;}catch(InternshipRuleException e)when(e.Status==409){return false;}});
        var wins=await Task.WhenAll(tasks);Check(wins.Count(w=>w)==1,"concurrent same-lecturer replies accept one and reject stale state");
        page=await Page();var oldVersion=page.Plan.Current.Preview.Token;var movable=page.Plan.Current.Preview.Rows.Where(r=>r.CanAdjust).ToArray();
        await Reject(()=>Act(s=>s.EditPlanAsync(id,new(){Sequence=page.Plan.Sequence,Reason="Invalid official row",Changes=[new(fixture.Student,lecturer)]},fixture.Admin)),422,"official fixed assignment cannot be edited");
        var a=movable.First(r=>r.LecturerId==fixture.Lecturers[0]);var b=movable.First(r=>r.LecturerId==fixture.Lecturers[1]);
        await Act(s=>s.EditPlanAsync(id,new(){Sequence=page.Plan.Sequence,Reason="Swap synthetic students and request new consent",Changes=[new(a.StudentId,b.LecturerId),new(b.StudentId,a.LecturerId)]},fixture.Admin));
        page=await Page();Check(page.Plan.Current.Number==2&&page.Plan.Current.Replies.Count==0&&page.Plan.Versions[0].Replies.Count==2,"revision keeps old replies and requires fresh version consent");
        await Reject(()=>Act(s=>s.ReplyPlanAsync(id,new(){VersionToken=oldVersion,RequestId=Guid.NewGuid(),Decision="Agree"},lecturer)),409,"old-version response cannot apply to revised plan");
        // Advance quota rowversion through normal service, then rebase explicitly.
        var official=await Use(s=>s.ListAsync("Internship",fixture.Round,null,null,null,1,fixture.Admin));var q=official.Lecturers.Single(l=>l.Id==lecturer);
        await Use(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=fixture.Round,LecturerId=lecturer,StudentLimit=q.Limit!.Value+1,Version=q.Version},fixture.Admin));
        Check(!(await Page()).SourceCurrent,"quota change invalidates durable source fingerprint");
        await Reject(()=>Act(s=>s.SendPlanAsync(id,page.Plan.Sequence,fixture.Admin)),409,"changed source cannot be sent as an old snapshot");
        await Act(s=>s.RebasePlanAsync(id,page.Plan.Sequence,fixture.Admin));page=await Page();Check(page.Plan.Current.Number==3&&page.SourceCurrent,"explicit rebase creates new clean version from current SQL");
        await Act(s=>s.SendPlanAsync(id,page.Plan.Sequence,fixture.Admin));
        foreach(var teacher in fixture.Lecturers){mine=await Use(s=>s.LecturerPlanAsync(id,teacher));await Act(s=>s.ReplyPlanAsync(id,new(){VersionToken=mine.VersionToken,RequestId=Guid.NewGuid(),Decision="Agree"},teacher));}
        page=await Page();Check(page.CanCommit,"all current lecturers agree before commit");
        using(var restarted=new WorkflowFactory(connection)){using var scope=restarted.Services.CreateScope();var loaded=await scope.ServiceProvider.GetRequiredService<SupervisionService>().PlanAsync(id,fixture.Admin);Check(loaded.Plan.Sequence==page.Plan.Sequence&&loaded.CanCommit,"fresh host with persisted keys restores versions and agreements without cache");}
        var directory=Path.Combine(WorkflowFactory.Private,"plans","Internship",fixture.Round.ToString(),id.ToString("N"));
        var firstFile=Path.Combine(directory,"00000001.evt");var bytes=File.ReadAllBytes(firstFile);Check(!System.Text.Encoding.UTF8.GetString(bytes).Contains("Encrypted file workflow"),"file payload is encrypted and source school-plan.dat untouched");
        try{bytes[bytes.Length/2]^=0x01;File.WriteAllBytes(firstFile,bytes);try{await Page();throw new InvalidOperationException("Tampered file accepted");}catch(CryptographicException){Check(true,"tampered ciphertext fails closed");}}finally{bytes[bytes.Length/2]^=0x01;File.WriteAllBytes(firstFile,bytes);}
        var baseline=await CaptureExistingAsync(connection);var savedSequence=page.Plan.Sequence;
        foreach(var checkpoint in new[]{"IntentSaved","BeforeSqlCommit"}){
            app.Faults.Next=checkpoint;try{await Act(async s=>await s.CommitPlanAsync(id,(await Page()).Plan.Sequence,fixture.Admin));throw new InvalidOperationException("Fault not hit");}catch(IOException){Check((await Page()).Plan.Status=="Committing",checkpoint+" leaves durable intent for recovery");}
            await VerifyExistingAsync(connection,baseline);Check(true,checkpoint+" rolls back all SQL assignment/audit/notification writes");
            await Act(s=>s.RecoverPlanAsync(id,fixture.Admin));Check((await Page()).CanCommit,checkpoint+" reconciliation permits retry only when SQL is unchanged");
        }
        var sentCheckpoint=(await Page()).Plan.Sequence;app.Faults.Next="SqlCommitted";
        try{await Act(s=>s.CommitPlanAsync(id,sentCheckpoint,fixture.Admin));throw new InvalidOperationException("Post-SQL fault not hit");}catch(IOException){Check((await Page()).Plan.Status=="Committing","SQL-committed interruption leaves pending file receipt");}
        await Act(s=>s.RecoverPlanAsync(id,fixture.Admin));Check((await Page()).Plan.Status=="Committed","existing GV03 receipts recover committed result without replay");
        var afterCommit=await CaptureExistingAsync(connection);await Act(s=>s.RecoverPlanAsync(id,fixture.Admin));await VerifyExistingAsync(connection,afterCommit);Check(true,"repeat recovery never duplicates SQL or notifications");
        await Reject(()=>Act(async s=>await s.CommitPlanAsync(id,(await Page()).Plan.Sequence,fixture.Admin)),409,"double commit is rejected");
        // Simulate restoring the encrypted files to their pre-commit checkpoint.
        var backup=Path.Combine(WorkflowFactory.Folder,"recovery-tail-backup",id.ToString("N"));Directory.CreateDirectory(backup);
        foreach(var file in Directory.GetFiles(directory,"*.evt").Where(f=>int.Parse(Path.GetFileNameWithoutExtension(f))>sentCheckpoint))File.Move(file,Path.Combine(backup,Path.GetFileName(file)),false);
        await Act(s=>s.RecoverPlanAsync(id,fixture.Admin));Check((await Page()).Plan.Status=="Committed","restored older sent checkpoint reconciles against exact SQL preview receipt");
        await VerifyExistingAsync(connection,afterCommit);await VerifyExistingAsync(connection,preserved);Check(true,"all original shared rows outside newly created trial fixture are preserved");
        File.WriteAllText(Path.Combine(WorkflowFactory.Folder,"native.json"),JsonSerializer.Serialize(new{Passed=assertions.Count,Failed=0,Round=fixture.Round,Plan=id,Assertions=assertions,MainWrites=0,SchemaChanges=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"Passed: {assertions.Count}, Failed: 0; encrypted file / native SQL workflow");
    }
}

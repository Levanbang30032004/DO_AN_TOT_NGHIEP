using System.Net;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;

internal static partial class Entry
{
    private static async Task Native()
    {
        var connection=Environment.GetEnvironmentVariable("GV03_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Shared test connection required.");
        if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only the shared synthetic database is permitted.");
        await Stage3SchemaVerifier.VerifyAsync(connection);
        using var app=new TestApp(connection){UseStage3Sql=true};
        app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(app.TempRoot,"supervision");
        var count=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);count++;Console.WriteLine("PASS GV03 native: "+label);}
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        async Task Reject(Func<Task> action,int status,string label){try{await action();throw new InvalidOperationException(label);}catch(InternshipRuleException e){Check(e.Status==status,label);}}
        var tag="GV3"+Guid.NewGuid().ToString("N")[..8];
        // Scoped synthetic rows in the existing shared database. No database creation,
        // initialization, reset, production source, or real-person fixture is used.
        var f=await app.ReadAsync(async db=>{
            var now=app.Clock.GetUtcNow().UtcDateTime;
            var dept=new Department{DepartmentCode=tag,DepartmentName="Synthetic GV03 faculty"};
            var major=new Major{Department=dept,MajorCode=tag,MajorName="Synthetic GV03 major"};
            var cls=new Class{Major=major,ClassName=tag,CohortYear=tag};
            var term=new AcademicTerm{TermName=tag,AcademicYear=tag,Semester=1,StartDate=DateOnly.FromDateTime(now.AddDays(-30)),EndDate=DateOnly.FromDateTime(now.AddDays(90))};
            var ir=new InternshipRound{Department=dept,Term=term,RoundName=tag,Status="Open",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),InternshipStart=DateOnly.FromDateTime(now.AddDays(8)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(60))};
            var tr=new ThesisRound{Department=dept,Term=term,RoundName=tag,Status="Open",MaxGroupSize=3,TopicProposalEnd=now.AddDays(-2),RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7)};
            db.AddRange(ir,tr,cls);
            var roles=await db.Roles.ToDictionaryAsync(r=>r.RoleCode);
            var users=new List<User>();
            using var hs=app.Services.CreateScope();var hasher=hs.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            foreach(var (name,role) in new[]{("admin","Admin"),("admin2","Admin"),("a","Lecturer"),("b","Lecturer"),("employer","Employer")}.Concat(Enumerable.Range(0,8).Select(i=>("s"+i,"Student")))){
                var u=new User{FullName="Synthetic "+name,Email=tag+name+"@example.invalid",IsActive=true,CreatedAt=now,UserRoles=[new(){Role=roles[role],AssignedAt=now}]};
                u.PasswordHash=hasher.HashPassword(u,TestApp.Password);
                if(role=="Lecturer")u.Lecturer=new(){LecturerCode=tag+name,Department=dept,MaxInternshipQuota=0,MaxThesisQuota=0};
                if(role=="Student")u.Student=new(){StudentCode=tag+name,Class=cls,Gpa=name=="s2"?null:name=="s3"?1.99m:2m,AccumulatedCredits=0};
                if(role=="Employer")u.CompanyCompanyNavigation=new(){CompanyName="Synthetic GV03 employer",VerificationStatus="Approved"};
                users.Add(u);db.Add(u);
            }
            await db.SaveChangesAsync();
            return new{Admin=users[0].UserId,Admin2=users[1].UserId,A=users[2].UserId,B=users[3].UserId,S=users.Skip(5).Select(u=>u.UserId).ToArray(),Round=ir.InternshipRoundId,Thesis=tr.ThesisRoundId,Major=major.MajorId,Department=dept.DepartmentId};
        });
        var cohort=await Use<TrainingCatalogService,int>(s=>s.SaveCohortAsync(new(){Code=tag,Name="Synthetic confirmed cohort"},f.Admin));
        var program=await Use<TrainingCatalogService,int>(s=>s.SaveProgramAsync(new(){Code=tag,Name="Synthetic program",CohortId=cohort,MajorId=f.Major,InternshipCredits=3m,ThesisCredits=7m,SourceReference="Synthetic GV03 rule"},f.Admin));
        var pf=await Use<TrainingCatalogService,TrainingProgramForm>(s=>s.ProgramAsync(program,f.Admin));
        await Use<TrainingCatalogService,int>(s=>s.SetProgramStatusAsync(program,"Approved",pf.Version!,f.Admin));
        for(var i=0;i<f.S.Length;i++){
            var mapping=await Use<TrainingCatalogService,TrainingMappingForm>(s=>s.MappingAsync(tag+"s"+i,f.Admin));mapping.ProgramVersionId=program;mapping.SourceReference="Synthetic verified mapping";
            await Use<TrainingCatalogService,int>(s=>s.SaveMappingAsync(mapping,f.Admin));
        }
        foreach(var (module,round) in new[]{("Internship",f.Round),("Thesis",f.Thesis)}){
            var scope=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module=module,RoundId=round,ProgramVersionId=program,SourceReference="Synthetic verified scope"},f.Admin));
            var preview=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module=module,RoundId=round,ScopeId=scope,InputKind="Manual",ManualCodes=string.Join('\n',Enumerable.Range(0,8).Select(i=>tag+"s"+i)),SourceReference="Synthetic accepted school roster"},f.Admin));
            await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(preview,f.Admin));
            foreach(var id in new[]{f.A,f.B})await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module=module,RoundId=round,LecturerId=id,StudentLimit=2,Version="new"},f.Admin));
        }
        Check(await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==f.Round))==8,"accepted synthetic roster includes null and low GPA without making them eligible");
        SupervisionPreviewForm Manual(int student,int lecturer,bool replace=false,string module="Internship")=>new(){Module=module,RoundId=module=="Internship"?f.Round:f.Thesis,Mode="Manual",StudentIds=[student],LecturerId=lecturer,Reason="Synthetic reasoned assignment",Reference="Synthetic authority",ReplaceExisting=replace};
        async Task<Guid> Preview(SupervisionPreviewForm form,int? actor=null)=>await Use<SupervisionService,Guid>(s=>s.PreviewAsync(form,actor??f.Admin));
        async Task<SupervisionPreview> Review(Guid token,int? actor=null)=>await Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(token,actor??f.Admin));
        async Task Confirm(Guid token,int? actor=null,bool mapping=false)=>await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,actor??f.Admin,mapping));
        var first=await Preview(Manual(f.S[0],f.A));Check((await Review(first)).Rows.Single().Error==null,"eligible student previews without a company or thesis group");await Confirm(first);
        await Reject(()=>Confirm(first),404,"confirmation replay is rejected");
        Check(await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.StudentId==f.S[0]&&e.InternshipRoundId==f.Round&&e.SupervisorLecturerId==f.A&&e.AssignmentSource=="Manual")),"official assignment persists in CourseEnrollments");
        Check(await app.ReadAsync(db=>db.AuditLogs.AnyAsync(a=>a.ActionType=="GV03.SupervisorAssigned"&&a.DetailDescription!.Contains("Synthetic reasoned assignment"))),"assignment reason and source are audited");
        var placement=await app.ReadAsync(async db=>{var p=new InternshipPlacement{StudentId=f.S[0],InternshipRoundId=f.Round,Status="Active",ExternalCompanyName="Synthetic company",ExternalCompanyAddress="Synthetic address"};db.Add(p);await db.SaveChangesAsync();await db.Entry(p).ReloadAsync();return p;});
        Check(placement.SupervisorLecturerId==f.A,"later placement inherits the official supervisor through the SQL trigger");
        foreach(var student in new[]{f.S[2],f.S[3]})Check((await Review(await Preview(Manual(student,f.A)))).Rows.Single().Error!=null,"null or insufficient GPA is rejected at assignment preview");
        var duplicate=Manual(f.S[1],f.A);duplicate.StudentIds=[f.S[1],f.S[1]];Check((await Review(await Preview(duplicate))).Rows.All(r=>r.Error!=null),"duplicate student rows cannot assign twice");
        Check((await Review(await Preview(Manual(f.S[0],f.B)))).Rows.Single().Error!=null,"existing assignments are preserved unless replacement is explicit");
        var replace=await Preview(Manual(f.S[0],f.B,true));await Confirm(replace);
        Check(await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==placement.PlacementId).Select(p=>p.SupervisorLecturerId).SingleAsync())==f.B,"reasoned replacement synchronizes the unassessed placement");
        var quota=(await Use<SupervisionService,SupervisionPage>(s=>s.ListAsync("Internship",f.Round,null,null,null,1,f.Admin))).Lecturers.Single(l=>l.Id==f.B);
        await Reject(()=>Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=f.Round,LecturerId=f.B,StudentLimit=0,Version=quota.Version},f.Admin)),409,"quota cannot fall below assigned student load");
        var stale=await Preview(Manual(f.S[1],f.A));
        await app.ReadAsync(async db=>{var p=await db.Students.FindAsync(f.S[1]);p!.Gpa=1.99m;await db.SaveChangesAsync();return 0;});
        await Reject(()=>Confirm(stale),409,"GPA changed after preview invalidates confirmation");
        await app.ReadAsync(async db=>{var p=await db.Students.FindAsync(f.S[1]);p!.Gpa=2m;await db.SaveChangesAsync();return 0;});
        var auto=Manual(f.S[1],f.A);auto.Mode="Auto";var ap=await Preview(auto);var ar=await Review(ap);
        Check(ar.Rows.Count(r=>r.Error==null)==3&&ar.Rows.Any(r=>r.Error!=null),"automatic allocation fills configured capacity and keeps excess students unassigned");await Confirm(ap);
        var loads=(await Use<SupervisionService,SupervisionPage>(s=>s.ListAsync("Internship",f.Round,null,null,null,1,f.Admin))).Lecturers;
        Check(loads.All(l=>l.Load<=l.Limit)&&loads.Where(l=>l.Id==f.A||l.Id==f.B).All(l=>l.Load==2),"automatic allocation balances loads and never increases quotas");
        var remaining=await app.ReadAsync(db=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==f.Round&&e.SupervisorLecturerId==null&&e.Student.Gpa>=2).Select(e=>e.StudentId).FirstAsync());
        foreach(var q in loads)await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=f.Round,LecturerId=q.Id,StudentLimit=3,Version=q.Version},f.Admin));
        var race1=await Preview(Manual(remaining,f.A));var race2=await Preview(Manual(remaining,f.B),f.Admin2);
        async Task<int> Race(Guid token,int actor){try{await Confirm(token,actor);return 200;}catch(InternshipRuleException e){return e.Status;}}
        var raced=await Task.WhenAll(Race(race1,f.Admin),Race(race2,f.Admin2));
        Check(raced.Order().SequenceEqual(new[]{200,409}),"concurrent Admin confirmations produce one success and one stale conflict");
        await Reject(()=>Review(race2,f.Admin),404,"preview tokens are private to their Admin");
        var ts=Manual(f.S[0],f.A,module:"Thesis");var tp=await Preview(ts);await Confirm(tp);
        tp=await Preview(Manual(f.S[1],f.A,module:"Thesis"));await Confirm(tp);
        var group=await app.ReadAsync(async db=>{var g=new ThesisGroup{GroupName=tag,GroupType="Group",Status="Forming",ThesisRoundId=f.Thesis,CreatedAt=DateTime.UtcNow};db.Add(g);await db.SaveChangesAsync();db.ThesisGroupMembers.AddRange(new ThesisGroupMember{GroupId=g.GroupId,ThesisRoundId=f.Thesis,StudentId=f.S[0],MemberRole="Leader",MemberStatus="Active",JoinedAt=DateTime.UtcNow},new ThesisGroupMember{GroupId=g.GroupId,ThesisRoundId=f.Thesis,StudentId=f.S[1],MemberRole="Member",MemberStatus="Active",JoinedAt=DateTime.UtcNow});await db.SaveChangesAsync();await db.Entry(g).ReloadAsync();return g;});
        Check(group.SupervisorLecturerId==f.A,"a later thesis group inherits the common official supervisor without merging a lecturer roster");
        var both=Manual(f.S[0],f.B,true,"Thesis");both.StudentIds=[f.S[0],f.S[1]];await Confirm(await Preview(both));
        Check(await app.ReadAsync(db=>db.ThesisGroups.Where(g=>g.GroupId==group.GroupId).Select(g=>g.SupervisorLecturerId).SingleAsync())==f.B,"whole-group replacement stays consistent with both official member assignments");
        async Task SqlReject(Func<DoAnDbContext,Task> action,int expected,string label){try{await app.ReadAsync(async db=>{await using var tx=await db.Database.BeginTransactionAsync();await action(db);await tx.RollbackAsync();return 0;});throw new InvalidOperationException(label);}catch(Exception e)when(e is SqlException||e.InnerException is SqlException){var sql=e as SqlException??(SqlException)e.InnerException!;Check(sql.Number==expected,label);}}
        await SqlReject(async db=>{var q=db.CourseEnrollments.Where(e=>e.StudentId==f.S[0]&&e.ThesisRoundId==f.Thesis);await q.ExecuteUpdateAsync(x=>x.SetProperty(e=>e.RegistrationStatus,"Withdrawn"));await q.ExecuteUpdateAsync(x=>x.SetProperty(e=>e.RegistrationStatus,"Enrolled"));},51121,"original enrollment trigger still prevents silently reversing withdrawal");
        await SqlReject(db=>db.ThesisGroups.Where(g=>g.GroupId==group.GroupId).ExecuteUpdateAsync(x=>x.SetProperty(g=>g.SupervisorLecturerId,f.A)),51209,"legacy group writes cannot contradict the official supervisor");
        await app.ReadAsync(async db=>{var p=await db.InternshipPlacements.FindAsync(placement.PlacementId);p!.Status="Completed";p.FinalScore=8m;await db.SaveChangesAsync();return 0;});
        var aq=(await Use<SupervisionService,SupervisionPage>(s=>s.ListAsync("Internship",f.Round,null,null,null,1,f.Admin))).Lecturers.Single(l=>l.Id==f.A);
        await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=f.Round,LecturerId=f.A,StudentLimit=5,Version=aq.Version},f.Admin));
        var hist=await Preview(Manual(f.S[0],f.A,true));
        try{await Confirm(hist);throw new InvalidOperationException("History must reject replacement");}catch(SqlException e){Check(e.Number==51207,"completed internship history prevents reassignment and rolls back");}
        using var admin=app.Client();using var studentClient=app.Client();using var aClient=app.Client();using var bClient=app.Client();using var employer=app.Client();using var guest=app.Client();
        foreach(var (client,name) in new[]{(admin,"admin"),(studentClient,"s0"),(aClient,"a"),(bClient,"b"),(employer,"employer")})Check(Checks.Redirect(await Checks.LoginInto(client,tag+name)),"real cookie sign-in for "+name);
        Check((await admin.GetAsync("/Admin/Supervision?module=Internship&roundId="+f.Round)).StatusCode==HttpStatusCode.OK,"Admin supervision Razor view renders on native SQL");
        Check((await admin.PostAsync("/Admin/Supervision/Quota",Checks.Form(("Module","Internship"),("RoundId",f.Round.ToString())))).StatusCode==HttpStatusCode.BadRequest,"quota POST enforces CSRF");
        foreach(var client in new[]{studentClient,aClient,employer,guest})Check(Checks.Denied(await client.GetAsync("/Admin/Supervision")),"other roles cannot access Admin supervision");
        var own=Checks.Decode(await studentClient.GetStringAsync("/Student/Supervision?studentId="+f.S[1]));
        Check(own.Contains(tag+"s0")&&!own.Contains(tag+"s1"),"Student sees only their own assignments despite forged query identity");
        var mine=Checks.Decode(await bClient.GetStringAsync("/Lecturer/Supervision?lecturerId="+f.A));
        Check(mine.Contains(tag+"s0"),"Lecturer sees assigned students using their authenticated identity");
        Check(Checks.Denied(await aClient.GetAsync("/Student/Supervision")),"Lecturer cannot enter Student supervision");
        var export=await Use<SupervisionService,byte[]>(s=>s.ExportAsync("Internship",f.Round,null,f.Admin));
        using(var wb=new XLWorkbook(new MemoryStream(export)))Check(wb.Worksheet(1).LastRowUsed()!.RowNumber()==9,"export includes the full scoped roster");
        SupervisionPreviewForm School(string status="Enrolled",bool formula=false){
            using var wb=new XLWorkbook();var ws=wb.AddWorksheet("School");var headers=new[]{"StudentCode","LecturerCodeOrName","Module","RoundId","RegistrationStatus"};
            for(var i=0;i<headers.Length;i++)ws.Cell(1,i+1).Value=headers[i];
            ws.Cell(2,1).Value=tag+"s7";if(formula)ws.Cell(2,1).FormulaA1="1+1";ws.Cell(2,2).Value="Thầy Synthetic a";ws.Cell(2,3).Value="Thesis";ws.Cell(2,4).Value=f.Thesis.ToString();ws.Cell(2,5).Value=status;
            var bytes=new MemoryStream();wb.SaveAs(bytes);bytes.Position=0;return new(){Module="Thesis",RoundId=f.Thesis,Mode="School",Reason="Synthetic school allocation",Reference="Synthetic school decision",File=new FormFile(bytes,0,bytes.Length,"File","synthetic.xlsx")};
        }
        var school=await Preview(School());Check((await Review(school)).Rows.Single().Error==null,"Excel matches a unique normalized lecturer name and validates module and round");
        await Reject(()=>Confirm(school),422,"name mapping requires explicit Admin confirmation");await Confirm(school,mapping:true);
        Check((await Review(await Preview(School("Reserved")))).Rows.Single().Error!=null,"reserved source rows cannot become official assignments");
        await Reject(()=>Preview(School(formula:true)),422,"assignment Excel formulas are rejected");
        await SqlReject(db=>db.CourseEnrollments.Where(e=>e.StudentId==f.S[6]&&e.ThesisRoundId==f.Thesis).ExecuteUpdateAsync(x=>x.SetProperty(e=>e.SupervisorLecturerId,f.B).SetProperty(e=>e.AssignedByUserId,f.Admin).SetProperty(e=>e.AssignedAt,DateTime.UtcNow).SetProperty(e=>e.AssignmentSource,"Manual").SetProperty(e=>e.AssignmentReason,"Synthetic quota attack").SetProperty(e=>e.AssignmentReference,"Synthetic")),51206,"native SQL trigger independently blocks assignments over quota");
        Check(await app.ReadAsync(db=>db.ThesisGroups.CountAsync(g=>g.ThesisRoundId==f.Thesis))==1,"school supervision never creates one large thesis group per lecturer");
        Console.WriteLine($"Passed: {count}, Failed: 0, Skipped: 0");
    }
}

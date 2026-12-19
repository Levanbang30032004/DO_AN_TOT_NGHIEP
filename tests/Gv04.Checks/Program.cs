using System.Net;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv04Checks;

internal static partial class Entry
{
    public static async Task<int> Main(string[] args){
        try{
            if(args.SequenceEqual(new[]{"--partner-position","--allow-isolated-test-writes"})){await PartnerPosition();return 0;}
            if(args.SequenceEqual(new[]{"--native-shared","--allow-test-database-writes"})){await Native();return 0;}
            if(args.SequenceEqual(new[]{"--invariants-shared","--allow-test-database-writes"})){await Invariants();return 0;}
            if(args.SequenceEqual(new[]{"--browser-shared","--allow-test-database-writes"})){await Browser();return 0;}
            if(args.SequenceEqual(new[]{"--contracts","--verify-old-add-gv04"})){Contracts();return 0;}
            if(args.SequenceEqual(new[]{"--main-read-only","--owner-authorized"})){await MainReadOnly();return 0;}
            throw new InvalidOperationException("Explicit native/browser/contracts scope required.");
        }catch(Exception e){Console.Error.WriteLine($"GV04 STOP: {e.GetType().Name}; SQL={(e as SqlException)?.Number??(e.InnerException as SqlException)?.Number}; {e.Message}; {e.InnerException?.Message}\n{e.StackTrace}");return 1;}
    }
    private static string SharedConnection(){var c=Environment.GetEnvironmentVariable("GV04_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Guarded shared connection required.");if(new SqlConnectionStringBuilder(c).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only the approved shared synthetic database is allowed.");return c;}
    private static TestApp App(string connection){var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(app.TempRoot,"supervision");app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(app.TempRoot,"internship-files");return app;}
    private static async Task Native()
    {
        var connection=SharedConnection();await Stage3SchemaVerifier.VerifyAsync(connection);using var app=App(connection);var passed=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);passed++;Console.WriteLine("PASS GV04 native: "+label);}
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        async Task Reject(Func<Task> action,int status,string label){try{await action();throw new InvalidOperationException(label);}catch(InternshipRuleException e){Check(e.Status==status,label);}}
        var tag="G4"+Guid.NewGuid().ToString("N")[..8];
        var f=await app.ReadAsync(async db=>{
            var now=app.Clock.GetUtcNow().UtcDateTime;var dept=new Department{DepartmentCode=tag,DepartmentName="Synthetic GV04 faculty"};var major=new Major{Department=dept,MajorCode=tag,MajorName="Synthetic GV04 major"};var cls=new Class{Major=major,ClassName=tag,CohortYear=tag};
            var term=new AcademicTerm{TermName=tag,AcademicYear=tag,Semester=1,StartDate=DateOnly.FromDateTime(now.AddDays(-30)),EndDate=DateOnly.FromDateTime(now.AddDays(90))};var round=new InternshipRound{Department=dept,Term=term,RoundName=tag,Status="Open",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),InternshipStart=DateOnly.FromDateTime(now.AddDays(1)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(60))};db.AddRange(cls,round);
            var roles=await db.Roles.ToDictionaryAsync(r=>r.RoleCode);var users=new List<User>();using var hs=app.Services.CreateScope();var hasher=hs.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            foreach(var (name,role) in new[]{("admin","Admin"),("admin2","Admin"),("lecturer","Lecturer"),("owner2","Employer")}.Concat(Enumerable.Range(0,8).Select(i=>("s"+i,"Student")))){
                var u=new User{Email=tag+name+"@example.invalid",FullName="Synthetic "+name,IsActive=true,CreatedAt=now,UserRoles=[new(){Role=roles[role],AssignedAt=now}]};u.PasswordHash=hasher.HashPassword(u,TestApp.Password);
                if(role=="Student")u.Student=new(){StudentCode=tag+name,Class=cls,Gpa=name=="s5"?null:name=="s6"?1.99m:2m,AccumulatedCredits=0,Skills="C# SQL"};
                if(role=="Lecturer")u.Lecturer=new(){LecturerCode=tag,Department=dept,MaxInternshipQuota=0,MaxThesisQuota=0};db.Add(u);users.Add(u);
            }
            await db.SaveChangesAsync();return new{Tag=tag,Admin=users[0].UserId,Admin2=users[1].UserId,Lecturer=users[2].UserId,Owner2=users[3].UserId,Students=users.Skip(4).Select(u=>u.UserId).ToArray(),Major=major.MajorId,Round=round.InternshipRoundId,Department=dept.DepartmentId};
        });
        var cohort=await Use<TrainingCatalogService,int>(s=>s.SaveCohortAsync(new(){Code=tag,Name="Synthetic cohort"},f.Admin));
        var program=await Use<TrainingCatalogService,int>(s=>s.SaveProgramAsync(new(){Code=tag,Name="Synthetic verified program",CohortId=cohort,MajorId=f.Major,InternshipCredits=3m,ThesisCredits=7m,SourceReference="Synthetic training authority"},f.Admin));
        var pf=await Use<TrainingCatalogService,TrainingProgramForm>(s=>s.ProgramAsync(program,f.Admin));await Use<TrainingCatalogService,int>(s=>s.SetProgramStatusAsync(program,"Approved",pf.Version!,f.Admin));
        for(var i=0;i<8;i++){var mapping=await Use<TrainingCatalogService,TrainingMappingForm>(s=>s.MappingAsync(tag+"s"+i,f.Admin));mapping.ProgramVersionId=program;mapping.SourceReference="Synthetic source mapping";await Use<TrainingCatalogService,int>(s=>s.SaveMappingAsync(mapping,f.Admin));}
        var scopeId=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=f.Round,ProgramVersionId=program,SourceReference="Synthetic scope"},f.Admin));
        var enrollmentToken=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=f.Round,ScopeId=scopeId,InputKind="Manual",ManualCodes=string.Join('\n',Enumerable.Range(0,8).Where(i=>i!=5).Select(i=>tag+"s"+i)),SourceReference="Synthetic official roster"},f.Admin));
        await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(enrollmentToken,f.Admin));
        await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=f.Round,LecturerId=f.Lecturer,StudentLimit=12,Version="new"},f.Admin));
        var st=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=f.Round,Mode="Manual",StudentIds=f.Students.Take(5).ToArray(),LecturerId=f.Lecturer,Reason="Synthetic GV03 official supervision",Reference="Synthetic authority"},f.Admin));await Use<SupervisionService,int>(s=>s.ConfirmAsync(st,f.Admin,false));
        using(var scope=app.Services.CreateScope())scope.ServiceProvider.GetRequiredService<SupervisionDraftStore>().Save(new("synthetic-source",DateTime.UtcNow,f.Students.Select((id,i)=>new SchoolSupervisionRow(id,f.Lecturer,"Synthetic lecturer",i==5?"Reserved":"Enrolled",null)).ToArray(),tag+" combined course",20,["Internship","Thesis"]));
        var saved=await Use<InternshipPartnerService,PartnerSaved>(s=>s.SaveAsync(0,new(){Name=tag+" Partner A",Industry="Software",Contact="Synthetic contact",CreateAccount=true,LoginEmail=tag+"owner1@example.invalid"},f.Admin));
        var company1=saved.Id;var bytes=app.Services.GetRequiredService<StudentHandoverStore>().Take(f.Admin,saved.HandoverId)!;string password1;
        using(var wb=new XLWorkbook(new MemoryStream(bytes)))password1=wb.Worksheet(1).Cell(2,3).GetString();System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);
        var owner1=await app.ReadAsync(db=>db.Companies.Where(c=>c.CompanyId==company1).Select(c=>c.EmployerUserId!.Value).SingleAsync());
        Check(company1<0&&company1!=owner1,"partner identity is independent from Employer identity without a new table");
        var accountless=await Use<InternshipPartnerService,PartnerSaved>(s=>s.SaveAsync(0,new(){Name=tag+" Partner B",Industry="Software"},f.Admin));var company2=accountless.Id;
        Check(await app.ReadAsync(db=>db.Companies.AnyAsync(c=>c.CompanyId==company2&&c.EmployerUserId==null)),"school can manage a real-source partner before issuing a website account");
        var cd=await Use<InternshipPartnerService,PartnerDetails>(s=>s.DetailsAsync(company2,f.Admin));cd.Form.ExistingEmployerUserId=f.Owner2;await Use<InternshipPartnerService,PartnerSaved>(s=>s.SaveAsync(company2,cd.Form,f.Admin));
        Check(await app.ReadAsync(db=>db.Companies.AnyAsync(c=>c.CompanyId==company2&&c.EmployerUserId==f.Owner2)),"explicit link reuses an existing Employer account and preserves company identity");
        await Reject(()=>Use<InternshipPartnerService,PartnerSaved>(s=>s.SaveAsync(0,new(){Name=tag+" Partner A"},f.Admin)),409,"duplicate partner name is blocked");
        await Reject(()=>Use<InternshipPartnerService,PartnerPage>(s=>s.ListAsync(null,null,1,f.Lecturer)),403,"Lecturer cannot manage partner companies");
        async Task<int> Position(int company,string label,int quota)=>await Use<InternshipPartnerService,int>(s=>s.SavePositionAsync(company,0,new(){RoundId=f.Round,Title=tag+label,Description="Synthetic tasks",Requirements="C# SQL",Quota=quota,Deadline=app.Clock.GetUtcNow().AddDays(3).UtcDateTime.AddHours(7),TargetMajorId=f.Major,AllocationEnabled=true},f.Admin));
        var pos1=await Position(company1," A",2);var pos2=await Position(company2," B",2);
        AllocationForm Manual(int student,int position,bool demo=false)=>new(){RoundId=f.Round,Mode="Manual",StudentIds=[student],PositionId=position,Demo=demo,Reason="Synthetic school allocation",Reference="Synthetic allocation source"};
        async Task<Guid> Preview(AllocationForm form,int? actor=null)=>await Use<InternshipAllocationService,Guid>(s=>s.PreviewAsync(form,actor??f.Admin));
        async Task<AllocationPreview> Review(Guid token,int? actor=null)=>await Use<InternshipAllocationService,AllocationPreview>(s=>s.PreviewAsync(token,actor??f.Admin));
        async Task Confirm(Guid token,int? actor=null)=>await Use<InternshipAllocationService,int>(s=>s.ConfirmAsync(token,actor??f.Admin));
        async Task<InternshipPlacement> Placement(int student)=>await app.ReadAsync(db=>db.InternshipPlacements.AsNoTracking().Where(p=>p.StudentId==student&&p.InternshipRoundId==f.Round&&p.Status!="Dropped").SingleAsync());
        async Task Decide(InternshipPlacement p,string decision,int actor,string role,string? reason=null)=>await Use<InternshipAllocationService,int>(s=>s.DecideAsync(p.PlacementId,new(){Version=PlacementVersion(p),Decision=decision,Reason=reason,SupervisorName="Synthetic workplace mentor"},actor,role));
        Check((await Review(await Preview(Manual(f.Students[5],pos1)))).Rows.Single().Error!=null,"missing GPA/enrollment cannot pass official allocation");
        Check((await Review(await Preview(Manual(f.Students[6],pos1)))).Rows.Single().Error!=null,"GPA below 2 is blocked despite official roster membership");
        Check((await Review(await Preview(Manual(f.Students[7],pos1)))).Rows.Single().Error!=null,"official GV03 supervision is mandatory");
        var first=await Preview(Manual(f.Students[0],pos1));Check((await Review(first)).Rows.Single().Error==null,"eligible student previews without an internship application");await Confirm(first);
        var p0=await Placement(f.Students[0]);Check(p0.Status=="PendingApproval"&&p0.PlacementSource=="School"&&p0.ApplicationId==null&&p0.CourseEnrollmentId!=null&&p0.SupervisorLecturerId==f.Lecturer,"school allocation creates a pending placement with official enrollment and supervisor, without a fake application");
        await Reject(()=>Confirm(first),404,"confirmation replay cannot create a duplicate placement");
        var selfPdf=Encoding.ASCII.GetBytes("%PDF-1.4\nSynthetic local CV\n%%EOF");
        var application=await Use<InternshipRecruitmentService,int>(s=>s.ApplyAsync(pos1,new(){Cv=new FormFile(new MemoryStream(selfPdf),0,selfPdf.Length,"Cv","synthetic.pdf")},new(f.Students[1],AppRoles.Student)));
        var applicationRow=(await Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(s=>s.ApplicationsAsync(new(f.Students[1],AppRoles.Student),null,f.Round,1))).Rows.Single();
        await Use<InternshipRecruitmentService,int>(s=>s.DecideApplicationAsync(application,new(){Version=applicationRow.Version,Decision="Confirmed"},new(owner1,AppRoles.Employer)));
        Check(await app.ReadAsync(db=>InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==pos1))==2,"self recruitment and pending school allocation share one capacity counter");
        var selfPlacement=await Placement(f.Students[1]);Check(selfPlacement.CompanyId==company1&&selfPlacement.PlacementSource=="Application"&&selfPlacement.PositionId==pos1,"self recruitment uses the actual partner key and retains its real application");
        Check((await Review(await Preview(Manual(f.Students[2],pos1)))).Rows.Single().Error!=null,"school preview counts the pending reserved seat and rejects full positions");
        var posForm=await Use<InternshipPartnerService,PartnerPositionForm>(s=>s.PositionAsync(company1,pos1,f.Admin));posForm.Quota=1;
        await Reject(()=>Use<InternshipPartnerService,int>(s=>s.SavePositionAsync(company1,pos1,posForm,f.Admin)),409,"Admin cannot lower quota below shared occupancy");
        await Reject(()=>Decide(p0,"Rejected",f.Owner2,AppRoles.Employer,"Synthetic wrong owner"),404,"another Employer cannot decide a school placement");
        await Reject(()=>Decide(p0,"Rejected",owner1,AppRoles.Employer),422,"rejection requires a reason");await Decide(p0,"Rejected",owner1,AppRoles.Employer,"Synthetic capacity refusal");
        Check(await app.ReadAsync(db=>InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==pos1))==1,"rejection releases only its reserved seat");
        Check(await app.ReadAsync(db=>db.InternshipPlacements.AnyAsync(p=>p.PlacementId==p0.PlacementId&&p.Status=="Dropped"&&p.EmployerDecision=="Rejected")),"rejected allocation remains in immutable history");
        await Confirm(await Preview(Manual(f.Students[0],pos2)));var second=await Placement(f.Students[0]);Check(second.PlacementId!=p0.PlacementId,"reallocation creates a new result while preserving the rejected row");
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Students[0]))!.Gpa=1.99m;await db.SaveChangesAsync();return 0;});
        await Reject(()=>Decide(second,"Accepted",f.Owner2,AppRoles.Employer),409,"Employer acceptance rechecks changed GPA and official scope");
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Students[0]))!.Gpa=2m;await db.SaveChangesAsync();return 0;});await Decide(second,"Accepted",f.Owner2,AppRoles.Employer);
        var accepted=await Placement(f.Students[0]);Check(accepted.Status=="Active"&&accepted.EmployerDecision=="Accepted"&&accepted.EmployerDecisionByUserId==f.Owner2,"valid Employer reception activates the existing diary/report workflow");
        var subject=await Use<EvaluationService,EvaluationSelection>(s=>s.SelectAsync("InternshipStudent",accepted.PlacementId,null,new(f.Owner2,AppRoles.Employer)));
        Check(subject.Subject.EvaluatorType=="Enterprise","Employer grading authority follows linked user identity while score formulas stay unchanged");
        await Decide(selfPlacement,"Cancelled",f.Admin,AppRoles.Admin,"Synthetic reassignment source change");
        Check(await app.ReadAsync(db=>InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==pos1))==0,"Admin cancellation also releases self-recruitment placement capacity");
        async Task<int> Race(Guid token,int actor){try{await Confirm(token,actor);return 200;}catch(InternshipRuleException e){return e.Status;}}
        var race1=await Preview(Manual(f.Students[2],pos2));var race2=await Preview(Manual(f.Students[3],pos2),f.Admin2);
        var raced=await Task.WhenAll(Race(race1,f.Admin),Race(race2,f.Admin2));Check(raced.Order().SequenceEqual(new[]{200,409}),"two Admins competing for the last place produce one success and one stale conflict");
        Check(await app.ReadAsync(db=>InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==pos2))==2,"concurrency never exceeds configured quota");
        await Reject(()=>Review(race2,f.Admin),404,"preview token is private to its Admin");
        var stale=await Preview(Manual(f.Students[4],pos1));var changed=await Use<InternshipPartnerService,PartnerPositionForm>(s=>s.PositionAsync(company1,pos1,f.Admin));changed.Quota=3;await Use<InternshipPartnerService,int>(s=>s.SavePositionAsync(company1,pos1,changed,f.Admin));
        await Reject(()=>Confirm(stale),409,"quota/rowversion change invalidates an earlier preview");
        var demo=await Preview(Manual(f.Students[5],pos1,true));Check((await Review(demo)).Rows.Single().Error==null,"demo preview can use a provisional GV03 supervisor without inventing academic data");
        await Reject(()=>Confirm(demo),409,"demo preview can never be confirmed as an official placement");
        using(var book=new XLWorkbook(new MemoryStream(await Use<InternshipAllocationService,byte[]>(s=>s.ExportPreviewAsync(demo,f.Admin)))))Check(book.Worksheet(1).Name=="DuKienTrinhDien","demo export is explicitly labelled provisional");
        var before=await app.ReadAsync(db=>db.InternshipPlacements.CountAsync());var fault=await Preview(Manual(f.Students[4],pos1));app.Commands.FailAudit=true;
        try{try{await Confirm(fault);throw new InvalidOperationException("Expected injected audit failure");}catch(DbUpdateException e)when(e.InnerException is SqlException{Number:51297}){Check(true,"native audit failure is not reported as success");}}finally{app.Commands.FailAudit=false;}
        Check(await app.ReadAsync(db=>db.InternshipPlacements.CountAsync())==before,"audit failure rolls back the placement and all notifications");
        var seedDiary=await app.ReadAsync(async db=>{var r=await db.InternshipRounds.FindAsync(f.Round);var diary=new InternshipDiary{PlacementId=accepted.PlacementId,WeekNumber=1,StartDate=r!.InternshipStart,EndDate=r.InternshipStart,TasksPerformed="Synthetic existing work",SubmittedAt=DateTime.UtcNow};db.Add(diary);await db.SaveChangesAsync();return diary.DiaryId;});
        await Reject(()=>Decide(accepted,"Cancelled",f.Admin,AppRoles.Admin,"Synthetic history attempt"),409,"placement with existing work cannot be cancelled/reassigned");
        using var admin=app.Client();using var studentClient=app.Client();using var employer1=app.Client();using var employer2=app.Client();using var lecturer=app.Client();using var guest=app.Client();
        foreach(var (client,name,password) in new[]{(admin,"admin",TestApp.Password),(studentClient,"s0",TestApp.Password),(employer1,"owner1",password1),(employer2,"owner2",TestApp.Password),(lecturer,"lecturer",TestApp.Password)})Check(Checks.Redirect(await Checks.LoginInto(client,tag+name,password)),"actual cookie login: "+name);
        foreach(var url in new[]{"/Admin/Partners","/Admin/Partners/"+company1,"/Admin/Partners/"+company1+"/Position/"+pos1,"/Admin/InternshipAllocation?roundId="+f.Round})Check((await admin.GetAsync(url)).StatusCode==HttpStatusCode.OK,"Admin native Razor renders "+url.Split('?')[0]);
        Check((await admin.PostAsync("/Admin/InternshipAllocation/Preview",Checks.Form(("RoundId",f.Round.ToString())))).StatusCode==HttpStatusCode.BadRequest,"allocation POST requires CSRF");
        foreach(var client in new[]{studentClient,employer1,lecturer,guest})Check(Checks.Denied(await client.GetAsync("/Admin/InternshipAllocation")),"other roles cannot enter Admin allocation");
        var own=Checks.Decode(await studentClient.GetStringAsync("/Student/Allocations?studentId="+f.Students[1]));Check(own.Contains(tag+"s0")&&!own.Contains(tag+"s1"),"Student sees only their own company allocation despite forged identity");
        var em=Checks.Decode(await employer2.GetStringAsync("/Employer/Allocations?companyId="+company1));Check(em.Contains(tag+"s0")&&!em.Contains(tag+"s1"),"Employer scope follows linked account rather than company PK or forged query");
        Check((await studentClient.GetAsync("/Student/Internships/Placement/"+accepted.PlacementId)).StatusCode==HttpStatusCode.OK,"accepted placement connects to existing diary/report screen");
        Check((await lecturer.GetAsync("/Lecturer/Allocations")).StatusCode==HttpStatusCode.OK,"Lecturer sees supervised placements and unallocated official students");
        await Reject(()=>Use<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(pos2,new(owner1,AppRoles.Employer))),404,"legacy position management respects new company ownership");
        var history=await Use<InternshipPartnerService,PartnerDetails>(s=>s.DetailsAsync(company1,f.Admin));Check(history.History.Any(h=>h.ActionType=="GV04.Rejected"),"partner history includes acceptance/rejection lifecycle");
        using(var book=new XLWorkbook(new MemoryStream(await Use<InternshipAllocationService,byte[]>(s=>s.ExportAsync(f.Round,company2,null,f.Lecturer,f.Admin)))))Check(book.Worksheet(1).LastRowUsed()!.RowNumber()>=2,"scoped Excel export includes assigned students");
        var auto=new AllocationForm{RoundId=f.Round,Mode="Auto",StudentIds=[f.Students[1],f.Students[4]],Reason="Synthetic balanced allocation",Reference="Synthetic authority"};var automatic=await Review(await Preview(auto));Check(automatic.Rows.All(r=>r.Error==null)&&automatic.Rows.All(r=>r.PositionId==pos1),"automatic allocation uses remaining compatible capacity and preserves existing placements");
        Check(await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.StudentId==f.Students[5]))==0&&await app.ReadAsync(db=>db.Students.Where(s=>s.StudentId==f.Students[5]).Select(s=>s.Gpa).SingleAsync())==null,"demo keeps reserved student academic data and missing enrollment untouched");
        Console.WriteLine("GV04_SYNTHETIC_FIXTURE "+JsonSerializer.Serialize(new{f.Tag,f.Admin,f.Admin2,f.Lecturer,f.Owner2,f.Round,f.Major,Company1=company1,Company2=company2,Position1=pos1,Position2=pos2}));
        Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
    }
    private static string PlacementVersion(InternshipPlacement p)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{p.PlacementId,p.Status,p.SupervisorLecturerId,p.PositionId,p.PlacementSource,p.EmployerDecision,RowVersion=Convert.ToHexString(p.RowVersion)}))));
}

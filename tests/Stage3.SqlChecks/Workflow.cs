using System.Net;
using System.Globalization;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage3Checks;

internal static partial class Entry
{
    private static async Task Workflow(string connection,Action<bool,string> check,bool browser=false)
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("vi-VN");
        using var app=new TestApp(connection){UseStage3Sql=true};
        var tag="S3"+Guid.NewGuid().ToString("N")[..8];
        var f=await app.ReadAsync(async db=> {
            if(db.Database.ProviderName!="Microsoft.EntityFrameworkCore.SqlServer"||!db.Stage3Enabled)throw new InvalidOperationException("Native verified schema required.");
            var now=app.Clock.GetUtcNow().UtcDateTime;
            var dept=new Department{DepartmentCode=tag,DepartmentName="Synthetic Stage3 department"};
            var major=new Major {Department=dept,MajorCode=tag,MajorName="Synthetic Stage3 major"};
            var group=new Class {Major=major,ClassName=tag};db.Add(group);
            var term=new AcademicTerm {AcademicYear=tag,Semester=1,TermName="Synthetic Stage3 term",StartDate=DateOnly.FromDateTime(now.AddDays(-30)),EndDate=DateOnly.FromDateTime(now.AddDays(90))};
            var round=new InternshipRound {Department=dept,Term=term,RoundName=tag+" internship",Status="Open",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),InternshipStart=DateOnly.FromDateTime(now.AddDays(8)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(60))};
            var thesis=new ThesisRound {Department=dept,Term=term,RoundName=tag+" thesis",Status="Open",MaxGroupSize=3,TopicProposalEnd=now.AddDays(-3),RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7)};
            db.Add(round);db.Add(thesis);
            var roles=await db.Roles.ToDictionaryAsync(r=>r.RoleCode);var users=new List<User>();
            using var hashingScope=app.Services.CreateScope();var hasher=hashingScope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            foreach(var (name,role) in new[]{("admin",AppRoles.Admin),("admin2",AppRoles.Admin),("student",AppRoles.Student),("peer",AppRoles.Student),("lecturer",AppRoles.Lecturer),("employer",AppRoles.Employer)}) {
                var u=new User {Email=tag+name+"@example.invalid",FullName="Synthetic "+name,IsActive=true,CreatedAt=now,UserRoles=[new(){Role=roles[role],AssignedAt=now}]};
                u.PasswordHash=hasher.HashPassword(u,TestApp.Password);
                if(role==AppRoles.Student)u.Student=new(){StudentCode=tag+name,Class=group,Gpa=name=="student"?2m:1.99m,AccumulatedCredits=0};
                if(role==AppRoles.Lecturer)u.Lecturer=new(){LecturerCode=tag,Department=dept,MaxInternshipQuota=0,MaxThesisQuota=0};
                if(role==AppRoles.Employer)u.CompanyCompanyNavigation=new(){CompanyName="Synthetic Stage3 employer",VerificationStatus="Approved"};
                db.Add(u);users.Add(u);
            }
            for(var i=0;i<24;i++)db.Users.Add(new(){Email=tag+"extra"+i+"@example.invalid",FullName="Synthetic roster "+i,PasswordHash="synthetic-not-a-login",IsActive=true,CreatedAt=now,UserRoles=[new(){Role=roles[AppRoles.Student]}],Student=new(){StudentCode=tag+i.ToString("D2"),Class=group,Gpa=2m,AccumulatedCredits=0}});
            await db.SaveChangesAsync();
            return new{Admin=users[0].UserId,Admin2=users[1].UserId,Student=users[2].UserId,Peer=users[3].UserId,Major=major.MajorId,Round=round.InternshipRoundId,Thesis=thesis.ThesisRoundId};
        });
        if(browser) {
            Directory.CreateDirectory(app.TempRoot);var file=Path.Combine(app.TempRoot,"synthetic-enrollments.xlsx");
            using(var book=new XLWorkbook()){var sheet=book.AddWorksheet("DanhSach");var headers=new[]{"MaSinhVien","HocPhan","MaDot","KhoaDaoTao"};for(var i=0;i<4;i++)sheet.Cell(1,i+1).Value=headers[i];
                for(var i=0;i<2;i++){sheet.Cell(i+2,1).Value=tag+(i==0?"student":"peer");sheet.Cell(i+2,2).Value="Internship";sheet.Cell(i+2,3).Value=f.Round.ToString();sheet.Cell(i+2,4).Value=tag;}book.SaveAs(file);}
            Console.WriteLine("STAGE3_FIXTURE "+System.Text.Json.JsonSerializer.Serialize(new{Tag=tag,f.Major,f.Round,f.Thesis,ExcelPath=file}));
            await GradingChecks.BrowserHost.Run(app);return;
        }
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull {using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        async Task Reject(Func<Task> action,int status,string label) {try{await action();check(false,label);}catch(InternshipRuleException e){check(e.Status==status,label);}}
        using var admin=app.Client();using var admin2=app.Client();using var student=app.Client();using var lecturer=app.Client();using var employer=app.Client();using var guest=app.Client();
        foreach(var (client,name) in new[]{(admin,"admin"),(admin2,"admin2"),(student,"student"),(lecturer,"lecturer"),(employer,"employer")})
            check(Checks.Redirect(await Checks.LoginInto(client,tag+name)),"Native HTTP login: "+name);
        var cohort=await Use<TrainingCatalogService,int>(s=>s.SaveCohortAsync(new(){Code=tag,Name="Synthetic confirmed cohort"},f.Admin));
        var program=await Use<TrainingCatalogService,int>(s=>s.SaveProgramAsync(new(){Code=tag,Name="Synthetic approved program",CohortId=cohort,MajorId=f.Major,VersionNumber=1,InternshipCredits=3.25m,ThesisCredits=6.75m,SourceReference="Synthetic school decision"},f.Admin));
        var draft=await Use<TrainingCatalogService,TrainingProgramForm>(s=>s.ProgramAsync(program,f.Admin));
        await Use<TrainingCatalogService,int>(s=>s.SetProgramStatusAsync(program,"Approved",draft.Version!,f.Admin));
        check(await app.ReadAsync(db=>db.TrainingProgramVersions.AnyAsync(p=>p.ProgramVersionId==program&&p.TotalCredits==10m&&p.Status=="Approved")),"Create cohort, configure credits, approve program and persist computed SQL total");
        await Reject(()=>Use<TrainingCatalogService,int>(s=>s.SaveProgramAsync(draft,f.Admin)),409,"Approved program cannot be overwritten with a stale draft");
        var profiles=await app.ReadAsync(db=>db.Students.Where(s=>s.StudentCode.StartsWith(tag)).Select(s=>s.StudentCode).ToArrayAsync());
        foreach(var code in profiles) {
            var mapping=await Use<TrainingCatalogService,TrainingMappingForm>(s=>s.MappingAsync(code,f.Admin));mapping.ProgramVersionId=program;mapping.SourceReference="Synthetic confirmed mapping";
            await Use<TrainingCatalogService,int>(s=>s.SaveMappingAsync(mapping,f.Admin));
        }
        var scopeId=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=f.Round,ProgramVersionId=program,SourceReference="Synthetic scope approval"},f.Admin));
        var thesisScope=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Thesis",RoundId=f.Thesis,ProgramVersionId=program,SourceReference="Synthetic thesis scope approval"},f.Admin));
        foreach(var category in new[]{"Cohorts","Programs","Scopes","Mappings"}) {
            var page=await Use<TrainingCatalogService,TrainingCatalogPage>(s=>s.ListAsync(category,tag,1,f.Admin));check(page.Total>0,"Native catalog search/projection: "+category);
            check((await admin.GetAsync("/Admin/Training?category="+category+"&search="+tag)).StatusCode==HttpStatusCode.OK,"Native catalog Razor rendering: "+category);
        }
        const string root="/Admin/CourseEnrollments";
        var unaccepted=Checks.Decode(await student.GetStringAsync("/Student/AcademicEligibility?module=Internship&roundId="+f.Round));
        check(unaccepted.Contains("Không có tên trong danh sách học phần")&&unaccepted.Contains("Chương trình hiện tại theo hồ sơ"),"Active mapped Student with passing GPA still needs an actual official enrollment");
        foreach(var denied in new[]{student,lecturer,employer,guest}) {
            check(Checks.Denied(await denied.GetAsync("/Admin/Training")),"Training catalog denies non-Admin");
            check(Checks.Denied(await denied.GetAsync(root+"/List?module=Internship&roundId="+f.Round)),"Official roster denies non-Admin");
        }
        CourseEnrollmentPreparationForm Form(string codes)=>new(){Module="Internship",RoundId=f.Round,ScopeId=scopeId,InputKind="Manual",ManualCodes=codes,SourceReference="Synthetic official course list"};
        Task<Guid> Preview(string codes,int? actor=null)=>Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(Form(codes),actor??f.Admin));
        Task<CoursePreparationPage> Page(Guid token,int? actor=null)=>Use<CourseEnrollmentPreparationService,CoursePreparationPage>(s=>s.PageAsync(token,actor??f.Admin,null,null,1));
        var token=await Preview(tag+"student\n"+tag+"peer");
        var template=await Use<CourseEnrollmentPreparationService,byte[]>(s=>s.TemplateAsync("Internship",f.Round,f.Admin));
        using(var book=new XLWorkbook(new MemoryStream(template))) {
            var sheet=book.Worksheet("DanhSach");var line=2;
            foreach(var code in new[]{tag+"student",tag+"peer"}){sheet.Cell(line,1).Value=code;sheet.Cell(line,2).Value="Internship";sheet.Cell(line,3).Value=f.Round.ToString();sheet.Cell(line,4).Value=tag;line++;}
            using var bytes=new MemoryStream();book.SaveAs(bytes);
            using var form=new MultipartFormDataContent();
            foreach(var field in new Dictionary<string,string>{{"Module","Internship"},{"RoundId",f.Round.ToString()},{"ScopeId",scopeId.ToString()},{"InputKind","Excel"},{"SourceReference","Synthetic official Excel"},{"__RequestVerificationToken",Checks.Token(await admin.GetStringAsync(root))}})form.Add(new StringContent(field.Value),field.Key);
            form.Add(new ByteArrayContent(bytes.ToArray()),"File","synthetic.xlsx");var uploaded=await admin.PostAsync(root+"/Preview",form);
            check(Checks.Redirect(uploaded),"Native HTTP Excel upload uses the real reader and server scope");
            token=Guid.Parse(uploaded.Headers.Location!.ToString().Split('/').Last());
        }
        var preview=await Page(token);
        check(preview.Snapshot.CanConfirm&&preview.Rows.Count==2&&preview.Rows.Any(r=>r.Validation.Gpa==1.99m),"Trusted SQL mappings allow confirmation and retain below-GPA student");
        check((await admin2.GetAsync(root+"/Preview/"+token)).StatusCode==HttpStatusCode.NotFound,"Native preview remains private between Admins");
        check((await admin.PostAsync(root+"/Confirm/"+token,Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Native confirmation requires CSRF");
        var confirm=await Checks.Post(admin,root+"/Preview/"+token,root+"/Confirm/"+token,new(){["Gpa"]="4",["ScopeId"]="999",["ActorId"]=f.Admin2.ToString()});
        check(Checks.Redirect(confirm),"Actual HTTP confirmation commits trusted batch, enrollment and audit");
        var batch=await app.ReadAsync(db=>db.CourseEnrollmentBatches.Where(b=>b.ConfirmationKey==token).Select(b=>b.BatchId).SingleAsync());
        check(await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.BatchId==batch))==2&&await app.ReadAsync(db=>db.AuditLogs.AnyAsync(a=>a.ActionType=="Stage3.CourseListAccepted"&&a.EntityId==batch.ToString())),"Batch, both students and acceptance audit persisted together");
        await Reject(()=>Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,f.Admin)),409,"Native replay produces no second receipt");
        var official=await Use<CourseEnrollmentService,OfficialEnrollmentPage>(s=>s.ListAsync("Internship",f.Round,null,null,1,f.Admin));
        check(official.Total==2&&(await Use<CourseEnrollmentService,OfficialEnrollmentPage>(s=>s.ListAsync("Internship",f.Round,null,"GpaFailed",1,f.Admin))).Total==1,"Official roster and GPA filters retain low-GPA enrollment");
        var own=Checks.Decode(await student.GetStringAsync("/Student/AcademicEligibility?module=Internship&roundId="+f.Round+"&studentId="+f.Peer));
        check(own.Contains("Đủ điều kiện học vụ")&&own.Contains(tag)&&own.Contains("3,25")&&!own.Contains(tag+"peer"),"Student sees SQL-backed own enrollment and program credits, ignoring forged ID");
        var invalid=Form(tag+"00");invalid.ScopeId=thesisScope;
        await Reject(()=>Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(invalid,f.Admin)),422,"Wrong module scope cannot pass preview");
        token=await Preview(tag+"00");await app.ReadAsync(async db=>{var s=await db.Students.SingleAsync(s=>s.StudentCode==tag+"00");s.Gpa=1.99m;await db.SaveChangesAsync();return 0;});
        await Reject(()=>Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,f.Admin)),409,"GPA changed after preview invalidates confirmation");
        token=await Preview(tag+"01");var failing=token;var beforeBatches=await app.ReadAsync(db=>db.CourseEnrollmentBatches.CountAsync());
        app.Commands.FailAudit=true;
        try {try{await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(failing,f.Admin));check(false,"Injected SQL audit failure");}catch(DbUpdateException e)when(e.InnerException is Microsoft.Data.SqlClient.SqlException{Number:51297}){check(true,"Native SQL audit error propagates without success");}}
        finally{app.Commands.FailAudit=false;}
        check(await app.ReadAsync(db=>db.CourseEnrollmentBatches.CountAsync())==beforeBatches&&!await app.ReadAsync(db=>db.CourseEnrollmentBatches.AnyAsync(b=>b.ConfirmationKey==failing)),"SQL audit failure rolls back batch and all enrollments");
        var first=await Preview(tag+"02",f.Admin);var second=await Preview(tag+"02",f.Admin2);
        async Task<int> Compete(Guid t,int actor){try{await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(t,actor));return 200;}catch(InternshipRuleException e){return e.Status;}}
        var raced=await Task.WhenAll(Compete(first,f.Admin),Compete(second,f.Admin2));
        check(raced.Order().SequenceEqual(new[]{200,409}),"Two native SQL Admin confirmations serialize to one success and one stale conflict");
        check(await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==f.Round&&e.Student.StudentCode==tag+"02"))==1,"Concurrent confirmation creates only one student-round enrollment");
        token=await Preview(tag+"03");app.Clock.Advance(TimeSpan.FromMinutes(16));
        await Reject(()=>Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,f.Admin)),404,"Expired native preview cannot confirm");
        var remainder=profiles.Where(c=>c!=tag+"student"&&c!=tag+"peer"&&c!=tag+"02");
        token=await Preview(string.Join('\n',remainder));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,f.Admin));
        var pageOne=await Use<CourseEnrollmentService,OfficialEnrollmentPage>(s=>s.ListAsync("Internship",f.Round,null,null,1,f.Admin));
        var pageTwo=await Use<CourseEnrollmentService,OfficialEnrollmentPage>(s=>s.ListAsync("Internship",f.Round,null,null,2,f.Admin));
        check(pageOne.Total==26&&pageOne.Rows.Count==20&&pageTwo.Rows.Count==6,"Native official SQL roster pages 20 then 6 rows");
        using(var queryScope=app.Services.CreateScope()) {
            var context=queryScope.ServiceProvider.GetRequiredService<DoAnTotNghiep.Data.DoAnDbContext>();
            var all=await context.Students.Where(s=>s.StudentCode.StartsWith(tag)).Include(s=>s.Class).ThenInclude(c=>c.Major).Include(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role).ToArrayAsync();
            var reader=queryScope.ServiceProvider.GetRequiredService<ICourseEnrollmentSource>();app.Commands.Reset();
            foreach(var profile in all)CourseEnrollmentEligibility.Assess(profile,"Internship",f.Round,profile.Class.Major.DepartmentId,reader,app.Clock);
            check(app.Commands.Reads==1,"Measured native SQL eligibility loads one round snapshot for 26 students without N+1");
        }
        var thesisForm=Form(tag+"student");thesisForm.Module="Thesis";thesisForm.RoundId=f.Thesis;thesisForm.ScopeId=thesisScope;
        token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(thesisForm,f.Admin));
        await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,f.Admin));
        check((await Use<CourseEnrollmentService,OfficialEnrollmentPage>(s=>s.ListAsync("Thesis",f.Thesis,null,null,1,f.Admin))).Total==1,"Thesis intake persists independently through the same verified workflow");
        var export=await Use<CourseEnrollmentService,byte[]>(s=>s.ExportAsync("Internship",f.Round,null,null,f.Admin));
        using(var book=new XLWorkbook(new MemoryStream(export)))check(book.Worksheet("DanhSachChinhThuc").LastRowUsed()!.RowNumber()==27,"Official Excel export reads every accepted SQL row");
        check(await app.ReadAsync(db=>db.Students.AnyAsync(s=>s.StudentId==f.Peer&&s.Gpa==1.99m&&s.AccumulatedCredits==0)),"Course intake preserves SQL academic data");
    }
}

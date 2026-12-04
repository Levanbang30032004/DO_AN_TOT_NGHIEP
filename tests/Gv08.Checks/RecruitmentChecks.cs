using System.Net;
using System.Text;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv08Checks;

internal static partial class Entry
{
    private sealed class RecruitmentState
    {
        public int Round {get;set;} public int Scope {get;set;} public int Position {get;set;}
        public int RejectPosition {get;set;} public int First {get;set;} public int Second {get;set;} public int MissingGpa {get;set;}
        public int Phase {get;set;} public List<string> Checks {get;set;}=[];
    }
    private static async Task RecruitmentChecks(bool browser)
    {
        const string reference="KIỂM THỬ tổng hợp tuyển dụng 03/12/2026, dùng hồ sơ tổng hợp đã có; không phải danh sách nhà trường hoặc dữ liệu main.";
        const string roundName="[QA RECRUITMENT 20261203] Kiểm tra tuyển dụng";
        var connection=Environment.GetEnvironmentVariable("GV08_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Approved shared connection required");
        if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Shared-only guard");
        await Stage3SchemaVerifier.VerifyAsync(connection);
        using var existing=JsonDocument.Parse(File.ReadAllText(".qa/test-results/acceptance-demo-20261202/checkpoint.json"));
        var demo=existing.RootElement;var admin=demo.GetProperty("Admin").GetInt32();var employer=demo.GetProperty("Employer").GetInt32();
        var department=demo.GetProperty("Department").GetInt32();var program=demo.GetProperty("Program").GetInt32();var term=demo.GetProperty("Term").GetInt32();
        var existingIds=demo.GetProperty("Students").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        var added=demo.GetProperty("AddedStudents").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        const string folder=".qa/test-results/recruitment-20261203";Directory.CreateDirectory(folder);
        var stateFile=Path.Combine(folder,"checkpoint.json");
        var state=File.Exists(stateFile)?JsonSerializer.Deserialize<RecruitmentState>(File.ReadAllText(stateFile))!:new();
        void Save()=>File.WriteAllText(stateFile,JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
        void Verify(bool ok,string label){if(!ok)throw new InvalidOperationException(label);state.Checks.Add(label);Save();Console.WriteLine("PASS RECRUITMENT "+label);}
        using var app=new TestApp(connection){UseStage3Sql=true};
        app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Internship:FileDirectory"]=Path.GetFullPath(Path.Combine(folder,"files"));
        // No initialize/seed/reset, no changes to the existing demo clock or existing accounts.
        async Task<T> S<Svc,T>(Func<Svc,Task<T>> work) where Svc:notnull {using var scope=app.Services.CreateScope();return await work(scope.ServiceProvider.GetRequiredService<Svc>());}
        Task<T> Read<T>(Func<DoAnDbContext,Task<T>> work)=>S<DoAnDbContext,T>(work);
        async Task Reject(Func<Task> work,string label){try{await work();}catch(InternshipRuleException){Verify(true,label);return;}throw new InvalidOperationException(label);}
        var now=app.Clock.GetUtcNow().UtcDateTime;
        if(state.First==0){var ready=await Read(db=>db.Students.Where(s=>added.Contains(s.StudentId)&&s.TrainingProgramVersionId==program&&s.Gpa>=2&&s.Gpa<=4).OrderBy(s=>s.StudentId).Select(s=>s.StudentId).Take(2).ToArrayAsync());
            if(ready.Length!=2)throw new InvalidOperationException("Need two existing synthetic students; never provision replacements implicitly");
            state.First=ready[0];state.Second=ready[1];state.MissingGpa=await Read(db=>db.Students.Where(s=>existingIds.Contains(s.StudentId)&&s.TrainingProgramVersionId==program&&s.Gpa==null).OrderBy(s=>s.StudentId).Select(s=>s.StudentId).FirstAsync());Save();}
        if(state.Round==0){state.Round=await Read(db=>db.InternshipRounds.Where(r=>r.RoundName==roundName).Select(r=>r.InternshipRoundId).SingleOrDefaultAsync());
            if(state.Round==0)state.Round=await S<InternshipRoundService,int>(s=>s.SaveAsync(0,new(){Name=roundName,TermId=term,DepartmentId=department,
                RegistrationStart=now.AddHours(7).AddDays(-1),RegistrationEnd=now.AddHours(7).AddDays(7),Start=DateOnly.FromDateTime(now.AddDays(8)),End=DateOnly.FromDateTime(now.AddDays(40))},new(admin,"Admin")));Save();}
        var rounds=await S<InternshipRoundService,InternshipPage<InternshipRoundRow>>(s=>s.ListAsync(new(admin,"Admin"),roundName,1));
        if(rounds.Rows.Single().Status=="Draft")await S<InternshipRoundService,int>(s=>s.SetStatusAsync(state.Round,new(){Decision="Open",Version=rounds.Rows.Single().Version},new(admin,"Admin")));
        if(state.Scope==0){state.Scope=await Read(db=>db.RoundTrainingScopes.Where(s=>s.InternshipRoundId==state.Round&&s.ProgramVersionId==program).Select(s=>s.ScopeId).SingleOrDefaultAsync());
            if(state.Scope==0)state.Scope=await S<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=state.Round,ProgramVersionId=program,SourceReference=reference},admin));Save();}
        async Task<int> Position(string title)=>await Read(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==state.Round&&p.Title==title).Select(p=>p.PositionId).SingleOrDefaultAsync()) is var id && id!=0?id:
            await S<InternshipRecruitmentService,int>(s=>s.SaveAsync(0,new(){Title=title,RoundId=state.Round,Description=reference,Requirements="C#, SQL, kiểm thử. Nội dung tổng hợp.",Benefits="Hướng dẫn thực hành minh họa.",Location="Môi trường tổng hợp",Quota=1,Deadline=now.AddHours(7).AddDays(2)},new(employer,"Employer")));
        async Task<InternshipPositionDetails> Detail(int id)=>await S<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(id,new(admin,"Admin")));
        async Task<int> Notices(int id)=>await Read(db=>db.Notifications.CountAsync(n=>n.TargetUrl=="/Student/Internships/Position/"+id));
        if(state.Position==0){state.Position=await Position("[QA RECRUITMENT 20261203] Phát triển website thực tập");Save();}
        if(state.Phase<1){
            var pending=await S<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(admin,"Admin"),null,state.Round,1));
            Verify(pending.PendingPositions>0,"Admin counts pending recruitment");
            Verify(await Read(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==admin&&n.TargetUrl=="/Admin/InternshipRounds/Position/"+state.Position)),"Employer submission notifies Admin");
            Verify((await S<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(state.First,"Student"),null,state.Round,1))).Total==0,"Pending position hidden from Student");
            var d=await Detail(state.Position);if(d.Position.Status=="Pending")await S<InternshipRecruitmentService,int>(s=>s.ReviewAsync(state.Position,new(){Decision="Approved",Version=d.Position.Version},new(admin,"Admin")));
            Verify(await Read(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==employer&&n.Title=="Kết quả xét duyệt tin tuyển"&&n.TargetUrl=="/Employer/Internships/Position/"+state.Position)),"Employer receives approval result");
            Verify(await Notices(state.Position)==0,"Approval before course acceptance advertises to no unqualified students");
            var visible=await S<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(state.First,"Student"),"Phát triển website",state.Round,1));
            Verify(visible.Total==1&&!visible.Rows.Single().CanApply&&visible.Rows.Single().ApplicationBlockReason!.Contains("danh sách"),"Approved position visible with explicit missing-course application reason");
            var early=await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(admin,state.Position));
            Verify(early.NewRecipients==0,"Preview cannot bypass missing course acceptance");
            state.Phase=1;Save();
        }
        if(state.Phase<2){
            if(!await Read(db=>db.CourseEnrollments.AnyAsync(e=>e.InternshipRoundId==state.Round))){
                var token=await S<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=state.Round,ScopeId=state.Scope,InputKind="Existing",SourceReference=reference,
                    Selection=new(){StudentIds=[state.First,state.Second,state.MissingGpa]}},admin));
                await S<CourseEnrollmentService,DoAnTotNghiep.Areas.Admin.ViewModels.CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,admin));
            }
            Verify(await Read(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==state.Round))==3,"Existing synthetic students accepted; missing GPA retained, never fabricated");
            var preview=await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(admin,state.Position));
            Verify(preview.Eligible==2&&preview.NewRecipients==2&&await Notices(state.Position)==0,"Late enrollment preview finds exactly two eligible recipients and is read-only");
            await Reject(async()=>{await S<RecruitmentAnnouncementService,RecruitmentNoticeResult>(s=>s.SendAsync(admin,state.Position,preview.Token,false));},"Supplement requires explicit confirmation");
            await Reject(async()=>{await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(state.First,state.Position));},"Student cannot send recruitment notifications");
            await S<RecruitmentAnnouncementService,RecruitmentNoticeResult>(s=>s.SendAsync(admin,state.Position,preview.Token,true));
            Verify(await Notices(state.Position)==2,"Supplement persists one notification per eligible student");
            var repeated=await S<RecruitmentAnnouncementService,RecruitmentNoticeResult>(s=>s.SendAsync(admin,state.Position,preview.Token,true));
            Verify(repeated.AlreadySent&&await Notices(state.Position)==2,"Repeated confirmation is idempotent");
            var messages=await Read(db=>db.Notifications.Where(n=>n.TargetUrl=="/Student/Internships/Position/"+state.Position).Select(n=>n.Message).ToArrayAsync());
            var company=await Read(db=>db.Companies.Where(c=>c.EmployerUserId==employer).Select(c=>c.CompanyName).SingleAsync());
            Verify(messages.All(m=>m.Contains(company)&&m.Contains("Phát triển website")&&m.Contains("Hạn ứng tuyển")),"Recruitment notice names company, role and deadline");
            var noticeId=await Read(db=>db.Notifications.Where(n=>n.RecipientUserId==state.First&&n.TargetUrl=="/Student/Internships/Position/"+state.Position).Select(n=>n.NotificationId).SingleAsync());
            await S<NotificationService,bool>(s=>s.ReadAsync(noticeId,state.First));
            Verify((await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(admin,state.Position))).NewRecipients==0,"Read notifications are never sent again");
            Verify(!(await S<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(state.Position,new(state.MissingGpa,"Student")))).CanApply,"Missing GPA blocks applications after official enrollment");
            state.Phase=2;Save();
        }
        IFormFile Pdf(){var bytes=Encoding.ASCII.GetBytes("%PDF-1.4\nsynthetic recruitment CV\n%%EOF");return new FormFile(new MemoryStream(bytes),0,bytes.Length,"Cv","synthetic-cv.pdf"){Headers=new HeaderDictionary(),ContentType="application/pdf"};}
        if(state.Phase<3){
            foreach(var student in new[]{state.First,state.Second})if(!await Read(db=>db.InternshipApplications.AnyAsync(a=>a.PositionId==state.Position&&a.StudentId==student)))
                await S<InternshipRecruitmentService,int>(s=>s.ApplyAsync(state.Position,new(){Cv=Pdf(),CoverLetter=reference},new(student,"Student")));
            Verify(await Read(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==employer&&n.Title=="Có hồ sơ ứng tuyển mới"))>=2,"Employer receives application notifications");
            Verify(!(await S<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(state.Position,new(state.First,"Student")))).CanApply,"Already-applied Student sees no duplicate application action");
            var firstApplication=await Read(db=>db.InternshipApplications.Where(a=>a.PositionId==state.Position&&a.StudentId==state.First).Select(a=>a.ApplicationId).SingleAsync());
            var ownCv=await S<InternshipPlacementService,string>(s=>s.DownloadKeyAsync("cv",firstApplication,state.First,["Student"]));
            Verify(ownCv==await S<InternshipPlacementService,string>(s=>s.DownloadKeyAsync("cv",firstApplication,employer,["Employer"])),"Student and owning Employer can access the same submitted CV");
            await Reject(async()=>{await S<InternshipPlacementService,string>(s=>s.DownloadKeyAsync("cv",firstApplication,state.Second,["Student"]));},"Other Student cannot download a private CV");
            Verify(await S<PrivateInternshipFiles,bool>(s=>{using var cv=s.Open(ownCv);return Task.FromResult(cv is not null);}),"Submitted CV is stored as an accessible private PDF");
            var apps=await S<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(s=>s.ApplicationsAsync(new(employer,"Employer"),null,state.Round,1));
            var ids=await Read(db=>db.InternshipApplications.Where(a=>a.PositionId==state.Position).Select(a=>new{a.StudentId,a.ApplicationId,a.Status}).ToArrayAsync());
            foreach(var row in ids){if(row.Status is "Confirmed" or "Rejected")continue;var decision=row.StudentId==state.First?"Confirmed":"Rejected";
                await S<InternshipRecruitmentService,int>(s=>s.DecideApplicationAsync(row.ApplicationId,new(){Decision=decision,Version=apps.Rows.Single(a=>a.Id==row.ApplicationId).Version,Note=reference},new(employer,"Employer")));}
            Verify(await Read(db=>db.InternshipPlacements.CountAsync(p=>p.InternshipRoundId==state.Round&&p.StudentId==state.First&&p.Status=="Active"))==1,"Acceptance creates one linked internship placement");
            Verify(await Read(db=>db.Notifications.CountAsync(n=>(n.RecipientUserId==state.First||n.RecipientUserId==state.Second)&&n.Title=="Kết quả ứng tuyển thực tập"))>=2,"Both acceptance and rejection notify the affected Student");
            Verify((await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(admin,state.Position))).BlockReason!.Contains("chỉ tiêu"),"Full position cannot send supplemental advertisements");
            state.RejectPosition=await Position("[QA RECRUITMENT 20261203] Tin từ chối");Save();
            var rejected=await Detail(state.RejectPosition);if(rejected.Position.Status=="Pending")await S<InternshipRecruitmentService,int>(s=>s.ReviewAsync(state.RejectPosition,new(){Decision="Rejected",Version=rejected.Position.Version,Note=reference},new(admin,"Admin")));
            Verify(await Notices(state.RejectPosition)==0,"Rejected recruitment never advertises to Student");
            state.Phase=3;Save();
        }
        if(state.Phase<4){
            app.Clock.Advance(TimeSpan.FromDays(3));
            Verify((await S<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(state.Second,"Student"),null,state.Round,1))).Total==0,"Expired recruitment disappears without changing machine time");
            Verify((await S<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(admin,state.Position))).BlockReason!.Contains("hết hạn"),"Expired advertisement cannot be backfilled");
            state.Phase=4;Save();
        }
        Console.WriteLine($"Recruitment checkpoint: {state.Checks.Count} passed; main writes=0; no database/account initialization or reset.");
        if(browser){
            // A fresh process retains real current time. One ephemeral loopback bridge; never reopen demo5117.
            try { await GradingChecks.BrowserHost.Run(app); }
            finally { File.WriteAllText(Path.Combine(folder,"browser-sql.json"),JsonSerializer.Serialize(new{app.Commands.Reads,app.Commands.Writes,app.Commands.Failures,app.Commands.SqlTimeouts})); }
        }
    }
}

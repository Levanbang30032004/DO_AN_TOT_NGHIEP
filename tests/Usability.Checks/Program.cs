using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Globalization;
using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace UsabilityChecks { internal static class Runner { public static Task Main(string[] args) => Stage4Checks.Entry.Usability(args); } }

namespace Stage4Checks
{
    internal static partial class Entry
    {
        public static async Task Usability(string[] args)
        {
            Checks? c=null;
            try {
                if(args.Length>0 && !(args.Length==1 && new[] {"--browser-host","--reproduce","--journeys","--errors"}.Contains(args[0])))
                    throw new InvalidOperationException("SQLite RAM/TestServer only; no SQL arguments accepted.");
                CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("vi-VN");
                using var app=new TestApp(); app.UseAcceptedInternshipEnrollments = true;
                app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"]="2.0";
                app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"]="60";
                app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"]="2.5";
                app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"]="90";
                app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(app.TempRoot,"internship");
                app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.Combine(app.TempRoot,"thesis");
                await app.ReadAsync(db=>db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite"?Task.FromResult(0):throw new InvalidOperationException("Refusing fixtures outside SQLite RAM."));
                await app.SeedAsync();var f=await Fixtures(app);await UsabilityFixtures(app,f);
                c=new Checks(app);
                if(args.SequenceEqual(new[] {"--browser-host"})) {await GradingChecks.BrowserHost.Run(app);return;}
                if(args.SequenceEqual(new[] {"--errors"}) || args.SequenceEqual(new[] {"--journeys"})) {
                    if(args[0]=="--errors")await ErrorStates(app,c);
                    else await CompleteJourneys(app,c,f);
                    Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");return;
                }
                await AssignmentNoOp(app,c,f,args.SequenceEqual(new[] {"--reproduce"}));
                if(args.Length>0)return;
                await RuntimeConditions(app,c,f);
                await ErrorStates(app,c);
                await Navigate(app,c,f);
                await CompleteJourneys(app,c,f);
                Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
                Console.WriteLine("Synthetic SQLite RAM/TestServer only. No main SQL or real student data; configured thresholds are fixture examples.");
            } catch(Exception e) {Console.Error.WriteLine($"Passed: {c?.Passed??0}, Failed: 1, Skipped: 0\n{e}");Environment.ExitCode=1;}
        }
        private static async Task UsabilityFixtures(TestApp app,Fixture f)
        {
            await app.ReadAsync(async db=>{
                var teacher=(await db.Lecturers.FindAsync(f.Teacher))!;teacher.MaxInternshipQuota=10;teacher.MaxThesisQuota=10;
                var student=(await db.Students.FindAsync(f.Student))!;student.Gpa=3;student.AccumulatedCredits=90;
                var peer=(await db.Students.FindAsync(f.Peer))!;peer.Gpa=3;peer.AccumulatedCredits=90;
                var now=app.Clock.GetUtcNow().UtcDateTime;var term=await db.AcademicTerms.FirstAsync();
                var round=new InternshipRound {TermId=term.TermId,DepartmentId=f.Department,RoundName="Usability registration",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(10),InternshipStart=DateOnly.FromDateTime(now.AddDays(11)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(50)),Status="Open"};
                db.InternshipPositions.Add(new() {InternshipRound=round,CompanyId=f.Employer,Title="Usability approved role",Description="Synthetic",Requirements="Synthetic",Quota=3,Deadline=now.AddDays(5),ApprovalStatus="Approved",CreatedAt=now});
                var thesis=new ThesisRound {TermId=term.TermId,DepartmentId=f.Department,RoundName="Usability proposal",TopicProposalEnd=now.AddDays(5),RegistrationStart=now.AddDays(6),RegistrationEnd=now.AddDays(10),DefenseDate=DateOnly.FromDateTime(now.AddDays(40)),Status="Draft",MaxGroupSize=3};
                db.ThesisTopics.Add(new() {ThesisRound=thesis,LecturerId=f.Teacher,Title="Usability pending topic",Description="Synthetic",MaxGroupCount=3,MaxStudentsPerGroup=3,ApprovalStatus="Pending",CreatedAt=now});
                var employerRole=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Employer);
                foreach(var state in new[] {"Pending","Rejected"}) {
                    var user=new User {FullName="Synthetic "+state,Email=state.ToLowerInvariant()+"@example.invalid",IsActive=false,CreatedAt=now};
                    user.PasswordHash=new Microsoft.AspNetCore.Identity.PasswordHasher<User>().HashPassword(user,TestApp.Password);
                    user.UserRoles.Add(new() {Role=employerRole,AssignedAt=now});user.CompanyCompanyNavigation=new() {CompanyName="Synthetic "+state,VerificationStatus=state};db.Users.Add(user);await db.SaveChangesAsync();
                    db.AuditLogs.Add(new() {EntityName="AccountRegistration",EntityId=user.UserId.ToString(),ActionType="Registration.Submitted",DetailDescription="Employer",CreatedAt=now});
                    if(state=="Rejected") {db.AuditLogs.Add(new() {ActorUserId=f.Admin,EntityName="AccountRegistration",EntityId=user.UserId.ToString(),ActionType="Registration.Rejected",DetailDescription="Synthetic rejection reason",CreatedAt=now});db.Notifications.Add(new() {RecipientUserId=user.UserId,Title="Synthetic review outcome",Message="Synthetic rejection reason",TargetUrl="/Account/Profile",CreatedAt=now});}
                }
                await db.SaveChangesAsync();return 0;
            });
        }
        private static async Task AssignmentNoOp(TestApp app,Checks c,Fixture f,bool reproduce)
        {
            using var admin=await c.Login("admin");
            foreach(var (module,id) in new[] {("Internship",f.Placement),("Thesis",f.Member)}) {
                var p=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,module,id));
                await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,module,id,p.Token));
                c.That(await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,module,id)) is not null,"Precondition: own "+module+" publication is visible");
                var url=module=="Internship"?$"/Admin/InternshipRounds/Placement/{f.Placement}":$"/Admin/ThesisWorkflow/Assignment/{f.Group}";
                var html=await admin.GetStringAsync(url);
                var values=new Dictionary<string,string> { ["Version"]=Checks.Field(html,"Version") };
                if(module=="Internship")values["LecturerId"]=f.Teacher.ToString();
                else {values["SupervisorId"]=f.Teacher.ToString();values["ReviewerId"]=f.Reviewer.ToString();}
                var auditBefore=await app.ReadAsync(db=>db.AuditLogs.CountAsync());var noticesBefore=await app.ReadAsync(db=>db.Notifications.CountAsync());
                var action=module=="Internship"?$"/Admin/InternshipRounds/Assign/{f.Placement}":$"/Admin/ThesisWorkflow/Assign/{f.Group}";
                var response=await Checks.Post(admin,url,action,values);
                c.That(Checks.Redirect(response),"Same-assignment form submits successfully: "+module);
                var visible=await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,module,id)) is not null;
                if(reproduce)Console.WriteLine((visible?"NOT REPRODUCED: ":"REPRODUCED: ")+module+" no-op assignment hides a published result; response="+(int)response.StatusCode);
                else {
                    c.That(visible,"Saving unchanged "+module+" assignment preserves Student publication");
                    c.That(await app.ReadAsync(db=>db.AuditLogs.CountAsync())==auditBefore && await app.ReadAsync(db=>db.Notifications.CountAsync())==noticesBefore,"No-op "+module+" creates neither assignment revision nor notification");
                }
            }
        }
    }
}

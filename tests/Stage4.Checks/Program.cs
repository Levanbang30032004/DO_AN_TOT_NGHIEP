using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Globalization;
using System.Net;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private sealed record Fixture(int Admin,int Admin2,int Student,int Peer,int Teacher,int Reviewer,int Employer,int Placement,int MissingPlacement,int Member,int PeerMember,int Group,int Department);
    public static async Task Main(string[] args)
    {
        Checks? c=null;
        try {
            if(args.Length>0 && !args.SequenceEqual(new[] {"--browser-host"})) throw new InvalidOperationException("Only SQLite RAM/TestServer is supported.");
            CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("vi-VN");
            using var app=new TestApp();
            await app.ReadAsync(db=>db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite"?Task.FromResult(0):throw new InvalidOperationException("SQLite RAM required."));
            await app.SeedAsync();var f=await Fixtures(app);
            if(args.Length>0) {await SeedRegistrations(app);await GradingChecks.BrowserHost.Run(app);return;}
            c=new Checks(app);await Results(app,c,f);await Registrations(app,c,f);await Reports(app,c,f);await ResultFailures(app,c,f);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. Main SQL, existing K63 data, schema and production publication untouched.");
        } catch(Exception e) {Console.Error.WriteLine($"Passed: {c?.Passed??0}, Failed: 1, Skipped: 0\n{e}");Environment.ExitCode=1;}
    }
    private static async Task<T> Use<TService,T>(TestApp app,Func<TService,Task<T>> action) where TService:notnull
    {using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<TService>());}
    private static async Task<Fixture> Fixtures(TestApp app)
    {
        var f=await app.ReadAsync(async db=> {
            var users=await db.Users.ToDictionaryAsync(u=>u.Email.Split('@')[0]);var roles=await db.Roles.ToDictionaryAsync(r=>r.RoleCode);
            var department=await db.Lecturers.Select(l=>l.DepartmentId).SingleAsync();var classroom=await db.Students.Where(s=>s.StudentId==users["student"].UserId).Select(s=>s.ClassId).SingleAsync();
            var now=app.Clock.GetUtcNow().UtcDateTime;
            User Add(string name,string role) {
                var u=new User {FullName="Fixture "+name,Email=name+"@example.invalid",IsActive=true,CreatedAt=now};u.PasswordHash=new PasswordHasher<User>().HashPassword(u,TestApp.Password);
                u.UserRoles.Add(new() {Role=roles[role],AssignedAt=now});
                if(role==AppRoles.Student)u.Student=new() {StudentCode="PEER",ClassId=classroom};
                else u.Lecturer=new() {LecturerCode="REVIEW",DepartmentId=department,MaxThesisQuota=10,MaxInternshipQuota=10};
                db.Users.Add(u);return u;
            }
            var peer=Add("peer",AppRoles.Student);var reviewer=Add("reviewer",AppRoles.Lecturer);
            var term=new AcademicTerm {TermName="Stage 4 memory term",AcademicYear="2026-2027",Semester=1,StartDate=DateOnly.FromDateTime(now.AddDays(-90)),EndDate=DateOnly.FromDateTime(now.AddDays(90))};
            var ir=new InternshipRound {Term=term,DepartmentId=department,RoundName="Memory internship results",Status="InProgress",RegistrationStart=now.AddDays(-30),RegistrationEnd=now.AddDays(-20),InternshipStart=DateOnly.FromDateTime(now.AddDays(-10)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(30))};
            var placement=new InternshipPlacement {InternshipRound=ir,StudentId=users["student"].UserId,CompanyId=users["employer"].UserId,SupervisorLecturerId=users["lecturer"].UserId,Status="Active",FinalScore=9.99m};
            var missing=new InternshipPlacement {InternshipRound=ir,Student=peer.Student!,CompanyId=users["employer"].UserId,SupervisorLecturerId=users["lecturer"].UserId,Status="Active"};db.InternshipPlacements.AddRange(placement,missing);
            var tr=new ThesisRound {Term=term,DepartmentId=department,RoundName="Memory thesis results",Status="InProgress",TopicProposalEnd=now.AddDays(-40),RegistrationStart=now.AddDays(-30),RegistrationEnd=now.AddDays(-20),MaxGroupSize=3};
            var group=new ThesisGroup {ThesisRound=tr,GroupName="Memory thesis group",GroupType="Group",Status="InProgress",SupervisorLecturerId=users["lecturer"].UserId,ReviewerLecturer=reviewer.Lecturer,CreatedAt=now};
            var owner=new ThesisGroupMember {ThesisGroup=group,StudentId=users["student"].UserId,MemberStatus="Active",MemberRole="Leader",JoinedAt=now};
            var member=new ThesisGroupMember {ThesisGroup=group,Student=peer.Student!,MemberStatus="Active",MemberRole="Member",JoinedAt=now};db.ThesisGroupMembers.AddRange(owner,member);
            var topic=new ThesisTopic {ThesisRound=tr,LecturerId=users["lecturer"].UserId,Title="Memory approved topic",Description="Memory",ApprovalStatus="Approved",MaxGroupCount=3,MaxStudentsPerGroup=3,CreatedAt=now};
            var registration=new ThesisRegistration {ThesisGroup=group,ThesisTopic=topic,PriorityOrder=1,Status="Approved",RegisteredAt=now};db.ThesisRegistrations.Add(registration);
            await db.SaveChangesAsync();owner.ThesisRoundId=tr.ThesisRoundId;member.ThesisRoundId=tr.ThesisRoundId;registration.ThesisRoundId=tr.ThesisRoundId;await db.SaveChangesAsync();
            return new Fixture(users["admin"].UserId,users["admin2"].UserId,users["student"].UserId,peer.UserId,users["lecturer"].UserId,reviewer.UserId,users["employer"].UserId,placement.PlacementId,missing.PlacementId,owner.GroupMemberId,member.GroupMemberId,group.GroupId,department);
        });
        var templates=new Dictionary<string,int>();
        foreach(var type in new[] {"Enterprise","InternshipLecturer","ThesisSupervisor","ThesisReviewer"}) templates[type]=await Use<RubricService,int>(app,s=>s.SaveAsync(0,new() {TemplateName="Memory "+type,ModuleType=type.StartsWith("Thesis")?"Thesis":"Internship",EvaluatorType=type,IsActive=true,
            Criteria=[new() {CriteriaName="Memory criterion",MaxScore=10,WeightPercent=100,OrderIndex=1}]},new(f.Admin,AppRoles.Admin)));
        foreach(var (type,target,id,student,actor,role,score) in new (string,string,int,int?,int,string,decimal)[] {
            ("Enterprise","InternshipStudent",f.Placement,null,f.Employer,AppRoles.Employer,8m),
            ("InternshipLecturer","InternshipStudent",f.Placement,null,f.Teacher,AppRoles.Lecturer,6m),
            ("ThesisSupervisor","ThesisGroup",f.Group,null,f.Teacher,AppRoles.Lecturer,8m),
            ("ThesisReviewer","ThesisGroup",f.Group,null,f.Reviewer,AppRoles.Lecturer,6m),
            ("ThesisSupervisor","ThesisIndividual",f.Group,f.Student,f.Teacher,AppRoles.Lecturer,9m),
            ("ThesisReviewer","ThesisIndividual",f.Group,f.Peer,f.Reviewer,AppRoles.Lecturer,4m)}) {
            var form=await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(templates[type],target,id,student,new(actor,role)));
            form.Scores.ForEach(s=>s.Score=score);form.GeneralComment=student==f.Peer?"PEER_PRIVATE_COMMENT":"<script>memory comment</script>";
            await Use<EvaluationService,int>(app,s=>s.SaveAsync(form,new(actor,role)));
        }
        return f;
    }
    private static async Task Results(TestApp app,Checks c,Fixture f)
    {
        using var admin=await c.Login("admin");using var student=await c.Login("student");using var peer=await c.Login("peer");using var teacher=await c.Login("lecturer");using var employer=await c.Login("employer");using var guest=app.Client();
        foreach(var client in new[] {student,peer,teacher,employer,guest}) {
            c.That(Checks.Denied(await client.GetAsync("/Admin/FinalResults")),"Final-result administration enforces Admin role");
            c.That(Checks.Denied(await client.GetAsync("/Admin/FinalResults/Preview/Internship/"+f.Placement)),"Preview rejects non-admin account");
        }
        var before=await app.ReadAsync(async db=>JsonSerializer.Serialize(new {E=await db.Evaluations.AsNoTracking().OrderBy(e=>e.EvaluationId).ToArrayAsync(),S=await db.EvaluationScores.AsNoTracking().OrderBy(s=>s.EvaluationId).ToArrayAsync()}));
        c.That(!(await student.GetStringAsync("/Student/Results")).Contains("9.99"),"Existing final-score value alone grants no publication access");
        c.That((await student.GetAsync($"/Student/Results/Internship/{f.Placement}")).StatusCode==HttpStatusCode.NotFound,"Unpublished result detail is blocked at server");
        var tt=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.Placement));
        c.That(tt.Ready && tt.Final==7.20m && tt.Weights==new ResultWeights(60,40),"Internship uses approved 60/40 temporary policy");
        var thesis=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Thesis",f.Member));
        var peerThesis=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Thesis",f.PeerMember));
        c.That(thesis.Final==7.5m && thesis.Components[0].Target=="ThesisIndividual" && thesis.Components[1].Target=="ThesisGroup", "Each grader independently prefers personal score then group fallback");
        c.That(peerThesis.Final==6m && peerThesis.Final!=thesis.Final && thesis.Components.Count==2,"Two students in one group can have different final scores without double counting");
        c.That(FinalResultPolicy.Total(new(50,50),1.66m,1.67m)==1.67m,"Final rounding occurs once at two decimals, half up");
        var missing=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.MissingPlacement));
        c.That(!missing.Ready && missing.Final is null && missing.Reason!.Contains("Thiếu"),"Missing required component never becomes zero or a final score");
        c.That((await admin.GetAsync("/Admin/FinalResults")).IsSuccessStatusCode,"Admin list translates paging and calculation queries");
        c.That((await admin.PostAsync($"/Admin/FinalResults/Publish/Internship/{f.Placement}",Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Publishing requires CSRF");
        var preview=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.Placement));
        c.That(await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.FinalScore).SingleAsync())==9.99m,"Preview preserves stored scores and writes no publication");
        try {await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin2,"Internship",f.Placement,preview.Token));c.That(false,"Other Admin cannot use signed preview");} catch(GradingRuleException e) {c.That(e.Status==403,"Confirmation token is bound to previewing Admin");}
        await app.ReadAsync(async db=> {await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_publication BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Result.Published.v1' BEGIN SELECT RAISE(ABORT,'memory publication failure'); END;");return 0;});
        try {await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token));c.That(false,"Publication trigger must fail");} catch(DbUpdateException) {c.That(true,"Injected receipt failure aborts publication");}
        c.That(await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.FinalScore).SingleAsync())==9.99m && (await student.GetAsync($"/Student/Results/Internship/{f.Placement}")).StatusCode==HttpStatusCode.NotFound,"Failed publication rolls back score and keeps Student blocked");
        await app.ReadAsync(async db=> {await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_publication;");return 0;});
        var data=new Dictionary<string,string> { ["Token"]=preview.Token,["__RequestVerificationToken"]=Checks.Token(await admin.GetStringAsync("/Admin/FinalResults/Preview/Internship/"+f.Placement)) };
        var sends=await Task.WhenAll(admin.PostAsync($"/Admin/FinalResults/Publish/Internship/{f.Placement}",Checks.Form(data)),admin.PostAsync($"/Admin/FinalResults/Publish/Internship/{f.Placement}",Checks.Form(data)));
        c.That(sends.All(Checks.Redirect),"Concurrent confirmation returns one commit and one existing receipt");
        c.That(await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType=="Result.Published.v1"))==1 && await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Kết quả đánh giá đã được công bố"))==1,"Publication creates one receipt and one generic notification");
        var html=await student.GetStringAsync($"/Student/Results/Internship/{f.Placement}");
        c.That(html.Contains("data-published-final") && html.Contains("7,20") && html.Contains("&lt;script&gt;") && !html.Contains("<script>memory"),"Published own final and selected component text are safely rendered");
        c.That((await peer.GetAsync($"/Student/Results/Internship/{f.Placement}")).StatusCode==HttpStatusCode.NotFound && (await peer.GetAsync($"/Student/Results/Internship/{f.Placement}/Download")).StatusCode==HttpStatusCode.NotFound,"Other Student cannot read or download published result by ID");
        var download=await student.GetAsync($"/Student/Results/Internship/{f.Placement}/Download");
        using(var book=new XLWorkbook(new MemoryStream(await download.Content.ReadAsByteArrayAsync()))) c.That(book.Worksheet("Ket qua").Cell(4,2).GetValue<decimal>()==7.2m && book.Worksheets.SelectMany(s=>s.CellsUsed()).All(cell=>!cell.HasFormula),"Own Excel contains published snapshot and no formulas");
        c.That(download.Headers.CacheControl?.NoStore==true,"Published download is not cacheable");
        foreach(var member in new[] {f.Member,f.PeerMember}) {var p=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Thesis",member));await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Thesis",member,p.Token));}
        var own=await student.GetStringAsync($"/Student/Results/Thesis/{f.Member}");
        c.That(!own.Contains("PEER_PRIVATE_COMMENT") && own.Contains("7,50"),"Group membership does not expose another member's personal evaluation");
        var published=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.Placement));
        await Use<FinalResultService,int>(app,async s=> {await s.WithdrawAsync(f.Admin,"Internship",f.Placement,new() {Version=published.Version,Reason="Memory correction review"});return 0;});
        c.That((await student.GetAsync($"/Student/Results/Internship/{f.Placement}/Download")).StatusCode==HttpStatusCode.NotFound,"Withdrawal immediately revokes Student result download");
        c.That(!await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token)) && (await student.GetAsync($"/Student/Results/Internship/{f.Placement}")).StatusCode==HttpStatusCode.NotFound,"Old publication form cannot revive a withdrawn result");
        var after=await app.ReadAsync(async db=>JsonSerializer.Serialize(new {E=await db.Evaluations.AsNoTracking().OrderBy(e=>e.EvaluationId).ToArrayAsync(),S=await db.EvaluationScores.AsNoTracking().OrderBy(s=>s.EvaluationId).ToArrayAsync()}));
        c.That(before==after,"Calculation, publication and withdrawal preserve every original grading sheet");
    }
}

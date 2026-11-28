using System.Net;
using System.Net.Http.Headers;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private static async Task InternshipBrowserFixtures(TestApp app, Fixture f)
    {
        var data = await app.ReadAsync(async db => {
            var round = await db.InternshipRounds.Where(r=>r.RoundName=="Completion application round").Select(r=>r.InternshipRoundId).SingleAsync();
            var classId = await db.Students.Where(s=>s.StudentId==f.Student).Select(s=>s.ClassId).SingleAsync();
            var role = await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Student); var profiles = new List<Student>();
            foreach (var code in Enumerable.Range(0,21).Select(i=>"BROWSERACADEMIC"+i.ToString("D2")).Concat(["BROWSERWITHDRAWN","BROWSERBELOW","BROWSERINVALID"])) {
                var profile = new Student {StudentCode=code,ClassId=classId,Gpa=code=="BROWSERINVALID"?null:code=="BROWSERBELOW"?1.99m:2m,AccumulatedCredits=0};
                db.Users.Add(new(){FullName=code,Email=code.ToLowerInvariant()+"@example.invalid",PasswordHash="synthetic-not-a-login",IsActive=true,
                    CreatedAt=app.Clock.GetUtcNow().UtcDateTime,UserRoles=[new(){Role=role}],Student=profile}); profiles.Add(profile);
            }
            await db.SaveChangesAsync(); return (Round:round,Profiles:profiles);
        });
        app.CourseEnrollments[(f.Peer,"Internship",data.Round)]=null;
        foreach (var profile in data.Profiles) app.CourseEnrollments[(profile.StudentId,"Internship",data.Round)]=profile.StudentCode=="BROWSERWITHDRAWN"
            ? app.Enrollment(profile.StudentId,"Internship",data.Round,f.Department) with {RegistrationStatus="Withdrawn"} : null;
    }
    private sealed class CourseListSource : ICourseEnrollmentSource
    {
        public CourseEnrollmentLookup Value {get;set;} = new(true,[]);
        public CourseEnrollmentLookup Read(int studentId,string module,int roundId) => Value;
    }
    private static void CourseListPolicyChecks(Checks c)
    {
        var clock=new ChecksClock(); var source=new CourseListSource();
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Internship:Eligibility:Default:MinimumGpa"]="0",["Internship:Eligibility:Default:MinimumCredits"]="9999",
            ["Thesis:Eligibility:Rounds:11:MinimumGpa"]="4",["Thesis:Eligibility:Rounds:11:MinimumCredits"]="9999"}).Build();
        var profile=new Student {StudentId=101,StudentCode="BOUNDARY",Gpa=2m,AccumulatedCredits=0,
            Class=new(){MajorId=7,CohortYear="Unconfirmed display value",Major=new(){MajorId=7,DepartmentId=7}},
            StudentNavigation=new(){IsActive=true,UserRoles=[new(){Role=new(){RoleCode=AppRoles.Student}}]}};
        foreach (var module in new[]{"Internship","Thesis"}) {
            var valid=new OfficialCourseEnrollment(1,101,module,11,7,"OFFICIAL_COHORT",["OFFICIAL_COHORT"],true,1,"Synthetic official list",1,clock.GetUtcNow().AddDays(-1),"v1") { Program = new(101,101,7,"FIXTURE",1,3m,7m) };
            CourseEligibilityAssessment Assess(int department=7) => module=="Internship"
                ? new InternshipPolicy(config,source,clock).ForRound(11).Assess(profile,department)
                : new ThesisEligibilityPolicy(config,source,clock).ForRound(11).Assess(profile,department);
            source.Value=new(true,[valid]);
            foreach (var (gpa,expected) in new (decimal?,bool)[]{(null,false),(-0.01m,false),(1.99m,false),(2m,true),(2.01m,true),(4m,true),(4.01m,false)}) {
                profile.Gpa=gpa; c.That(Assess().CanRegister==expected,module+" GPA boundary: "+(gpa?.ToString()??"missing"));
            }
            profile.Gpa=2m;
            foreach(var credits in new[]{0,60,9999}){profile.AccumulatedCredits=credits;c.That(Assess().CanRegister,module+" has no minimum accumulated credits: "+credits);}
            source.Value=new(false,[]);c.That(!Assess().CanRegister&&Assess().EnrollmentState==CourseEnrollmentState.Unavailable,module+" unavailable course-list schema never implies enrollment");
            source.Value=new(true,[]);c.That(!Assess().CanRegister&&Assess().EnrollmentState==CourseEnrollmentState.Missing,module+" active account and passing GPA are distinct from enrollment");
            source.Value=new(true,[valid,valid]);c.That(!Assess().CanRegister&&Assess().EnrollmentState==CourseEnrollmentState.Invalid,module+" duplicate enrollment fails closed");
            foreach(var bad in new[]{valid with {StudentId=102},valid with {RoundId=12},valid with {Module=module=="Internship"?"Thesis":"Internship"},valid with {DepartmentId=8},
                valid with {StudentCohortCode="OTHER_COHORT"},valid with {ScopeCohortCodes=[]},valid with {ScopeApproved=false},valid with {SourceReference=""},
                valid with {EnrollmentId=0},valid with {BatchId=0},valid with {AcceptedByUserId=0},valid with {AcceptedAt=default},valid with {AcceptedAt=clock.GetUtcNow().AddHours(1)},
                valid with {Version=""},valid with {RegistrationStatus="Pending"},valid with {RegistrationStatus="Withdrawn"}}) {
                source.Value=new(true,[bad]);c.That(!Assess().CanRegister,module+" wrong-scope/unaccepted/withdrawn enrollment is rejected");
            }
            source.Value=new(true,[valid]); profile.StudentNavigation.IsActive=false;c.That(!Assess().CanRegister,module+" inactive account is rejected");
            profile.StudentNavigation.IsActive=true;
            foreach (var program in new CourseProgramSnapshot?[] { null, valid.Program! with { StudentProgramVersionId=0 },
                valid.Program! with { StudentProgramVersionId=102 }, valid.Program! with { MajorId=8 }, valid.Program! with { ProgramCode="" },
                valid.Program! with { VersionNumber=0 }, valid.Program! with { InternshipCredits=0 }, valid.Program! with { ThesisCredits=-1 },
                valid.Program! with { InternshipCredits=1.001m }, valid.Program! with { ThesisCredits=1000m } }) {
                source.Value=new(true,[valid with {Program=program}]);
                c.That(!Assess().CanRegister&&Assess().ProgramLabel is null&&Assess().TotalCredits is null,module+" rejects missing, mismatched or invalid program configuration without inventing credits");
            }
            source.Value=new(true,[valid]);
            c.That(Assess().ProgramLabel=="FIXTURE · phiên bản 1"&&Assess().InternshipCredits==3m&&Assess().ThesisCredits==7m&&Assess().TotalCredits==10m,
                module+" displays credits and computed total only from the accepted program snapshot");
            profile.StudentNavigation.IsActive=true;c.That(!Assess(8).CanRegister,module+" another department is rejected");
            var roles=profile.StudentNavigation.UserRoles.ToArray();profile.StudentNavigation.UserRoles.Clear();c.That(!Assess().CanRegister,module+" missing Student role is rejected");
            foreach(var role in roles)profile.StudentNavigation.UserRoles.Add(role);
            c.That(Assess().Cohort=="OFFICIAL_COHORT",module+" cohort comes from authoritative membership/scope, never inferred from class label");
            c.That(!Assess().Reason.Contains("nợ môn")&&!Assess().EnrollmentStatus.Contains("xác minh"),module+" current assessment has no debt workflow");
        }
        c.That(new InternshipPolicy(config).ForRound(11).Assess(profile,7).EnrollmentState==CourseEnrollmentState.Unavailable&&
            new ThesisEligibilityPolicy(config).ForRound(11).Assess(profile,7).EnrollmentState==CourseEnrollmentState.Unavailable,"Both production policies use an unavailable course-list source until schema integration");
    }
    private static async Task InternshipAcademicChecks(Checks c)
    {
        CourseListPolicyChecks(c);
        using var app=new TestApp();app.UseAcceptedThesisEnrollments=true;
        app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(app.TempRoot,"internship");
        await app.ReadAsync(db=>db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite"?Task.FromResult(0):throw new InvalidOperationException("RAM only"));
        await app.SeedAsync();
        var f=await app.ReadAsync(async db=>{
            var s=await db.Students.Include(s=>s.StudentNavigation).Include(s=>s.Class).ThenInclude(cl=>cl.Major).SingleAsync(s=>s.StudentNavigation.Email=="student@example.invalid");
            s.Gpa=2m;s.AccumulatedCredits=0;var now=app.Clock.GetUtcNow().UtcDateTime;
            var term=new AcademicTerm {TermName="Course-list term",AcademicYear="2026-2027",Semester=1,StartDate=DateOnly.FromDateTime(now.AddDays(-30)),EndDate=DateOnly.FromDateTime(now.AddDays(90))};
            var round=new InternshipRound {Term=term,DepartmentId=s.Class.Major.DepartmentId,RoundName="Academic internship audit",Status="Draft",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(3),InternshipStart=DateOnly.FromDateTime(now.AddDays(4)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(40))};
            var employer=await db.Companies.Select(co=>co.CompanyId).SingleAsync();
            var position=new InternshipPosition {InternshipRound=round,CompanyId=employer,Title="Course-list position",Description="Synthetic",Requirements="Synthetic",Quota=3,Deadline=now.AddDays(2),ApprovalStatus="Approved",CreatedAt=now};
            db.InternshipPositions.Add(position);await db.SaveChangesAsync();
            return (Student:s.StudentId,Round:round.InternshipRoundId,Position:position.PositionId,Department:round.DepartmentId,Class:s.ClassId,Employer:employer,
                Admin:await db.Users.Where(u=>u.Email=="admin@example.invalid").Select(u=>u.UserId).SingleAsync());
        });
        var local=new Checks(app,c);using var admin=await local.Login("admin");using var student=await local.Login("student");using var employer=await local.Login("employer");using var lecturer=await local.Login("lecturer");using var guest=app.Client();
        var overview="/Admin/RoundReadiness?module=Internship&id="+f.Round;
        var preview=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Internship",f.Round,new(f.Admin,AppRoles.Admin)));
        c.That(preview.CanOpen&&preview.OfficiallyEligible==0&&preview.MissingEnrollment>0,"Opening is independent of individual course enrollment");
        foreach(var denied in new[]{student,employer,lecturer,guest})c.That(Checks.Denied(await denied.GetAsync(overview)),"Academic roster remains Admin-only");
        var row=(await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),null,1))).Rows.Single();
        c.That(Checks.Denied(await student.PostAsync("/Admin/InternshipRounds/SetStatus/"+f.Round,Checks.Form())),"Student cannot open a round");
        c.That(Checks.Redirect(await Checks.Post(admin,"/Admin/InternshipRounds","/Admin/InternshipRounds/SetStatus/"+f.Round,new(){["Version"]=row.Version,["Decision"]="Open"})),"Admin opens a valid round without creating course enrollment");
        var notices=await app.ReadAsync(db=>db.Notifications.Where(n=>n.RecipientUserId==f.Student&&n.TargetUrl=="/Student/Internships?roundId="+f.Round).Select(n=>n.Message).ToArrayAsync());
        c.That(notices.Length==1&&notices[0].Contains("chưa phải xác nhận đủ điều kiện")&&!notices[0].Contains("nợ môn"),"Schedule notice describes the course-list requirement without certifying enrollment");
        c.That((await Use<NotificationRecipientResolver,int[]>(app,s=>s.EligibleInternshipStudentsAsync(f.Round,null,app.Clock.GetUtcNow().UtcDateTime))).Length==0,"Application reminders require internship enrollment; a thesis enrollment cannot substitute");
        var apply="/Student/Internships/Apply/"+f.Position;
        async Task<HttpResponseMessage> Submit(string? tokenPage=null,bool csrf=true){
            using var form=new MultipartFormDataContent();if(csrf)form.Add(new StringContent(Checks.Token(await student.GetStringAsync(tokenPage??apply))),"__RequestVerificationToken");
            form.Add(new StringContent("Enrolled"),"EnrollmentStatus");form.Add(new StringContent("true"),"CanRegister");form.Add(new StringContent("4"),"Gpa");
            var pdf=new ByteArrayContent("%PDF-1.4\nSynthetic CV\n%%EOF"u8.ToArray());pdf.Headers.ContentType=new MediaTypeHeaderValue("application/pdf");form.Add(pdf,"Cv","cv.pdf");return await student.PostAsync(apply,form);
        }
        c.That((await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Forged internship enrollment/GPA fields cannot bypass an absent course list");
        c.That((await Submit(csrf:false)).StatusCode==HttpStatusCode.BadRequest,"Internship course-list POST still requires CSRF");
        var key=(f.Student,"Internship",f.Round);var accepted=app.Enrollment(f.Student,"Internship",f.Round,f.Department);
        app.CourseEnrollments[(f.Student,"Thesis",f.Round)]=accepted with {Module="Thesis"};
        c.That((await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Same numeric round in the thesis list grants no internship rights");
        foreach(var bad in new[]{accepted with {StudentCohortCode="OTHER"},accepted with {RoundId=f.Round+1},accepted with {RegistrationStatus="Withdrawn"}}){
            app.CourseEnrollments[key]=bad;c.That((await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Wrong cohort/round or withdrawn enrollment cannot submit");}
        app.CourseEnrollments[key]=accepted;
        foreach(var before in new[]{true,false}){
            var now=app.Clock.GetUtcNow().UtcDateTime;await app.ReadAsync(async db=>{var r=(await db.InternshipRounds.FindAsync(f.Round))!;r.RegistrationStart=now.AddDays(before?1:-3);r.RegistrationEnd=before?now.AddDays(3):now.AddMinutes(-1);await db.SaveChangesAsync();return 0;});
            try {try{await Use<InternshipRecruitmentService,int>(app,s=>s.ApplyAsync(f.Position,new(),new(f.Student,AppRoles.Student)));c.That(false,"Outside registration window");}catch(InternshipRuleException e){c.That(e.Status==422,"Accepted enrollment never bypasses the internship registration window");}
                c.That((await Submit("/Student/Internships")).StatusCode==HttpStatusCode.NotFound,"Out-of-window HTTP form is not exposed");}
            finally{await app.ReadAsync(async db=>{var r=(await db.InternshipRounds.FindAsync(f.Round))!;r.RegistrationStart=now.AddDays(-1);r.RegistrationEnd=now.AddDays(3);await db.SaveChangesAsync();return 0;});}
        }
        c.That(Checks.Redirect(await Submit()),"GPA exactly 2.0, zero credits and accepted enrollment allow application");
        c.That(await app.ReadAsync(db=>db.Students.AnyAsync(s=>s.StudentId==f.Student&&s.Gpa==2m&&s.AccumulatedCredits==0)),"Forged fields never update the student academic profile");
        var application=await app.ReadAsync(db=>db.InternshipApplications.Select(a=>a.ApplicationId).SingleAsync());
        async Task<HttpResponseMessage> Accept()=>await Checks.Post(employer,"/Employer/Internships/Applications","/Employer/Internships/Decide/"+application,
            new(){["Version"]=(await Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(new(f.Employer,AppRoles.Employer),null,null,1))).Rows.Single().Version,["Decision"]="Confirmed"});
        app.CourseEnrollments[key]=null;c.That((await Accept()).StatusCode==HttpStatusCode.UnprocessableEntity,"Employer acceptance rechecks current course-list membership");
        app.CourseEnrollments[key]=accepted with {RegistrationStatus="Withdrawn"};c.That((await Accept()).StatusCode==HttpStatusCode.UnprocessableEntity,"Withdrawn course enrollment blocks acceptance");
        c.That(await app.ReadAsync(db=>db.InternshipPlacements.CountAsync())==0,"Rejected course enrollment creates no placement");
        app.CourseEnrollments[key]=accepted;c.That(Checks.Redirect(await Accept()),"Accepted current enrollment permits the existing employer acceptance workflow");
        await app.ReadAsync(async db=>{var role=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Student);for(var i=0;i<21;i++)db.Users.Add(new(){FullName="Course roster "+i.ToString("D2"),Email="course-roster-"+i+"@example.invalid",PasswordHash="synthetic-not-a-login",IsActive=i!=20,CreatedAt=app.Clock.GetUtcNow().UtcDateTime,UserRoles=[new(){Role=role}],Student=new(){StudentCode="ACADEMIC"+i.ToString("D2"),ClassId=f.Class,Gpa=2m,AccumulatedCredits=0}});await db.SaveChangesAsync();return 0;});
        var first=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Internship",f.Round,new(f.Admin,AppRoles.Admin),"NotEnrolled",1,"ACADEMIC"));
        var second=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Internship",f.Round,new(f.Admin,AppRoles.Admin),"NotEnrolled",2,"ACADEMIC"));
        c.That(first.AcademicTotal==21&&first.InternshipAcademicRows.Count==20&&second.InternshipAcademicRows.Count==1,"Server course-list search/filter/paging includes all matching profiles");
        c.That(second.InternshipAcademicRows.Single().Assessment.Reason.Contains("đang hoạt động"),"Inactive profiles remain visible to Admin with a reason");
        var html=Checks.Decode(await admin.GetStringAsync(overview+"&academic=NotEnrolled&search=ACADEMIC"));
        c.That(html.Contains("Khóa đào tạo")&&html.Contains("Lớp")&&html.Contains("danh sách học phần")&&!html.Contains("nợ môn")&&html.Contains("search=ACADEMIC")&&html.Contains("Trang sau"),"Admin displays class, cohort, GPA, membership and reasons without debt columns");
        c.That((await admin.GetAsync(overview+"&academic=Debt")).StatusCode==HttpStatusCode.BadRequest,"Removed debt filter is rejected");
        foreach(var denied in new[]{admin,employer,lecturer,guest})c.That(Checks.Denied(await denied.GetAsync("/Student/AcademicEligibility?module=Internship&roundId="+f.Round)),"Self-service course eligibility is Student-only");
        var own=Checks.Decode(await student.GetStringAsync("/Student/AcademicEligibility?module=Internship&roundId="+f.Round+"&studentId=999&userId=999"));
        c.That(own.Contains("Điều kiện đăng ký học phần của bạn")&&own.Contains("Đủ điều kiện học vụ")&&!own.Contains("ACADEMIC00"),"Student sees only personal course eligibility; forged user IDs are ignored");
        c.That((await student.GetAsync("/Student/AcademicEligibility?module=Other&roundId="+f.Round)).StatusCode==HttpStatusCode.NotFound,"Self-service rejects another module");
        c.That((await student.GetAsync("/Student/AcademicEligibility?module=Internship&roundId=999999")).StatusCode==HttpStatusCode.NotFound,"Self-service rejects an inaccessible round");
        c.That((await student.PostAsync("/Student/AcademicEligibility",Checks.Form())).StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.BadRequest,"Self-service eligibility has no write action");
    }
}

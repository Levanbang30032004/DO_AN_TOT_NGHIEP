using System.Globalization;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace CompletionChecks { internal static class Runner { public static Task Main(string[] args)=>Stage4Checks.Entry.Completion(args); } }
namespace Stage4Checks
{
    internal static partial class Entry
    {
        public static async Task Completion(string[] args)
        {
            Checks? c=null;
            try {
                if(args.Length>0 && !args.SequenceEqual(new[]{"--browser-host"}) && !args.SequenceEqual(new[]{"--cv-only"}) && !args.SequenceEqual(new[]{"--internship-schedule"}) && !args.SequenceEqual(new[]{"--cv-browser-missing"}))throw new InvalidOperationException("Only isolated RAM/TestServer is allowed.");
                CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("vi-VN");
                using var app=new TestApp(); app.UseAcceptedInternshipEnrollments = true;
                app.AdditionalConfiguration["Stage3:Enabled"]="false"; // Explicit SQLite RAM runner, never SQL Server.
                app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(app.TempRoot,"internship");
                app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"]="2.0";
                app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"]="60";
                app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"]="2.5";
                app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"]="90";
                await app.ReadAsync(db=>db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite"?Task.FromResult(0):throw new InvalidOperationException("Refusing fixture writes outside SQLite RAM."));
                await app.SeedAsync();var f=await Fixtures(app);await CompletionFixtures(app,f);
                if(args.Contains("--internship-schedule")){c=new Checks(app);await InternshipScheduleChecks(app,c,f);Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");return;}
                if(args.Contains("--cv-only")){c=new Checks(app);await CvWorkflow(app,c,f);Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");return;}
                if(args.Length>0){await InternshipBrowserFixtures(app,f);if(args.Contains("--cv-browser-missing"))app.UseAcceptedInternshipEnrollments=false;await GradingChecks.BrowserHost.Run(app);return;}
                c=new Checks(app);SourceOrganizationChecks(app,c);await CvWorkflow(app,c,f);await Readiness(app,c,f);await Upcoming(app,c,f);await ErrorPages(app,c);await ProductionErrorPipeline(app,c);await ThesisAcademicChecks(app,c,f);await EmailChecks(app,c);await RateLimitChecks(c);
                await InternshipAcademicChecks(c);CourseEnrollmentPreviewChecks(c);await CourseEnrollmentExcelChecks(c);await Stage3PreparationChecks(c);
                Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
                Console.WriteLine("Synthetic SQLite RAM, TestServer and fake SMTP only. No main database or real delivery.");
            }catch(Exception e){Console.Error.WriteLine($"Passed: {c?.Passed??0}, Failed: 1, Skipped: 0\n{e}");Environment.ExitCode=1;}
        }
        private static async Task CompletionFixtures(TestApp app,Fixture f)=>await app.ReadAsync(async db=>{
            var now=app.Clock.GetUtcNow().UtcDateTime;
            foreach(var id in new[]{f.Student,f.Peer}){var s=(await db.Students.FindAsync(id))!;s.Gpa=3.25m;s.AccumulatedCredits=100;}
            var teacher=(await db.Lecturers.FindAsync(f.Teacher))!;teacher.MaxInternshipQuota=20;teacher.MaxThesisQuota=20;
            var round=new InternshipRound{TermId=await db.AcademicTerms.Select(t=>t.TermId).FirstAsync(),DepartmentId=f.Department,RoundName="Completion application round",Status="Open",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),InternshipStart=DateOnly.FromDateTime(now.AddDays(8)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(40))};
            for(var i=1;i<=3;i++)db.InternshipPositions.Add(new(){InternshipRound=round,CompanyId=f.Employer,Title="Completion position "+i,Description="Synthetic fixture",Requirements="Synthetic fixture",Quota=4,Deadline=now.AddDays(6),ApprovalStatus="Approved",CreatedAt=now});
            await db.SaveChangesAsync();return 0;
        });
    }
}

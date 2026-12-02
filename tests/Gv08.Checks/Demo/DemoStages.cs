using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static partial async Task Stage(DemoFactory app,State state){
        var step=Environment.GetEnvironmentVariable("ACCEPTANCE_STAGE")??"enrollments";
        if(step=="grading-read"){await GradingReadDemo(app,state);return;}
        if(step=="supervision"){await Supervision(app,state);await Preserve(app,true);return;}
        if(step=="topics"){await ProposeTopics(app,state);await Preserve(app,true);return;}
        if(step=="registration"){await OpenRegistration(app,state);return;}
        if(step=="groups"){await Groups(app,state);await Preserve(app,true);return;}
        if(step=="matching"){await MatchGroups(app,state);await Preserve(app,true);return;}
        if(step=="internships"){await Internships(app,state);await Preserve(app,true);return;}
        if(step=="reports"){await Reports(app,state);await Preserve(app,true);return;}
        if(step=="grades"){await Grades(app,state);await Preserve(app,true);return;}
        if(step=="verify"){await VerifyDemo(app,state);return;}
        if(step=="history"){await CombinedHistoryDemo(app,state);await Preserve(app,true);return;}
        if(step=="source-revalidation"){await SourceRevalidation(app,state);await Preserve(app,true);return;}
        if(step!="enrollments")throw new InvalidOperationException("Unknown demo stage");
        foreach(var module in new[]{"Internship","Thesis"}){
            var round=module=="Internship"?state.InternshipRound:state.ThesisRound;
            var existing=await app.Read(db=>db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round).Select(e=>e.StudentId).ToArrayAsync());
            if(existing.Length==321&&existing.Order().SequenceEqual(state.Students.Order())){Console.WriteLine("Already complete: "+module+" enrollments; no repeat write");continue;}
            if(existing.Length!=0)throw new InvalidOperationException("Partial enrollment state requires review; never overwrite/reset");
            var form=new CourseEnrollmentPreparationForm{Module=module,RoundId=round,ScopeId=module=="Internship"?state.InternshipScope:state.ThesisScope,
                InputKind="Existing",Selection=new(){StudentIds=state.Students},SourceReference=Reference};
            var token=await app.Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(form,state.Admin));
            var preview=await app.Use<CourseEnrollmentPreparationService,CoursePreparationPage>(s=>s.PageAsync(token,state.Admin,null,null,1));
            if(!preview.Snapshot.CanConfirm||preview.Snapshot.Rows.Count!=321||preview.Snapshot.Rows.Count(r=>r.Validation.GpaPassed)!=318)throw new InvalidOperationException("Demo preview must have 321 valid rows / 318 GPA pass");
            var receipt=await app.Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,state.Admin));
            state.Completed[module+"-enrollments"]="Batch #"+receipt.BatchId+"; 321 synthetic students, 318 GPA passed, 3 missing";Save(app,state);
            Console.WriteLine("PASS DEMO "+module+" confirmed 321 existing/synthetic profiles in shared test database only; batch #"+receipt.BatchId);
        }
        await Preserve(app,true);
    }
}

using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static async Task Grades(DemoFactory app,State state){
        if(state.Completed.ContainsKey("grades")){Console.WriteLine("Already complete: sample publications");return;}
        if(!state.Completed.ContainsKey("reports"))throw new InvalidOperationException("Complete appraised reports first");
        app.Clock.Set("reporting");
        var internshipPolicy=await app.Use<RoundGradingPolicyService,RoundPolicyPage>(s=>s.PageAsync(state.InternshipRound,state.Admin));
        if(internshipPolicy.Policy is null)await Act<RoundGradingPolicyService>(s=>s.ApplyAsync(new(){RoundId=state.InternshipRound,Version=internshipPolicy.Version,Reference=Reference,Confirm=true},state.Admin));
        var thesisPolicy=await app.Use<RoundGradingPolicyService,RoundPolicyPage>(s=>s.ThesisPageAsync(state.ThesisRound,state.Admin));
        if(thesisPolicy.Policy is null)await Act<RoundGradingPolicyService>(s=>s.ApplyThesisAsync(new(){RoundId=state.ThesisRound,Version=thesisPolicy.Version,SupervisorWeight=30,EnterpriseWeight=20,CouncilWeight=50,
            Reference="KIỂM THỬ: 30% GVHD, 20% doanh nghiệp, 50% hội đồng; chỉ đợt tổng hợp, không phải quy định trường.",Confirm=true},state.Admin));
        var templates=new Dictionary<string,int>();
        foreach(var type in new[]{"Enterprise","InternshipLecturer","ThesisSupervisor","ThesisEnterprise","DefenseCouncil"}){
            var name="[DEMO 22/321] Phiếu độc lập "+type;
            var id=await app.Read(db=>db.RubricTemplates.Where(t=>t.TemplateName==name).Select(t=>(int?)t.TemplateId).SingleOrDefaultAsync());
            templates[type]=id??await app.Use<RubricService,int>(s=>s.SaveAsync(0,new(){TemplateName=name,ModuleType=type is "Enterprise" or "InternshipLecturer"?"Internship":"Thesis",EvaluatorType=type,
                SourceReference=Reference,Guidance="Mẫu minh họa kiểm thử, không dùng trên main hoặc khẳng định là mẫu trường.",IsActive=true,Criteria=[new(){CriteriaName="Kết quả thực hiện theo minh chứng tổng hợp",MaxScore=10,WeightPercent=100,OrderIndex=1}]},new(state.Admin,"Admin")));
        }
        var teacher=await app.Read(db=>db.ThesisGroups.Where(g=>g.GroupId==state.SampleGroup).Select(g=>g.SupervisorLecturerId!.Value).SingleAsync());
        var chair=state.AddedLecturers.First(id=>id!=teacher);var member=state.AddedLecturers.First(id=>id!=teacher && id!=chair);
        var councilName="[DEMO 22/321] Hội đồng minh họa";
        var council=await app.Read(db=>db.DefenseCouncils.Where(c=>c.ThesisRoundId==state.ThesisRound && c.CouncilName==councilName).Select(c=>(int?)c.CouncilId).SingleOrDefaultAsync());
        council??=await app.Use<ThesisDefenseService,int>(s=>s.SaveCouncilAsync(new(){RoundId=state.ThesisRound,Name=councilName,Status="Active",ConflictRule="ExcludeSupervisor",Reference=Reference,Confirm=true,Members=[
            new(){LecturerId=chair,RoleLabel="Chủ tịch minh họa, được xác nhận biên bản",IsActive=true,RequiredToScore=true,CanConfirm=true},
            new(){LecturerId=member,RoleLabel="Ủy viên minh họa",IsActive=true,RequiredToScore=true}]},state.Admin));
        using var scope=app.Services.CreateScope();var protection=scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        var defense=await app.Use<ThesisDefenseService,DefenseDetails>(s=>s.DetailsAsync(state.SampleGroup,new(state.Admin,"Admin")));
        if(!defense.ScheduleId.HasValue){
            var editor=await app.Use<ThesisDefenseService,DefenseScheduleEditor>(s=>s.ScheduleFormAsync(0,state.SampleGroup,state.Admin));
            var form=editor.Form;form.CouncilId=council.Value;form.Start=new(2026,12,17,10,0,0);form.End=new(2026,12,17,11,0,0);form.RoomCode="DEMO-01";form.Location="Phòng bảo vệ tổng hợp";form.Reason=Reference;
            var preview=await app.Use<ThesisDefenseService,DefenseSchedulePreview>(s=>s.PreviewScheduleAsync(form,state.Admin,protection));
            if(preview.Error is not null)throw new InvalidOperationException(preview.Error);
            await app.Use<ThesisDefenseService,int>(s=>s.ConfirmScheduleAsync(preview.Token,true,state.Admin,protection));
        }
        defense=await app.Use<ThesisDefenseService,DefenseDetails>(s=>s.DetailsAsync(state.SampleGroup,new(state.Admin,"Admin")));
        if(defense.ScheduleStatus=="Confirmed")await Act<ThesisDefenseService>(s=>s.ChangeScheduleAsync(defense.ScheduleId!.Value,new(){Version=defense.ScheduleVersion!,Reason=Reference,Confirm=true},state.Admin,false));
        foreach(var student in state.SampleStudents){
            var groupMember=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==state.SampleGroup && m.StudentId==student && m.MemberStatus=="Active").Select(m=>m.GroupMemberId).SingleAsync());
            if(!await app.Read(db=>db.ThesisEnterpriseAssignments.AnyAsync(a=>a.GroupMemberId==groupMember && a.Status=="Active"))){
                var edit=await app.Use<ThesisDefenseService,EnterpriseEditor>(s=>s.EnterpriseFormAsync(groupMember,state.Admin));edit.Form.CompanyId=state.Company;edit.Form.EmployerUserId=state.Employer;edit.Form.Reference=Reference;edit.Form.Confirm=true;
                await app.Use<ThesisDefenseService,int>(s=>s.AssignEnterpriseAsync(edit.Form,state.Admin));
            }
        }
        var index=0;
        foreach(var student in state.SampleStudents){
            var placement=await app.Read(db=>db.InternshipPlacements.Where(p=>p.InternshipRoundId==state.InternshipRound && p.StudentId==student).Select(p=>new{p.PlacementId,Teacher=p.SupervisorLecturerId!.Value}).SingleAsync());
            await Card("Enterprise","InternshipStudent",placement.PlacementId,student,state.Employer,"Employer",8m+index/10m);
            await Card("InternshipLecturer","InternshipStudent",placement.PlacementId,student,placement.Teacher,"Lecturer",8.4m+index/10m);
            await Publish("Internship",placement.PlacementId,student);
            await Card("ThesisSupervisor","ThesisIndividual",state.SampleGroup,student,teacher,"Lecturer",index==0?0m:8m+index/10m);
            await Card("ThesisEnterprise","ThesisIndividual",state.SampleGroup,student,state.Employer,"Employer",8.6m+index/10m);
            await Card("DefenseCouncil","ThesisIndividual",state.SampleGroup,student,chair,"Lecturer",8m);
            await Card("DefenseCouncil","ThesisIndividual",state.SampleGroup,student,member,"Lecturer",9m);
            var confirmation=await app.Use<ThesisDefenseService,CouncilResultPage>(s=>s.CouncilPageAsync(state.SampleGroup,student,new(chair,"Lecturer")));
            if(confirmation.Current is null)await Act<ThesisDefenseService>(s=>s.ConfirmCouncilAsync(new(){GroupId=state.SampleGroup,StudentId=student,Version=confirmation.Form.Version,
                Score=7.8m+index/10m,Reference=Reference,Reason="Kết quả xác nhận theo biên bản minh họa, được nhập rõ và khác trung bình phiếu thành viên.",Minutes=DemoPdf("Council minutes"),Confirm=true},new(chair,"Lecturer")));
            var groupMember=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==state.SampleGroup && m.StudentId==student).Select(m=>m.GroupMemberId).SingleAsync());
            await Publish("Thesis",groupMember,student);
            var internshipEnrollment=await app.Read(db=>db.CourseEnrollments.Where(e=>e.StudentId==student && e.InternshipRoundId==state.InternshipRound).Select(e=>e.EnrollmentId).SingleAsync());
            var thesisEnrollment=await app.Read(db=>db.CourseEnrollments.Where(e=>e.StudentId==student && e.ThesisRoundId==state.ThesisRound).Select(e=>e.EnrollmentId).SingleAsync());
            var combined=await app.Use<CombinedResultService,CombinedDetails>(s=>s.DetailsAsync(state.Admin,student));
            if(!combined.Result.PublishedScore.HasValue){
                var preview=await app.Use<CombinedResultService,CombinedPreview>(s=>s.PreviewAsync(state.Admin,new(){StudentId=student,InternshipEnrollmentId=internshipEnrollment,PlacementId=placement.PlacementId,ThesisEnrollmentId=thesisEnrollment,GroupMemberId=groupMember,Reference=Reference}));
                if(!preview.Result.Ready)throw new InvalidOperationException(preview.Result.Reason);
                await Act<CombinedResultService>(s=>s.PublishAsync(state.Admin,student,preview.Token));
            }
            var own=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));var source=own.Source??throw new InvalidOperationException("Published combined source missing");
            var expected=decimal.Round((source.Internship.Score*source.Program.InternshipCredits+source.Thesis.Score*source.Program.ThesisCredits)/(source.Program.InternshipCredits+source.Program.ThesisCredits),2,MidpointRounding.AwayFromZero);
            if(own.PublishedScore!=expected || source.Program.Id!=state.Program)throw new InvalidOperationException("Historical credit-weighted result is inconsistent");
            File.WriteAllBytes(Path.Combine(app.Folder,$"DEMO_KET_QUA_{student}.xlsx"),await app.Use<CombinedResultService,byte[]>(s=>s.StudentExportAsync(student,student)));
            Console.WriteLine($"PASS DEMO sample {++index}/{state.SampleStudents.Length}: two independent course receipts and credit-weighted publication verified");
        }
        state.Completed["grades"]=$"{state.SampleStudents.Length} students: 50/50 internship, separate 30/20/50 test thesis policy, independent council cards/manual minutes, course and credit-weighted publications; includes valid zero component";Save(app,state);
        async Task Act<S>(Func<S,Task> action)where S:notnull=>await app.Use<S,int>(async s=>{await action(s);return 0;});
        async Task Card(string type,string target,int id,int student,int actor,string role,decimal score){
            var template=templates[type];int? explicitStudent=target=="InternshipStudent"?null:student;
            if(await app.Read(db=>db.Evaluations.AnyAsync(e=>e.TemplateId==template && e.EvaluationTarget==target && e.EvaluatorUserId==actor && e.StudentId==explicitStudent && (target=="InternshipStudent"?e.InternshipPlacementId==id:e.ThesisGroupId==id))))return;
            var form=await app.Use<EvaluationService,EvaluationForm>(s=>s.FormAsync(template,target,id,explicitStudent,new(actor,role)));form.Scores.ForEach(r=>r.Score=score);form.GeneralComment=Reference;form.Evidence=DemoPdf("Independent "+type+" card");
            await app.Use<EvaluationService,int>(s=>s.SaveAsync(form,new(actor,role)));
        }
        async Task Publish(string module,int id,int student){
            if(await app.Use<FinalResultService,PublishedResult?>(s=>s.StudentAsync(student,module,id)) is not null)return;
            var preview=await app.Use<FinalResultService,ResultPreview>(s=>s.PreviewAsync(state.Admin,module,id));
            if(!preview.Result.Ready)throw new InvalidOperationException(preview.Result.Reason);
            await app.Use<FinalResultService,bool>(s=>s.PublishAsync(state.Admin,module,id,preview.Token));
        }
        Console.WriteLine("PASS DEMO "+state.Completed["grades"]);
    }
}

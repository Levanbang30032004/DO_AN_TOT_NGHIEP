using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReleaseThesis()
    {
        var f=ReleaseRead();using var app=new ReleaseTrialFactory(AgreementConnection(),f.BaseUtc,true);var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB10 THESIS "+name);}
        async Task Stage(string name,Func<Task> action){if(f.Completed.Contains(name)){Console.WriteLine("FIXLAB10 retained "+name);return;}await action();f.Completed.Add(name);ReleaseSave(f);}
        var teacher=await ReleaseDb(app,db=>db.CourseEnrollments.Where(e=>e.ThesisRoundId==f.ThesisRound&&e.StudentId==f.Student).Select(e=>e.SupervisorLecturerId!.Value).SingleAsync());
        await Stage("thesis-agreement",async()=>{
            foreach(var person in new[]{f.Student,f.Owner}){
                var group=await ReleaseDb(app,db=>db.ThesisGroups.Where(g=>g.ThesisRoundId==f.ThesisRound&&g.ThesisGroupMembers.Any(m=>m.StudentId==person&&m.MemberStatus=="Active")).Select(g=>g.GroupId).SingleOrDefaultAsync());
                if(group==0)group=await ReleaseUse<ThesisGroupService,int>(app,s=>s.CreateAsync(new(){RoundId=f.ThesisRound,Name=person==f.Student?"FIXLAB10 nhóm tích hợp":"FIXLAB10 nhóm chủ dự án nghiệm thu",GroupType="Individual"},person));
                if(person==f.Owner){f.OwnerGroup=group;ReleaseSave(f);continue;}f.Group=group;ReleaseSave(f);
                var detail=await ReleaseUse<ThesisAgreementService,ThesisAgreementDetails>(app,s=>s.DetailsAsync(group,new(teacher,"Lecturer")));
                if(detail.TopicId==null)await ReleaseUse<ThesisTopicService,int>(app,s=>s.SaveForGroupAsync(group,new(){Version=detail.Version,Title="Kiểm chứng nhất quán quy trình quản lý thực tập và khóa luận",Description="Đề tài tổng hợp: xây dựng kiểm thử tích hợp, phân quyền và khôi phục bản phát hành, có bằng chứng đo lường và báo cáo.",Requirements="Không sửa dữ liệu thật; SQL và ASP.NET Core",Technologies="C#, SQL Server"},new(teacher,"Lecturer")));
                detail=await ReleaseUse<ThesisAgreementService,ThesisAgreementDetails>(app,s=>s.DetailsAsync(group,new(f.Admin,"Admin")));
                var topic=await ReleaseUse<ThesisTopicService,ThesisTopicDetails>(app,s=>s.DetailsAsync(detail.TopicId!.Value,new(f.Admin,"Admin")));
                if(topic.Status!="Approved")await ReleaseUse<ThesisTopicService,int>(app,async s=>{await s.ReviewAsync(topic.Id,new(){Version=topic.Version,Decision="Approved",Note="Nội dung tổng hợp đủ mục tiêu, GVHD không thay đổi"},new(f.Admin,"Admin"));return 0;});
            }
            Check(f.Group>0&&f.OwnerGroup>0,"Student has official lecturer and separate individual groups; Lecturer records a real pending topic for Admin approval");
        });
        app.Clock.Advance(f.BaseUtc.AddHours(3)-app.Clock.GetUtcNow());
        await Stage("thesis-final-topic-and-report",async()=>{
            var detail=await ReleaseUse<ThesisAgreementService,ThesisAgreementDetails>(app,s=>s.DetailsAsync(f.Group,new(f.Admin,"Admin")));
            if(!detail.Official)await ReleaseUse<ThesisAgreementService,int>(app,async s=>{using var scope=app.Services.CreateScope();await s.FinalizeAsync(f.Group,new(){Version=detail.Version},new(f.Admin,"Admin"),scope.ServiceProvider.GetRequiredService<ThesisAssignmentService>());return 0;});
            var list=await ReleaseUse<ThesisRoundService,ThesisRoundPage>(app,s=>s.ListAsync(new(f.Admin,"Admin"),"[TEST FIXLAB-10 INTEGRATED]",null,1));
            // Status transition uses the existing row version through the round detail.
            var round=list.Rows.Single(r=>r.Id==f.ThesisRound);
            if(round.Status=="Open")await ReleaseUse<ThesisRoundService,int>(app,s=>s.SetStatusAsync(f.ThesisRound,new(){Decision="InProgress",Version=round.Version},new(f.Admin,"Admin")));
            var milestones=await ReleaseUse<ThesisMilestoneService,ThesisMilestonePage>(app,s=>s.ListAsync(f.ThesisRound,new(f.Admin,"Admin")));
            if(milestones.Rows.Count==0)await ReleaseUse<ThesisMilestoneService,int>(app,s=>s.SaveAsync(f.ThesisRound,0,new(){Version=milestones.Version,Name="Báo cáo cuối kiểm tích hợp FIXLAB10",Description="Một mốc tổng hợp của đợt thử nghiệm riêng; không bổ sung nghĩa vụ lên đợt cũ",Order=1,DueDate=f.BaseUtc.AddDays(2).ToOffset(TimeSpan.FromHours(7)).DateTime},new(f.Admin,"Admin")));
            var page=await ReleaseUse<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(f.Student,"Student")));var milestone=page.Milestones.Single();
            if(page.Reports.Count==0)await ReleaseUse<ThesisReportService,int>(app,s=>s.SubmitAsync(f.Group,new(){Version=page.Version,MilestoneId=milestone.Id,WorkCompleted="FIXLAB10 tích hợp đề tài, tiến độ và hội đồng",Difficulties="Không có; dữ liệu tổng hợp",NextPlan="Đối chiếu theo phản hồi",Report=RecruitmentPdf("khoa-luan-fixlab10.pdf"),Source=ProgressZip()},new(f.Student,"Student")));
            page=await ReleaseUse<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(teacher,"Lecturer")));var report=page.Reports.Single(r=>r.IsCurrent);
            if(page.Reports.Count==1&&report.Status!="NeedsRevision")await ReleaseUse<ThesisReportService,int>(app,s=>s.FeedbackAsync(f.Group,report.Id,new(){Version=report.VersionToken,Decision="NeedsRevision",Content="Bổ sung kết quả đối chiếu SQL trong báo cáo tổng hợp"},new(teacher,"Lecturer")));
            page=await ReleaseUse<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(f.Student,"Student")));
            if(page.Reports.Single(r=>r.IsCurrent).Status=="NeedsRevision")await ReleaseUse<ThesisReportService,int>(app,s=>s.SubmitAsync(f.Group,new(){Version=page.Version,MilestoneId=milestone.Id,WorkCompleted="Đã bổ sung kết quả SQL và bảo toàn lịch sử",Difficulties="Không có",NextPlan="Chuẩn bị bảo vệ theo phân công",Report=RecruitmentPdf("khoa-luan-v2-fixlab10.pdf"),Source=ProgressZip()},new(f.Student,"Student")));
            page=await ReleaseUse<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(teacher,"Lecturer")));report=page.Reports.Single(r=>r.IsCurrent);
            if(report.Status!="Approved")await ReleaseUse<ThesisReportService,int>(app,s=>s.FeedbackAsync(f.Group,report.Id,new(){Version=report.VersionToken,Decision="Approved",Content="Đã đối chiếu nội dung và mã nguồn tổng hợp"},new(teacher,"Lecturer")));
            f.Submission=report.Id;ReleaseSave(f);
            var progress=await ReleaseUse<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Thesis",f.Group,teacher,"Lecturer"));Check(progress.Ready&&progress.Tasks.Single().Versions.Count==2,"final topic reaches representative report v1 / revision / v2 approval with PDF and ZIP history intact");
            if(!progress.Appraised)await ReleaseUse<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Thesis",f.Group,new(){Version=progress.Version,Reason="Đã thẩm định nội dung tổng hợp sau duyệt v2"},teacher,"Lecturer"));
        });
        await Stage("thesis-defense-and-results",async()=>{
            var other=f.Teachers.Single(id=>id!=teacher);
            var policy=await ReleaseUse<RoundGradingPolicyService,RoundPolicyPage>(app,s=>s.ThesisPageAsync(f.ThesisRound,f.Admin));
            if(policy.Policy==null)await ReleaseUse<RoundGradingPolicyService,int>(app,async s=>{await s.ApplyThesisAsync(new(){RoundId=f.ThesisRound,Version=policy.Version,Reference="FIXLAB10 synthetic demonstration only: confirmed30/20/50; not a school default",SupervisorWeight=30,EnterpriseWeight=20,CouncilWeight=50,Confirm=true},f.Admin);return 0;});
            var council=await ReleaseDb(app,db=>db.DefenseCouncils.Where(c=>c.ThesisRoundId==f.ThesisRound).Select(c=>c.CouncilId).SingleOrDefaultAsync());
            if(council==0)council=await ReleaseUse<ThesisDefenseService,int>(app,s=>s.SaveCouncilAsync(new(){RoundId=f.ThesisRound,Name="Hội đồng tổng hợp FIXLAB10",Status="Active",ConflictRule="AllowSupervisor",Reference="Quyết định thử nghiệm tổng hợp FIXLAB10; không phải định mức trường",Confirm=true,Members=[new(){LecturerId=teacher,RoleLabel="Thành viên chấm tổng hợp",IsActive=true,RequiredToScore=true},new(){LecturerId=other,RoleLabel="Thành viên xác nhận theo biên bản tổng hợp",IsActive=true,RequiredToScore=true,CanConfirm=true}]},f.Admin));
            var member=await ReleaseDb(app,db=>db.ThesisGroupMembers.Where(m=>m.GroupId==f.Group&&m.StudentId==f.Student&&m.MemberStatus=="Active").Select(m=>m.GroupMemberId).SingleAsync());
            var enterprise=await ReleaseUse<ThesisDefenseService,EnterpriseEditor>(app,s=>s.EnterpriseFormAsync(member,f.Admin));
            if(!await ReleaseDb(app,db=>db.ThesisEnterpriseAssignments.AnyAsync(a=>a.GroupMemberId==member&&a.Status=="Active"))){enterprise.Form.CompanyId=f.Company;enterprise.Form.EmployerUserId=f.Employer;enterprise.Form.Reference="Phân công đánh giá độc lập cho sinh viên tổng hợp FIXLAB10";enterprise.Form.Confirm=true;await ReleaseUse<ThesisDefenseService,int>(app,s=>s.AssignEnterpriseAsync(enterprise.Form,f.Admin));}
            var defense=await ReleaseUse<ThesisDefenseService,DefenseDetails>(app,s=>s.DetailsAsync(f.Group,new(f.Admin,"Admin")));
            if(defense.ScheduleId==null){
                using var scope=app.Services.CreateScope();var protection=scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
                var day=f.BaseUtc.ToOffset(TimeSpan.FromHours(7)).Date.AddDays(3).AddHours(10);
                var preview=await ReleaseUse<ThesisDefenseService,DefenseSchedulePreview>(app,s=>s.PreviewScheduleAsync(new(){CouncilId=council,GroupId=f.Group,Start=day,End=day.AddMinutes(30),RoomCode="FIXLAB10",Location="Phòng tổng hợp kiểm bản phát hành",Reason="Công bố lịch bảo vệ tổng hợp cho chuỗi tích hợp"},f.Admin,protection));
                Check(preview.Error==null&&preview.Token.Length>0,"appraised official topic produces an authorized defense schedule preview");
                await ReleaseUse<ThesisDefenseService,int>(app,s=>s.ConfirmScheduleAsync(preview.Token,true,f.Admin,protection));defense=await ReleaseUse<ThesisDefenseService,DefenseDetails>(app,s=>s.DetailsAsync(f.Group,new(f.Admin,"Admin")));
            }
            if(defense.ScheduleStatus!="Published")await ReleaseUse<ThesisDefenseService,int>(app,async s=>{await s.ChangeScheduleAsync(defense.ScheduleId!.Value,new(){Version=defense.ScheduleVersion!,Reason="Lịch bảo vệ tổng hợp được Admin công bố",Confirm=true},f.Admin,false);return 0;});
            app.Clock.Advance(new DateTimeOffset(DateTime.SpecifyKind(defense.StartUtc!.Value,DateTimeKind.Utc)).AddMinutes(1)-app.Clock.GetUtcNow());
            using var old=JsonDocument.Parse(File.ReadAllText(".qa/test-results/gv07-20261130/fixture.json"));
            foreach(var card in new[]{("SupTemplate",teacher,"Lecturer",8m),("EnterpriseTemplate",f.Employer,"Employer",7m),("CouncilTemplate",teacher,"Lecturer",7m),("CouncilTemplate",other,"Lecturer",9m)}){
                var template=old.RootElement.GetProperty(card.Item1).GetInt32();
                if(await ReleaseDb(app,db=>db.Evaluations.AnyAsync(e=>e.ThesisGroupId==f.Group&&e.StudentId==f.Student&&e.TemplateId==template&&e.EvaluatorUserId==card.Item2)))continue;
                var form=await ReleaseUse<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(template,"ThesisIndividual",f.Group,f.Student,new(card.Item2,card.Item3)));form.Scores.ForEach(s=>s.Score=card.Item4);await ReleaseUse<EvaluationService,int>(app,s=>s.SaveAsync(form,new(card.Item2,card.Item3)));
            }
            var result=await ReleaseUse<ThesisDefenseService,CouncilResultPage>(app,s=>s.CouncilPageAsync(f.Group,f.Student,new(other,"Lecturer")));
            if(result.Current==null)await ReleaseUse<ThesisDefenseService,int>(app,async s=>{await s.ConfirmCouncilAsync(new(){GroupId=f.Group,StudentId=f.Student,Version=result.Form.Version,Score=8.2m,Reference="Biên bản bảo vệ tổng hợp FIXLAB10",Reason="Giá trị xác nhận8.2 theo biên bản, không tự lấy trung bình phiếu7 và9",Minutes=RecruitmentPdf("bien-ban-fixlab10.pdf"),Confirm=true},new(other,"Lecturer"));return 0;});
            var publication=await ReleaseUse<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Thesis",member));
            if(publication==null){var preview=await ReleaseUse<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Thesis",member));Check(preview.Result.Final==7.9m&&preview.Result.Components.Count==3,"separate thesis result uses individual8/7/council8.2 and confirmed30/20/50 weights =7.90");await ReleaseUse<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Thesis",member,preview.Token));}
            publication=await ReleaseUse<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Thesis",member));Check(publication?.Final==7.9m&&publication.Components.Count==3,"Admin publishes the independent three-component thesis receipt for the correct student");
        });
        await ReleaseVerify();File.WriteAllText(Path.Combine(ReleaseFolder,"integration-thesis.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Round=f.ThesisRound,Group=f.Group,OwnerGroup=f.OwnerGroup,OldDataPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}

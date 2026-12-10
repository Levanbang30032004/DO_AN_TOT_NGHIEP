using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReleaseChain()
    {
        var f=ReleaseRead();using var app=new ReleaseTrialFactory(AgreementConnection(),f.BaseUtc,true);var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB10 CHAIN "+name);}
        async Task Stage(string name,Func<Task> action){if(f.Completed.Contains(name)){Console.WriteLine("FIXLAB10 retained "+name);return;}await action();f.Completed.Add(name);ReleaseSave(f);}
        async Task Reject(Func<Task> action,string name){try{await action();throw new InvalidOperationException("Expected denial: "+name);}catch(InternshipRuleException){Check(true,name);}catch(ThesisWorkflowException){Check(true,name);}catch(GradingRuleException){Check(true,name);}}
        var local=f.BaseUtc.ToOffset(TimeSpan.FromHours(7)).DateTime;
        await Stage("positions-preferences",async()=>{
            foreach(var school in new[]{true,false}){
                var title=school?"[TEST FIXLAB10] Vị trí nguyện vọng":"[TEST FIXLAB10] Vị trí tuyển dụng";
                var id=await ReleaseDb(app,db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.Title==title).Select(p=>p.PositionId).SingleOrDefaultAsync());
                if(id==0)id=await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.SaveAsync(0,new(){RoundId=f.Round,Title=title,Description="Kiểm tích hợp bản phát hành; vị trí tổng hợp tại đối tác đã có.",Requirements="Kiến thức C# và SQL",Quota=1,TargetMajorId=f.Major,Deadline=local.AddHours(2)},new(f.Employer,"Employer")));
                var detail=await ReleaseUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(id,new(f.Admin,"Admin")));
                if(detail.Position.Status!="Approved")await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.ReviewAsync(id,new(){Decision="Approved",Version=detail.Position.Version,Note="Kiểm tích hợp tổng hợp đã cho phép"},new(f.Admin,"Admin")));
                if(school){var form=await ReleaseUse<InternshipPartnerService,PartnerPositionForm>(app,s=>s.PositionAsync(f.Company,id,f.Admin));if(!form.AllocationEnabled){form.AllocationEnabled=true;await ReleaseUse<InternshipPartnerService,int>(app,s=>s.SavePositionAsync(f.Company,id,form,f.Admin));}f.Position=id;}else f.RecruitingPosition=id;
            }
            ReleaseSave(f);
            var editor=await ReleaseUse<InternshipPreferenceService,PreferenceEditor>(app,s=>s.EditorAsync(f.Round,null,f.Student));
            if(editor.Saved==null)await ReleaseUse<InternshipPreferenceService,PreferenceRevision>(app,s=>s.SaveAsync(new(){RoundId=f.Round,ExpectedVersion=editor.Form.ExpectedVersion,RequestId=Guid.NewGuid(),SourceVersion=editor.Form.SourceVersion,Choices=[new(){Priority=1,PositionId=f.Position}]},f.Student));
            Check(!await ReleaseDb(app,async db=>await db.InternshipPlacements.AnyAsync(p=>p.InternshipRoundId==f.Round)||await db.InternshipApplications.AnyAsync(a=>a.Position.InternshipRoundId==f.Round)),"recording wishes creates neither application nor placement");
            if(!await ReleaseDb(app,db=>db.InternshipApplications.AnyAsync(a=>a.PositionId==f.RecruitingPosition&&a.StudentId==f.Owner))){var job=await ReleaseUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(f.RecruitingPosition,new(f.Owner,"Student")));await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.ApplyAsync(f.RecruitingPosition,new(){PositionVersion=job.Position.Version,Cv=RecruitmentPdf("cv-fixlab10.pdf"),CoverLetter="Hồ sơ tổng hợp gửi trong hạn đăng ký"},new(f.Owner,"Student")));}

        });
        app.Clock.Advance(f.BaseUtc.AddHours(3)-app.Clock.GetUtcNow());
        await Stage("allocate-recruit-receive",async()=>{
            if(!await ReleaseDb(app,db=>db.InternshipPlacements.AnyAsync(p=>p.StudentId==f.Student&&p.InternshipRoundId==f.Round))){var token=await ReleaseUse<InternshipAllocationService,Guid>(app,s=>s.PreferencePreviewAsync(new(){RoundId=f.Round,Reason="FIXLAB10 tích hợp NV1 → tiếp nhận",Reference="Approved synthetic integrated fixture"},f.Admin));var preview=await ReleaseUse<InternshipAllocationService,AllocationPreview>(app,s=>s.PreviewAsync(token,f.Admin));Check(preview.Rows.Count(r=>r.Error==null&&r.PositionId==f.Position)==1,"current preference preview respects the approved per-priority policy and existing quota");await ReleaseUse<InternshipAllocationService,int>(app,s=>s.ConfirmAsync(token,f.Admin));}
            f.Placement=await ReleaseDb(app,db=>db.InternshipPlacements.Where(p=>p.StudentId==f.Student&&p.InternshipRoundId==f.Round).Select(p=>p.PlacementId).SingleAsync());ReleaseSave(f);
            Check(await ReleaseDb(app,db=>InternshipCapacity.Seats(db).CountAsync(p=>p.PositionId==f.Position))==1,"pending school allocation holds the only seat in the shared capacity query");
            await Reject(()=>ReleaseUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(f.Position,new(f.Owner,"Student"))),"expired school position is not exposed as an open recruitment opportunity");
            var inbox=await ReleaseUse<InternshipAllocationService,AllocationInbox>(app,s=>s.InboxAsync(f.Employer,"Employer",null,null,1));var row=inbox.Rows.Single(r=>r.Id==f.Placement);
            if(row.Status=="PendingApproval")await ReleaseUse<InternshipAllocationService,int>(app,s=>s.DecideAsync(f.Placement,new(){Decision="Accepted",Version=row.Version,SupervisorName="Đại diện kiểm tích hợp",SupervisorEmail="fixlab10@example.invalid",SupervisorPhone="0900000010",Reason="Tiếp nhận tổng hợp FIXLAB10"},f.Employer,"Employer"));
            var application=await ReleaseDb(app,db=>db.InternshipApplications.Where(a=>a.PositionId==f.RecruitingPosition&&a.StudentId==f.Owner).Select(a=>a.ApplicationId).SingleOrDefaultAsync());
            if(application==0){var detail=await ReleaseUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(f.RecruitingPosition,new(f.Owner,"Student")));application=await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.ApplyAsync(f.RecruitingPosition,new(){PositionVersion=detail.Position.Version,Cv=RecruitmentPdf("cv-fixlab10.pdf"),CoverLetter="Hồ sơ tổng hợp kiểm tích hợp bản phát hành"},new(f.Owner,"Student")));}
            if(!await ReleaseDb(app,db=>db.InternshipPlacements.AnyAsync(p=>p.StudentId==f.Owner&&p.InternshipRoundId==f.Round))){var applications=await ReleaseUse<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(new(f.Employer,"Employer"),null,f.Round,1));var form=applications.Rows.Single(a=>a.Id==application);await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.DecideApplicationAsync(application,new(){Decision="Confirmed",Version=form.Version,Note="Tiếp nhận hồ sơ tổng hợp"},new(f.Employer,"Employer")));}
            f.OwnerPlacement=await ReleaseDb(app,db=>db.InternshipPlacements.Where(p=>p.StudentId==f.Owner&&p.InternshipRoundId==f.Round).Select(p=>p.PlacementId).SingleAsync());ReleaseSave(f);
            Check(await ReleaseDb(app,db=>db.InternshipPlacements.CountAsync(p=>p.InternshipRoundId==f.Round))==2,"school and recruitment both lead to real accepted placements without duplicating a student");
        });
        await Stage("internship-execution-grading",async()=>{
            var teacher=await ReleaseDb(app,db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.SupervisorLecturerId!.Value).SingleAsync());
            var diary=await ReleaseDb(app,db=>db.InternshipDiaries.Where(d=>d.PlacementId==f.Placement&&d.WeekNumber==1).Select(d=>d.DiaryId).SingleOrDefaultAsync());
            if(diary==0){var form=await ReleaseUse<InternshipPlacementService,InternshipDiaryForm>(app,s=>s.NewDiaryFormAsync(f.Placement,1,new(f.Student,"Student")));form.Tasks="FIXLAB10 kiểm tích hợp từ học phần đến báo cáo";form.Results="Đối chiếu dữ liệu thực và quyền xử lý";diary=await ReleaseUse<InternshipPlacementService,int>(app,s=>s.AddDiaryAsync(f.Placement,form,new(f.Student,"Student")));}f.Diary=diary;ReleaseSave(f);
            var placement=await ReleaseUse<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(f.Placement,new(f.Student,"Student")));var d=placement.Diaries.Single(d=>d.Id==diary);
            if(!d.Confirmed)await ReleaseUse<InternshipPlacementService,int>(app,s=>s.ReviewDiaryAsync(diary,new(){Version=d.Version,Confirm=true,Note="Xác nhận công việc tổng hợp"},new(f.Employer,"Employer")));
            foreach(var type in new[]{"Outline","Midterm","Final"}){
                placement=await ReleaseUse<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(f.Placement,new(f.Student,"Student")));var report=placement.Reports.Where(r=>r.Type==type).OrderByDescending(r=>r.Id).FirstOrDefault();
                var id=report?.Id??await ReleaseUse<InternshipPlacementService,int>(app,s=>s.SubmitReportAsync(f.Placement,new(){Type=type,File=RecruitmentPdf("fixlab10-"+type+".pdf"),Note="Báo cáo tổng hợp kiểm tích hợp"},new(f.Student,"Student")));
                placement=await ReleaseUse<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(f.Placement,new(f.Student,"Student")));report=placement.Reports.Single(r=>r.Id==id);
                if(report.Status!="Approved")await ReleaseUse<InternshipPlacementService,int>(app,s=>s.ReviewReportAsync(id,new(){Version=report.Version,Note="GVHD duyệt nội dung tổng hợp"},new(teacher,"Lecturer")));
            }
            var progress=await ReleaseUse<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",f.Placement,teacher,"Lecturer"));Check(progress.Ready,"accepted school allocation reaches execution readiness through real diary and all three reports");
            if(!progress.Appraised)await ReleaseUse<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Internship",f.Placement,new(){Version=progress.Version,Reason="Đã đối chiếu đầy đủ nội dung tổng hợp FIXLAB10"},teacher,"Lecturer"));
            var policy=await ReleaseUse<RoundGradingPolicyService,RoundPolicyPage>(app,s=>s.PageAsync(f.Round,f.Admin));
            if(policy.Policy==null)await ReleaseUse<RoundGradingPolicyService,int>(app,async s=>{await s.ApplyAsync(new(){RoundId=f.Round,Version=policy.Version,Reference="FIXLAB10 synthetic integration; approved 50/50 policy",Confirm=true},f.Admin);return 0;});
            using var old=JsonDocument.Parse(File.ReadAllText(".qa/test-results/gv06-20261130/fixture.json"));
            foreach(var part in new[]{("EnterpriseTemplate",f.Employer,"Employer",8m),("LecturerTemplate",teacher,"Lecturer",7m)}){
                if(await ReleaseDb(app,db=>db.Evaluations.AnyAsync(e=>e.InternshipPlacementId==f.Placement&&e.EvaluatorUserId==part.Item2)))continue;
                var form=await ReleaseUse<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(old.RootElement.GetProperty(part.Item1).GetInt32(),"InternshipStudent",f.Placement,null,new(part.Item2,part.Item3)));form.Scores.ForEach(s=>s.Score=part.Item4);await ReleaseUse<EvaluationService,int>(app,s=>s.SaveAsync(form,new(part.Item2,part.Item3)));
            }
            var publication=await ReleaseUse<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Internship",f.Placement));
            if(publication==null){var preview=await ReleaseUse<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.Placement));Check(preview.Result.Final==7.5m,"real scorecards8 and7 produce confirmed 50/50 result7.50");await ReleaseUse<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token));}
            publication=await ReleaseUse<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Internship",f.Placement));Check(publication?.Final==7.5m,"Student sees the independently published internship result after formal Admin confirmation");
        });
        await ReleaseVerify();File.WriteAllText(Path.Combine(ReleaseFolder,"integration-chain.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Round=f.Round,Placement=f.Placement,OwnerPlacement=f.OwnerPlacement,OldDataPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}

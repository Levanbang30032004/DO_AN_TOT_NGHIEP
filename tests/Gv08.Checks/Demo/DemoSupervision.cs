using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static async Task Supervision(DemoFactory app,State state){
        foreach(var module in new[]{"Internship","Thesis"}){
            var key="supervision-"+module;if(state.Completed.ContainsKey(key)){Console.WriteLine("Already complete: "+key);continue;}
            var round=module=="Internship"?state.InternshipRound:state.ThesisRound;
            if(module=="Internship"){
                var status=await app.Read(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==round).Select(r=>r.Status).SingleAsync());
                if(status=="Draft"){
                    var rows=await app.Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(s=>s.ListAsync(new(state.Admin,"Admin"),"[DEMO 22/321]",1));
                    await app.Use<InternshipRoundService,int>(s=>s.SetStatusAsync(round,new(){Decision="Open",Version=rows.Rows.Single(r=>r.Id==round).Version},new(state.Admin,"Admin")));
                }
            }else if(await app.Read(db=>db.ThesisRounds.Where(r=>r.ThesisRoundId==round).Select(r=>r.Status).SingleAsync())=="Draft"){
                Console.WriteLine("CHECKPOINT thesis supervision pending approved topics and registration opening; no time/state guard bypass");continue;
            }
            var page=await app.Use<SupervisionService,SupervisionPage>(s=>s.ListAsync(module,round,null,null,null,1,state.Admin));
            foreach(var lecturer in page.Lecturers.Where(l=>state.Lecturers.Contains(l.Id)&&l.Limit!=20))
                await app.Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module=module,RoundId=round,LecturerId=lecturer.Id,StudentLimit=20,Version=lecturer.Version},state.Admin));
            var manualStudent=state.AddedStudents.First();var manualLecturer=state.AddedLecturers.First();
            if(!await app.Read(db=>db.CourseEnrollments.AnyAsync(e=>e.StudentId==manualStudent&&(module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round)&&e.SupervisorLecturerId!=null))){
                var token=await app.Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module=module,RoundId=round,Mode="Manual",StudentIds=[manualStudent],LecturerId=manualLecturer,Reference=Reference,Reason="Phân công thủ công một hồ sơ tổng hợp trước khi cân bằng tự động; không ghi đè."},state.Admin));
                await app.Use<SupervisionService,int>(s=>s.ConfirmAsync(token,state.Admin,false));
            }
            var automatic=await app.Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module=module,RoundId=round,Mode="Auto",ReplaceExisting=false,Reference=Reference,Reason="Phân công tự động hồ sơ tổng hợp đủ học vụ, cùng khoa, ưu tiên chuyên môn và cân bằng tải; giữ phân công thủ công."},state.Admin));
            var preview=await app.Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(automatic,state.Admin));
            await app.Use<SupervisionService,int>(s=>s.ConfirmAsync(automatic,state.Admin,false));
            var assignments=await app.Read(db=>db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round)
                .Select(e=>new{e.StudentId,e.SupervisorLecturerId,e.Student.Gpa,Department=e.SupervisorLecturer==null?0:e.SupervisorLecturer.DepartmentId}).ToArrayAsync());
            if(assignments.Count(e=>e.SupervisorLecturerId!=null)!=318||assignments.Any(e=>e.Gpa==null&&e.SupervisorLecturerId!=null)||assignments.Any(e=>e.SupervisorLecturerId!=null&&e.Department!=state.Department))throw new InvalidOperationException("Supervisor eligibility/scope invariant failed");
            if(assignments.Where(e=>e.SupervisorLecturerId!=null).GroupBy(e=>e.SupervisorLecturerId).Any(g=>g.Count()>20))throw new InvalidOperationException("Supervisor student capacity exceeded");
            if(assignments.Single(e=>e.StudentId==manualStudent).SupervisorLecturerId!=manualLecturer)throw new InvalidOperationException("Automatic matching overwrote manual allocation");
            state.Completed[key]="318 assigned (manual preserved + automatic); 3 missing GPA remain unassigned; cap20/same faculty";Save(app,state);
            Console.WriteLine($"PASS DEMO {module}: 318 supervisor assignments, 3 GPA-missing preserved; preview skipped {preview.Rows.Count(r=>r.Error!=null)} ineligible/out-of-roster profiles");
        }
    }
    private static async Task ProposeTopics(DemoFactory app,State state){
        if(state.Completed.ContainsKey("topics")){Console.WriteLine("Already complete: 22 proposed/approved topics");return;}
        if(app.Clock.Phase!="proposal")throw new InvalidOperationException("Use proposal business-time phase before creating topics; no bypass");
        var topics=Topics();
        for(var i=0;i<22;i++){
            var teacher=state.Lecturers[i];var draft=topics[i];var title="[DEMO] "+draft.Title;
            var id=await app.Read(db=>db.ThesisTopics.Where(t=>t.ThesisRoundId==state.ThesisRound&&t.LecturerId==teacher&&t.Title==title).Select(t=>(int?)t.TopicId).SingleOrDefaultAsync());
            id??=await app.Use<ThesisTopicService,int>(s=>s.SaveAsync(0,new(){ThesisRoundId=state.ThesisRound,Title=title,Description=draft.Description+"\n\n"+Reference,Requirements=draft.Requirements,Technologies=draft.Technologies,MaxGroupCount=5,MaxStudentsPerGroup=4},new(teacher,"Lecturer")));
            var details=await app.Use<ThesisTopicService,ThesisTopicDetails>(s=>s.DetailsAsync(id.Value,new(state.Admin,"Admin")));
            if(details.Status=="Pending")await app.Use<ThesisTopicService,int>(async s=>{await s.ReviewAsync(id.Value,new(){Version=details.Version,Decision="Approved",Note="Duyệt nội dung minh họa theo yêu cầu chủ dự án; kiểm thử, không phải đề tài chính thức nhà trường."},new(state.Admin,"Admin"));return 0;});
            state.TopicIds=state.TopicIds.Union([id.Value]).ToArray();Save(app,state);Console.WriteLine($"DEMO topic checkpoint: {state.TopicIds.Length}/22 lecturer proposals reviewed");
        }
        if(state.TopicIds.Length!=22)throw new InvalidOperationException("Expected22 distinct topics");
        state.Completed["topics"]="22 Lecturer proposals approved by Admin before registration; cap5 groups/topic,4 students/group";Save(app,state);
    }
    private static async Task OpenRegistration(DemoFactory app,State state){
        if(!state.Completed.ContainsKey("topics"))throw new InvalidOperationException("Complete proposal/review first");
        app.Clock.Set("registration");
        if(!state.Completed.ContainsKey("native-registration-schedule")){
            var start=DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7).AddMinutes(-2),DateTimeKind.Unspecified);
            var thesis=await app.Use<ThesisRoundService,ThesisRoundScheduleForm>(s=>s.ScheduleFormAsync(state.ThesisRound,new(state.Admin,"Admin")));
            thesis.TopicProposalEnd=start.AddMinutes(-1);thesis.RegistrationStart=start;thesis.Confirm=true;
            thesis.Reason="Chỉ đợt tổng hợp: đăng ký ở thời điểm hiện tại để dấu thời gian phân công không vượt giờ SQL; giữ guard và lịch main.";
            await app.Use<ThesisRoundService,int>(s=>s.AdjustScheduleAsync(state.ThesisRound,thesis,new(state.Admin,"Admin")));
            var internship=await app.Use<InternshipRoundService,InternshipRoundScheduleForm>(s=>s.ScheduleAsync(state.InternshipRound,new(state.Admin,"Admin")));
            internship.RegistrationStart=start;internship.Confirm=true;internship.Reason=thesis.Reason;
            await app.Use<InternshipRoundService,int>(s=>s.AdjustScheduleAsync(state.InternshipRound,internship,new(state.Admin,"Admin")));
            state.Completed["native-registration-schedule"]="Synthetic schedules adjusted by Admin service, reason/version/audit; SQL clock guards retained; main unchanged";Save(app,state);
        }
        var rows=await app.Use<ThesisRoundService,ThesisRoundPage>(s=>s.ListAsync(new(state.Admin,"Admin"),"[DEMO 22/321]",null,1));var row=rows.Rows.Single(r=>r.Id==state.ThesisRound);
        if(row.Status=="Draft")await app.Use<ThesisRoundService,int>(s=>s.SetStatusAsync(state.ThesisRound,new(){Decision="Open",Version=row.Version},new(state.Admin,"Admin")));
        state.Completed["registration-open"]="Business test clock03/12, thesis approved topics and Open; system clock unchanged";Save(app,state);
        await Supervision(app,state);await Preserve(app,true);
    }
}

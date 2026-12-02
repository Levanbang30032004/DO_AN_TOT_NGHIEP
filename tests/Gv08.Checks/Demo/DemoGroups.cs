using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static async Task Groups(DemoFactory app,State state)
    {
        if(state.Completed.ContainsKey("groups")){Console.WriteLine("Already complete: groups and preferences");return;}
        if(!state.Completed.ContainsKey("supervision-Thesis"))throw new InvalidOperationException("Complete official supervision before grouping");
        app.Clock.Set("registration");
        var roster=await app.Read(db=>db.CourseEnrollments.Where(e=>e.ThesisRoundId==state.ThesisRound && e.SupervisorLecturerId!=null)
            .OrderBy(e=>e.StudentId).Select(e=>new{e.StudentId,e.Student.StudentCode,Supervisor=e.SupervisorLecturerId!.Value}).ToArrayAsync());
        var topics=await app.Read(db=>db.ThesisTopics.Where(t=>t.ThesisRoundId==state.ThesisRound && t.ApprovalStatus=="Approved")
            .Select(t=>new{t.TopicId,Teacher=t.LecturerId!.Value,Quota=t.Lecturer!.MaxThesisQuota}).ToArrayAsync());
        // Existing fixture lecturers retain their own group quota. Rebalance only the new demo
        // enrollments before groups exist; never raise a profile quota or replace the manual example.
        var loads=roster.GroupBy(e=>e.Supervisor).ToDictionary(g=>g.Key,g=>g.Count());
        foreach(var allocation in roster.GroupBy(e=>e.Supervisor)){
            var capacity=Math.Min(20,topics.Single(t=>t.Teacher==allocation.Key).Quota*4);
            var excess=allocation.OrderBy(e=>e.StudentId).Skip(capacity).ToArray();
            foreach(var person in excess){
                if(state.GroupIds.Length>0)throw new InvalidOperationException("Group capacity changed after grouping; explicit review required");
                var target=topics.Where(t=>t.Teacher!=allocation.Key && loads.GetValueOrDefault(t.Teacher)<Math.Min(20,t.Quota*4))
                    .OrderBy(t=>loads.GetValueOrDefault(t.Teacher)).ThenBy(t=>t.Teacher).First();
                var token=await app.Use<DoAnTotNghiep.Areas.Admin.Services.SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=state.ThesisRound,Mode="Manual",StudentIds=[person.StudentId],LecturerId=target.Teacher,ReplaceExisting=true,
                    Reference=Reference,Reason="Cân bằng riêng đợt tổng hợp trước lập nhóm theo hạn mức nhóm hiện hữu; không sửa hồ sơ, quota hoặc phân công fixture cũ."},state.Admin));
                await app.Use<DoAnTotNghiep.Areas.Admin.Services.SupervisionService,int>(s=>s.ConfirmAsync(token,state.Admin,false));
                loads[allocation.Key]--;loads[target.Teacher]=loads.GetValueOrDefault(target.Teacher)+1;
            }
        }
        roster=await app.Read(db=>db.CourseEnrollments.Where(e=>e.ThesisRoundId==state.ThesisRound && e.SupervisorLecturerId!=null)
            .OrderBy(e=>e.StudentId).Select(e=>new{e.StudentId,e.Student.StudentCode,Supervisor=e.SupervisorLecturerId!.Value}).ToArrayAsync());
        // Validate the complete plan before creating any group. Student and group limits are independent.
        foreach(var allocation in roster.GroupBy(e=>e.Supervisor)){
            var topic=topics.Single(t=>t.Teacher==allocation.Key);
            if((allocation.Count()+3)/4>Math.Min(5,topic.Quota))throw new InvalidOperationException("Existing teacher group capacity requires review; no quota overwrite");
        }
        var sequence=0;
        foreach(var allocation in roster.GroupBy(e=>e.Supervisor).OrderBy(g=>g.Key))foreach(var members in allocation.Chunk(4)){
            sequence++;var name=$"[DEMO] Nhóm {sequence:000}";var leader=members[0].StudentId;
            var id=await app.Read(db=>db.ThesisGroups.Where(g=>g.ThesisRoundId==state.ThesisRound && g.GroupName==name).Select(g=>(int?)g.GroupId).SingleOrDefaultAsync());
            id??=await app.Use<ThesisGroupService,int>(s=>s.CreateAsync(new(){RoundId=state.ThesisRound,Name=name,GroupType=members.Length==1?"Individual":"Group"},leader));
            state.GroupIds=state.GroupIds.Union([id.Value]).ToArray();Save(app,state);
            foreach(var member in members.Skip(1)){
                var status=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==id && m.StudentId==member.StudentId).Select(m=>m.MemberStatus).SingleOrDefaultAsync());
                if(status=="Active")continue;
                if(status!="Invited"){
                    var details=await app.Use<ThesisGroupService,ThesisGroupDetails>(s=>s.DetailsAsync(id.Value,leader));
                    await app.Use<ThesisGroupService,int>(s=>s.InviteAsync(id.Value,new(){Version=details.Version,StudentCode=member.StudentCode},leader));
                }
                var invitations=await app.Use<ThesisGroupService,ThesisGroupPage>(s=>s.ListAsync(member.StudentId,state.ThesisRound,1));
                var invite=invitations.Invitations.Single(i=>i.GroupId==id);
                await app.Use<ThesisGroupService,int>(s=>s.RespondAsync(id.Value,new(){Version=invite.Version},member.StudentId,true));
            }
            if(!await app.Read(db=>db.ThesisRegistrations.AnyAsync(r=>r.GroupId==id))){
                var detail=await app.Use<ThesisRegistrationService,ThesisPreferenceDetails>(s=>s.DetailsAsync(id.Value,new(leader,"Student")));
                var topic=topics.Single(t=>t.Teacher==allocation.Key).TopicId;
                // The first group deliberately prefers a different teacher first. Matching must retain GV-03.
                var other=topics.First(t=>t.Teacher!=allocation.Key).TopicId;
                await app.Use<ThesisRegistrationService,int>(s=>s.SaveAsync(id.Value,new(){Version=detail.Version,FirstTopicId=sequence==1?other:topic,SecondTopicId=sequence==1?topic:null},new(leader,"Student")));
            }
            if(sequence%10==0)Console.WriteLine($"DEMO group checkpoint: {sequence} complete groups, invitations accepted, representative preferences saved");
        }
        var active=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.ThesisRoundId==state.ThesisRound && m.MemberStatus=="Active").Select(m=>m.StudentId).ToArrayAsync());
        if(active.Length!=318 || !active.Order().SequenceEqual(roster.Select(r=>r.StudentId).Order()))throw new InvalidOperationException("Expected exactly318 distinct eligible group members");
        state.Completed["groups"]=$"{sequence} groups, 318 eligible members, max4/group; invitations accepted and preferences submitted by representative; 3 missing GPA excluded";Save(app,state);
        Console.WriteLine("PASS DEMO "+state.Completed["groups"]);
    }
    private static async Task MatchGroups(DemoFactory app,State state)
    {
        if(state.Completed.ContainsKey("matching")){Console.WriteLine("Already complete: topic matching");return;}
        if(!state.Completed.ContainsKey("groups"))throw new InvalidOperationException("Complete groups first");
        app.Clock.Set("execution");
        var preview=await app.Use<ThesisMatchingService,ThesisMatchingPage>(s=>s.PreviewAsync(state.ThesisRound,new(state.Admin,"Admin")));
        if(preview.Matched>0){
            if(preview.Unmatched!=0 || preview.Rows.Where(r=>r.Outcome=="Matched").Any(r=>!state.GroupIds.Contains(r.GroupId)))throw new InvalidOperationException("Unexpected matching rows; preserve existing data");
            await app.Use<ThesisMatchingService,int>(s=>s.ConfirmAsync(state.ThesisRound,new(){Version=preview.Version},new(state.Admin,"Admin")));
        }
        var groups=await app.Read(db=>db.ThesisGroups.Where(g=>g.ThesisRoundId==state.ThesisRound).Select(g=>new{g.GroupId,g.SupervisorLecturerId,
            Approved=g.ThesisRegistrations.Count(r=>r.Status=="Approved"),Consistent=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").All(m=>db.CourseEnrollments.Any(e=>e.ThesisRoundId==g.ThesisRoundId && e.StudentId==m.StudentId && e.SupervisorLecturerId==g.SupervisorLecturerId))}).ToArrayAsync());
        if(groups.Length!=state.GroupIds.Length || groups.Any(g=>g.Approved!=1 || !g.Consistent))throw new InvalidOperationException("Matching must preserve official supervisor and approve exactly one topic per group");
        var repeat=await app.Use<ThesisMatchingService,ThesisMatchingPage>(s=>s.PreviewAsync(state.ThesisRound,new(state.Admin,"Admin")));
        if(repeat.Matched!=0 || repeat.Preserved!=groups.Length)throw new InvalidOperationException("Published matching was not preserved");
        var rows=await app.Use<ThesisRoundService,ThesisRoundPage>(s=>s.ListAsync(new(state.Admin,"Admin"),"[DEMO 22/321]",null,1));var row=rows.Rows.Single(r=>r.Id==state.ThesisRound);
        if(row.Status=="Open")await app.Use<ThesisRoundService,int>(s=>s.SetStatusAsync(state.ThesisRound,new(){Decision="InProgress",Version=row.Version},new(state.Admin,"Admin")));
        state.Completed["matching"]=$"{groups.Length} groups matched; official supervisors retained, wrong-supervisor first wish skipped, replay preview preserves all groups";Save(app,state);
        Console.WriteLine("PASS DEMO "+state.Completed["matching"]);
    }
}

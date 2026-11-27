using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static async Task MoreEvents(TestApp app, Checks c, Fixture f)
    {
        Task<int[]> Targets(string title) => app.ReadAsync(db=>db.Notifications.Where(n=>n.Title==title).Select(n=>n.RecipientUserId).ToArrayAsync());
        foreach(var (company,approve) in new[] {(f.PendingCompany,true),(f.RejectedCompany,false)}) {
            c.That(await Use<RegistrationService,bool>(app,s=>s.ReviewAsync(company,f.Admin,approve,approve,"Memory decision")), "Employer approval/rejection commits: "+approve);
            c.That((await Targets(approve?"Doanh nghiệp đã được duyệt":"Hồ sơ doanh nghiệp bị từ chối")).Contains(company), "Employer decision stored for exact account: "+approve);
        }
        c.That(!await app.ReadAsync(db=>db.Users.Where(u=>u.UserId==f.RejectedCompany).AnyAsync(u=>u.IsActive)), "Rejected employer remains locked despite stored notice");
        var invite=await Use<ThesisGroupService,ThesisGroupDetails>(app,s=>s.DetailsAsync(f.InviteGroup,f.Student));
        await Use<ThesisGroupService,int>(app,s=>s.InviteAsync(f.InviteGroup,new() {Version=invite.Version,StudentCode="MEMBER"},f.Student));
        var page=await Use<ThesisGroupService,ThesisGroupPage>(app,s=>s.ListAsync(f.Member,invite.RoundId,1));
        await Use<ThesisGroupService,int>(app,s=>s.RespondAsync(f.InviteGroup,new() {Version=page.Invitations.Single().Version},f.Member,false));
        c.That((await Targets("Lời mời nhóm đã bị từ chối")).SequenceEqual(new[] {f.Student}), "Declined invitation notifies only current representative");
        invite=await Use<ThesisGroupService,ThesisGroupDetails>(app,s=>s.DetailsAsync(f.InviteGroup,f.Student));
        await Use<ThesisGroupService,int>(app,s=>s.InviteAsync(f.InviteGroup,new() {Version=invite.Version,StudentCode="MEMBER"},f.Student));
        page=await Use<ThesisGroupService,ThesisGroupPage>(app,s=>s.ListAsync(f.Member,invite.RoundId,1));
        await Use<ThesisGroupService,int>(app,s=>s.RespondAsync(f.InviteGroup,new() {Version=page.Invitations.Single().Version},f.Member,true));
        c.That((await Targets("Lời mời nhóm đã được chấp nhận")).SequenceEqual(new[] {f.Student}), "Accepted invitation notifies only representative");
        var topic=await app.ReadAsync(async db=> {
            var owner=(await db.Students.FindAsync(f.Student))!;owner.Gpa=3;owner.AccumulatedCredits=120;
            var t=new ThesisTopic {ThesisRoundId=invite.RoundId,LecturerId=f.Teacher,Title="Memory approved preferences",Description="Fixture",ApprovalStatus="Approved",MaxGroupCount=4,MaxStudentsPerGroup=3,CreatedAt=app.Clock.GetUtcNow().UtcDateTime};
            db.ThesisTopics.Add(t);await db.SaveChangesAsync();return t.TopicId;
        });
        var preferences=await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(f.InviteGroup,new(f.Student,AppRoles.Student)));
        var form=new ThesisPreferenceForm {Version=preferences.Version,FirstTopicId=topic};
        await Use<ThesisRegistrationService,int>(app,s=>s.SaveAsync(f.InviteGroup,form,new(f.Student,AppRoles.Student)));
        c.That((await Targets("Nguyện vọng khóa luận của nhóm đã cập nhật")).Order().SequenceEqual(new[] {f.Student,f.Member}.Order()), "Preferences notify exactly the active group members");
        try { await Use<ThesisRegistrationService,int>(app,s=>s.SaveAsync(f.InviteGroup,form,new(f.Student,AppRoles.Student))); c.That(false,"Stale preferences must fail"); }
        catch(ThesisWorkflowException e) { c.That(e.Status==409,"Stale preference form cannot duplicate notification"); }
        preferences=await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(f.InviteGroup,new(f.Student,AppRoles.Student)));
        await Use<ThesisRegistrationService,int>(app,s=>s.SaveAsync(f.InviteGroup,new() {Version=preferences.Version,FirstTopicId=topic},new(f.Student,AppRoles.Student)));
        c.That((await Targets("Nguyện vọng khóa luận của nhóm đã cập nhật")).Length==2, "Saving unchanged preferences creates no extra group notice");

        var proposed=await Use<ThesisTopicService,int>(app,s=>s.SaveAsync(0,new() {ThesisRoundId=f.ReviewRound,Title="Memory proposed topic",Description="Fixture",MaxGroupCount=2,MaxStudentsPerGroup=3},new(f.Teacher,AppRoles.Lecturer)));
        c.That((await Targets("Đề tài khóa luận chờ duyệt")).Contains(f.Admin), "New topic proposal creates active Admin review task");
        foreach(var (topicId,decision) in new[] {(proposed,"Approved"),(f.RejectedTopic,"Rejected")}) {
            var detail=await Use<ThesisTopicService,ThesisTopicDetails>(app,s=>s.DetailsAsync(topicId,new(f.Admin,AppRoles.Admin)));
            await Use<ThesisTopicService,int>(app,async s=> {await s.ReviewAsync(topicId,new() {Version=detail.Version,Decision=decision,Note="Fixture"},new(f.Admin,AppRoles.Admin));return 0;});
            c.That((await Targets(decision=="Approved"?"Đề tài đã được duyệt":"Đề tài bị từ chối")).Contains(f.Teacher), "Topic decision reaches author only: "+decision);
        }
        var edit=await Use<ThesisTopicService,ThesisTopicForm>(app,s=>s.EditAsync(f.RejectedTopic,new(f.Teacher,AppRoles.Lecturer)));
        await Use<ThesisTopicService,int>(app,s=>s.SaveAsync(f.RejectedTopic,edit,new(f.Teacher,AppRoles.Lecturer)));
        c.That((await Targets("Đề tài khóa luận chờ duyệt")).Count(id=>id==f.Admin)==2, "Resubmitted rejected topic creates a fresh Admin review task");

        var now=app.Clock.GetUtcNow().UtcDateTime;
        var term=await app.ReadAsync(db=>db.AcademicTerms.Select(t=>t.TermId).FirstAsync());
        var ir=await Use<InternshipRoundService,int>(app,s=>s.SaveAsync(0,new() {Name="Memory open round",DepartmentId=f.Department,TermId=term,
            RegistrationStart=now.AddHours(6),RegistrationEnd=now.AddHours(7).AddDays(10),Start=DateOnly.FromDateTime(now.AddDays(11)),End=DateOnly.FromDateTime(now.AddDays(40))},new(f.Admin,AppRoles.Admin)));
        var rounds=await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),null,1));
        await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(ir,new() {Version=rounds.Rows.Single(r=>r.Id==ir).Version,Decision="Open"},new(f.Admin,AppRoles.Admin)));
        var studentTargets=await Targets("Đợt thực tập đã mở"); var outside=await c.Id("student2");
        c.That(studentTargets.Contains(f.Member) && !studentTargets.Contains(outside), "Opening internship round targets eligible students in its department");
        c.That((await Targets("Đợt thực tập của khoa đã mở")).Contains(f.Teacher) && (await Targets("Đợt thực tập nhận tin tuyển")).Contains(f.Employer), "Opening internship round informs department lecturers and approved employers");
        await app.ReadAsync(async db=> {var r=(await db.ThesisRounds.FindAsync(f.ReviewRound))!;r.RegistrationStart=now.AddHours(-1);r.TopicProposalEnd=now.AddDays(-1);r.RegistrationEnd=now.AddDays(10);r.DefenseDate=DateOnly.FromDateTime(now.AddDays(60));await db.SaveChangesAsync();return 0;});
        var thesisRounds=await Use<ThesisRoundService,ThesisRoundPage>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),null,null,1));
        await Use<ThesisRoundService,int>(app,s=>s.SetStatusAsync(f.ReviewRound,new() {Version=thesisRounds.Rows.Single(r=>r.Id==f.ReviewRound).Version,Decision="Open"},new(f.Admin,AppRoles.Admin)));
        var thesisTargets=await Targets("Đợt khóa luận đã mở");
        c.That(thesisTargets.Contains(f.Member) && !thesisTargets.Contains(outside), "Opening thesis round announces approved-topic registration only within department");
        c.That((await Targets("Đợt khóa luận của khoa đã mở")).Contains(f.Teacher), "Opening thesis round notifies department lecturer");

        var matchedRound=await app.ReadAsync(db=>db.ThesisGroups.Where(g=>g.GroupId==f.MatchingGroup).Select(g=>g.ThesisRoundId).SingleAsync());
        var milestones=await Use<ThesisMilestoneService,ThesisMilestonePage>(app,s=>s.ListAsync(matchedRound,new(f.Admin,AppRoles.Admin)));
        await Use<ThesisMilestoneService,int>(app,s=>s.SaveAsync(matchedRound,0,new() {Version=milestones.Version,Name="Memory first milestone",Order=1,DueDate=now.AddHours(7).AddDays(2)},new(f.Admin,AppRoles.Admin)));
        c.That((await Targets("Có mốc báo cáo khóa luận mới")).SequenceEqual(new[] {f.Student}), "New milestone notifies only the matched group's active students");
        var assigned=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(f.MatchingGroup,new(f.Admin,AppRoles.Admin)));
        var reviewer=await app.ReadAsync(db=>db.ThesisGroups.Where(g=>g.GroupId==f.Group).Select(g=>g.ReviewerLecturerId).SingleAsync());
        await Use<ThesisAssignmentService,int>(app,s=>s.AssignAsync(f.MatchingGroup,new() {Version=assigned.Preferences.Version,SupervisorId=f.Teacher,ReviewerId=reviewer},new(f.Admin,AppRoles.Admin)));
        c.That((await Targets("Phân công khóa luận thay đổi")).SequenceEqual(new[] {f.Student}), "Reviewer assignment change reaches the correct group's students");
        var beforeAssignment=await Count(app);
        assigned=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(f.MatchingGroup,new(f.Admin,AppRoles.Admin)));
        await Use<ThesisAssignmentService,int>(app,s=>s.AssignAsync(f.MatchingGroup,new() {Version=assigned.Preferences.Version,SupervisorId=f.Teacher,ReviewerId=reviewer},new(f.Admin,AppRoles.Admin)));
        c.That(await Count(app)==beforeAssignment, "Saving an unchanged lecturer assignment creates no notification noise");

        // A rubric activated via Edit must behave like activation through the separate action.
        var rubric=await Use<RubricService,int>(app,s=>s.SaveAsync(0,new() {TemplateName="Memory lecture rubric",ModuleType="Internship",EvaluatorType="InternshipLecturer",IsActive=false,
            Criteria=[new() {CriteriaName="Criterion",MaxScore=10,WeightPercent=100,OrderIndex=1}]},new(f.Admin,AppRoles.Admin)));
        var rubricForm=await Use<RubricService,RubricTemplateForm>(app,s=>s.EditAsync(rubric,new(f.Admin,AppRoles.Admin)));rubricForm.IsActive=true;
        await Use<RubricService,int>(app,s=>s.SaveAsync(rubric,rubricForm,new(f.Admin,AppRoles.Admin)));
        c.That((await Targets("Có hoạt động đánh giá thực tập cần thực hiện")).SequenceEqual(new[] {f.Teacher}), "Edit activation notifies only assigned lecturer with a pending evaluation");
        var evaluation=await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(rubric,"InternshipStudent",f.Placement,null,new(f.Teacher,AppRoles.Lecturer)));
        evaluation.Scores.ForEach(s=>s.Score=7.5m);
        await Use<EvaluationService,int>(app,s=>s.SaveAsync(evaluation,new(f.Teacher,AppRoles.Lecturer)));
        var evaluationRecipients=await Targets("Có phiếu đánh giá mới");
        c.That(evaluationRecipients.Contains(f.Admin) && evaluationRecipients.All(id=>id!=f.Student && id!=f.Member), "Saved evaluation informs Admin without sending results to Students");
        var remaining=await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.SupervisorLecturerId==f.Teacher && p.PlacementId!=f.Placement && (p.Status=="Active" || p.Status=="Completed")).Select(p=>p.PlacementId).ToArrayAsync());
        foreach(var placement in remaining) {
            var next=await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(rubric,"InternshipStudent",placement,null,new(f.Teacher,AppRoles.Lecturer)));
            next.Scores.ForEach(s=>s.Score=7.5m);
            await Use<EvaluationService,int>(app,s=>s.SaveAsync(next,new(f.Teacher,AppRoles.Lecturer)));
        }
        var detailRubric=await Use<RubricService,RubricDetails>(app,s=>s.DetailsAsync(rubric,new(f.Admin,AppRoles.Admin)));
        await Use<RubricService,int>(app,async s=> {await s.SetActiveAsync(rubric,new() {Version=detailRubric.Version,IsActive=false},new(f.Admin,AppRoles.Admin));return 0;});
        detailRubric=await Use<RubricService,RubricDetails>(app,s=>s.DetailsAsync(rubric,new(f.Admin,AppRoles.Admin)));
        await Use<RubricService,int>(app,async s=> {await s.SetActiveAsync(rubric,new() {Version=detailRubric.Version,IsActive=true},new(f.Admin,AppRoles.Admin));return 0;});
        c.That((await Targets("Có hoạt động đánh giá thực tập cần thực hiện")).Length==1, "Rubric reactivation skips assignments already evaluated");
    }
}

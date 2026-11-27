using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static Task<Fixture> Fixtures(TestApp app) => app.ReadAsync<Fixture>(async db => {
        var now=app.Clock.GetUtcNow().UtcDateTime; var users=await db.Users.ToDictionaryAsync(u=>u.Email.Split('@',StringSplitOptions.None)[0]);
        var roles=await db.Roles.ToDictionaryAsync(r=>r.RoleCode); var student=users["student"].UserId; var admin=users["admin"].UserId; var teacher=users["lecturer"].UserId; var company=users["employer"].UserId;
        var classId=await db.Students.Where(s=>s.StudentId==student).Select(s=>s.ClassId).SingleAsync();
        var dept=await db.Lecturers.Select(l=>l.DepartmentId).SingleAsync(); var otherDept=await db.Departments.Where(d=>d.DepartmentId!=dept).Select(d=>d.DepartmentId).SingleAsync();
        User Add(string name,string role,bool active=true) {
            var u=new User { FullName="Fixture "+name, Email=name+"@example.invalid", IsActive=active, CreatedAt=now };
            u.PasswordHash=new PasswordHasher<User>().HashPassword(u,TestApp.Password); u.UserRoles.Add(new UserRole { Role=roles[role],AssignedAt=now });
            if(role==AppRoles.Student) u.Student=new Student { StudentCode=name.ToUpperInvariant(),ClassId=classId,Gpa=3.2m,AccumulatedCredits=120 };
            if(role==AppRoles.Lecturer) u.Lecturer=new Lecturer { LecturerCode=name.ToUpperInvariant(),DepartmentId=dept,MaxInternshipQuota=100,MaxThesisQuota=100 };
            if(role==AppRoles.Employer) u.CompanyCompanyNavigation=new Company { CompanyName="Fixture "+name, VerificationStatus="Pending" };
            db.Users.Add(u);return u;
        }
        var member=Add("member",AppRoles.Student);var candidate=Add("candidate",AppRoles.Student);var reviewer=Add("reviewer",AppRoles.Lecturer);
        var pending=Add("pendingcompany",AppRoles.Employer,false);var rejected=Add("rejectedcompany",AppRoles.Employer,false);
        (await db.Lecturers.FindAsync(teacher))!.MaxThesisQuota=100;
        await db.SaveChangesAsync();
        foreach(var u in new[] {pending,rejected}) db.AuditLogs.Add(new AuditLog { EntityName="AccountRegistration",EntityId=u.UserId.ToString(),ActionType="Registration.Submitted",DetailDescription=AppRoles.Employer,CreatedAt=now });
        var term=new AcademicTerm { TermName="Reporting memory term",AcademicYear="2026-2027",Semester=1,StartDate=DateOnly.FromDateTime(now.AddDays(-90)),EndDate=DateOnly.FromDateTime(now.AddDays(90)) };
        var ir=new InternshipRound { Term=term,DepartmentId=dept,RoundName="TEST internship A",RegistrationStart=now.AddDays(-10),RegistrationEnd=now.AddDays(-5),InternshipStart=DateOnly.FromDateTime(now.AddDays(-4)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(40)),Status="InProgress" };
        var irB=new InternshipRound { Term=term,DepartmentId=otherDept,RoundName="TEST internship B",RegistrationStart=now.AddDays(-10),RegistrationEnd=now.AddDays(-5),InternshipStart=DateOnly.FromDateTime(now.AddDays(-4)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(40)),Status="InProgress" };
        var placement=new InternshipPlacement { InternshipRound=ir,StudentId=student,CompanyId=company,SupervisorLecturerId=teacher,Status="Active",FinalScore=9.99m };
        db.InternshipPlacements.Add(placement); db.InternshipPlacements.Add(new() { InternshipRound=irB,StudentId=users["student2"].UserId,Status="Active",ExternalCompanyName="=HYPERLINK(\"https://invalid\")" });
        var position=new InternshipPosition { InternshipRound=ir,CompanyId=company,Title="TEST position",Description="Fixture",Requirements="Fixture",Quota=10,Deadline=now.AddDays(2),ApprovalStatus="Approved",CreatedAt=now };
        var application=new InternshipApplication { Position=position,StudentId=member.UserId,CvFileUrl="fixture-not-exported",Status="Pending",AppliedAt=now };
        db.InternshipApplications.Add(application);
        ThesisRound Round(string name,string status,DateTime start,DateTime end) => new() { Term=term,DepartmentId=dept,RoundName=name,Status=status,TopicProposalEnd=start.AddDays(-2),RegistrationStart=start,RegistrationEnd=end,MaxGroupSize=3 };
        var tr=Round("TEST thesis progress","InProgress",now.AddDays(-20),now.AddDays(-10));
        var inviteRound=Round("TEST invitations","Open",now.AddDays(-2),now.AddDays(5));
        var reviewRound=Round("TEST topic review","Draft",now.AddDays(10),now.AddDays(20));
        var matchingRound=Round("TEST matching","Open",now.AddDays(-15),now.AddDays(-5));
        ThesisGroup Group(ThesisRound round,string name,int owner,string status) {
            var g=new ThesisGroup { ThesisRound=round,GroupName=name,GroupType="Group",Status=status,CreatedAt=now };
            g.ThesisGroupMembers.Add(new() { StudentId=owner,MemberStatus="Active",MemberRole="Leader",JoinedAt=now }); db.ThesisGroups.Add(g); return g;
        }
        var group=Group(tr,"TEST progress group",student,"InProgress"); group.SupervisorLecturerId=teacher; group.ReviewerLecturerId=reviewer.UserId;
        group.ThesisGroupMembers.Add(new() { StudentId=member.UserId,MemberStatus="Active",MemberRole="Member",JoinedAt=now,FinalIndividualScore=7.77m });
        var g2=Group(tr,"TEST missing group",candidate.UserId,"InProgress");g2.SupervisorLecturerId=teacher;g2.ReviewerLecturerId=reviewer.UserId;
        var inviteGroup=Group(inviteRound,"TEST invite group",student,"Forming"); var matchGroup=Group(matchingRound,"TEST matching group",student,"Registered");
        for(int i=0;i<23;i++) db.ThesisGroups.Add(new() { ThesisRound=reviewRound,GroupName="TEST empty group "+i,GroupType="Group",Status="Forming",CreatedAt=now });
        ThesisTopic Topic(ThesisRound round,string name,string status) => new() { ThesisRound=round,LecturerId=teacher,Title=name,Description="Fixture",ApprovalStatus=status,MaxGroupCount=10,MaxStudentsPerGroup=3,CreatedAt=now };
        var topic=Topic(tr,"TEST matched topic","Approved");var matchTopic=Topic(matchingRound,"TEST match candidate","Approved");
        var pendingTopic=Topic(reviewRound,"TEST approve topic","Pending");var rejectTopic=Topic(reviewRound,"TEST reject topic","Pending");
        db.ThesisTopics.AddRange(pendingTopic,rejectTopic);
        foreach(var g in new[] {group,g2}) g.ThesisRegistrations.Add(new() { ThesisTopic=topic,PriorityOrder=1,Status="Approved",RegisteredAt=now.AddDays(-15),ApprovedAt=now.AddDays(-10) });
        matchGroup.ThesisRegistrations.Add(new() { ThesisTopic=matchTopic,PriorityOrder=1,Status="Pending",RegisteredAt=now.AddDays(-10) });
        var milestones=Enumerable.Range(0,4).Select(i=>new ThesisMilestone { ThesisRound=tr,MilestoneName="Mốc kiểm tra "+i,OrderIndex=i+1,DueDate=i==3?now.AddDays(2):now.AddDays(-1) }).ToArray();db.ThesisMilestones.AddRange(milestones);
        var sub=new ThesisSubmission { ThesisGroup=group,ThesisMilestone=milestones[0],SubmittedByStudentId=student,VersionNumber=1,ReportFileUrl="fixture-not-exported",SubmittedAt=milestones[0].DueDate,Status="Submitted" };db.ThesisSubmissions.Add(sub);
        db.ThesisSubmissions.Add(new() { ThesisGroup=group,ThesisMilestone=milestones[1],SubmittedByStudentId=student,VersionNumber=1,ReportFileUrl="fixture-not-exported",SubmittedAt=milestones[1].DueDate.AddHours(-1),Status="NeedsRevision" });
        db.ThesisSubmissions.Add(new() { ThesisGroup=group,ThesisMilestone=milestones[1],SubmittedByStudentId=student,VersionNumber=2,ReportFileUrl="fixture-not-exported",SubmittedAt=milestones[1].DueDate.AddHours(1),Status="Submitted" });
        var t1=new RubricTemplate { TemplateName="TEST enterprise",ModuleType="Internship",EvaluatorType="Enterprise",IsActive=true };
        var t2=new RubricTemplate { TemplateName="TEST supervisor",ModuleType="Thesis",EvaluatorType="ThesisSupervisor",IsActive=true };
        db.Evaluations.Add(new() { Template=t1,EvaluatorUserId=company,EvaluationTarget="InternshipStudent",InternshipPlacement=placement,TotalScore=8.25m,EvaluatedAt=now });
        db.Evaluations.Add(new() { Template=t2,EvaluatorUserId=teacher,EvaluationTarget="ThesisGroup",ThesisGroup=group,TotalScore=6.75m,EvaluatedAt=now });
        var notices=Enumerable.Range(0,26).Select(i=>new Notification { RecipientUserId=student,Title="Student notice "+i,Message="<script>fixture-unsafe</script>",TargetUrl=i==25?"https://evil.invalid":i==24?"/Lecturer/ThesisTopics/Details/1":"/Student/Internships/Applications",CreatedAt=now,IsRead=false }).ToArray();db.Notifications.AddRange(notices);
        var foreign=new Notification { RecipientUserId=users["student2"].UserId,Title="FOREIGN PRIVATE NOTICE",Message="Private",CreatedAt=now };db.Notifications.Add(foreign);
        await db.SaveChangesAsync();
        // Composite round foreign keys must be explicit after generated round IDs are known.
        foreach(var g in new[] {group,g2,inviteGroup,matchGroup}) {
            foreach(var m in g.ThesisGroupMembers) m.ThesisRoundId=g.ThesisRoundId;
            foreach(var r in g.ThesisRegistrations) r.ThesisRoundId=g.ThesisRoundId;
        }
        foreach(var s in new[] {sub}.Concat(db.ThesisSubmissions.Local.Where(s=>s!=sub))) s.ThesisRoundId=tr.ThesisRoundId;
        await db.SaveChangesAsync();
        return new(admin,student,member.UserId,teacher,company,dept,otherDept,ir.InternshipRoundId,tr.ThesisRoundId,reviewRound.ThesisRoundId,group.GroupId,inviteGroup.GroupId,matchGroup.GroupId,pendingTopic.TopicId,rejectTopic.TopicId,application.ApplicationId,placement.PlacementId,sub.SubmissionId,notices[0].NotificationId,foreign.NotificationId,pending.UserId,rejected.UserId);
    });
}

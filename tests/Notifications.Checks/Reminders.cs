using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static async Task Reminders(Checks c)
    {
        using var app=new TestApp(); app.UseAcceptedInternshipEnrollments = true; app.UseAcceptedThesisEnrollments = true;
        app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"]="2.5";app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"]="90";
        app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"]="2.5";app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"]="90";
        await app.SeedAsync();var f=await Fixtures(app);var now=app.Clock.GetUtcNow().UtcDateTime;var due=now.AddDays(7).AddMinutes(5);
        c.That(!await app.ReadAsync(db=>db.AuditLogs.AnyAsync(l=>l.ActionType==NotificationEventTypes.Cursor)),"Reminder worker is safely disabled by default and never writes on startup");
        var refs=await app.ReadAsync(async db=> {
            var round=(await db.InternshipRounds.FindAsync(f.InternshipRound))!;round.Status="Open";round.RegistrationStart=now.AddDays(-2);round.RegistrationEnd=due;
            var preferenceRound=(await db.ThesisRounds.FindAsync((await db.ThesisGroups.FindAsync(f.InviteGroup))!.ThesisRoundId))!;preferenceRound.RegistrationEnd=due;
            var owner=(await db.Students.FindAsync(f.Student))!;owner.Gpa=3.3m;owner.AccumulatedCredits=120;
            var position=await db.InternshipPositions.SingleAsync();position.Deadline=due;
            var milestones=await db.ThesisMilestones.Where(m=>m.ThesisRoundId==f.ThesisRound).OrderBy(m=>m.OrderIndex).ToArrayAsync();
            milestones[0].DueDate=due;for(int i=1;i<milestones.Length;i++)milestones[i].DueDate=now.AddDays(12+i);
            var group=(await db.ThesisGroups.SingleAsync(g=>g.ThesisRoundId==f.ThesisRound && g.GroupId!=f.Group));
            var candidate=await db.Users.Where(u=>u.Email=="candidate@example.invalid").Select(u=>u.UserId).SingleAsync();
            await db.SaveChangesAsync();return (Milestone:milestones[0].MilestoneId,Position:position.PositionId,Group:group.GroupId,Candidate:candidate);
        });
        var original=await Count(app);
        c.That(await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync())==0 && await Count(app)==original,"First reminder scan creates only a checkpoint, with no historical blast");
        app.Clock.Advance(TimeSpan.FromMinutes(10));
        foreach(var days in new[] {7,3,1}) {
            var delivered=await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
            c.That(delivered>0,"Actual deadline scan creates "+days+"-day reminders");
            var details=await app.ReadAsync(db=>db.AuditLogs.Where(l=>l.ActionType==NotificationEventTypes.Reminder).Select(l=>l.DetailDescription!).ToArrayAsync());
            c.That(details.Any(d=>d.Contains("\"Days\":"+days)),"Reminder receipt persists exact "+days+"-day bucket");
            c.That(await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync())==0,"New service scope/restart does not replay same "+days+"-day reminder");
            if(days==7) {
                c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Student && n.Title=="Sắp hết hạn đăng ký nguyện vọng")),"Eligible group representative receives official preference-registration reminder");
                await app.ReadAsync(async db=> {
                    var group=(await db.ThesisGroups.FindAsync(f.InviteGroup))!;group.Status="Registered";
                    var topic=new ThesisTopic {ThesisRoundId=group.ThesisRoundId,LecturerId=f.Teacher,Title="Fixture preference",Description="Fixture",ApprovalStatus="Approved",MaxGroupCount=2,MaxStudentsPerGroup=3,CreatedAt=app.Clock.GetUtcNow().UtcDateTime};
                    db.ThesisRegistrations.Add(new() {GroupId=group.GroupId,ThesisRoundId=group.ThesisRoundId,ThesisTopic=topic,PriorityOrder=1,Status="Pending",RegisteredAt=app.Clock.GetUtcNow().UtcDateTime});await db.SaveChangesAsync();return 0;
                });
            }
            if(days==7) app.Clock.Advance(TimeSpan.FromDays(4));else if(days==3)app.Clock.Advance(TimeSpan.FromDays(2));
        }
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Student && (n.Title=="Sắp hết hạn đăng ký thực tập" || n.Title=="Sắp đến hạn báo cáo khóa luận"))),"Already placed student and submitted group representative receive no redundant student reminders");
        c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==f.Student && n.Title=="Sắp hết hạn đăng ký nguyện vọng"))==1,"Submitted preferences stop later 3/1-day registration reminders");
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Member && n.Title=="Tin tuyển phù hợp sắp hết hạn")),"Already-applied student is not reminded to apply again");
        var outside=await app.ReadAsync(db=>db.Users.Where(u=>u.Email=="student2@example.invalid").Select(u=>u.UserId).SingleAsync());
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==outside && n.Title!="FOREIGN PRIVATE NOTICE")),"Reminder scan never targets student in another department");
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==refs.Candidate && n.Title=="Sắp đến hạn báo cáo khóa luận")),"Current group representative receives milestone reminder while offline");
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Teacher && n.Title=="Mốc báo cáo của nhóm sắp hết hạn")),"Currently assigned lecturer receives oversight reminder");
        var future=app.Clock.GetUtcNow().UtcDateTime.AddDays(1).AddMinutes(2);
        await app.ReadAsync(async db=> { (await db.ThesisMilestones.FindAsync(refs.Milestone))!.DueDate=future;await db.SaveChangesAsync();return 0; });
        app.Clock.Advance(TimeSpan.FromMinutes(3));
        var parallel=await Task.WhenAll(Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync()),Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync()));
        c.That(parallel.Count(x=>x>0)==1 && parallel.Count(x=>x==0)==1,"Concurrent scheduler instances commit one reminder set after deadline changes");
        var hashes=await app.ReadAsync(db=>db.AuditLogs.Where(l=>l.ActionType==NotificationEventTypes.Reminder).Select(l=>l.EntityId).ToArrayAsync());
        c.That(hashes.Distinct().Count()==hashes.Length,"Every persisted recipient/deadline/bucket key is unique across scans and restarts");
        await app.ReadAsync(async db=> {
            (await db.ThesisSubmissions.FindAsync(f.Submission))!.Status="Approved";
            db.ThesisSubmissions.Add(new() {GroupId=refs.Group,ThesisRoundId=f.ThesisRound,MilestoneId=refs.Milestone,SubmittedByStudentId=refs.Candidate,VersionNumber=1,ReportFileUrl="fixture",Status="Approved",SubmittedAt=app.Clock.GetUtcNow().UtcDateTime});
            (await db.ThesisMilestones.FindAsync(refs.Milestone))!.DueDate=app.Clock.GetUtcNow().UtcDateTime.AddDays(1).AddMinutes(2);
            await db.SaveChangesAsync();return 0;
        });
        var milestoneCount=await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Sắp đến hạn báo cáo khóa luận" || n.Title=="Mốc báo cáo của nhóm sắp hết hạn"));
        app.Clock.Advance(TimeSpan.FromMinutes(3));await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Sắp đến hạn báo cáo khóa luận" || n.Title=="Mốc báo cáo của nhóm sắp hết hạn"))==milestoneCount,"Approved current submissions stop both student and lecturer reminders");
        await app.ReadAsync(async db=> { (await db.InternshipRounds.FindAsync(f.InternshipRound))!.Status="Closed";(await db.InternshipPositions.FindAsync(refs.Position))!.Deadline=app.Clock.GetUtcNow().UtcDateTime.AddDays(1).AddMinutes(2);await db.SaveChangesAsync();return 0; });
        var positionCount=await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Tin tuyển phù hợp sắp hết hạn"));
        app.Clock.Advance(TimeSpan.FromMinutes(3));await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Tin tuyển phù hợp sắp hết hạn"))==positionCount,"Closed round suppresses all related position reminders");
        app.Clock.Advance(TimeSpan.FromHours(23)+TimeSpan.FromMinutes(50));await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Admin && n.Title=="Có nhóm cần ghép hoặc phân công")),"Registration deadline crossing creates actionable Admin matching task");
        await app.ReadAsync(async db=> { var pending=await db.ThesisMilestones.Where(m=>m.ThesisRoundId==f.ThesisRound && m.MilestoneId!=refs.Milestone).OrderBy(m=>m.MilestoneId).FirstAsync();pending.DueDate=app.Clock.GetUtcNow().UtcDateTime.AddMinutes(5);await db.SaveChangesAsync();return 0; });
        app.Clock.Advance(TimeSpan.FromMinutes(10));await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Admin && n.Title=="Tiến độ khóa luận cần theo dõi")),"Missed current milestone creates Admin progress task");
        await app.ReadAsync(async db=> { var round=(await db.InternshipRounds.FindAsync(f.InternshipRound))!;round.Status="Open";round.RegistrationEnd=app.Clock.GetUtcNow().UtcDateTime.AddDays(10);(await db.InternshipPositions.FindAsync(refs.Position))!.Deadline=app.Clock.GetUtcNow().UtcDateTime.AddDays(1).AddMinutes(2);(await db.Companies.FindAsync(f.Employer))!.VerificationStatus="Rejected";await db.SaveChangesAsync();return 0; });
        app.Clock.Advance(TimeSpan.FromMinutes(3));await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.Title=="Tin tuyển phù hợp sắp hết hạn"))==positionCount,"Employer without valid approval cannot advertise or trigger reminders");
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title.Contains("nhật ký") && n.Title.Contains("hạn"))),"No internship diary deadline is invented");
    }
}

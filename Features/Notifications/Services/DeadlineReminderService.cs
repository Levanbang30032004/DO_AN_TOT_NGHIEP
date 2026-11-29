using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed partial class DeadlineReminderService(DoAnDbContext db, TimeProvider clock, NotificationRecipientResolver recipients,
    InternshipPolicy internshipPolicy, ThesisEligibilityPolicy thesisPolicy, NotificationRealtimeDispatcher realtime)
{
    // The persisted checkpoint prevents startup backfill. Receipts include the actual UTC deadline and recipient.
    public async Task<int> RunOnceAsync(CancellationToken cancellation = default)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,cancellation);
        await ManagementSupport.LockAsync(db);
        var now=clock.GetUtcNow().UtcDateTime;
        var previous=await db.AuditLogs.Where(l=>l.EntityName==NotificationEventTypes.LedgerEntity && l.ActionType==NotificationEventTypes.Cursor)
            .OrderByDescending(l=>l.LogId).Select(l=>(DateTime?)l.CreatedAt).FirstOrDefaultAsync(cancellation);
        if(previous is null) {
            Checkpoint(now,false); await db.SaveChangesAsync(cancellation); await tx.CommitAsync(cancellation); return 0;
        }
        if(now<=previous.Value) { await tx.CommitAsync(cancellation); return 0; }
        var skipped=now-previous.Value>TimeSpan.FromMinutes(30);
        var from=skipped?now.AddMinutes(-15):previous.Value;
        var admins=await recipients.RoleAsync(AppRoles.Admin);var count=0;
        foreach(var days in new[] {7,3,1}) {
            cancellation.ThrowIfCancellationRequested(); var lower=from.AddDays(days);var upper=now.AddDays(days);
            var internshipRounds=await db.InternshipRounds.AsNoTracking().Where(r=>r.Status=="Open" && r.RegistrationStart<=now && r.RegistrationEnd>lower && r.RegistrationEnd<=upper).ToArrayAsync(cancellation);
            foreach(var round in internshipRounds) {
                var eligible=await recipients.EligibleInternshipStudentsAsync(round,internshipPolicy.ForRound(round.InternshipRoundId),null,now);
                var registered=await db.InternshipApplications.Where(a=>a.Position.InternshipRoundId==round.InternshipRoundId && (a.Status=="Pending" || a.Status=="Interview" || a.Status=="Offered" || a.Status=="Confirmed")).Select(a=>a.StudentId).Distinct().ToArrayAsync(cancellation);
                count+=await Deliver("internship-registration",round.InternshipRoundId,round.RegistrationEnd,days,eligible.Except(registered),"Sắp hết hạn đăng ký thực tập",$"Còn khoảng {days} ngày đến hạn đăng ký đợt thực tập. Kiểm tra tin tuyển và điều kiện trước khi ứng tuyển.","/Student/Internships?roundId="+round.InternshipRoundId,now,cancellation);
                count+=await Deliver("internship-closing-admin",round.InternshipRoundId,round.RegistrationEnd,days,admins,"Đợt thực tập sắp hết đăng ký","Đợt thực tập sắp kết thúc đăng ký. Vui lòng kiểm tra các hồ sơ hoặc tin tuyển còn cần xử lý.","/Admin/InternshipRounds",now,cancellation);
            }
            var positions=await db.InternshipPositions.AsNoTracking().Include(p=>p.InternshipRound).Where(p=>p.ApprovalStatus=="Approved" && p.Deadline>lower && p.Deadline<=upper &&
                p.InternshipRound.Status=="Open" && p.InternshipRound.RegistrationStart<=now && p.InternshipRound.RegistrationEnd>=now &&
                p.Company.VerificationStatus=="Approved" && p.Company.CompanyNavigation.IsActive && p.Company.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer) &&
                p.InternshipApplications.Count(a=>a.InternshipPlacement!=null && a.InternshipPlacement.Status!="Dropped")<p.Quota).ToArrayAsync(cancellation);
            foreach(var position in positions) count+=await Deliver("position",position.PositionId,position.Deadline,days,
                await recipients.EligibleInternshipStudentsAsync(position.InternshipRound,internshipPolicy.ForRound(position.InternshipRoundId),position.PositionId,now),
                "Tin tuyển phù hợp sắp hết hạn",$"Một tin tuyển đã duyệt còn khoảng {days} ngày nhận hồ sơ. Bạn chưa ứng tuyển tin này.","/Student/Internships/Position/"+position.PositionId,now,cancellation);
            var thesisRounds=await db.ThesisRounds.AsNoTracking().Where(r=>r.Status=="Open" && r.RegistrationStart<=now && r.RegistrationEnd>lower && r.RegistrationEnd<=upper).ToArrayAsync(cancellation);
            foreach(var round in thesisRounds) {
                var condition=thesisPolicy.ForRound(round.ThesisRoundId);
                if(condition.Configured) {
                    var leaders=await db.ThesisGroupMembers.AsNoTracking().Where(m=>m.ThesisRoundId==round.ThesisRoundId && m.MemberStatus=="Active" && m.MemberRole=="Leader" &&
                        (m.ThesisGroup.Status=="Forming" || m.ThesisGroup.Status=="Registered") && m.ThesisGroup.SupervisorLecturerId==null && m.ThesisGroup.ReviewerLecturerId==null &&
                        !m.ThesisGroup.ThesisRegistrations.Any(r=>r.Status=="Pending" || r.Status=="Approved") &&
                        m.ThesisGroup.ThesisGroupMembers.Count(x=>x.MemberStatus=="Active")<=round.MaxGroupSize &&
                        m.ThesisGroup.ThesisGroupMembers.Count(x=>x.MemberStatus=="Active" && x.MemberRole=="Leader")==1 &&
                        m.ThesisGroup.ThesisGroupMembers.All(x=>x.MemberStatus!="Active" || x.Student.StudentNavigation.IsActive && x.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student) &&
                            x.Student.Class.Major.DepartmentId==round.DepartmentId && x.Student.Gpa!=null && x.Student.Gpa>=condition.MinimumGpa && x.Student.Gpa<=4))
                        .Select(m=>new {m.StudentId,m.GroupId}).ToArrayAsync(cancellation);
                    var groupIds=leaders.Select(l=>l.GroupId).ToArray();
                    var academicGroups=await ThesisGroupRules.Query(db).AsNoTracking().Where(g=>groupIds.Contains(g.GroupId)).ToDictionaryAsync(g=>g.GroupId,cancellation);
                    foreach(var leader in leaders)
                        if(academicGroups[leader.GroupId].ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").All(m=>condition.Allows(m.Student,round.DepartmentId)))
                            count+=await Deliver("thesis-preferences",leader.GroupId,round.RegistrationEnd,days,[leader.StudentId],"Sắp hết hạn đăng ký nguyện vọng",$"Đại diện nhóm cần kiểm tra và gửi nguyện vọng trong khoảng {days} ngày tới.","/Student/Thesis/Preferences/"+leader.GroupId,now,cancellation);
                }
                count+=await Deliver("thesis-closing-admin",round.ThesisRoundId,round.RegistrationEnd,days,admins,"Đợt khóa luận sắp hết đăng ký","Đợt khóa luận sắp kết thúc đăng ký. Hãy kiểm tra kế hoạch ghép và phân công sau hạn.","/Admin/ThesisWorkflow",now,cancellation);
            }
            var milestones=await db.ThesisMilestones.AsNoTracking().Where(m=>(m.ThesisRound.Status=="InProgress" || m.ThesisRound.Status=="Defense") && m.DueDate>lower && m.DueDate<=upper).ToArrayAsync(cancellation);
            foreach(var milestone in milestones) {
                var groups=await db.ThesisGroups.AsNoTracking().Where(g=>g.ThesisRoundId==milestone.ThesisRoundId && (g.Status=="Registered" || g.Status=="InProgress" || g.Status=="DefenseAllowed") &&
                    g.SupervisorLecturerId!=null && g.ThesisRegistrations.Count(r=>r.Status=="Approved")==1)
                    .Select(g=>new {g.GroupId,g.SupervisorLecturerId,g.ReviewerLecturerId,
                        State=g.ThesisSubmissions.Where(s=>s.MilestoneId==milestone.MilestoneId).OrderByDescending(s=>s.VersionNumber).ThenByDescending(s=>s.SubmissionId).Select(s=>s.Status).FirstOrDefault(),
                        Leader=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active" && m.MemberRole=="Leader" && m.Student.Class.Major.DepartmentId==g.ThesisRound.DepartmentId).Select(m=>(int?)m.StudentId).FirstOrDefault()}).ToArrayAsync(cancellation);
                foreach(var group in groups) {
                    if(group.State=="Approved") continue;
                    if(group.Leader is int leader && (group.State is null or "NeedsRevision")) count+=await Deliver("milestone-student-"+group.GroupId,milestone.MilestoneId,milestone.DueDate,days,
                        await recipients.ForRoleAsync([leader],AppRoles.Student),"Sắp đến hạn báo cáo khóa luận",$"Mốc báo cáo của nhóm còn khoảng {days} ngày. Đại diện nhóm cần nộp báo cáo hoặc bản sửa hiện hành.","/Student/Thesis/Reports/"+group.GroupId,now,cancellation);
                    count+=await Deliver("milestone-teacher-"+group.GroupId,milestone.MilestoneId,milestone.DueDate,days,await recipients.GroupLecturersAsync(group.GroupId),
                        "Mốc báo cáo của nhóm sắp hết hạn",$"Nhóm được phân công có mốc tiến độ còn khoảng {days} ngày. Hãy theo dõi hoặc phản hồi bản hiện hành.","/Lecturer/Thesis/Reports/"+group.GroupId,now,cancellation);
                }
            }
        }
        var matching=await db.ThesisRounds.AsNoTracking().Where(r=>(r.Status=="Open" || r.Status=="InProgress") && r.RegistrationEnd>from && r.RegistrationEnd<=now &&
            r.ThesisGroups.Any(g=>g.Status!="Forming" && (!g.ThesisRegistrations.Any(t=>t.Status=="Approved") || g.SupervisorLecturerId==null || g.ReviewerLecturerId==null))).ToArrayAsync(cancellation);
        foreach(var round in matching) count+=await Deliver("matching-pending",round.ThesisRoundId,round.RegistrationEnd,0,admins,"Có nhóm cần ghép hoặc phân công","Đợt đã hết đăng ký và còn nhóm cần ghép/chốt hoặc phân công. Vui lòng kiểm tra danh sách hiện tại.","/Admin/ThesisWorkflow",now,cancellation);
        var overdue=await db.ThesisMilestones.AsNoTracking().Where(m=>(m.ThesisRound.Status=="InProgress" || m.ThesisRound.Status=="Defense") && m.DueDate>from && m.DueDate<=now &&
            m.ThesisRound.ThesisGroups.Any(g=>g.Status!="Forming" && g.ThesisRegistrations.Any(r=>r.Status=="Approved") &&
                (!g.ThesisSubmissions.Any(s=>s.MilestoneId==m.MilestoneId) || g.ThesisSubmissions.Where(s=>s.MilestoneId==m.MilestoneId).OrderByDescending(s=>s.VersionNumber).Select(s=>(DateTime?)s.SubmittedAt).FirstOrDefault()>m.DueDate)))
            .Select(m=>new {m.MilestoneId,m.ThesisRoundId,m.DueDate}).ToArrayAsync(cancellation);
        foreach(var milestone in overdue) count+=await Deliver("overdue-progress",milestone.MilestoneId,milestone.DueDate,0,admins,"Tiến độ khóa luận cần theo dõi","Mốc vừa hết hạn còn nhóm chưa nộp hoặc nộp trễ. Vui lòng xem báo cáo tiến độ theo nhóm.","/Admin/ThesisWorkflow/Progress/"+milestone.ThesisRoundId,now,cancellation);
        count+=await ExecutionReminders(from,now,cancellation);
        Checkpoint(now,skipped);await db.SaveChangesAsync(cancellation);await tx.CommitAsync(cancellation);
        await realtime.FlushCommittedAsync(db,cancellation); return count;
    }
    private void Checkpoint(DateTime now,bool skipped) => NotificationDispatchLedger.Record(db,"cursor:v1:"+now.Ticks,NotificationEventTypes.Cursor,null,now,new {Version=1,SkippedOldWindow=skipped});
    private async Task<int> Deliver(string kind,int id,DateTime due,int days,IEnumerable<int> candidates,string title,string message,string url,DateTime now,CancellationToken cancellation)
    {
        var ids=candidates.Distinct().ToArray();if(ids.Length==0)return 0;
        var keys=ids.ToDictionary(user=>user,user=>$"reminder:v1:{kind}:{id}:{DateTime.SpecifyKind(due,DateTimeKind.Utc).Ticks}:{days}:{user}");
        var hashes=keys.ToDictionary(k=>k.Key,k=>NotificationDispatchLedger.Hash(k.Value));var sent=new HashSet<string>();
        foreach(var batch in hashes.Values.Chunk(500)) foreach(var hash in await db.AuditLogs.Where(l=>l.EntityName==NotificationEventTypes.LedgerEntity && batch.Contains(l.EntityId!)).Select(l=>l.EntityId!).ToArrayAsync(cancellation)) sent.Add(hash);
        var fresh=ids.Where(user=>!sent.Contains(hashes[user])).ToArray(); NotificationWriter.Add(db,now,fresh,title,message,url);
        foreach(var user in fresh) NotificationDispatchLedger.Record(db,keys[user],NotificationEventTypes.Reminder,null,now,new {Version=1,Key=keys[user],Recipient=user,DeadlineUtc=due,Days=days});
        return fresh.Length;
    }
}

public sealed class DeadlineReminderWorker(IServiceScopeFactory scopes,TimeProvider clock,IConfiguration configuration,ILogger<DeadlineReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Explicit opt-in is required before this worker may write to a deployed/main database.
        if(!configuration.GetValue<bool>("Notifications:Reminders:Enabled")) return;
        using var timer=new PeriodicTimer(TimeSpan.FromMinutes(15),clock);
        do {
            try { using var scope=scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<DeadlineReminderService>().RunOnceAsync(stoppingToken); }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) { break; }
            catch(Exception e) { logger.LogWarning("Deadline reminder scan failed ({ErrorType}); committed receipts will be checked on retry.",e.GetType().Name); }
        } while(await timer.WaitForNextTickAsync(stoppingToken));
    }
}

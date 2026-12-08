using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class ThesisAssignmentService(DoAnDbContext db, TimeProvider clock, ThesisRegistrationService registrations, ThesisEligibilityPolicy eligibility)
{
    public async Task<ThesisAssignmentDetails> DetailsAsync(int id, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin); var g = await GroupAsync(db, id, actor);
        var lecturers = await db.Lecturers.AsNoTracking().Where(l => l.DepartmentId == g.ThesisRound.DepartmentId && l.LecturerNavigation.IsActive &&
            l.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer)).OrderBy(l => l.LecturerNavigation.FullName)
            .Select(l => new ThesisChoice(l.LecturerId, l.LecturerNavigation.FullName + " · hạn mức hướng dẫn " + l.MaxThesisQuota)).ToListAsync();
        var approved = g.ThesisRegistrations.Any(r => r.Status == "Approved");
        var canAssign = approved ? g.ThesisRound.Status is "Open" or "InProgress" or "Defense" && g.Status is "Registered" or "InProgress" or "DefenseAllowed" : MatchingOpen(g);
        if (!approved) canAssign &= g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").All(m => eligibility.ForRound(g.ThesisRoundId).Allows(m.Student, g.ThesisRound.DepartmentId));
        return new(await registrations.DetailsAsync(id, actor), lecturers, canAssign, approved,
            "Hạn mức MaxThesisQuota là số nhóm hướng dẫn tối đa trong từng đợt; không áp dụng hạn mức này cho phản biện.", g.SupervisorLecturerId, g.ReviewerLecturerId);
    }
    private bool MatchingOpen(ThesisGroup g) => g.ThesisRound.Status is "Open" or "InProgress" && clock.GetUtcNow().UtcDateTime > g.ThesisRound.RegistrationEnd &&
        g.Status is "Registered" or "InProgress";
    private async Task LecturersAsync(ThesisGroup g, ThesisAssignmentForm form)
    {
        if(db.Stage3Enabled){
            var ids=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
            var enrollment=await db.CourseEnrollments.Where(e=>e.ThesisRoundId==g.ThesisRoundId&&ids.Contains(e.StudentId)&&e.RegistrationStatus=="Enrolled").Select(e=>e.SupervisorLecturerId).ToArrayAsync();
            var official=enrollment.Where(id=>id!=null).Distinct().ToArray();
            Require(official.Length==0||(enrollment.Length==ids.Length&&enrollment.All(id=>id==form.SupervisorId)),"Mọi thành viên phải khớp cùng GVHD chính thức; không ghép thành viên chưa phân công hoặc đổi giảng viên tại đây.",409);
        }
        Require(form.ReviewerId != form.SupervisorId, "Giảng viên hướng dẫn và phản biện phải khác nhau.");
        foreach (var id in new int?[] { form.SupervisorId, form.ReviewerId }.Where(id => id.HasValue).Select(id => id!.Value))
            Require(await db.Lecturers.AnyAsync(l => l.LecturerId == id && l.DepartmentId == g.ThesisRound.DepartmentId && l.LecturerNavigation.IsActive &&
                l.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer)), "Giảng viên phải đang hoạt động và thuộc khoa của đợt.");
        var quota = await db.Lecturers.Where(l => l.LecturerId == form.SupervisorId).Select(l => l.MaxThesisQuota).SingleAsync();
        var load = await db.ThesisGroups.CountAsync(other => other.GroupId != g.GroupId && other.ThesisRoundId == g.ThesisRoundId &&
            other.SupervisorLecturerId == form.SupervisorId);
        Require(load < quota, "Giảng viên hướng dẫn đã đủ hạn mức trong đợt.", 409);
    }
    public async Task<int> ApproveAsync(int id, ThesisAssignmentForm form, ThesisActor actor) => await WriteAsync(db, await RoundIdAsync(db, id), actor, [AppRoles.Admin], async () => {
        Validate(form); var g = await GroupAsync(db, id, actor); Current(await GroupVersionAsync(db, g), form.Version);
        Require(MatchingOpen(g), "Chỉ chốt đề tài sau khi hết đăng ký, khi đợt còn mở hoặc đang thực hiện.", 409);
        Require(!g.ThesisRegistrations.Any(r => r.Status == "Approved"), "Nhóm đã có đề tài chính thức; không được ghi đè.", 409);
        try { ThesisGroupRules.Ready(g); } catch (ThesisGroupRuleException error) { throw new ThesisWorkflowException(error.Message, error.Status); }
        Require(g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").All(m => eligibility.ForRound(g.ThesisRoundId).Allows(m.Student, g.ThesisRound.DepartmentId)),
            "Chưa thể chốt đề tài: mọi thành viên cần GPA từ 2.0/4 và có đăng ký học phần chính thức đúng khoa, khóa đào tạo và đợt.");
        var chosen = g.ThesisRegistrations.SingleOrDefault(r => r.RegistrationId == form.RegistrationId && r.Status == "Pending");
        Require(chosen is not null, "Chọn một nguyện vọng đang chờ của chính nhóm này.");
        var topic = chosen!.ThesisTopic;
        if(db.Stage3Enabled)Require(topic.LecturerId==form.SupervisorId,"Đề tài phải thuộc GVHD đã phân công chính thức cho nhóm.",409);
        Require(topic.ApprovalStatus == "Approved" && topic.ThesisRoundId == g.ThesisRoundId && topic.MaxStudentsPerGroup >= g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active"),
            "Đề tài không còn được duyệt, khác đợt hoặc không đủ sĩ số.");
        Require(await db.ThesisRegistrations.CountAsync(r => r.TopicId == topic.TopicId && r.Status == "Approved") < topic.MaxGroupCount,
            "Đề tài đã đủ chỉ tiêu nhóm.", 409);
        await LecturersAsync(g, form);
        chosen.Status = "Approved"; chosen.ApprovedAt = clock.GetUtcNow().UtcDateTime;
        foreach (var other in g.ThesisRegistrations.Where(r => r != chosen)) other.Status = "Cancelled";
        g.SupervisorLecturerId = form.SupervisorId; g.ReviewerLecturerId = form.ReviewerId;
        g.Status = g.ThesisRound.Status == "InProgress" ? "InProgress" : "Registered";
        await NotificationEvents.GroupAssignmentAsync(db,g,clock.GetUtcNow().UtcDateTime);
        NotificationWriter.Add(db, clock.GetUtcNow().UtcDateTime, g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").Select(m => m.StudentId),
            "Nhóm đã được ghép đề tài", "Nhà trường đã chốt đề tài cho nhóm của bạn. Vui lòng xem kết quả phân công.", $"/Student/Thesis/Preferences/{id}");
        Log(db, clock, actor, "Thesis.TopicAssigned", "ThesisGroup", id, $"Registration={chosen.RegistrationId}; Supervisor={form.SupervisorId}; Reviewer={form.ReviewerId}"); return id;
    }, quotaLock: true);
    public async Task<int> AssignAsync(int id, ThesisAssignmentForm form, ThesisActor actor) => await WriteAsync(db, await RoundIdAsync(db, id), actor, [AppRoles.Admin], async () => {
        // RegistrationId is not used to change the already approved topic.
        Validate(form);
        var g = await GroupAsync(db, id, actor); Current(await GroupVersionAsync(db, g), form.Version);
        Require(g.ThesisRound.Status is "Open" or "InProgress" or "Defense" && g.Status is "Registered" or "InProgress" or "DefenseAllowed" &&
            g.ThesisRegistrations.Count(r => r.Status == "Approved") == 1, "Chỉ phân công cho nhóm đã có đề tài, chưa kết thúc.", 409);
        await LecturersAsync(g, form);
        var changed = g.SupervisorLecturerId!=form.SupervisorId || g.ReviewerLecturerId!=form.ReviewerId;
        var previous = new[] {g.SupervisorLecturerId,g.ReviewerLecturerId}.Where(x=>x!=null && x!=form.SupervisorId && x!=form.ReviewerId).Select(x=>x!.Value).ToArray();
        g.SupervisorLecturerId = form.SupervisorId; g.ReviewerLecturerId = form.ReviewerId;
        if(changed) {
            await NotificationEvents.GroupAssignmentAsync(db,g,clock.GetUtcNow().UtcDateTime);
            NotificationWriter.Add(db,clock.GetUtcNow().UtcDateTime,await new NotificationRecipientResolver(db).GroupStudentsAsync(id),"Phân công khóa luận thay đổi","Nhà trường đã cập nhật giảng viên hướng dẫn hoặc phản biện của nhóm.","/Student/Thesis/Reports/"+id);
            NotificationWriter.Add(db,clock.GetUtcNow().UtcDateTime,await new NotificationRecipientResolver(db).ForRoleAsync(previous,AppRoles.Lecturer),"Phân công khóa luận được điều chỉnh","Một phân công trước đây đã thay đổi. Chỉ nhóm trong danh sách hiện tại thuộc quyền truy cập của bạn.","/Lecturer/Thesis");
            Log(db, clock, actor, "Thesis.LecturersAssigned", "ThesisGroup", id, $"Supervisor={form.SupervisorId}; Reviewer={form.ReviewerId}");
        }
        return id;
    }, quotaLock: true);
}

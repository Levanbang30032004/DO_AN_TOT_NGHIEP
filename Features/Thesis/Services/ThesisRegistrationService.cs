using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class ThesisRegistrationService(DoAnDbContext db, TimeProvider clock, ThesisEligibilityPolicy policy)
{
    internal static ThesisWorkGroupRow Row(ThesisGroup g) => new(g.GroupId, g.ThesisRoundId, g.GroupName, g.ThesisRound.RoundName, g.Status,
        g.ThesisRegistrations.SingleOrDefault(r => r.Status == "Approved")?.ThesisTopic.Title,
        g.SupervisorLecturer?.LecturerNavigation.FullName, g.ReviewerLecturer?.LecturerNavigation.FullName);
    public async Task<ThesisWorkPage> ListAsync(ThesisActor actor, int? roundId, int page)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        var query = Scoped(db, actor).AsNoTracking();
        var roundQuery = actor.Role == AppRoles.Admin ? db.ThesisRounds.AsNoTracking() : query.Select(g => g.ThesisRound).Distinct();
        var rounds = await roundQuery.OrderByDescending(r => r.ThesisRoundId)
            .Select(r => new ThesisChoice(r.ThesisRoundId, r.RoundName)).ToListAsync();
        if (actor.Role == AppRoles.Student && roundId.HasValue)
            Require(rounds.Any(r => r.Id == roundId.Value), "Không tìm thấy đợt khóa luận trong phạm vi của bạn.", 404);
        if (roundId.HasValue) query = query.Where(g => g.ThesisRoundId == roundId);
        var total = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (total + 19) / 20));
        var groups = await query.Include(g => g.ThesisRound).Include(g => g.ThesisRegistrations).ThenInclude(r => r.ThesisTopic)
            .Include(g => g.SupervisorLecturer).ThenInclude(l => l!.LecturerNavigation).Include(g => g.ReviewerLecturer).ThenInclude(l => l!.LecturerNavigation)
            .OrderByDescending(g => g.GroupId).Skip((page - 1) * 20).Take(20).ToListAsync();
        DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? academic = null;
        if (actor.Role == AppRoles.Student && roundId.HasValue)
        {
            var student = await db.Students.AsNoTracking().Include(s => s.Class).ThenInclude(c => c.Major)
                .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
                .SingleAsync(s => s.StudentId == actor.UserId);
            academic = policy.ForRound(roundId.Value).Assess(student, student.Class.Major.DepartmentId);
        }
        return new(groups.Select(Row).ToArray(), total, page, roundId, rounds) { Academic = academic };
    }
    public async Task<ThesisPreferenceDetails> DetailsAsync(int id, ThesisActor actor)
    {
        var g = await GroupAsync(db, id, actor); var condition = policy.ForRound(g.ThesisRoundId);
        var representative = actor.Role == AppRoles.Student && g.ThesisGroupMembers.Any(m => m.StudentId == actor.UserId && m.MemberStatus == "Active" && m.MemberRole == "Leader");
        var directProposal = await DirectProposalAsync(g);
        string? reason = null;
        if (!condition.Configured) reason = condition.Label;
        else if (!g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").All(m => condition.Allows(m.Student, g.ThesisRound.DepartmentId)))
            reason = "Có thành viên chưa đạt GPA từ 2.0/4 hoặc chưa có tên trong danh sách học phần chính thức đúng khoa, khóa đào tạo và đợt. Mọi thành viên cần tài khoản Student hoạt động.";
        else if (!ThesisGroupRules.RegistrationOpen(g.ThesisRound, clock.GetUtcNow().UtcDateTime)) reason = "Đợt chưa mở hoặc đã hết thời gian đăng ký nguyện vọng.";
        else if (g.Status is not ("Forming" or "Registered") || g.ThesisRegistrations.Any(r => r.Status == "Approved")) reason = "Nhóm đã được chốt đề tài hoặc đã bắt đầu thực hiện.";
        else if (directProposal) reason = "Nhóm sử dụng luồng đề xuất trực tiếp cho GVHD.";
        else if (g.ReviewerLecturerId is not null || g.SupervisorLecturerId is not null && !await InitialSupervisorAsync(db,g)) reason = "Nhóm đã được phân công; không được thay nguyện vọng.";
        var topics = await db.ThesisTopics.AsNoTracking().Where(t => t.ThesisRoundId == g.ThesisRoundId && t.ApprovalStatus == "Approved")
            .OrderBy(t => t.Title).ThenBy(t => t.TopicId).Select(t => new ThesisTopicOption(t.TopicId, t.Title, t.MaxStudentsPerGroup, t.MaxGroupCount)).ToListAsync();
        return new(Row(g), await GroupVersionAsync(db, g), representative, representative && reason is null, condition.Label, reason, topics,
            g.ThesisRegistrations.OrderBy(r => r.PriorityOrder).Select(r => new ThesisPreferenceRow(r.RegistrationId, r.TopicId, r.ThesisTopic.Title, r.PriorityOrder, r.Status)).ToArray()) {
                Academic = actor.Role == AppRoles.Student ? condition.Assess(g.ThesisGroupMembers.Single(m => m.StudentId == actor.UserId && m.MemberStatus == "Active").Student, g.ThesisRound.DepartmentId) : null,
                UseDirectProposal = actor.Role == AppRoles.Student && directProposal
            };
    }
    public async Task<int> SaveAsync(int id, ThesisPreferenceForm form, ThesisActor actor) => await WriteAsync(db, await RoundIdAsync(db, id), actor, [AppRoles.Student], async () => {
        Validate(form); var g = await GroupAsync(db, id, actor); Representative(g, actor); Current(await GroupVersionAsync(db, g), form.Version);
        Require(!await DirectProposalAsync(g),"Nhóm sử dụng luồng đề xuất trực tiếp cho GVHD. Mở lại trang đề tài để tiếp tục.",409);
        Require(ThesisGroupRules.RegistrationOpen(g.ThesisRound, clock.GetUtcNow().UtcDateTime), "Không còn trong thời gian đăng ký nguyện vọng.", 409);
        Require(g.Status is "Forming" or "Registered" && !g.ThesisRegistrations.Any(r => r.Status == "Approved") &&
            (g.SupervisorLecturerId is null || await InitialSupervisorAsync(db,g)) && g.ReviewerLecturerId is null, "Nhóm đã được chốt hoặc phân công; không được thay nguyện vọng.", 409);
        var condition = policy.ForRound(g.ThesisRoundId); Require(condition.Configured, condition.Label);
        Require(g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").All(m => condition.Allows(m.Student, g.ThesisRound.DepartmentId)),
            "Mọi thành viên phải đạt GPA từ 2.0/4, có tên trong danh sách học phần chính thức đúng khoa, khóa đào tạo và đợt, với tài khoản Student hoạt động.");
        Require(form.ThirdTopicId is null || form.SecondTopicId is not null, "Phải chọn nguyện vọng thứ hai trước nguyện vọng thứ ba.");
        var selected = new int?[] { form.FirstTopicId, form.SecondTopicId, form.ThirdTopicId }.Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        Require(selected.Distinct().Count() == selected.Length, "Các nguyện vọng phải là các đề tài khác nhau.");
        var topics = await db.ThesisTopics.Where(t => selected.Contains(t.TopicId) && t.ThesisRoundId == g.ThesisRoundId && t.ApprovalStatus == "Approved").ToListAsync();
        Require(topics.Count == selected.Length && topics.All(t => t.MaxStudentsPerGroup >= g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active")),
            "Đề tài phải đã duyệt, cùng đợt và nhận đủ sĩ số của nhóm.");
        var before = g.ThesisRegistrations.OrderBy(r => r.PriorityOrder).Select(r => r.TopicId).ToArray();
        // Priority is CHECK(1..3) and unique: swaps cannot use temporary out-of-range ranks.
        // Replace only unapproved preferences in two saves under the same transaction; audit retains the previous ordering.
        db.ThesisRegistrations.RemoveRange(g.ThesisRegistrations); await db.SaveChangesAsync();
        for (var i = 0; i < selected.Length; i++) db.ThesisRegistrations.Add(new() { GroupId = id, ThesisRoundId = g.ThesisRoundId,
            TopicId = selected[i], PriorityOrder = i + 1, Status = "Pending", RegisteredAt = clock.GetUtcNow().UtcDateTime });
        g.Status = "Registered";
        if (!before.SequenceEqual(selected))
            NotificationWriter.Add(db, clock.GetUtcNow().UtcDateTime, await new NotificationRecipientResolver(db).GroupStudentsAsync(id),
                "Nguyện vọng khóa luận của nhóm đã cập nhật", "Đại diện nhóm đã lưu nguyện vọng. Các thành viên có thể kiểm tra thứ tự đăng ký hiện tại.", $"/Student/Thesis/Preferences/{id}");
        Log(db, clock, actor, "Thesis.PreferencesSaved", "ThesisGroup", id, JsonSerializer.Serialize(new { Before = before, After = selected })); return id;
    });
    private async Task<bool> DirectProposalAsync(ThesisGroup group) =>
        RecordedTopic(group) ||
        db.Stage3Enabled && group.ThesisRegistrations.Any(r=>ThesisAgreementService.IsStudentProposal(r.ThesisTopic)) ||
        group.ThesisRegistrations.Count==0 && await InitialSupervisorAsync(db,group);

    private static bool RecordedTopic(ThesisGroup g)=>g.SupervisorLecturerId!=null&&g.ThesisRegistrations.Any(r=>
        r.ThesisTopic.LecturerId==g.SupervisorLecturerId&&r.ThesisTopic.CreatedAt>=g.ThesisRound.RegistrationStart);
}

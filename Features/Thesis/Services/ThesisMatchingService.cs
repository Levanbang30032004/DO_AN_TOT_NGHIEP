using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class ThesisMatchingService(DoAnDbContext db, TimeProvider clock, ThesisEligibilityPolicy eligibility)
{
    // Preview is read-only. Read all inputs in one consistent transaction; confirmation
    // takes the same administration/round locks as manual allocation before recomputing.
    public async Task<ThesisMatchingPage> PreviewAsync(int roundId, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var page = await BuildAsync(roundId);
        await tx.CommitAsync();
        return page;
    }

    public Task<int> ConfirmAsync(int roundId, ThesisVersionForm form, ThesisActor actor) =>
        WriteAsync(db, roundId, actor, [AppRoles.Admin], async () =>
        {
            Validate(form);
            var page = await BuildAsync(roundId);
            Current(page.Version, form.Version);
            Require(page.BlockReason is null, page.BlockReason ?? "Đợt chưa cho phép ghép tự động.", 409);
            Require(page.Matched > 0, "Không có kết quả mới để xác nhận. Hãy đối chiếu các nhóm chưa ghép.", 409);

            var choices = page.Rows.Where(r => r.Outcome == "Matched").ToArray();
            var ids = choices.Select(r => r.GroupId).ToArray();
            var groups = await db.ThesisGroups.Include(g => g.ThesisRound).Where(g => ids.Contains(g.GroupId)).ToDictionaryAsync(g => g.GroupId);
            var wishes = await db.ThesisRegistrations.Where(r => ids.Contains(r.GroupId)).ToListAsync();
            var now = clock.GetUtcNow().UtcDateTime;
            var recipients = await db.ThesisGroupMembers.AsNoTracking().Where(m => ids.Contains(m.GroupId) && m.MemberStatus == "Active")
                .Select(m => new { m.GroupId, m.StudentId }).ToListAsync();
            foreach (var row in choices)
            {
                NotificationWriter.Add(db, now, recipients.Where(m => m.GroupId == row.GroupId).Select(m => m.StudentId),
                    "Nhóm đã được ghép đề tài", "Nhà trường đã chốt đề tài cho nhóm của bạn. Vui lòng xem kết quả phân công.", $"/Student/Thesis/Preferences/{row.GroupId}");
                var group = groups[row.GroupId];
                foreach (var wish in wishes.Where(r => r.GroupId == row.GroupId))
                {
                    wish.Status = wish.RegistrationId == row.RegistrationId ? "Approved" : "Cancelled";
                    if (wish.Status == "Approved") wish.ApprovedAt = now;
                }
                group.SupervisorLecturerId = row.SupervisorId;
                if(row.SupervisorId is int supervisor) NotificationWriter.Add(db,now,[supervisor],"Nhóm khóa luận được ghép vào đề tài","Bạn được phân công hướng dẫn một nhóm qua kết quả ghép tự động. Vui lòng xem danh sách hiện tại.","/Lecturer/Thesis");
                group.Status = group.ThesisRound.Status == "InProgress" ? "InProgress" : "Registered";
                Log(db, clock, actor, "Thesis.AutoTopicAssigned", "ThesisGroup", group.GroupId,
                    $"Registration={row.RegistrationId}; Supervisor={row.SupervisorId}; Priority={row.Priority}; Preview={page.Version}");
            }
            Log(db, clock, actor, "Thesis.AutoMatchingConfirmed", "ThesisRound", roundId,
                $"Matched={page.Matched}; Preserved={page.Preserved}; Unmatched={page.Unmatched}; Preview={page.Version}");
            return roundId;
        }, quotaLock: true);

    private async Task<ThesisMatchingPage> BuildAsync(int roundId)
    {
        var round = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == roundId);
        Require(round is not null, "Không tìm thấy đợt khóa luận.", 404);
        var groups = await ThesisGroupRules.Query(db).AsNoTracking()
            .Include(g => g.ThesisRegistrations).Where(g => g.ThesisRoundId == roundId).OrderBy(g => g.GroupId).ToListAsync();
        var topics = await db.ThesisTopics.AsNoTracking().Where(t => t.ThesisRoundId == roundId).OrderBy(t => t.TopicId).ToListAsync();
        var lecturerIds = topics.Where(t => t.LecturerId.HasValue).Select(t => t.LecturerId!.Value)
            .Concat(groups.Where(g => g.SupervisorLecturerId.HasValue).Select(g => g.SupervisorLecturerId!.Value)).Distinct().ToArray();
        var lecturers = await db.Lecturers.AsNoTracking().Include(l => l.LecturerNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .Where(l => lecturerIds.Contains(l.LecturerId)).OrderBy(l => l.LecturerId).ToListAsync();
        var lecturerMap = lecturers.ToDictionary(l => l.LecturerId);
        var topicMap = topics.ToDictionary(t => t.TopicId);
        var topicLoad = groups.SelectMany(g => g.ThesisRegistrations).Where(r => r.Status == "Approved")
            .GroupBy(r => r.TopicId).ToDictionary(g => g.Key, g => g.Count());
        var supervisorLoad = groups.Where(g => g.SupervisorLecturerId.HasValue).GroupBy(g => g.SupervisorLecturerId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var open = round!.Status is "Open" or "InProgress" && clock.GetUtcNow().UtcDateTime > round.RegistrationEnd;
        var block = open ? null : "Chỉ ghép tự động sau hạn đăng ký, khi đợt còn mở hoặc đang thực hiện.";
        // Hash the complete allocation inputs, not client-supplied choices. No GPA rounding
        // before ordering. Academic evidence is rechecked before new official allocation.
        var version = ManagementSupport.Version(new
        {
            round.ThesisRoundId, round.RoundName, round.Status, round.DepartmentId, round.RegistrationStart, round.RegistrationEnd, round.MaxGroupSize, Open = open,
            Groups = groups.Select(g => new
            {
                g.GroupId, g.GroupName, g.GroupType, g.Status, g.SupervisorLecturerId, g.ReviewerLecturerId,
                Members = g.ThesisGroupMembers.OrderBy(m => m.GroupMemberId).Select(m => new
                {
                    m.GroupMemberId, m.ThesisRoundId, m.StudentId, m.MemberStatus, m.MemberRole, m.Student.Gpa,
                    CourseEnrollment = eligibility.ForRound(roundId).EnrollmentVersion(m.StudentId),
                    Department = m.Student.Class.Major.DepartmentId, Active = ThesisGroupRules.ActiveAccount(m)
                }).ToArray(),
                Wishes = g.ThesisRegistrations.OrderBy(r => r.RegistrationId).Select(r => new
                { r.RegistrationId, r.ThesisRoundId, r.TopicId, r.PriorityOrder, r.Status, r.RegisteredAt, r.ApprovedAt }).ToArray()
            }).ToArray(),
            Topics = topics.Select(t => new { t.TopicId, t.Title, t.LecturerId, t.ApprovalStatus, t.MaxStudentsPerGroup, t.MaxGroupCount }).ToArray(),
            Lecturers = lecturers.Select(l => new { l.LecturerId, l.DepartmentId, l.MaxThesisQuota, l.LecturerNavigation.FullName,
                l.LecturerNavigation.IsActive, HasRole = l.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer) }).ToArray(),
            Revision = await RevisionAsync(db, "ThesisRound", roundId)
        });

        var candidates = groups.Select(g =>
        {
            var members = g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").ToArray();
            decimal? gpa = members.Length > 0 && members.All(m => m.Student.Gpa is >= 0 and <= 4)
                ? members.Average(m => m.Student.Gpa!.Value) : null;
            return (Group: g, Members: members.Length, Gpa: gpa);
        }).OrderByDescending(x => x.Gpa).ThenBy(x => x.Group.GroupId);
        var rows = new List<ThesisMatchingRow>();
        foreach (var candidate in candidates)
        {
            var (g, count, gpa) = candidate;
            ThesisMatchingRow Row(string outcome, string reason) => new(g.GroupId, g.GroupName, gpa, count, outcome, reason);
            var initialSupervisor=await InitialSupervisorAsync(db,g);
            if (g.ThesisRegistrations.Any(r => r.Status == "Approved") || g.SupervisorLecturerId.HasValue && !initialSupervisor || g.ReviewerLecturerId.HasValue)
            {
                rows.Add(Row("Preserved", "Giữ nguyên đề tài hoặc phân công đã chốt."));
                continue;
            }
            if (!open) { rows.Add(Row("Unmatched", block!)); continue; }
            if (g.Status is not ("Registered" or "InProgress"))
            { rows.Add(Row("Unmatched", "Nhóm chưa đăng ký hoặc đã kết thúc.")); continue; }
            try { ThesisGroupRules.Ready(g); }
            catch (ThesisGroupRuleException error) { rows.Add(Row("Unmatched", error.Message)); continue; }
            if (!gpa.HasValue) { rows.Add(Row("Unmatched", "Thiếu GPA hợp lệ của thành viên đang hoạt động.")); continue; }
            if (!g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").All(m => eligibility.ForRound(roundId).Allows(m.Student, round.DepartmentId)))
            { rows.Add(Row("Unmatched", "Mọi thành viên cần GPA từ 2.0/4 và có đăng ký học phần chính thức đúng khoa, khóa đào tạo và đợt trước khi chốt đề tài.")); continue; }
            var wishes = g.ThesisRegistrations.Where(r => r.Status == "Pending").OrderBy(r => r.PriorityOrder).ToArray();
            if (wishes.Length is < 1 or > 3 || wishes.Select(r => r.TopicId).Distinct().Count() != wishes.Length ||
                !wishes.Select(r => r.PriorityOrder).SequenceEqual(Enumerable.Range(1, wishes.Length)))
            { rows.Add(Row("Unmatched", "Nguyện vọng chờ chưa đủ hoặc không đúng thứ tự 1–3.")); continue; }
            var reasons = new List<string>();
            ThesisMatchingRow? match = null;
            foreach (var wish in wishes)
            {
                string? reason = null;
                if (wish.ThesisRoundId != roundId || !topicMap.TryGetValue(wish.TopicId, out var topic) || topic.ApprovalStatus != "Approved")
                    reason = "đề tài chưa duyệt hoặc khác đợt";
                else if (topic.MaxStudentsPerGroup < count) reason = "đề tài không đủ sĩ số";
                else if (initialSupervisor && topic.LecturerId != g.SupervisorLecturerId) reason = "giảng viên đề tài khác phân công học phần chính thức";
                else if (topicLoad.GetValueOrDefault(topic.TopicId) >= topic.MaxGroupCount) reason = "đề tài hết chỉ tiêu";
                else if (topic.LecturerId is not int lecturerId || !lecturerMap.TryGetValue(lecturerId, out var lecturer) ||
                    lecturer.DepartmentId != round.DepartmentId || !lecturer.LecturerNavigation.IsActive ||
                    !lecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer))
                    reason = "chưa có giảng viên đề xuất hoạt động cùng khoa";
                else if (supervisorLoad.GetValueOrDefault(lecturerId) + (g.SupervisorLecturerId==lecturerId?0:1) > lecturer.MaxThesisQuota) reason = "giảng viên đã đủ hạn mức hướng dẫn";
                else
                {
                    match = new(g.GroupId, g.GroupName, gpa, count, "Matched", "Dự kiến chốt; phân công phản biện sau.",
                        wish.RegistrationId, topic.TopicId, topic.Title, wish.PriorityOrder, lecturerId, lecturer.LecturerNavigation.FullName);
                    topicLoad[topic.TopicId] = topicLoad.GetValueOrDefault(topic.TopicId) + 1;
                    if(g.SupervisorLecturerId!=lecturerId)supervisorLoad[lecturerId] = supervisorLoad.GetValueOrDefault(lecturerId) + 1;
                    break;
                }
                reasons.Add($"NV{wish.PriorityOrder}: {reason}");
            }
            rows.Add(match ?? Row("Unmatched", string.Join("; ", reasons)));
        }
        return new(roundId, round.RoundName, version, open && rows.Any(r => r.Outcome == "Matched"), block, rows);
    }
}

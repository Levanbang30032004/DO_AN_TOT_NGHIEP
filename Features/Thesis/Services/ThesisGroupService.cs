using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisGroupRules;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed class ThesisGroupService(DoAnDbContext db, TimeProvider clock, ThesisEligibilityPolicy policy)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
    private async Task<Student> StudentAsync(int userId)
    {
        var student = await db.Students.AsNoTracking().Include(s => s.Class).ThenInclude(c => c.Major)
            .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .SingleOrDefaultAsync(s => s.StudentId == userId && s.StudentNavigation.IsActive &&
                s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student));
        Require(student is not null, "Bạn cần tài khoản Student đang hoạt động để quản lý nhóm.", 403);
        return student!;
    }
    private static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ThesisGroupRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.", field: errors[0].MemberNames.FirstOrDefault());
    }
    private async Task<ThesisRound> RoundAsync(int roundId, Student student)
    {
        var round = await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == roundId && r.DepartmentId == student.Class.Major.DepartmentId);
        Require(round is not null, "Không tìm thấy đợt khóa luận trong khoa của bạn.", 404);
        return round!;
    }
    private async Task<ThesisGroup> GroupAsync(int id, Student student)
    {
        var group = await Query(db).SingleOrDefaultAsync(g => g.GroupId == id && g.ThesisRound.DepartmentId == student.Class.Major.DepartmentId);
        Require(group is not null, "Không tìm thấy nhóm trong phạm vi của bạn.", 404);
        return group!;
    }
    private async Task LockRoundAsync(int roundId)
    {
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={roundId}");
    }
    private async Task<int> WriteAsync(int roundId, int userId, Func<Student, Task<int>> change)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Take the update lock before reading memberships, including creates and invitation responses.
            await LockRoundAsync(roundId);
            var student = await StudentAsync(userId);
            var result = await change(student);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return result;
        }
        catch
        {
            // A failed transfer must not render tracked, rolled-back role changes on the error page.
            db.ChangeTracker.Clear();
            throw;
        }
    }
    private async Task<int> GroupRoundAsync(int id) => await db.ThesisGroups.AsNoTracking().Where(g => g.GroupId == id)
        .Select(g => g.ThesisRoundId).SingleOrDefaultAsync();
    private async Task<long> RevisionAsync(int id) => await db.AuditLogs.Where(l => l.EntityName == "ThesisGroup" && l.EntityId == Id(id))
        .MaxAsync(l => (long?)l.LogId) ?? 0;
    private static string Version(ThesisGroup g, long revision) => ManagementSupport.Version(new {
        g.GroupId, g.ThesisRoundId, g.GroupName, g.GroupType, g.Status, g.SupervisorLecturerId, g.ReviewerLecturerId,
        RoundStatus = g.ThesisRound.Status, g.ThesisRound.MaxGroupSize, g.ThesisRound.RegistrationStart, g.ThesisRound.RegistrationEnd,
        Members = g.ThesisGroupMembers.OrderBy(m => m.GroupMemberId).Select(m => new {
            m.GroupMemberId, m.StudentId, m.MemberRole, m.MemberStatus, m.JoinedAt, m.LeftAt,
            AccountActive = ActiveAccount(m)
        }).ToArray(), Revision = revision
    });
    private async Task CurrentAsync(ThesisGroup g, string? version) => Require(!string.IsNullOrEmpty(version) &&
        version == Version(g, await RevisionAsync(g.GroupId)), "Nhóm đã thay đổi. Hãy tải lại trang trước khi thao tác.", 409);
    private void Log(int userId, string action, ThesisGroup group) => db.AuditLogs.Add(new AuditLog {
        ActorUserId = userId, ActionType = action, EntityName = "ThesisGroup", EntityId = Id(group.GroupId), CreatedAt = Now
    });
    private static ThesisGroupMember OwnMember(ThesisGroup g, int userId, string status = "Active")
    {
        var member = g.ThesisGroupMembers.SingleOrDefault(m => m.StudentId == userId && m.MemberStatus == status);
        Require(member is not null, "Bạn không có quyền thực hiện thao tác với nhóm này.", 404);
        return member!;
    }
    private static ThesisGroupMember Leader(ThesisGroup g, int userId)
    {
        var member = OwnMember(g, userId);
        Ready(g);
        Require(member.MemberRole == "Leader", "Chỉ đại diện hiện tại được thực hiện thao tác này.", 403);
        return member;
    }
    private async Task<bool> HasCommitmentAsync(int id) => await db.ThesisRegistrations.AnyAsync(r => r.GroupId == id) ||
        await db.ThesisSubmissions.AnyAsync(s => s.GroupId == id);
    private async Task<bool> RosterEditableAsync(ThesisGroup group) => RegistrationOpen(group.ThesisRound, Now) &&
        group.Status == "Forming" && (group.SupervisorLecturerId is null || await IsInitialSupervisorAsync(group)) && group.ReviewerLecturerId is null && !await HasCommitmentAsync(group.GroupId);
    private async Task<bool> IsInitialSupervisorAsync(ThesisGroup group)
    {
        if(!db.Stage3Enabled)return false;
        var ids=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
        return ids.Length>0&&await db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==group.ThesisRoundId&&ids.Contains(e.StudentId)&&e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId==group.SupervisorLecturerId)==ids.Length;
    }
    private async Task EditableAsync(ThesisGroup group) => Require(await RosterEditableAsync(group),
        "Chỉ được thay đổi thành viên khi đợt đang nhận đăng ký và nhóm chưa đăng ký đề tài, được phân công hoặc bắt đầu làm.", 409);
    private static bool Transferable(ThesisGroup g) => g.ThesisRound.Status is "Open" or "InProgress" or "Defense" &&
        g.Status is "Forming" or "Registered" or "InProgress" or "DefenseAllowed";
    private async Task AvailableAsync(int roundId, int studentId) => Require(!await db.ThesisGroupMembers.AnyAsync(m =>
        m.ThesisRoundId == roundId && m.StudentId == studentId && m.MemberStatus == "Active"), "Sinh viên đã có nhóm trong đợt này.", 409);
    private async Task CompatibleSupervisorAsync(ThesisGroup group,int studentId)
    {
        if(!db.Stage3Enabled)return;
        var ids=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).Append(studentId).Distinct().ToArray();
        var official=await db.CourseEnrollments.Where(e=>e.ThesisRoundId==group.ThesisRoundId&&e.RegistrationStatus=="Enrolled"&&ids.Contains(e.StudentId)).Select(e=>e.SupervisorLecturerId).ToArrayAsync();
        Require(official.All(id=>id==null)||(official.Length==ids.Length&&official.All(id=>id!=null)&&official.Distinct().Count()==1),
            "Thành viên có GVHD khác nhau hoặc có người chưa được phân công. Chỉ lập nhóm cùng GVHD chính thức; không tự đổi giảng viên.",409);
    }

    public async Task<ThesisGroupPage> ListAsync(int userId, int? roundId, int page, ThesisGroupCreateForm? create = null)
    {
        var student = await StudentAsync(userId);
        var rounds = await db.ThesisRounds.AsNoTracking().Where(r => r.DepartmentId == student.Class.Major.DepartmentId)
            .OrderByDescending(r => r.Status == "Open").ThenByDescending(r => r.ThesisRoundId)
            .Select(r => new ThesisGroupRoundChoice(r.ThesisRoundId, r.RoundName, r.Status)).ToListAsync();
        roundId ??= rounds.FirstOrDefault()?.Id;
        if (roundId is null) return new(rounds, null, null, "", null, null, 0, false, null, [], 0, 1, create ?? new());
        var round = await RoundAsync(roundId.Value, student);
        var ownId = await db.ThesisGroupMembers.AsNoTracking().Where(m => m.ThesisRoundId == roundId && m.StudentId == userId && m.MemberStatus == "Active")
            .Select(m => (int?)m.GroupId).SingleOrDefaultAsync();
        var invites = Query(db).AsNoTracking().Where(g => g.ThesisRoundId == roundId &&
            g.ThesisGroupMembers.Any(m => m.StudentId == userId && m.MemberStatus == "Invited"));
        var total = await invites.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (total + 19) / 20));
        var rows = await invites.OrderByDescending(g => g.GroupId).Skip((page - 1) * 20).Take(20).ToListAsync();
        var result = new List<ThesisGroupInvitation>();
        foreach (var g in rows)
            result.Add(new(g.GroupId, g.GroupName, Version(g, await RevisionAsync(g.GroupId)), ownId is null &&
                g.GroupType == "Group" && g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active") < round.MaxGroupSize && await RosterEditableAsync(g)));
        return new(rounds, roundId, round.RoundName, policy.ForRound(roundId.Value).Label, round.RegistrationStart, round.RegistrationEnd,
            round.MaxGroupSize, ownId is null && RegistrationOpen(round, Now), ownId, result, total, page, create ?? new() { RoundId = roundId.Value });
    }

    public async Task<ThesisGroupDetails> DetailsAsync(int id, int userId)
    {
        var student = await StudentAsync(userId); var g = await GroupAsync(id, student); var own = OwnMember(g, userId);
        var editable = await RosterEditableAsync(g);
        return new(g.GroupId, g.ThesisRoundId, g.GroupName, g.ThesisRound.RoundName, g.GroupType, g.Status,
            Version(g, await RevisionAsync(id)), g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").OrderBy(m => m.MemberRole != "Leader").ThenBy(m => m.StudentId)
                .Select(m => new ThesisGroupMemberRow(m.StudentId, m.Student.StudentNavigation.FullName, m.MemberRole == "Leader", ActiveAccount(m))).ToArray(),
            userId, own.MemberRole == "Leader", editable, Transferable(g), editable && g.GroupType == "Group" &&
                g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active") < g.ThesisRound.MaxGroupSize,
            own.MemberRole == "Leader" ? g.ThesisGroupMembers.Where(m => m.MemberStatus == "Invited").OrderBy(m => m.GroupMemberId)
                .Select(m => m.Student.StudentNavigation.FullName).ToArray() : [], policy.ForRound(g.ThesisRoundId).Label);
    }

    public Task<int> CreateAsync(ThesisGroupCreateForm form, int userId) => WriteAsync(form.RoundId, userId, async student => {
        Validate(form); var round = await RoundAsync(form.RoundId, student);
        Require(RegistrationOpen(round, Now), "Đợt chưa mở hoặc đã hết thời gian lập nhóm.", 409);
        await AvailableAsync(round.ThesisRoundId, userId);
        var group = new ThesisGroup { ThesisRoundId = round.ThesisRoundId, GroupName = form.Name.Trim(), GroupType = form.GroupType, Status = "Forming", CreatedAt = Now };
        group.ThesisGroupMembers.Add(new ThesisGroupMember { ThesisRoundId = round.ThesisRoundId, StudentId = userId,
            MemberStatus = "Active", MemberRole = "Leader", JoinedAt = Now });
        db.ThesisGroups.Add(group); await db.SaveChangesAsync(); Log(userId, "Thesis.GroupCreated", group); return group.GroupId;
    });

    public async Task<int> InviteAsync(int id, ThesisGroupInviteForm form, int userId) => await WriteAsync(await GroupRoundAsync(id), userId, async student => {
        Validate(form); var g = await GroupAsync(id, student); Leader(g, userId); await CurrentAsync(g, form.Version); await EditableAsync(g);
        Require(g.GroupType == "Group", "Nhóm cá nhân không nhận thêm thành viên.", 409);
        Require(g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active") < g.ThesisRound.MaxGroupSize, "Nhóm đã đủ thành viên.", 409);
        var code = form.StudentCode.Trim();
        var invited = await db.Students.AsNoTracking().Where(s => s.StudentCode == code && s.StudentNavigation.IsActive &&
            s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) && s.Class.Major.DepartmentId == g.ThesisRound.DepartmentId)
            .Select(s => (int?)s.StudentId).SingleOrDefaultAsync();
        Require(invited is not null && invited != userId, "Không tìm thấy sinh viên khác có tài khoản Student hoạt động trong khoa. Hãy kiểm tra mã sinh viên.", field: nameof(form.StudentCode));
        await AvailableAsync(g.ThesisRoundId, invited!.Value);
        await CompatibleSupervisorAsync(g,invited.Value);
        var member = g.ThesisGroupMembers.SingleOrDefault(m => m.StudentId == invited);
        Require(member is null || member.MemberStatus == "Left", "Sinh viên đã là thành viên hoặc đã có lời mời trong nhóm này.", 409);
        if (member is null) { member = new ThesisGroupMember { GroupId = id, ThesisRoundId = g.ThesisRoundId, StudentId = invited.Value }; db.ThesisGroupMembers.Add(member); }
        member.MemberStatus = "Invited"; member.MemberRole = "Member"; member.JoinedAt = Now; member.LeftAt = null;
        NotificationWriter.Add(db, Now, [invited.Value], "Lời mời tham gia nhóm khóa luận", "Bạn nhận được lời mời tham gia nhóm khóa luận. Vui lòng xem và phản hồi lời mời.", $"/Student/ThesisGroups?roundId={g.ThesisRoundId}");
        Log(userId, "Thesis.MemberInvited", g); return id;
    });

    public async Task<int> RespondAsync(int id, ThesisGroupActionForm form, int userId, bool accept) => await WriteAsync(await GroupRoundAsync(id), userId, async student => {
        Validate(form); var g = await GroupAsync(id, student); var invited = OwnMember(g, userId, "Invited"); await CurrentAsync(g, form.Version);
        if (accept)
        {
            await EditableAsync(g); Ready(g); await AvailableAsync(g.ThesisRoundId, userId);
            await CompatibleSupervisorAsync(g,userId);
            Require(g.GroupType == "Group" && g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active") < g.ThesisRound.MaxGroupSize, "Nhóm đã đủ thành viên hoặc là nhóm cá nhân.", 409);
            invited.MemberStatus = "Active"; invited.JoinedAt = Now; invited.LeftAt = null;
        }
        else { invited.MemberStatus = "Left"; invited.LeftAt = Now; }
        NotificationWriter.Add(db, Now, g.ThesisGroupMembers.Where(m => m.MemberStatus == "Active" && m.StudentId != userId && m.MemberRole == "Leader").Select(m => m.StudentId),
            accept ? "Lời mời nhóm đã được chấp nhận" : "Lời mời nhóm đã bị từ chối", "Một sinh viên đã phản hồi lời mời tham gia nhóm. Vui lòng xem danh sách thành viên.", $"/Student/ThesisGroups/Details/{id}");
        Log(userId, accept ? "Thesis.InvitationAccepted" : "Thesis.InvitationDeclined", g); return g.ThesisRoundId;
    });

    private static ThesisGroupMember Successor(ThesisGroup group, int? successorId, int userId)
    {
        var successor = group.ThesisGroupMembers.SingleOrDefault(m => m.StudentId == successorId && m.StudentId != userId && m.MemberStatus == "Active" && ActiveAccount(m));
        Require(successor is not null, "Hãy chọn một thành viên khác đang hoạt động trong nhóm làm đại diện.", field: nameof(ThesisGroupActionForm.SuccessorStudentId));
        return successor!;
    }
    public async Task<int> LeaveAsync(int id, ThesisGroupActionForm form, int userId) => await WriteAsync(await GroupRoundAsync(id), userId, async student => {
        Validate(form); var g = await GroupAsync(id, student); var own = OwnMember(g, userId); await CurrentAsync(g, form.Version); await EditableAsync(g);
        Ready(g); var remaining = g.ThesisGroupMembers.Count(m => m.MemberStatus == "Active" && m.StudentId != userId);
        ThesisGroupMember? next = null;
        if (own.MemberRole == "Leader" && remaining > 0) next = Successor(g, form.SuccessorStudentId, userId);
        else Require(form.SuccessorStudentId is null, "Thao tác rời nhóm không được tự thay đại diện.");
        own.MemberStatus = "Left"; own.MemberRole = "Member"; own.LeftAt = Now;
        if (remaining == 0)
            foreach (var invitation in g.ThesisGroupMembers.Where(m => m.MemberStatus == "Invited")) { invitation.MemberStatus = "Left"; invitation.LeftAt = Now; }
        // Release the filtered unique Leader index before assigning the successor, within the same transaction.
        await db.SaveChangesAsync();
        if (next is not null) next.MemberRole = "Leader";
        if (remaining > 0) Ready(g);
        Log(userId, "Thesis.MemberLeft", g); return g.ThesisRoundId;
    });

    public async Task<int> TransferAsync(int id, ThesisGroupActionForm form, int userId) => await WriteAsync(await GroupRoundAsync(id), userId, async student => {
        Validate(form); var g = await GroupAsync(id, student); var leader = Leader(g, userId); await CurrentAsync(g, form.Version);
        Require(Transferable(g), "Không thể chuyển đại diện khi đợt hoặc nhóm đã kết thúc.", 409);
        var next = Successor(g, form.SuccessorStudentId, userId);
        leader.MemberRole = "Member"; await db.SaveChangesAsync(); next.MemberRole = "Leader"; Ready(g);
        Log(userId, "Thesis.RepresentativeChanged", g); return id;
    });

    // Shared permission guard for the future submission flow; this does not create a submission endpoint.
    public async Task RequireRepresentativeAsync(int id, int userId)
    {
        var student = await StudentAsync(userId); var group = await GroupAsync(id, student); Leader(group, userId);
    }
}

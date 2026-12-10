using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data.Common;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class ThesisReportService(DoAnDbContext db, TimeProvider clock, PrivateThesisFiles files)
{
    private async Task<bool> OfficialAsync(ThesisGroup g){
        if(!db.Stage3Enabled)return true;
        var members=g.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
        return members.Length>0&&g.SupervisorLecturerId!=null&&await db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==g.ThesisRoundId&&members.Contains(e.StudentId)&&e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId==g.SupervisorLecturerId)==members.Length;
    }
    private static bool Working(ThesisGroup g) => g.ThesisRound.Status is "InProgress" or "Defense" &&
        g.Status is "Registered" or "InProgress" or "DefenseAllowed" && g.SupervisorLecturerId is not null && g.ThesisRegistrations.Count(r => r.Status == "Approved") == 1;
    private static async Task<string> PageVersionAsync(DoAnDbContext db, ThesisGroup g) => ManagementSupport.Version(new {
        Group = await GroupVersionAsync(db, g), Milestones = await ThesisMilestoneService.VersionAsync(db, g.ThesisRound),
        Reports = await db.ThesisSubmissions.AsNoTracking().Where(s => s.GroupId == g.GroupId).OrderBy(s => s.SubmissionId)
            .Select(s => new { s.SubmissionId, s.MilestoneId, s.VersionNumber, s.Status, Feedback = s.SubmissionFeedbacks.Max(f => (int?)f.FeedbackId) }).ToArrayAsync()
    });
    private static string FeedbackVersion(ThesisSubmission submission, string pageVersion) => ManagementSupport.Version(new {
        Page = pageVersion, submission.SubmissionId, submission.Status, submission.VersionNumber,
        Feedback = submission.SubmissionFeedbacks.OrderBy(f => f.FeedbackId).Select(f => f.FeedbackId).ToArray()
    });
    public async Task<ThesisReportPage> DetailsAsync(int id, ThesisActor actor, int page = 1)
    {
        var g = await GroupAsync(db, id, actor); var token = await PageVersionAsync(db, g);
        var milestones = await ThesisMilestoneService.RowsAsync(db, g.ThesisRound);
        var query = db.ThesisSubmissions.AsNoTracking().Where(s => s.GroupId == id);
        var count = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (count + 19) / 20));
        var latest = await query.GroupBy(s => s.MilestoneId).Select(g => new { Milestone = g.Key, Version = g.Max(s => s.VersionNumber) }).ToDictionaryAsync(x => x.Milestone, x => x.Version);
        var submissions = await query.Include(s => s.ThesisMilestone).Include(s => s.SubmissionFeedbacks).ThenInclude(f => f.AuthorUser)
            .OrderByDescending(s => s.SubmittedAt).ThenByDescending(s => s.SubmissionId).Skip((page - 1) * 20).Take(20).ToListAsync();
        var rows = new List<ThesisReportRow>();
        foreach (var s in submissions)
        {
            var content = await files.ReadContentAsync(s.ReportFileUrl, s.GroupId, s.MilestoneId, s.VersionNumber, s.SubmittedByStudentId);
            rows.Add(new(s.SubmissionId, s.MilestoneId, s.ThesisMilestone.MilestoneName, s.VersionNumber, s.Status, s.SubmittedAt,
                s.SubmittedAt > s.ThesisMilestone.DueDate, s.SourceCodeUrl is not null, s.ChangeLogNote, content?.WorkCompleted, content?.Difficulties, content?.NextPlan,
                FeedbackVersion(s, token), latest[s.MilestoneId] == s.VersionNumber, s.SubmissionFeedbacks.OrderBy(f => f.FeedbackId).Select(f => new ThesisFeedbackRow(f.AuthorUser.FullName, f.FeedbackContent, f.RequireRevision, f.CreatedAt)).ToArray()));
        }
        var approved=await query.Where(s=>s.Status=="Approved"&&!query.Any(n=>n.MilestoneId==s.MilestoneId&&n.VersionNumber>s.VersionNumber)).Select(s=>s.MilestoneId).ToArrayAsync();
        var available=milestones.Where(m=>!approved.Contains(m.Id)).Select(m=>m.Id).ToArray();
        return new(ThesisRegistrationService.Row(g), token, available.Length>0 && Working(g) && await OfficialAsync(g) && actor.Role == AppRoles.Student &&
            g.ThesisGroupMembers.Any(m => m.StudentId == actor.UserId && m.MemberStatus == "Active" && m.MemberRole == "Leader"),
            Working(g) && actor.Role == AppRoles.Lecturer && g.SupervisorLecturerId==actor.UserId, milestones, rows, page, count){SubmittableMilestoneIds=available};
    }
    public async Task<int> SubmitAsync(int id, ThesisReportForm form, ThesisActor actor)
    {
        string? ownedKey = null;
        try
        {
            return await WriteAsync(db, await RoundIdAsync(db, id), actor, [AppRoles.Student], async () => {
                Validate(form); var g = await GroupAsync(db, id, actor); Representative(g, actor); Current(await PageVersionAsync(db, g), form.Version);
                Require(Working(g), "Chỉ nộp khi nhóm có đề tài/phân công và đợt đang thực hiện hoặc bảo vệ.", 409);
                Require(await OfficialAsync(g),"Cần enrollment và GVHD chính thức GV-02/GV-03 cho toàn bộ thành viên; không dùng phân công trình diễn.",409);
                var milestones = await db.ThesisMilestones.Where(m => m.ThesisRoundId == g.ThesisRoundId).OrderBy(m => m.OrderIndex).ThenBy(m => m.MilestoneId).ToArrayAsync();
                var milestone = milestones.SingleOrDefault(m => m.MilestoneId == form.MilestoneId);
                Require(milestone is not null, "Mốc không thuộc đợt khóa luận của nhóm.");
                var last = await db.ThesisSubmissions.Where(s => s.GroupId == id && s.MilestoneId == form.MilestoneId).OrderByDescending(s => s.VersionNumber).FirstOrDefaultAsync();
                Require(last?.Status != "Approved", "Phiên bản hiện hành đã được duyệt; chỉ nộp lại khi giảng viên yêu cầu sửa.", 409);
                Require(last is null || last.VersionNumber < int.MaxValue, "Không thể cấp thêm phiên bản.", 409);
                var version = (last?.VersionNumber ?? 0) + 1; var now = clock.GetUtcNow().UtcDateTime;
                var bundle = await files.SaveAsync(form, id, form.MilestoneId, version, actor.UserId, now, milestone!.MilestoneId == milestones.Last().MilestoneId);
                ownedKey = bundle.ReportKey;
                db.ThesisSubmissions.Add(new ThesisSubmission { ThesisRoundId = g.ThesisRoundId, GroupId = id, MilestoneId = form.MilestoneId,
                    SubmittedByStudentId = actor.UserId, VersionNumber = version, ReportFileUrl = bundle.ReportKey, SourceCodeUrl = bundle.SourceKey,
                    ChangeLogNote = ManagementSupport.Clean(form.ChangeLogNote), SubmittedAt = now, Status = "Submitted" });
                NotificationWriter.Add(db,now,await new NotificationRecipientResolver(db).GroupLecturersAsync(id),"Có báo cáo khóa luận cần phản hồi","Nhóm được phân công đã nộp một phiên bản báo cáo mới. Vui lòng xem đúng phiên bản hiện hành.","/Lecturer/Thesis/Reports/"+id);
                Log(db, clock, actor, "Thesis.ReportSubmitted", "ThesisGroup", id, $"Milestone={form.MilestoneId}; Version={version}"); return id;
            });
        }
        catch
        {
            if (ownedKey is not null)
            {
                // A failed/uncertain commit must never remove files referenced by a committed row.
                try { if (!await db.ThesisSubmissions.AsNoTracking().AnyAsync(s => s.ReportFileUrl == ownedKey)) files.DeleteOwned(ownedKey); }
                catch (Exception cleanup) when (cleanup is DbException or IOException) { /* Retain an unreferenced bundle if cleanup cannot safely establish ownership. */ }
            }
            throw;
        }
    }
    public async Task<int> FeedbackAsync(int groupId, int submissionId, ThesisFeedbackForm form, ThesisActor actor) =>
        await WriteAsync(db, await RoundIdAsync(db, groupId), actor, [AppRoles.Lecturer], async () => {
            Validate(form); Require(form.Decision is "Approved" or "NeedsRevision", "Quyết định phản hồi không hợp lệ.");
            var g = await GroupAsync(db, groupId, actor); Require(Working(g), "Không phản hồi khi nhóm/đợt chưa thực hiện hoặc đã kết thúc.", 409);
            Require(!db.Stage3Enabled||g.SupervisorLecturerId==actor.UserId,"Chỉ GVHD của nhóm được duyệt hoặc yêu cầu chỉnh sửa báo cáo tiến độ.",403);
            var s = await db.ThesisSubmissions.Include(s => s.SubmissionFeedbacks).SingleOrDefaultAsync(s => s.GroupId == groupId && s.SubmissionId == submissionId);
            Require(s is not null, "Không tìm thấy bài nộp trong nhóm được phân công.", 404);
            Current(FeedbackVersion(s!, await PageVersionAsync(db, g)), form.Version);
            Require(!await db.ThesisSubmissions.AnyAsync(newer => newer.GroupId == groupId && newer.MilestoneId == s!.MilestoneId && newer.VersionNumber > s.VersionNumber),
                "Chỉ phản hồi/xác nhận phiên bản hiện hành của mốc. Hãy mở bản mới nhất.", 409);
            s!.Status = form.Decision;
            NotificationWriter.Add(db, clock.GetUtcNow().UtcDateTime, await new NotificationRecipientResolver(db).GroupStudentsAsync(groupId),
                "Báo cáo khóa luận có phản hồi", "Giảng viên đã phản hồi báo cáo của nhóm. Vui lòng xem đúng phiên bản được phản hồi.", $"/Student/Thesis/Reports/{groupId}");
            db.SubmissionFeedbacks.Add(new SubmissionFeedback { ThesisSubmissionId = submissionId, AuthorUserId = actor.UserId,
                FeedbackContent = form.Content.Trim(), RequireRevision = form.Decision == "NeedsRevision", CreatedAt = clock.GetUtcNow().UtcDateTime });
            Log(db, clock, actor, "Thesis.ReportFeedback", "ThesisGroup", groupId, $"Submission={submissionId}; Decision={form.Decision}"); return groupId;
        });
    public async Task<(FileStream Stream, string ContentType, string Name)> DownloadAsync(int submissionId, bool source, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        var s = await db.ThesisSubmissions.AsNoTracking().Where(s => s.SubmissionId == submissionId && Scoped(db, actor).Any(g => g.GroupId == s.GroupId)).SingleOrDefaultAsync();
        Require(s is not null, "Không tìm thấy tệp trong phạm vi được phép.", 404);
        Require(!source || s!.SourceCodeUrl == s.ReportFileUrl.Replace("report.pdf", "source.zip", StringComparison.Ordinal), "Bài nộp không có mã nguồn hợp lệ.", 404);
        var content = await files.ReadContentAsync(s!.ReportFileUrl, s.GroupId, s.MilestoneId, s.VersionNumber, s.SubmittedByStudentId);
        Require(content is not null, "Không tìm thấy nội dung phiên bản trong kho tệp. Cần đối chiếu bản sao lưu.", 404);
        var stream = await files.OpenAsync(s.ReportFileUrl, source, content!); Require(stream is not null, "Không tìm thấy tệp.", 404);
        return (stream!, source ? "application/zip" : "application/pdf", $"thesis-{s.GroupId}-{s.MilestoneId}-v{s.VersionNumber}." + (source ? "zip" : "pdf"));
    }
}

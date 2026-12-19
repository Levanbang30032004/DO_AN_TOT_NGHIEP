using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed partial class InternshipPlacementService(DoAnDbContext db, TimeProvider clock, PrivateInternshipFiles files, ICourseEnrollmentSource? enrollments = null)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private IQueryable<InternshipPlacement> Scoped(InternshipActor actor)
    {
        var query = db.InternshipPlacements.AsQueryable();
        return actor.Role switch {
            AppRoles.Admin => query,
            AppRoles.Student => query.Where(p => p.StudentId == actor.UserId),
            AppRoles.Employer => query.Where(p => p.Company!.CompanyNavigation.UserId == actor.UserId &&
                (p.Status == "Active" || p.Status == "Completed") && (p.PlacementSource != "School" || p.EmployerDecision == "Accepted")),
            AppRoles.Lecturer => query.Where(p => p.SupervisorLecturerId == actor.UserId),
            _ => query.Where(p => false)
        };
    }
    private static InternshipPlacementRow Row(InternshipPlacement p) => new(p.PlacementId, p.Student.StudentNavigation.FullName,
        p.Student.StudentCode, p.Company?.CompanyName ?? p.ExternalCompanyName ?? "Chưa có doanh nghiệp", p.InternshipRound.RoundName,
        p.SupervisorLecturer?.LecturerNavigation.FullName, p.Status, InternshipSupport.Version(p));
    private IQueryable<InternshipPlacement> Names(IQueryable<InternshipPlacement> query) => query.Include(p => p.Student).ThenInclude(s => s.StudentNavigation)
        .Include(p => p.Company).ThenInclude(c=>c!.CompanyNavigation).Include(p => p.InternshipRound).Include(p => p.SupervisorLecturer).ThenInclude(l => l!.LecturerNavigation);
    public async Task<InternshipPage<InternshipPlacementRow>> ListAsync(InternshipActor actor, string? search, int? roundId, int page)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.All);
        search = InternshipSupport.Search(search);
        var query = Scoped(actor).AsNoTracking();
        if (search is not null) query = query.Where(p => p.Student.StudentCode.Contains(search) || p.Student.StudentNavigation.FullName.Contains(search) || p.InternshipRound.RoundName.Contains(search));
        if (roundId.HasValue) query = query.Where(p => p.InternshipRoundId == roundId.Value);
        var total = await query.CountAsync(); page = InternshipSupport.Page(page, total);
        var rows = await Names(query).OrderByDescending(p => p.PlacementId).Skip((page - 1) * 20).Take(20).ToListAsync();
        return new(rows.Select(Row).ToArray(), total, page, search, roundId);
    }
    private async Task<InternshipPlacement> FindAsync(int id, InternshipActor actor, bool tracked = false)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.All);
        var query = Names(Scoped(actor));
        var p = await (tracked ? query : query.AsNoTracking()).SingleOrDefaultAsync(p => p.PlacementId == id);
        InternshipSupport.Require(p is not null, "Không tìm thấy phân công trong phạm vi được phép.", 404);
        return p!;
    }
    public async Task<InternshipPlacementDetails> DetailsAsync(int id, InternshipActor actor)
    {
        var p = await FindAsync(id, actor);
        var diaries = await db.InternshipDiaries.AsNoTracking().Where(d => d.PlacementId == id).OrderBy(d => d.WeekNumber).ToListAsync();
        var selfFound = db.SelfFoundTrialEnabled && p.CompanyId == null
            ? await db.SelfFoundInternshipRequests.AsNoTracking().Where(r => r.PlacementId == id && r.Status == "Approved")
                .Select(r => new { r.Id, r.Position }).SingleOrDefaultAsync() : null;
        var diaryReceipts = selfFound == null ? [] : await db.SelfFoundInternshipEvents.AsNoTracking()
            .Where(e => e.RequestId == selfFound.Id && e.Kind == "DiaryVerified").Select(e => e.Snapshot).ToArrayAsync();
        var verified = diaries.Where(d => diaryReceipts.Contains(System.Text.Json.JsonSerializer.Serialize(
            new SelfFoundInternshipService.DiaryVerification(d.DiaryId, InternshipSupport.Version(d))))).Select(d => d.DiaryId).ToHashSet();
        var reports = await db.InternshipReports.AsNoTracking().Where(r => r.PlacementId == id).Include(r => r.SubmissionFeedbacks)
            .ThenInclude(f => f.AuthorUser).OrderByDescending(r => r.SubmittedAt).ThenByDescending(r => r.ReportId).ToListAsync();
        var lecturers = actor.Role != AppRoles.Admin ? [] : await db.Lecturers.AsNoTracking().Where(l => l.DepartmentId == p.InternshipRound.DepartmentId &&
            l.LecturerNavigation.IsActive && l.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer))
            .OrderBy(l => l.LecturerNavigation.FullName).Select(l => new InternshipChoice(l.LecturerId, l.LecturerNavigation.FullName + " — hạn mức " + l.MaxInternshipQuota)).ToListAsync();
        var today=InternshipCalendar.Today(clock);var formal=true;string? submissionHint=null;
        try{await OfficialAsync(p);}catch(InternshipRuleException error){formal=false;submissionHint=error.Message;}
        var reviewing=p.Status=="Active"&&p.InternshipRound.Status is "Open" or "InProgress"&&today>=p.InternshipRound.InternshipStart&&InternshipCalendar.Accepted(p.Status,p.PlacementSource,p.EmployerDecision);
        var submitting=formal&&reviewing&&today<=p.InternshipRound.InternshipEnd;
        var next=InternshipCalendar.Weeks(p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd).FirstOrDefault(w=>w.Start<=today&&!diaries.Any(d=>d.WeekNumber==w.Number));
        submissionHint??=today<p.InternshipRound.InternshipStart?"Chưa đến ngày bắt đầu thực tập; có thể xem kế hoạch, chưa mở nộp bài.":today>p.InternshipRound.InternshipEnd?"Đã hết thời gian nộp mới; chỉ bổ sung theo yêu cầu sửa hợp lệ khi đợt còn hoạt động.":!reviewing?"Phân công chưa được tiếp nhận hợp lệ hoặc đợt/phân công đã dừng, đóng.":null;
        return new(Row(p), p.InternshipRound.InternshipStart, p.InternshipRound.InternshipEnd,
            diaries.Select(d => new InternshipDiaryRow(d.DiaryId, d.WeekNumber, d.StartDate, d.EndDate, d.TasksPerformed, d.ResultsAchieved,
                d.Difficulties, d.IsConfirmedByEnterprise, d.EnterpriseComment, d.LecturerFeedback, InternshipSupport.Version(d)){EnterpriseRevision=d.EnterpriseRevisionRequired,LecturerRevision=d.LecturerRevisionRequired,HasEvidence=d.EvidenceFileUrl!=null}).ToArray(),
            reports.Select(r => new InternshipReportRow(r.ReportId, r.ReportType, r.VersionNumber, r.Status, r.StudentNote, r.SubmittedAt,
                InternshipSupport.Version(r), r.SubmissionFeedbacks.OrderBy(f => f.FeedbackId).Select(f =>
                    new InternshipFeedbackRow(f.AuthorUser.FullName, f.FeedbackContent, f.RequireRevision, f.CreatedAt)).ToArray())).ToArray(), lecturers, p.InternshipRound.Status){CanSubmit=submitting,CanReview=reviewing,CanRevise=formal&&reviewing,SubmissionHint=submissionHint,NextDiaryWeek=submitting?next?.Number:null,CanSubmitReports=submitting&&new[]{"Outline","Midterm","Final"}.Any(t=>reports.Where(r=>r.ReportType==t).MaxBy(r=>r.VersionNumber)?.Status!="Approved"),
            SelfFoundRequestId=selfFound?.Id, ExternalAddress=p.ExternalCompanyAddress, ExternalPosition=selfFound?.Position,
            ExternalMentor=p.EnterpriseSupervisorName, VerifiedExternalDiaries=verified};
    }
    public Task<int> AssignAsync(int id, InternshipAssignForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Admin], async () =>
    {
        InternshipSupport.Validate(form);
        var p = await FindAsync(id, actor, true);
        InternshipSupport.Current(InternshipSupport.Version(p), form.Version);
        InternshipSupport.Require(p.Status == "Active" && InternshipSupport.Working(p.InternshipRound, Now), "Chỉ phân công khi đợt và phân công còn hoạt động.");
        var lecturer = await db.Lecturers.SingleOrDefaultAsync(l => l.LecturerId == form.LecturerId && l.DepartmentId == p.InternshipRound.DepartmentId);
        InternshipSupport.Require(lecturer is not null, "Giảng viên phải thuộc khoa của đợt.");
        await InternshipSupport.AuthorizeAsync(db, new(form.LecturerId, AppRoles.Lecturer), AppRoles.Lecturer);
        var assigned = await db.InternshipPlacements.CountAsync(x => x.PlacementId != id && x.InternshipRoundId == p.InternshipRoundId &&
            x.SupervisorLecturerId == form.LecturerId && (x.Status == "Active" || x.Status == "PendingApproval"));
        InternshipSupport.Require(assigned < lecturer!.MaxInternshipQuota, "Giảng viên đã đủ hạn mức của đợt.", 409);
        var previous = p.SupervisorLecturerId;
        if(db.Stage3Enabled){var official=await db.CourseEnrollments.Where(e=>e.StudentId==p.StudentId&&e.InternshipRoundId==p.InternshipRoundId).Select(e=>e.SupervisorLecturerId).SingleOrDefaultAsync();
            InternshipSupport.Require(official==null||official==form.LecturerId,"Giảng viên phải khớp phân công học phần chính thức; điều chỉnh tại GV-03.",409);}
        p.SupervisorLecturerId = form.LecturerId;
        if(previous!=form.LecturerId) {
            NotificationWriter.Add(db,Now,[p.StudentId],"Phân công hướng dẫn thực tập thay đổi","Nhà trường đã cập nhật giảng viên hướng dẫn thực tập của bạn.","/Student/Internships/Placement/"+id);
            await NotificationEvents.PlacementWorkAsync(db,p,Now,"Phân công thực tập được cập nhật","Có phân công thực tập được cập nhật cần bạn theo dõi.");
            if(previous is int old) NotificationWriter.Add(db,Now,await new NotificationRecipientResolver(db).ForRoleAsync([old],AppRoles.Lecturer),"Phân công thực tập được điều chỉnh","Một phân công trước đây đã được điều chỉnh. Danh sách hiện tại phản ánh phạm vi được phép truy cập.","/Lecturer/Internships");
            ManagementSupport.Log(db, actor.UserId, "Internship.LecturerAssigned", "InternshipPlacement", id, form.LecturerId.ToString());
        }
        return id;
    });
    private void AllowSubmission(InternshipPlacement p)
    {
        var today = DateOnly.FromDateTime(InternshipSupport.Local(Now));
        InternshipSupport.Require(p.Status == "Active" && InternshipSupport.Working(p.InternshipRound, Now) && today >= p.InternshipRound.InternshipStart,
            "Ngoài thời gian thực tập hoặc phân công đã dừng/đóng.");
    }
    public Task<int> AddDiaryAsync(int id, InternshipDiaryForm form, InternshipActor actor) => SaveDiaryAsync(id,0,form,actor);
    public Task<int> ReviewDiaryAsync(int id, InternshipDiaryReviewForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Employer, AppRoles.Lecturer], async () =>
    {
        InternshipSupport.Validate(form);
        var diary = await db.InternshipDiaries.SingleOrDefaultAsync(d => d.DiaryId == id);
        InternshipSupport.Require(diary is not null, "Không tìm thấy nhật ký.", 404);
        var p = await FindAsync(diary!.PlacementId, actor, true); AllowReview(p);
        InternshipSupport.Current(InternshipSupport.Version(diary), form.Version);
        InternshipSupport.Require(!form.RequireRevision||!form.Confirm,"Không thể vừa xác nhận vừa yêu cầu sửa.");
        var revisionChanged=db.Stage3Enabled&&(actor.Role==AppRoles.Employer?diary.EnterpriseRevisionRequired!=form.RequireRevision:diary.LecturerRevisionRequired!=form.RequireRevision);
        if(db.Stage3Enabled){
            if(actor.Role==AppRoles.Employer)diary.EnterpriseRevisionRequired=form.RequireRevision;
            else diary.LecturerRevisionRequired=form.RequireRevision;
        }
        var changed = actor.Role==AppRoles.Employer ? diary.EnterpriseComment!=form.Note.Trim() || diary.IsConfirmedByEnterprise!=form.Confirm : diary.LecturerFeedback!=form.Note.Trim();
        if (actor.Role == AppRoles.Employer) { diary.EnterpriseComment = form.Note.Trim(); diary.IsConfirmedByEnterprise = form.Confirm; }
        else diary.LecturerFeedback = form.Note.Trim();
        if(changed||revisionChanged){
            NotificationWriter.Add(db,Now,[p.StudentId],"Nhật ký thực tập có phản hồi","Giảng viên hoặc doanh nghiệp đã nhận xét/xác nhận nhật ký của bạn.","/Student/Internships/Placement/"+p.PlacementId);
            ManagementSupport.Log(db, actor.UserId, "Internship.DiaryReviewed", "InternshipDiary", id,System.Text.Json.JsonSerializer.Serialize(new{Role=actor.Role,form.Note,form.Confirm,form.RequireRevision}));
        }
        return diary.PlacementId;
    });
    public async Task<int> SubmitReportAsync(int id, InternshipReportForm form, InternshipActor actor)
    {
        string? key = null;
        try
        {
            return await InternshipSupport.WriteAsync(db, actor, [AppRoles.Student], async () =>
            {
                InternshipSupport.Validate(form);
                InternshipSupport.Require(form.Type is "Outline" or "Midterm" or "Final", "Loại báo cáo không hợp lệ.");
                var p = await FindAsync(id, actor, true);
                var last=await db.InternshipReports.Where(r=>r.PlacementId==id&&r.ReportType==form.Type).OrderByDescending(r=>r.VersionNumber).FirstOrDefaultAsync();
                InternshipSupport.Require(last?.Status!="Approved","Báo cáo đã duyệt; chỉ nộp phiên bản mới sau yêu cầu sửa của giảng viên.",409);
                if(last?.Status=="RevisionRequired")AllowReview(p);else AllowSubmission(p);
                await OfficialAsync(p);
                key = await files.SaveAsync(form.File!, "reports", 10 * 1024 * 1024);
                var version = (await db.InternshipReports.Where(r => r.PlacementId == id && r.ReportType == form.Type).MaxAsync(r => (int?)r.VersionNumber) ?? 0) + 1;
                var report = new InternshipReport { PlacementId = id, ReportType = form.Type, VersionNumber = version, FileUrl = key,
                    StudentNote = ManagementSupport.Clean(form.Note), SubmittedAt = Now, Status = "Submitted" };
                db.InternshipReports.Add(report); await db.SaveChangesAsync();
                await NotificationEvents.PlacementWorkAsync(db,p,Now,"Có báo cáo thực tập cần xem","Sinh viên đã nộp một phiên bản báo cáo thực tập. Vui lòng xem và phản hồi.");
                ManagementSupport.Log(db, actor.UserId, "Internship.ReportSubmitted", "InternshipReport", report.ReportId);
                return report.ReportId;
            });
        }
        catch { if (key is not null){try{if(!await db.InternshipReports.AsNoTracking().AnyAsync(r=>r.FileUrl==key))files.DeleteOwned(key);}catch(System.Data.Common.DbException){}} throw; }
    }
    public Task<int> ReviewReportAsync(int id, InternshipReportReviewForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Employer, AppRoles.Lecturer], async () =>
    {
        InternshipSupport.Validate(form);
        var report = await db.InternshipReports.Include(r => r.SubmissionFeedbacks).SingleOrDefaultAsync(r => r.ReportId == id);
        InternshipSupport.Require(report is not null, "Không tìm thấy báo cáo.", 404);
        var p = await FindAsync(report!.PlacementId, actor, true); AllowReview(p);
        InternshipSupport.Current(InternshipSupport.Version(report), form.Version);
        InternshipSupport.Require(!await db.InternshipReports.AnyAsync(r=>r.PlacementId==report.PlacementId&&r.ReportType==report.ReportType&&r.VersionNumber>report.VersionNumber),"Chỉ phản hồi phiên bản hiện hành; mở bản mới nhất.",409);
        InternshipSupport.Require(report.Status!="Approved"||(actor.Role==AppRoles.Lecturer&&form.RequireRevision),"Phiên bản đã duyệt; giảng viên chỉ mở lại khi có yêu cầu chỉnh sửa.",409);
        db.SubmissionFeedbacks.Add(new SubmissionFeedback { AuthorUserId = actor.UserId, InternshipReportId = id,
            FeedbackContent = form.Note.Trim(), RequireRevision = form.RequireRevision, CreatedAt = Now });
        if (form.RequireRevision) report.Status = "RevisionRequired";
        else if (actor.Role == AppRoles.Lecturer) report.Status = "Approved";
        NotificationWriter.Add(db, Now, await new NotificationRecipientResolver(db).ForRoleAsync([p.StudentId],AppRoles.Student), "Báo cáo thực tập có phản hồi", "Báo cáo thực tập của bạn đã có phản hồi mới. Vui lòng xem chi tiết hồ sơ.", $"/Student/Internships/Placement/{p.PlacementId}");
        ManagementSupport.Log(db, actor.UserId, "Internship.ReportReviewed", "InternshipReport", id, actor.Role);
        return report.PlacementId;
    });
    public async Task<string> DownloadKeyAsync(string kind, int id, int userId, IReadOnlyCollection<string> claimedRoles)
    {
        foreach (var role in AppRoles.All.Where(claimedRoles.Contains))
        {
            var actor = new InternshipActor(userId, role);
            try { await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.All); }
            catch (InternshipRuleException e) when (e.Status == 403) { continue; }
            if (kind == "cv")
            {
                var a = await db.InternshipApplications.AsNoTracking().Include(a => a.Position).ThenInclude(p => p.Company).ThenInclude(c => c.CompanyNavigation).Include(a => a.InternshipPlacement)
                    .SingleOrDefaultAsync(a => a.ApplicationId == id);
                if (a is not null && (role == AppRoles.Admin || (role == AppRoles.Student && a.StudentId == userId) ||
                    (role == AppRoles.Employer && a.Position.Company.CompanyNavigation.UserId == userId) ||
                    (role == AppRoles.Lecturer && a.InternshipPlacement?.SupervisorLecturerId == userId))) return a.CvFileUrl;
            }
            else if (kind == "report")
            {
                var r = await db.InternshipReports.AsNoTracking().Include(r => r.Placement).ThenInclude(p => p.Company).ThenInclude(c => c!.CompanyNavigation).SingleOrDefaultAsync(r => r.ReportId == id);
                if (r is not null && InternshipSupport.CanRead(r.Placement, actor)) return r.FileUrl;
            }
        }
        throw new InternshipRuleException("Không tìm thấy tệp trong phạm vi được phép.", 404);
    }
}

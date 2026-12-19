using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Globalization;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class AdminReportingService(DoAnDbContext db, TimeProvider clock)
{
    private Task Authorize(int userId) => GradingRules.AuthorizeAsync(db, new(userId, AppRoles.Admin), AppRoles.Admin);
    private async Task Validate(ReportFilter f)
    {
        GradingRules.Require(ReportText.Kinds.Contains(f.Kind) && f.Module is "All" or "Internship" or "Thesis", "Loại báo cáo hoặc học phần không hợp lệ.");
        GradingRules.Require(f.DepartmentId is null or > 0 && f.InternshipRoundId is null or > 0 && f.ThesisRoundId is null or > 0, "Mã bộ lọc phải là số nguyên dương.");
        f.Status = ManagementSupport.Clean(f.Status);
        GradingRules.Require(f.Status is null || ReportText.Statuses(f.Kind).Contains(f.Status), "Trạng thái không phù hợp với loại báo cáo.");
        GradingRules.Require(f.DepartmentId is null || await db.Departments.AnyAsync(d => d.DepartmentId == f.DepartmentId), "Không tìm thấy khoa.");
        GradingRules.Require(f.MajorId is null or >0 && f.CompanyId is null or >0,"Mã ngành/doanh nghiệp phải là số nguyên dương.");
        if(f.MajorId is int majorId) {
            var department=await db.Majors.Where(m=>m.MajorId==majorId).Select(m=>(int?)m.DepartmentId).SingleOrDefaultAsync();
            GradingRules.Require(department!=null && (f.DepartmentId==null || f.DepartmentId==department),"Ngành không thuộc khoa đã chọn hoặc không tồn tại.");
            f.DepartmentId??=department;
        }
        if(f.CompanyId is not null) {
            GradingRules.Require(await db.Companies.AnyAsync(c=>c.CompanyId==f.CompanyId),"Không tìm thấy doanh nghiệp.");
            GradingRules.Require(f.Kind is "Placements" or "Evaluations" && f.Module!="Thesis","Doanh nghiệp chỉ áp dụng cho báo cáo thực tập.");
            if(f.Kind=="Evaluations") f.Module="Internship";
        }
        GradingRules.Require(f.InternshipRoundId is null || await db.InternshipRounds.AnyAsync(r => r.InternshipRoundId == f.InternshipRoundId && (f.DepartmentId == null || r.DepartmentId == f.DepartmentId)), "Đợt thực tập không thuộc khoa đã chọn hoặc không tồn tại.");
        GradingRules.Require(f.ThesisRoundId is null || await db.ThesisRounds.AnyAsync(r => r.ThesisRoundId == f.ThesisRoundId && (f.DepartmentId == null || r.DepartmentId == f.DepartmentId)), "Đợt khóa luận không thuộc khoa đã chọn hoặc không tồn tại.");
    }
    private IQueryable<InternshipPlacement> Placements(ReportFilter f) => db.InternshipPlacements.AsNoTracking().Where(p =>
        (f.DepartmentId == null || p.InternshipRound.DepartmentId == f.DepartmentId) && (f.InternshipRoundId == null || p.InternshipRoundId == f.InternshipRoundId) &&
        (f.MajorId==null || p.Student.Class.MajorId==f.MajorId) && (f.CompanyId==null || p.CompanyId==f.CompanyId));
    private IQueryable<ThesisGroup> Groups(ReportFilter f) => db.ThesisGroups.AsNoTracking().Where(g =>
        f.CompanyId==null && (f.DepartmentId == null || g.ThesisRound.DepartmentId == f.DepartmentId) && (f.ThesisRoundId == null || g.ThesisRoundId == f.ThesisRoundId) &&
        (f.MajorId==null || g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active" && m.Student.Class.MajorId==f.MajorId)));
    private IQueryable<ReportDataRow> Progress(ReportFilter f)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return from g in Groups(f) where g.Status != "Forming" && g.ThesisRegistrations.Any(r => r.Status == "Approved")
               from m in db.ThesisMilestones where m.ThesisRoundId == g.ThesisRoundId
               let submitted = db.ThesisSubmissions.Where(s => s.GroupId == g.GroupId && s.MilestoneId == m.MilestoneId)
                   .OrderByDescending(s => s.VersionNumber).ThenByDescending(s => s.SubmissionId).Select(s => (DateTime?)s.SubmittedAt).FirstOrDefault()
               select new ReportDataRow { Id = g.GroupId, DetailId = m.MilestoneId, Module = "Thesis", RoundId = g.ThesisRoundId, Round = g.ThesisRound.RoundName,
                   DepartmentId = g.ThesisRound.DepartmentId, Department = g.ThesisRound.Department.DepartmentName, Name = g.GroupName, Code = "",
                   Subject = m.MilestoneName, Party = "", Supervisor = "", Reviewer = "", Due = m.DueDate, Submitted = submitted, Score = null,
                   Status = submitted == null ? (now > m.DueDate ? "Missing" : "Upcoming") : (submitted <= m.DueDate ? "OnTime" : "Late") };
    }
    private IQueryable<ReportDataRow> Query(ReportFilter f)
    {
        IQueryable<ReportDataRow> query;
        var selfFound = db.SelfFoundTrialEnabled;
        if (f.Kind == "Placements") query = Placements(f).Select(p => new ReportDataRow {
            Id = p.PlacementId, DetailId = 0, Module = "Internship", RoundId = p.InternshipRoundId, Round = p.InternshipRound.RoundName,
            DepartmentId = p.InternshipRound.DepartmentId, Department = p.InternshipRound.Department.DepartmentName,
            Code = p.Student.StudentCode, Name = p.Student.StudentNavigation.FullName,
            Subject = selfFound && p.CompanyId == null && db.SelfFoundInternshipRequests.Any(r => r.PlacementId == p.PlacementId && r.Status == "Approved") ? "Tự tìm" :
                selfFound && p.PlacementSource == "School" ? (p.AllocationReason != null && p.AllocationReason.StartsWith("Phân bổ theo NV") ?
                    "Phân bổ theo nguyện vọng" : "Phân bổ nhà trường") :
                selfFound && p.ApplicationId != null ? "Ứng tuyển" : "",
            Party = p.Company == null ? p.ExternalCompanyName ?? "Chưa có doanh nghiệp" : p.Company.CompanyName,
            Supervisor = p.SupervisorLecturer == null ? "Chưa phân công" : p.SupervisorLecturer.LecturerNavigation.FullName, Reviewer = "", Status = p.Status,
            Due = null, Submitted = null, Score = null });
        else if (f.Kind == "Groups") query = Groups(f).Select(g => new ReportDataRow {
            Id = g.GroupId, DetailId = 0, Module = "Thesis", RoundId = g.ThesisRoundId, Round = g.ThesisRound.RoundName,
            DepartmentId = g.ThesisRound.DepartmentId, Department = g.ThesisRound.Department.DepartmentName, Code = "", Name = g.GroupName,
            Subject = g.ThesisRegistrations.Where(r => r.Status == "Approved").OrderBy(r => r.RegistrationId).Select(r => r.ThesisTopic.Title).FirstOrDefault() ?? "Chưa ghép đề tài",
            Party = "", Supervisor = g.SupervisorLecturer == null ? "Chưa phân công" : g.SupervisorLecturer.LecturerNavigation.FullName,
            Reviewer = g.ReviewerLecturer == null ? "Chưa phân công" : g.ReviewerLecturer.LecturerNavigation.FullName,
            Status = g.ThesisRegistrations.Any(r => r.Status == "Approved") ? "Matched" : "Unmatched", Due = null, Submitted = null, Score = null });
        else if (f.Kind == "Progress") query = Progress(f);
        else query = db.Evaluations.AsNoTracking().Where(e =>
            (f.Module == "All" || e.Template.ModuleType == f.Module) &&
            (e.InternshipPlacementId != null && (f.DepartmentId == null || e.InternshipPlacement!.InternshipRound.DepartmentId == f.DepartmentId) && (f.InternshipRoundId == null || e.InternshipPlacement!.InternshipRoundId == f.InternshipRoundId) &&
                (f.CompanyId==null || e.InternshipPlacement!.CompanyId==f.CompanyId) && (f.MajorId==null || e.InternshipPlacement!.Student.Class.MajorId==f.MajorId) ||
             e.ThesisGroupId != null && f.CompanyId==null && (f.DepartmentId == null || e.ThesisGroup!.ThesisRound.DepartmentId == f.DepartmentId) && (f.ThesisRoundId == null || e.ThesisGroup!.ThesisRoundId == f.ThesisRoundId) &&
                (f.MajorId==null || (e.StudentId!=null ? e.Student!.Class.MajorId==f.MajorId : e.ThesisGroup!.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active" && m.Student.Class.MajorId==f.MajorId)))))
            .Select(e => new ReportDataRow { Id = e.EvaluationId, DetailId = 0, Module = e.Template.ModuleType,
                RoundId = e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRoundId : e.ThesisGroup!.ThesisRoundId,
                Round = e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRound.RoundName : e.ThesisGroup!.ThesisRound.RoundName,
                DepartmentId = e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRound.DepartmentId : e.ThesisGroup!.ThesisRound.DepartmentId,
                Department = e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRound.Department.DepartmentName : e.ThesisGroup!.ThesisRound.Department.DepartmentName,
                Code = e.EvaluationTarget == "InternshipStudent" ? e.InternshipPlacement!.Student.StudentCode : e.StudentId != null ? e.Student!.StudentCode : "",
                Name = e.EvaluationTarget == "InternshipStudent" ? e.InternshipPlacement!.Student.StudentNavigation.FullName :
                    e.EvaluationTarget == "ThesisIndividual" ? e.Student!.StudentNavigation.FullName + " — " + e.ThesisGroup!.GroupName : e.ThesisGroup!.GroupName,
                Subject = e.Template.TemplateName, Party = e.EvaluatorUser.FullName, Supervisor = e.Template.EvaluatorType, Reviewer = e.EvaluationTarget,
                Status = "Recorded", Due = null, Submitted = e.EvaluatedAt, Score = e.TotalScore });
        if (f.Status is not null) query = query.Where(r => r.Status == f.Status);
        return query;
    }
    private async Task<List<ReportMetric>> Metrics(ReportFilter f)
    {
        var ir = db.InternshipRounds.Where(r => (f.DepartmentId == null || r.DepartmentId == f.DepartmentId) && (f.InternshipRoundId == null || r.InternshipRoundId == f.InternshipRoundId) &&
            (f.CompanyId==null || r.InternshipPositions.Any(p=>p.CompanyId==f.CompanyId) || r.InternshipPlacements.Any(p=>p.CompanyId==f.CompanyId)));
        var tr = db.ThesisRounds.Where(r => f.CompanyId==null && (f.DepartmentId == null || r.DepartmentId == f.DepartmentId) && (f.ThesisRoundId == null || r.ThesisRoundId == f.ThesisRoundId));
        var companies = await db.Companies.Where(c=>f.CompanyId==null || c.CompanyId==f.CompanyId).GroupBy(c => c.VerificationStatus).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        var topics = await db.ThesisTopics.Where(t => tr.Any(r => r.ThesisRoundId == t.ThesisRoundId)).GroupBy(t => t.ApprovalStatus).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        var groups = Groups(f);
        var placements = Placements(f);
        var rows = new List<ReportMetric> {
            new("Sinh viên theo khoa", await db.Students.CountAsync(s => (f.DepartmentId == null || s.Class.Major.DepartmentId == f.DepartmentId) && (f.MajorId==null || s.Class.MajorId==f.MajorId) &&
                (f.CompanyId==null || placements.Any(p=>p.StudentId==s.StudentId)))),
            new("Giảng viên theo khoa", await db.Lecturers.CountAsync(l => (f.DepartmentId == null || l.DepartmentId == f.DepartmentId) && (f.CompanyId==null || placements.Any(p=>p.SupervisorLecturerId==l.LecturerId)))),
            new(f.CompanyId==null?"Doanh nghiệp toàn hệ thống":"Doanh nghiệp đã chọn", companies.Sum(c => c.Count)),
            new(f.CompanyId==null?"Doanh nghiệp chờ duyệt (toàn hệ thống)":"Doanh nghiệp đã chọn: chờ duyệt", companies.Where(c => c.Status == "Pending").Sum(c => c.Count)),
            new(f.CompanyId==null?"Doanh nghiệp được duyệt (toàn hệ thống)":"Doanh nghiệp đã chọn: được duyệt", companies.Where(c => c.Status == "Approved").Sum(c => c.Count)),
            new("Đợt thực tập", await ir.CountAsync()), new("Đợt khóa luận", await tr.CountAsync()),
            new("Tin tuyển thực tập", await db.InternshipPositions.CountAsync(p => ir.Any(r => r.InternshipRoundId == p.InternshipRoundId) && (f.CompanyId==null || p.CompanyId==f.CompanyId))),
            new("Đơn ứng tuyển", await db.InternshipApplications.CountAsync(a => ir.Any(r => r.InternshipRoundId == a.Position.InternshipRoundId) && (f.CompanyId==null || a.Position.CompanyId==f.CompanyId) && (f.MajorId==null || a.Student.Class.MajorId==f.MajorId))),
            new("Phân công thực tập", await Placements(f).CountAsync()),
            new("Đề tài đã duyệt", topics.Where(t => t.Status == "Approved").Sum(t => t.Count)),
            new("Đề tài chờ duyệt", topics.Where(t => t.Status == "Pending").Sum(t => t.Count)),
            new("Nhóm đã ghép", await groups.CountAsync(g => g.ThesisRegistrations.Any(r => r.Status == "Approved"))),
            new("Nhóm chưa ghép", await groups.CountAsync(g => !g.ThesisRegistrations.Any(r => r.Status == "Approved"))) };
        if (db.SelfFoundTrialEnabled && f.InternshipRoundId is int internshipRound && f.CompanyId == null && f.Module != "Thesis")
        {
            var counts = await InternshipPlacementSummary.ReadAsync(db, internshipRound, f.MajorId);
            rows.AddRange([
                new("Sinh viên học phần thực tập", counts.Enrolled), new("Đã có nơi thực tập chính thức", counts.Official),
                new("Chưa có nơi thực tập chính thức", counts.Enrolled - counts.Official), new("Qua ứng tuyển", counts.Applications),
                new("Qua phân bổ theo nguyện vọng", counts.Preferences), new("Tự tìm đã được duyệt", counts.SelfFound),
                new("Tự tìm đang chờ xét duyệt", counts.PendingSelfFound), new("Nguồn khác", counts.Other)
            ]);
        }
        var progress = await Progress(f).GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        foreach (var status in ReportText.Statuses("Progress")) rows.Add(new("Tiến độ: " + ReportText.Status(status), progress.Where(p => p.Status == status).Sum(p => p.Count)));
        var p = Placements(f).Where(p => (p.Status == "Active" || p.Status == "Completed"));
        var enterprise = p.Where(p => p.CompanyId != null && p.Company!.CompanyNavigation.UserId != p.StudentId && p.Company!.VerificationStatus == "Approved" && p.Company.CompanyNavigation.IsActive && p.Company.CompanyNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer));
        var lecturers = p.Where(p => p.SupervisorLecturerId != null && p.SupervisorLecturerId != p.StudentId && p.SupervisorLecturer!.LecturerNavigation.IsActive && p.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer));
        var eligibleGroups = groups.Where(g => g.Status != "Forming" && g.SupervisorLecturerId != null && g.ReviewerLecturerId != null && g.SupervisorLecturerId != g.ReviewerLecturerId &&
            g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active"));
        // Match the current grading service: each evaluator must be active and cannot grade their own group.
        var supervisors = eligibleGroups.Where(g => g.SupervisorLecturer!.LecturerNavigation.IsActive &&
            g.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer) &&
            !g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active" && m.StudentId == g.SupervisorLecturerId));
        var reviewers = eligibleGroups.Where(g => g.ReviewerLecturer!.LecturerNavigation.IsActive &&
            g.ReviewerLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer) &&
            !g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active" && m.StudentId == g.ReviewerLecturerId));
        var expected = await enterprise.CountAsync() + await lecturers.CountAsync() + await supervisors.CountAsync() + await reviewers.CountAsync();
        var done = await enterprise.CountAsync(p => p.Evaluations.Any(e => e.EvaluationTarget == "InternshipStudent" && e.Template.EvaluatorType == "Enterprise" && e.EvaluatorUserId == p.Company!.CompanyNavigation.UserId)) +
            await lecturers.CountAsync(p => p.Evaluations.Any(e => e.EvaluationTarget == "InternshipStudent" && e.Template.EvaluatorType == "InternshipLecturer" && e.EvaluatorUserId == p.SupervisorLecturerId)) +
            await supervisors.CountAsync(g => g.Evaluations.Any(e => e.EvaluationTarget == "ThesisGroup" && e.Template.EvaluatorType == "ThesisSupervisor" && e.EvaluatorUserId == g.SupervisorLecturerId)) +
            await reviewers.CountAsync(g => g.Evaluations.Any(e => e.EvaluationTarget == "ThesisGroup" && e.Template.EvaluatorType == "ThesisReviewer" && e.EvaluatorUserId == g.ReviewerLecturerId));
        rows.Add(new("Phiếu theo phân công hiện tại: đã chấm", done)); rows.Add(new("Phiếu theo phân công hiện tại: chưa chấm", expected - done));
        rows.Add(new("Phiếu cá nhân khóa luận đã ghi nhận (không mặc định bắt buộc)", await db.Evaluations.CountAsync(e => e.EvaluationTarget == "ThesisIndividual" && groups.Any(g => g.GroupId == e.ThesisGroupId) && (f.MajorId==null || e.Student!.Class.MajorId==f.MajorId))));
        return rows;
    }
    public async Task<ReportPage> PageAsync(int userId, ReportFilter f)
    {
        await Authorize(userId); await Validate(f);
        var query = Query(f); var total = await query.CountAsync(); f.Page = Math.Clamp(f.Page, 1, Math.Max(1, (total + 19) / 20));
        var rows = await query.OrderByDescending(r => r.Id).ThenBy(r => r.DetailId).Skip((f.Page - 1) * 20).Take(20).ToListAsync();
        return new(f, await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).Select(d => new ReportChoice(d.DepartmentId, d.DepartmentName)).ToListAsync(),
            await db.InternshipRounds.AsNoTracking().Where(r => f.DepartmentId == null || r.DepartmentId == f.DepartmentId).OrderByDescending(r => r.InternshipRoundId).Select(r => new ReportChoice(r.InternshipRoundId, r.RoundName)).ToListAsync(),
            await db.ThesisRounds.AsNoTracking().Where(r => f.DepartmentId == null || r.DepartmentId == f.DepartmentId).OrderByDescending(r => r.ThesisRoundId).Select(r => new ReportChoice(r.ThesisRoundId, r.RoundName)).ToListAsync(),
            await Metrics(f), rows, total, clock.GetUtcNow().UtcDateTime) {
                Majors=await db.Majors.AsNoTracking().Where(m=>f.DepartmentId==null || m.DepartmentId==f.DepartmentId).OrderBy(m=>m.MajorName).Select(m=>new ReportChoice(m.MajorId,m.MajorName)).ToArrayAsync(),
                Companies=await db.Companies.AsNoTracking().OrderBy(c=>c.CompanyName).Select(c=>new ReportChoice(c.CompanyId,c.CompanyName)).ToArrayAsync() };
    }
    public static string[] Headers(string kind) => kind switch {
        "Placements" => ["Mã phân công", "Đợt", "Khoa", "Mã sinh viên", "Sinh viên", "Doanh nghiệp", "Giảng viên", "Trạng thái"],
        "Groups" => ["Mã nhóm", "Đợt", "Khoa", "Nhóm", "Đề tài", "Hướng dẫn", "Phản biện", "Ghép đề tài"],
        "Progress" => ["Mã nhóm", "Đợt", "Khoa", "Nhóm", "Mốc tiến độ", "Hạn nộp (UTC+7)", "Bản mới nhất (UTC+7)", "Tình trạng"],
        _ => ["Mã phiếu", "Đợt", "Khoa", "Mã sinh viên", "Đối tượng", "Mẫu", "Người chấm", "Loại người chấm", "Phạm vi", "Điểm thành phần", "Thời gian (UTC+7)"] };
    public static object[] Cells(string kind, ReportDataRow r) => kind switch {
        "Placements" => [r.Id, r.Round, r.Department, r.Code, r.Name, r.Party, r.Supervisor, ReportText.Status(r.Status)],
        "Groups" => [r.Id, r.Round, r.Department, r.Name, r.Subject, r.Supervisor, r.Reviewer, ReportText.Status(r.Status)],
        "Progress" => [r.Id, r.Round, r.Department, r.Name, r.Subject, Local(r.Due), Local(r.Submitted), ReportText.Status(r.Status)],
        _ => [r.Id, r.Round, r.Department, r.Code, r.Name, r.Subject, r.Party, GradingText.Evaluator(r.Supervisor), GradingText.Target(r.Reviewer), r.Score ?? 0m, Local(r.Submitted)] };
    private static string Local(DateTime? date) => date is null ? "Chưa nộp" : date.Value.AddHours(7).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    public async Task<byte[]> ExportAsync(int userId, ReportFilter f)
    {
        await Authorize(userId); await Validate(f);
        var rows = await Query(f).OrderByDescending(r => r.Id).ThenBy(r => r.DetailId).Take(100001).ToListAsync();
        GradingRules.Require(rows.Count <= 100000, "Báo cáo vượt 100.000 dòng. Hãy thu hẹp bộ lọc rồi xuất lại; chưa xuất file bị cắt ngắn.", 413);
        using var workbook = new XLWorkbook(); var info = workbook.Worksheets.Add("Pham vi");
        info.Cell(1, 1).Value = ReportText.DataNotice;
        info.Cell(2, 1).Value = "Báo cáo"; info.Cell(2, 2).Value = ReportText.Kind(f.Kind);
        info.Cell(3, 1).Value = "Bộ lọc"; info.Cell(3, 2).Value = $"Khoa={f.DepartmentId}; Ngành={f.MajorId}; Doanh nghiệp={f.CompanyId}; Đợt thực tập={f.InternshipRoundId}; Đợt khóa luận={f.ThesisRoundId}; Học phần={f.Module}; Trạng thái={f.Status ?? "Tất cả"}";
        info.Cell(4, 1).Value = "Tổng dòng"; info.Cell(4, 2).Value = rows.Count;
        info.Cell(5, 1).Value = "Xuất lúc (UTC+7)"; info.Cell(5, 2).Value = Local(clock.GetUtcNow().UtcDateTime);
        info.Cell(6, 1).Value = "Điểm thành phần chưa phải điểm tổng kết; file chỉ dành cho Admin, không phải công bố điểm.";
        info.Cell(7, 1).Value = ReportText.ScopeNotice;
        var sheet = workbook.Worksheets.Add("Du lieu"); var headers = Headers(f.Kind);
        for (int col = 0; col < headers.Length; col++) sheet.Cell(1, col + 1).Value = headers[col];
        for (int row = 0; row < rows.Count; row++) {
            var cells = Cells(f.Kind, rows[row]);
            for (int col = 0; col < cells.Length; col++) {
                // Explicit values, never FormulaA1: names beginning =,+,-,@ remain text.
                var cell = sheet.Cell(row + 2, col + 1);
                if (cells[col] is int integer) cell.Value = integer;
                else if (cells[col] is decimal number) { cell.Value = (double)number; cell.Style.NumberFormat.Format = "0.00"; }
                else cell.Value = Convert.ToString(cells[col], CultureInfo.InvariantCulture) ?? "";
            }
        }
        sheet.Row(1).Style.Font.Bold = true; sheet.SheetView.FreezeRows(1); sheet.Range(1,1,Math.Max(1,rows.Count+1),headers.Length).SetAutoFilter();
        sheet.Columns(1, headers.Length).Width = 25; sheet.Column(1).Width = 15;
        using var stream = new MemoryStream(); workbook.SaveAs(stream); return stream.ToArray();
    }
}

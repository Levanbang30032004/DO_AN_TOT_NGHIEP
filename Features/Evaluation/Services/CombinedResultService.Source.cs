using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed partial class CombinedResultService
{
    private sealed record Profile(int StudentId, string StudentCode, string FullName, string ClassName, string Program);
    private IQueryable<CourseEnrollment> Enrollments(int student) => db.CourseEnrollments.AsNoTracking().Where(e => e.StudentId == student)
        .Include(e => e.Batch).Include(e => e.Scope).ThenInclude(s => s.ProgramVersion).ThenInclude(p => p.Cohort)
        .Include(e => e.Scope).ThenInclude(s => s.ProgramVersion).ThenInclude(p => p.Major)
        .Include(e => e.Scope).ThenInclude(s => s.InternshipRound).Include(e => e.Scope).ThenInclude(s => s.ThesisRound);

    private static bool Confirmed(CourseEnrollment e, string module)
    {
        var scope = e.Scope; var program = scope.ProgramVersion;
        var rounds = module == "Internship" ? e.InternshipRoundId != null && e.ThesisRoundId == null && e.InternshipRoundId == scope.InternshipRoundId && scope.ThesisRoundId == null
            : e.ThesisRoundId != null && e.InternshipRoundId == null && e.ThesisRoundId == scope.ThesisRoundId && scope.InternshipRoundId == null;
        return rounds && e.RegistrationStatus == "Enrolled" && e.Batch.ScopeId == scope.ScopeId && e.Batch.ConfirmedByUserId > 0 && e.Batch.ConfirmedAt != default &&
            e.Batch.ConfirmationKey != Guid.Empty && e.Batch.SourceHash.Length == 32 && !string.IsNullOrWhiteSpace(e.Batch.SourceReference) &&
            scope.ApprovedByUserId > 0 && scope.ApprovedAt != default && !string.IsNullOrWhiteSpace(scope.SourceReference) &&
            program.Status is "Approved" or "Retired" && program.ApprovedByUserId > 0 && program.ApprovedAt != null && !string.IsNullOrWhiteSpace(program.SourceReference) &&
            program.Major.DepartmentId == (module == "Internship" ? scope.InternshipRound?.DepartmentId : scope.ThesisRound?.DepartmentId);
    }
    private static CombinedEnrollment Enrollment(CourseEnrollment e, string module) => new(e.EnrollmentId, e.ScopeId, e.BatchId,
        (module == "Internship" ? e.InternshipRoundId : e.ThesisRoundId)!.Value,
        (module == "Internship" ? e.Scope.InternshipRound?.RoundName : e.Scope.ThesisRound?.RoundName) ?? "", e.Scope.ProgramVersionId,
        e.Scope.SourceReference, e.Batch.SourceReference, e.Batch.ConfirmedByUserId, e.Batch.ConfirmedAt,
        ManagementSupport.Version(new { e.EnrollmentId, e.StudentId, e.ScopeId, e.BatchId, e.InternshipRoundId, e.ThesisRoundId, e.RegistrationStatus,
            e.RowVersion, ScopeRowVersion = e.Scope.RowVersion, e.Scope.ApprovedByUserId, e.Scope.ApprovedAt, e.Batch.SourceHash, e.Batch.ConfirmationKey }));

    private async Task<(CombinedSource? Source, string? Reason, CombinedContext? Context)> Source(int actor, string role, int student, CombinedSelection s)
    {
        var enrollments = await Enrollments(student).Where(e => e.EnrollmentId == s.InternshipEnrollmentId || e.EnrollmentId == s.ThesisEnrollmentId).ToArrayAsync();
        var i = enrollments.SingleOrDefault(e => e.EnrollmentId == s.InternshipEnrollmentId);
        var t = enrollments.SingleOrDefault(e => e.EnrollmentId == s.ThesisEnrollmentId);
        if (i == null || t == null || !Confirmed(i, "Internship") || !Confirmed(t, "Thesis")) return (null, "Thiếu đăng ký chính thức hoặc chương trình, phạm vi, nguồn xác nhận chưa hợp lệ.", null);
        if (i.Scope.ProgramVersionId != t.Scope.ProgramVersionId) return (null, "Hai đăng ký không cùng phiên bản chương trình đào tạo. Cần nhà trường đối chiếu.", null);
        var p = i.Scope.ProgramVersion;
        if (!ValidCredits(p.InternshipCredits) || !ValidCredits(p.ThesisCredits)) return (null, "Thiếu hoặc sai số tín chỉ của chương trình đã xác nhận.", null);
        if (!await db.InternshipPlacements.AnyAsync(x => x.PlacementId == s.PlacementId && x.StudentId == student && x.InternshipRoundId == i.InternshipRoundId) ||
            !await db.ThesisGroupMembers.AnyAsync(x => x.GroupMemberId == s.GroupMemberId && x.StudentId == student && x.ThesisRoundId == t.ThesisRoundId && x.ThesisGroup.ThesisRoundId == t.ThesisRoundId))
            return (null, "Kết quả được chọn không thuộc đúng sinh viên và đợt đăng ký.", null);
        var ip = await courses.PublishedForCombinationAsync(actor, role, student, "Internship", s.PlacementId);
        var tp = await courses.PublishedForCombinationAsync(actor, role, student, "Thesis", s.GroupMemberId);
        var program = new CombinedProgram(p.ProgramVersionId, p.ProgramCode, p.ProgramName, p.VersionNumber, p.CohortId, p.Cohort.CohortCode,
            p.MajorId, p.Major.MajorName, p.InternshipCredits!.Value, p.ThesisCredits!.Value, p.SourceReference!, p.ApprovedByUserId!.Value, p.ApprovedAt!.Value);
        var context = new CombinedContext(program, Enrollment(i, "Internship"), Enrollment(t, "Thesis"), ip, tp);
        if (ip == null || tp == null) return (null, ip == null ? "Điểm thực tập chưa có biên nhận công bố hợp lệ hoặc đã thu hồi/thay đổi." : "Điểm đồ án cá nhân chưa có biên nhận công bố hợp lệ hoặc đã thu hồi/thay đổi.", context);
        return (new(s, program, Enrollment(i, "Internship"), Enrollment(t, "Thesis"), ip, tp,
            Calculate(ip.Score, tp.Score, program.InternshipCredits, program.ThesisCredits)), null, context);
    }
    private async Task<CombinedCalculation> Build(int actor, string role, int student, CombinedSelection? selected, AuditLog? knownLog = null, bool logLoaded = false, bool noEnrollments = false, Profile? knownProfile = null)
    {
        var profile = knownProfile ?? await db.Students.AsNoTracking().Where(s => s.StudentId == student)
            .Select(s => new Profile(s.StudentId, s.StudentCode, s.StudentNavigation.FullName, s.Class.ClassName,
                s.TrainingProgramVersion == null ? "Chưa ánh xạ" : s.TrainingProgramVersion.ProgramCode + " v" + s.TrainingProgramVersion.VersionNumber)).SingleOrDefaultAsync();
        GradingRules.Require(profile != null, "Không tìm thấy sinh viên.", 404);
        var log = logLoaded ? knownLog : await Last(student);
        var receipt = Read(log);
        selected ??= receipt?.Source.Selection;
        if (selected == null && log?.ActionType == Withdrawn) {
            try { selected = System.Text.Json.JsonSerializer.Deserialize<Withdrawal>(log.DetailDescription ?? "")?.Selection; }
            catch (System.Text.Json.JsonException) { }
        }
        string? reason = null;
        if (selected == null && !noEnrollments) {
            var registrations = await db.CourseEnrollments.AsNoTracking().Where(e => e.StudentId == student && e.RegistrationStatus == "Enrolled").Select(e => new { e.EnrollmentId, e.InternshipRoundId, e.ThesisRoundId }).ToArrayAsync();
            var internships = registrations.Where(e => e.InternshipRoundId != null).ToArray();
            var theses = registrations.Where(e => e.ThesisRoundId != null).ToArray();
            if (internships.Length == 1 && theses.Length == 1) {
                var placements = await db.InternshipPlacements.Where(p => p.StudentId == student && p.InternshipRoundId == internships[0].InternshipRoundId).Select(p => p.PlacementId).ToArrayAsync();
                var members = await db.ThesisGroupMembers.Where(m => m.StudentId == student && m.ThesisRoundId == theses[0].ThesisRoundId).Select(m => m.GroupMemberId).ToArrayAsync();
                if (placements.Length == 1 && members.Length == 1) selected = new(internships[0].EnrollmentId, placements[0], theses[0].EnrollmentId, members[0]);
                else reason = "Thiếu kết quả hoặc có nhiều lần học. Chọn rõ hai đăng ký và hai kết quả, kèm căn cứ xác nhận.";
            } else reason = internships.Length == 0 || theses.Length == 0 ? "Chưa có đăng ký chính thức cả hai học phần." : "Có nhiều lần đăng ký. Chọn rõ hai đăng ký và hai kết quả, kèm căn cứ xác nhận.";
        }
        CombinedSource? source = null;
        CombinedContext? context = null;
        if (selected != null) (source, reason, context) = await Source(actor, role, student, selected);
        reason ??= source == null ? "Chưa có đăng ký chính thức cả hai học phần." : null;
        // Policy is a display label (including localized decimal punctuation). Its business
        // definition is already bound to the immutable course receipt's Version. Preserve
        // the aggregate's historical label only for that exact, still-verified receipt.
        // All source IDs, scores, enrollment/program versions and other fields remain compared.
        if(receipt!=null && source!=null && receipt.StudentId==student && Snapshot(receipt.Source)==receipt.Version){
            static VerifiedCoursePublication HistoricalLabel(VerifiedCoursePublication current,VerifiedCoursePublication saved)=>
                current.ReceiptId==saved.ReceiptId && current.Version==saved.Version ? current with{Policy=saved.Policy}:current;
            source=source with{Internship=HistoricalLabel(source.Internship,receipt.Source.Internship),Thesis=HistoricalLabel(source.Thesis,receipt.Source.Thesis)};
        }
        var valid = receipt != null && source != null && receipt.StudentId == student && receipt.Version == Snapshot(source) && Snapshot(receipt.Source) == receipt.Version;
        var pending = log?.ActionType == Published;
        if (pending && !valid) reason = "Công bố tổng hợp cần đối chiếu và thu hồi: " + (reason ?? "Nguồn hoặc phiên bản đã thay đổi.");
        return new(student, profile!.StudentCode, profile.FullName, profile.ClassName, profile.Program, selected, source, reason,
            ManagementSupport.Version(new { Source = source, Selection = selected, Revision = log?.LogId, Reason = reason }), log?.LogId ?? 0,
            pending, valid ? receipt!.Source.Final : null, valid ? log!.CreatedAt : null) { Context = context };
    }
    public async Task<CombinedCalculation> StudentAsync(int student, int requestedStudent)
    {
        await Authorize(student, AppRoles.Student);
        GradingRules.Require(student == requestedStudent, "Không tìm thấy kết quả trong phạm vi.", 404);
        var row = await Build(student, AppRoles.Student, student, null);
        // Only a valid published aggregate exposes its source snapshot and score.
        return row.PublishedScore != null ? row : row with { Source = null, Context = null, Selection = null, Version = "", Reason = row.RequiresWithdrawal ? "Kết quả tổng hợp cần nhà trường đối chiếu; chưa có công bố hiện hành hợp lệ." : "Chưa có kết quả tổng hợp được công bố hiện hành." };
    }
}

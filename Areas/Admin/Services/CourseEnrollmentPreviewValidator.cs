using DoAnTotNghiep.Areas.Admin.ViewModels;

namespace DoAnTotNghiep.Areas.Admin.Services;

// No DbContext, account provisioning, academic updates, file I/O or confirmation endpoint.
public sealed class CourseEnrollmentPreviewValidator
{
    private static string Clean(string? value) => value?.Trim() ?? "";
    private static readonly StringComparer Codes = StringComparer.OrdinalIgnoreCase;

    public CourseEnrollmentPreview Validate(CourseEnrollmentScope scope, IReadOnlyList<CourseEnrollmentInput> input,
        IReadOnlyList<CourseEnrollmentStudentReference> students, IReadOnlyCollection<CourseEnrollmentKey> existing)
    {
        var errors = new List<CourseEnrollmentIssue>();
        var cohorts = scope.CohortCodes.Select(Clean).Where(c => c.Length > 0).ToHashSet(Codes);
        if (!scope.IsApproved || scope.Module is not ("Internship" or "Thesis") || scope.RoundId <= 0 || scope.DepartmentId <= 0 ||
            cohorts.Count == 0 || scope.MajorId is not > 0 || scope.ProgramVersionId is not > 0)
            errors.Add(new("ScopeUnconfirmed", "Phạm vi học phần, đợt, khoa, ngành, khóa đào tạo và chương trình chưa được xác nhận từ nguồn có thẩm quyền."));
        if (input.Count == 0) errors.Add(new("Empty", "Danh sách chưa có sinh viên."));
        if (input.Count > StudentExcelService.MaxRows)
            return new([], [new("TooManyRows", "Danh sách vượt giới hạn xử lý xem trước.")]);
        var references = students.GroupBy(s => Clean(s.StudentCode), Codes).ToDictionary(g => g.Key, g => g.ToArray(), Codes);
        var duplicates = input.Where(r => Clean(r.StudentCode).Length > 0).GroupBy(r => Clean(r.StudentCode), Codes)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(Codes);
        var enrolled = existing.Where(e => e.Module == scope.Module && e.RoundId == scope.RoundId).Select(e => e.StudentId).ToHashSet();
        var rows = new List<CourseEnrollmentPreviewRow>();
        foreach (var item in input)
        {
            var code = Clean(item.StudentCode);
            var issues = new List<CourseEnrollmentIssue>();
            var warnings = new List<string>();
            void Error(string key, string message) => issues.Add(new(key, message));
            if (item.RowNumber < 1) Error("InvalidRow", "Số dòng nguồn chưa hợp lệ.");
            if (code.Length == 0) Error("MissingCode", "Thiếu mã sinh viên.");
            if (code.Length > 20) Error("CodeTooLong", "Mã sinh viên vượt giới hạn 20 ký tự.");
            if (duplicates.Contains(code)) Error("DuplicateInSource", "Mã sinh viên bị trùng trong danh sách nguồn.");
            if (!string.IsNullOrWhiteSpace(item.SourceModule) && !Codes.Equals(Clean(item.SourceModule), scope.Module))
                Error("WrongModule", "Học phần của nguồn khác phạm vi đã chọn.");
            if (item.SourceRoundId.HasValue && item.SourceRoundId != scope.RoundId)
                Error("WrongRound", "Đợt trong nguồn khác đợt đã chọn.");
            if (string.IsNullOrWhiteSpace(item.SourceModule) || !item.SourceRoundId.HasValue)
                warnings.Add("Nguồn chưa có đủ metadata học phần/đợt; cần đối chiếu văn bản nguồn khi tích hợp xác nhận nhập.");
            int? studentId = null;
            decimal? gpa = null;
            if (code.Length > 0)
            {
                if (!references.TryGetValue(code, out var matches)) Error("UnknownStudent", "Không tìm thấy mã sinh viên hiện có; không tạo tài khoản trong luồng học phần.");
                else if (matches.Length != 1 || matches[0].StudentId <= 0) Error("AmbiguousStudent", "Dữ liệu tham chiếu mã sinh viên chưa duy nhất hoặc chưa hợp lệ.");
                else
                {
                    var student = matches[0]; studentId = student.StudentId;
                    gpa = student.Gpa;
                    if (!DoAnTotNghiep.Features.Shared.Services.CourseEnrollmentEligibility.PassesGpa(gpa))
                        warnings.Add("GPA hiện tại thiếu, ngoài thang 0–4 hoặc dưới 2.0. Xem trước dữ liệu không xác nhận đủ điều kiện tham gia.");
                    if (!student.IsActive || !student.HasStudentRole) Error("InactiveStudent", "Cần đối chiếu tài khoản Student đang hoạt động.");
                    if (student.DepartmentId != scope.DepartmentId) Error("WrongDepartment", "Sinh viên không thuộc khoa của đợt.");
                    if (scope.MajorId.HasValue && student.MajorId != scope.MajorId) Error("WrongMajor", "Ngành của sinh viên khác ngành của chương trình đã chọn.");
                    if (student.ProgramVersionId is not > 0) Error("UnconfirmedProgram", "Chưa có mapping chương trình chính thức của sinh viên.");
                    else if (student.ProgramVersionId != scope.ProgramVersionId) Error("WrongProgram", "Phiên bản chương trình của sinh viên ngoài phạm vi đã chọn.");
                    var cohort = Clean(student.ConfirmedCohortCode);
                    if (cohort.Length == 0) Error("UnconfirmedCohort", "Chưa có ánh xạ khóa đào tạo đã xác nhận; không suy đoán từ mã sinh viên hoặc tên lớp.");
                    else
                    {
                        if (!cohorts.Contains(cohort)) Error("WrongCohort", "Khóa đào tạo của sinh viên ngoài phạm vi đợt.");
                        if (!string.IsNullOrWhiteSpace(item.SourceCohortCode) && !Codes.Equals(Clean(item.SourceCohortCode), cohort))
                            Error("SourceCohortMismatch", "Khóa ghi trong nguồn khác khóa đã đối chiếu của sinh viên.");
                    }
                    if (enrolled.Contains(student.StudentId)) Error("AlreadyEnrolled", "Sinh viên đã có bản ghi đăng ký học phần trong đợt; không ghi đè hoặc tự kích hoạt lại.");
                }
            }
            rows.Add(new(item.RowNumber, code, studentId, issues.ToArray(), warnings.ToArray()) { Gpa = gpa });
        }
        return new(rows.ToArray(), errors.ToArray());
    }
}

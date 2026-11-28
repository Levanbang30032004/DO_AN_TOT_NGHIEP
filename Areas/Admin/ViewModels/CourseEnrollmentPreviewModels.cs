namespace DoAnTotNghiep.Areas.Admin.ViewModels;

// Preparation contracts only. HTTP actions must build trusted scope/reference
// snapshots on the server, never bind these snapshots from an uploaded form.
public sealed record CourseEnrollmentScope(string Module, int RoundId, int DepartmentId,
    IReadOnlyList<string> CohortCodes, bool IsApproved = false, int? MajorId = null, int? ProgramVersionId = null);
public sealed record CourseEnrollmentInput(int RowNumber, string? StudentCode,
    string? SourceModule = null, int? SourceRoundId = null, string? SourceCohortCode = null);
public sealed record CourseEnrollmentStudentReference(int StudentId, string StudentCode, int DepartmentId,
    string? ConfirmedCohortCode, bool IsActive, bool HasStudentRole, decimal? Gpa = null, int? MajorId = null, int? ProgramVersionId = null);
public sealed record CourseEnrollmentColumns(string SheetName, string StudentCode, string? Module = null, string? Round = null, string? Cohort = null);
public sealed record CourseEnrollmentKey(int StudentId, string Module, int RoundId);
public sealed record CourseEnrollmentIssue(string Code, string Message);
public sealed record CourseEnrollmentPreviewRow(int RowNumber, string StudentCode, int? StudentId,
    IReadOnlyList<CourseEnrollmentIssue> Errors, IReadOnlyList<string> Warnings)
{
    public bool IsValidData => Errors.Count == 0;
    public decimal? Gpa { get; init; }
    public bool GpaPassed => DoAnTotNghiep.Features.Shared.Services.CourseEnrollmentEligibility.PassesGpa(Gpa);
}
public sealed record CourseEnrollmentPreview(IReadOnlyList<CourseEnrollmentPreviewRow> Rows,
    IReadOnlyList<CourseEnrollmentIssue> Errors)
{
    // Data validation does not confirm course membership or authorize an import.
    public bool IsValidData => Errors.Count == 0 && Rows.Count > 0 && Rows.All(r => r.IsValidData);
}

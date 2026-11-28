using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static void CourseEnrollmentPreviewChecks(Checks c)
    {
        var validator = new CourseEnrollmentPreviewValidator();
        var scope = new CourseEnrollmentScope("Internship", 17, 3, ["DEMO_COHORT"], IsApproved: true);
        var student = new CourseEnrollmentStudentReference(101, "000123", 3, "DEMO_COHORT", true, true);
        var row = new CourseEnrollmentInput(2, "000123", "Internship", 17, "DEMO_COHORT");
        CourseEnrollmentPreview Preview(CourseEnrollmentInput[]? input = null, CourseEnrollmentStudentReference[]? refs = null,
            CourseEnrollmentKey[]? enrolled = null, CourseEnrollmentScope? selected = null) =>
            validator.Validate(selected ?? scope, input ?? [row], refs ?? [student], enrolled ?? []);
        bool Has(CourseEnrollmentPreview p, string code) => p.Errors.Any(e => e.Code == code) || p.Rows.Any(r => r.Errors.Any(e => e.Code == code));
        var valid = Preview();
        c.That(valid.IsValidData && valid.Rows.Single().StudentId == 101 && valid.Rows.Single().StudentCode == "000123", "Course preview resolves an existing student and preserves leading zeroes without provisioning");
        c.That(Preview([row with { StudentCode = " 000123 " }]).IsValidData, "Course preview trims surrounding whitespace without parsing student codes as numbers");
        foreach (var module in new[] { "Internship", "Thesis" })
            c.That(Preview([row with { SourceModule = module }], selected: scope with { Module = module }).IsValidData, "Same numeric round ID is valid only within its selected course module: " + module);
        c.That(Has(Preview([row with { StudentCode = "" }]), "MissingCode"), "Course preview identifies missing student codes");
        c.That(Has(Preview([row with { StudentCode = "not-an-existing-code" }]), "UnknownStudent"), "Unknown student is an error instead of an account creation request");
        c.That(Has(Preview([row, row with { RowNumber = 3, StudentCode = " 000123 " }]), "DuplicateInSource") && Preview([row, row with { RowNumber = 3 }]).Rows.All(r => !r.IsValidData), "All duplicate source rows are marked; no first-row-wins overwrite");
        c.That(Has(Preview(refs: [student, student with { StudentId = 102 }]), "AmbiguousStudent"), "Ambiguous reference mappings cannot select an arbitrary account");
        c.That(Has(Preview(refs: [student with { DepartmentId = 4 }]), "WrongDepartment"), "A student from another department is flagged");
        c.That(Has(Preview(refs: [student with { ConfirmedCohortCode = "OTHER_COHORT" }]), "WrongCohort"), "A student outside the approved cohort scope is flagged");
        c.That(Has(Preview(refs: [student with { ConfirmedCohortCode = null }]), "UnconfirmedCohort"), "A source-supplied cohort never substitutes an unconfirmed authoritative cohort");
        c.That(Has(Preview([row with { SourceCohortCode = "OTHER_COHORT" }]), "SourceCohortMismatch"), "A conflicting source cohort is flagged");
        c.That(Has(Preview([row with { SourceRoundId = 18 }]), "WrongRound") && Has(Preview([row with { SourceModule = "Thesis" }]), "WrongModule"), "Round and module metadata are checked separately");
        c.That(Has(Preview(enrolled: [new(101, "Internship", 17)]), "AlreadyEnrolled"), "Existing course enrollment is never overwritten or silently reactivated");
        c.That(Preview(enrolled: [new(101, "Thesis", 17), new(101, "Internship", 18)]).IsValidData, "Enrollment in another module or round is not a duplicate in this round");
        c.That(Has(Preview(refs: [student with { IsActive = false }]), "InactiveStudent") && Has(Preview(refs: [student with { HasStudentRole = false }]), "InactiveStudent"), "Inactive accounts and missing Student role need resolution before integration");
        foreach (var unapproved in new[] { scope with { IsApproved = false }, scope with { Module = "Unknown" }, scope with { RoundId = 0 }, scope with { DepartmentId = 0 }, scope with { CohortCodes = [] } })
            c.That(!Preview(selected: unapproved).IsValidData && Has(Preview(selected: unapproved), "ScopeUnconfirmed"), "Unconfirmed course scope never produces a valid preview");
        c.That(Has(Preview([]), "Empty") && !Preview([]).IsValidData, "Empty course lists are rejected");
        c.That(Has(Preview([row with { RowNumber = 0 }]), "InvalidRow"), "Preview retains valid source row identity");
        var metadataMissing = Preview([new(2, "000123")]);
        c.That(metadataMissing.Rows.Single().Warnings.Count > 0, "Missing source metadata is visible for Admin review rather than silently certified");
        c.That(Has(Preview(Enumerable.Repeat(row, StudentExcelService.MaxRows + 1).ToArray()), "TooManyRows"), "Oversized preview is rejected before processing all rows");
        c.That(student == new CourseEnrollmentStudentReference(101, "000123", 3, "DEMO_COHORT", true, true) && row == new CourseEnrollmentInput(2, "000123", "Internship", 17, "DEMO_COHORT"), "Preview leaves all reference and source records unchanged");
    }
}

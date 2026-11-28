using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using Stage1Checks;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;

namespace Stage4Checks;

internal static partial class Entry
{
    private static void CourseEnrollmentPreviewChecks(Checks c)
    {
        var validator = new CourseEnrollmentPreviewValidator();
        var scope = new CourseEnrollmentScope("Internship", 17, 3, ["DEMO_COHORT"], IsApproved: true, MajorId: 7, ProgramVersionId: 101);
        var student = new CourseEnrollmentStudentReference(101, "000123", 3, "DEMO_COHORT", true, true, MajorId: 7, ProgramVersionId: 101);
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
        c.That(metadataMissing.Rows.Single().Warnings.Any(w => w.Contains("metadata")), "Missing source metadata is visible for Admin review rather than silently certified");
        c.That(Has(Preview(Enumerable.Repeat(row, StudentExcelService.MaxRows + 1).ToArray()), "TooManyRows"), "Oversized preview is rejected before processing all rows");
        c.That(student == new CourseEnrollmentStudentReference(101, "000123", 3, "DEMO_COHORT", true, true, MajorId: 7, ProgramVersionId: 101) && row == new CourseEnrollmentInput(2, "000123", "Internship", 17, "DEMO_COHORT"), "Preview leaves all reference and source records unchanged");
        c.That(Has(Preview(refs: [student with { MajorId = 8 }]), "WrongMajor"), "A different major is rejected even within the same department/cohort");
        c.That(Has(Preview(refs: [student with { ProgramVersionId = 102 }]), "WrongProgram"), "A different program version is rejected even within the same cohort");
        c.That(Has(Preview(refs: [student with { ProgramVersionId = null }]), "UnconfirmedProgram"), "Missing authoritative program mapping is never invented from source metadata");
        foreach (var (gpa, passed) in new (decimal?, bool)[] { (null, false), (-1m, false), (1.99m, false), (2m, true), (2.01m, true), (4m, true), (4.01m, false) })
        {
            var result = Preview(refs: [student with { Gpa = gpa }]);
            c.That(result.IsValidData && result.Rows.Single().Gpa == gpa && result.Rows.Single().GpaPassed == passed,
                "Course preview shows current reference GPA without changing or certifying enrollment: " + gpa);
        }
    }
    private static async Task CourseEnrollmentExcelChecks(Checks c)
    {
        var reader = new CourseEnrollmentExcelReader();
        var columns = new CourseEnrollmentColumns("OfficialSource", "Student", "Module", "Round", "Cohort");
        async Task<IReadOnlyList<CourseEnrollmentInput>> Read(Action<IXLWorksheet>? change = null, CourseEnrollmentColumns? map = null, string name = "synthetic.xlsx")
        {
            using var book = new XLWorkbook(); var sheet = book.AddWorksheet("OfficialSource");
            var headers = new[] { "Student", "Module", "Round", "Cohort" };
            for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            sheet.Cell(2, 1).Value = "000123"; sheet.Cell(2, 2).Value = "Internship"; sheet.Cell(2, 3).Value = "17"; sheet.Cell(2, 4).Value = "DEMO_COHORT";
            change?.Invoke(sheet); using var data = new MemoryStream(); book.SaveAs(data); data.Position = 0;
            return await reader.ReadAsync(new FormFile(data, 0, data.Length, "file", name), map ?? columns);
        }
        async Task Reject(Func<Task> action, string reason)
        {
            try { await action(); c.That(false, reason); }
            catch (InvalidDataException) { c.That(true, reason); }
        }
        var rows = await Read();
        c.That(rows.Count == 1 && rows[0] == new CourseEnrollmentInput(2, "000123", "Internship", 17, "DEMO_COHORT"), "Course Excel reader preserves textual codes, row numbers and source metadata");
        await Reject(() => Read(s => s.Cell(2, 1).Value = 123), "Numeric student codes require source reconciliation rather than inferred leading zeroes");
        await Reject(() => Read(s => s.Cell(2, 1).FormulaA1 = "1+1"), "Excel formulas cannot provide student codes");
        await Reject(() => Read(s => s.Cell(2, 3).FormulaA1 = "1+1"), "Excel formulas cannot provide scope metadata");
        await Reject(() => Read(s => s.Cell(1, 1).FormulaA1 = "1+1"), "Excel header formulas are rejected");
        await Reject(() => Read(s => s.Cell(1, 1).Value = "Unknown"), "Excel must match the explicitly selected source mapping");
        await Reject(() => Read(s => s.Cell(1, 5).Value = "Student"), "Duplicate mapped columns are rejected");
        await Reject(() => Read(s => s.Row(2).Clear()), "Empty Excel course lists are rejected");
        await Reject(() => Read(s => s.Cell(2, 3).Value = "17.5"), "Fractional round metadata is rejected");
        await Reject(() => Read(s => { s.Cell(2, 3).Value = 17.5; s.Cell(2, 3).Style.NumberFormat.Format = "0"; }),
            "Excel display formatting cannot round fractional metadata into a valid round ID");
        await Reject(() => Read(s => s.Cell(2, 3).Value = "0"), "Nonpositive round metadata is rejected");
        await Reject(() => Read(s => s.Cell(StudentExcelService.MaxRows + 2, 1).Value = "too-many"), "Excel preview row count is bounded before processing");
        await Reject(() => Read(s => s.Cell(1, 101).Value = "wide"), "Excel preview column count is bounded");
        await Reject(() => Read(map: columns with { SheetName = "Missing" }), "Source worksheet must be explicit");
        await Reject(() => Read(map: columns with { Round = "Student" }), "Unapproved duplicate column mapping is rejected");
        await Reject(() => Read(name: "fake.pdf"), "Course input accepts XLSX only");
        var duplicate = await Read(s => { s.Cell(3, 1).Value = "000123"; s.Cell(3, 2).Value = "Internship"; s.Cell(3, 3).Value = "17"; s.Cell(3, 4).Value = "DEMO_COHORT"; });
        c.That(duplicate.Count == 2, "Excel reader preserves duplicate rows for explicit validation, never silently deduplicates");
        var minimum = await Read(map: new("OfficialSource", "Student"));
        c.That(minimum.Single().SourceModule is null && minimum.Single().SourceRoundId is null, "Excel metadata absent from the selected mapping is never invented from account data");
    }
}

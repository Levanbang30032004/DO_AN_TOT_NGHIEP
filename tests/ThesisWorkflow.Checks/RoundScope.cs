using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ThesisWorkflowChecks;

internal static partial class Entry
{
    private static async Task RoundScope(TestApp app, Checks c, Data f)
    {
        using var student = await c.Login("student");
        async Task<string> Preserved() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Students = await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToArrayAsync(),
            Registrations = await db.ThesisRegistrations.AsNoTracking().OrderBy(r => r.RegistrationId).ToArrayAsync(),
            EnrollmentAudits = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName != "UserSession").OrderBy(l => l.LogId).ToArrayAsync()
        }));
        var baseline = await Preserved();
        var overview = await Use(app, s => s.Reg.ListAsync(f.Student, null, 1));
        c.That(overview.Academic is null && overview.RoundId is null && overview.Rounds.Any(r => r.Id == f.Round), "All-round view has choices without a false academic assessment");
        var html = await student.GetStringAsync(StudentRoot);
        c.That(Checks.Decode(html).Contains("Chọn đợt để xem điều kiện học vụ") && !html.Contains("class=\"workflow-panel wf-academic\""), "Overview asks to choose a round instead of showing unverified academic cards");
        c.That(!Checks.Decode(html).Contains("Chưa chọn đúng học phần và đợt") && !Checks.Decode(html).Contains("Chương trình chưa được đối chiếu"), "Overview no longer displays the round-zero error or misleading program warning");
        c.That(html.IndexOf("id=\"roundId\"", StringComparison.Ordinal) < html.IndexOf("data-group-id", StringComparison.Ordinal), "Round selector is shown before the group list");
        var selected = await Use(app, s => s.Reg.ListAsync(f.Student, f.Round, 1));
        c.That(selected.Academic is { CanRegister: true, ProgramLabel: not null } && selected.RoundId == f.Round, "Selected allowed round assesses the correct existing official enrollment and program");
        html = await student.GetStringAsync(StudentRoot + "?roundId=" + f.Round);
        c.That(html.Contains("class=\"workflow-panel wf-academic\"") && Checks.Decode(html).Contains("Đủ điều kiện học vụ"), "Selected round renders the verified academic assessment");
        foreach (var id in new[] { 0, -1, int.MaxValue, f.OtherRound }) {
            c.That((await student.GetAsync(StudentRoot + "?roundId=" + id)).StatusCode == HttpStatusCode.NotFound, "Unknown or out-of-scope round cannot be used for assessment: " + id);
        }
        app.UseAcceptedThesisEnrollments = false;
        try {
            selected = await Use(app, s => s.Reg.ListAsync(f.Student, f.Round, 1));
            c.That(selected.Academic is { CanRegister: false, ProgramLabel: null }, "Missing official enrollment remains unconfirmed after selecting a valid round");
            html = await student.GetStringAsync(StudentRoot + "?roundId=" + f.Round);
            c.That(Checks.Decode(html).Contains("Không có tên trong danh sách học phần") && !Checks.Decode(html).Contains("Chưa chọn đúng học phần và đợt"), "Missing enrollment is distinguished from not selecting a round");
        } finally { app.UseAcceptedThesisEnrollments = true; }
        var preference = await Use(app, s => s.Reg.DetailsAsync(f.Group, f.Student));
        c.That(preference.CanSave && preference.Academic is { CanRegister: true }, "Group preferences still assess their own round and preserve representative permissions");
        c.That(await Preserved() == baseline, "Viewing round scope does not change profiles, registration data or business audit history");
    }
}

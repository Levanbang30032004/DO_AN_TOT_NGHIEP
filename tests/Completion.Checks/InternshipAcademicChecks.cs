using System.Net;
using System.Net.Http.Headers;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task InternshipBrowserFixtures(TestApp app, Fixture f)
    {
        var data = await app.ReadAsync(async db => {
            var round = await db.InternshipRounds.Where(r => r.RoundName == "Completion application round").Select(r => r.InternshipRoundId).SingleAsync();
            var classId = await db.Students.Where(s => s.StudentId == f.Student).Select(s => s.ClassId).SingleAsync();
            var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Student);
            var profiles = new List<Student>();
            foreach (var code in Enumerable.Range(0, 21).Select(i => "BROWSERACADEMIC" + i.ToString("D2")).Concat(["BROWSERDEBT", "BROWSERBELOW", "BROWSERINVALID"])) {
                var student = new Student { StudentCode = code, ClassId = classId, Gpa = code == "BROWSERINVALID" ? null : code == "BROWSERBELOW" ? 1.99m : 2m, AccumulatedCredits = 0 };
                db.Users.Add(new() { FullName = code, Email = code.ToLowerInvariant() + "@example.invalid", PasswordHash = "synthetic-not-a-login",
                    IsActive = true, CreatedAt = app.Clock.GetUtcNow().UtcDateTime, UserRoles = [new() { Role = role }], Student = student });
                profiles.Add(student);
            }
            await db.SaveChangesAsync(); return (Round: round, Profiles: profiles);
        });
        app.InternshipAcademicEvidence[(f.Peer, data.Round)] = null;
        foreach (var student in data.Profiles) app.InternshipAcademicEvidence[(student.StudentId, data.Round)] = student.StudentCode == "BROWSERDEBT"
            ? new(student.StudentId, data.Round, true, "Synthetic Chrome internship evidence", f.Admin, app.Clock.GetUtcNow().AddDays(-1), app.Clock.GetUtcNow().AddDays(10), 1, "browser-v1") : null;
    }

    private sealed class InternshipEvidenceSource : IInternshipAcademicVerificationSource
    {
        public InternshipAcademicVerification? Value { get; set; }
        public InternshipAcademicVerification? Read(int studentId, int roundId) => Value;
    }

    private static async Task InternshipAcademicChecks(Checks c)
    {
        var clock = new ChecksClock();
        var source = new InternshipEvidenceSource();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Internship:Eligibility:Default:MinimumGpa"] = "0", ["Internship:Eligibility:Default:MinimumCredits"] = "9999",
            ["Internship:Eligibility:Rounds:11:MinimumGpa"] = "4", ["Internship:Eligibility:Rounds:11:MinimumCredits"] = "9999"
        }).Build();
        var rule = new InternshipPolicy(configuration, source, clock).ForRound(11);
        var student = new Student { StudentId = 101, StudentCode = "BOUNDARY", Gpa = 2m, AccumulatedCredits = 0,
            Class = new() { Major = new() { DepartmentId = 7 } },
            StudentNavigation = new() { IsActive = true, UserRoles = [new() { Role = new() { RoleCode = AppRoles.Student } }] } };
        var valid = new InternshipAcademicVerification(101, 11, false, "Synthetic authoritative evidence", 1,
            clock.GetUtcNow().AddDays(-1), clock.GetUtcNow().AddDays(1), 1, "internship-v1");
        source.Value = valid;
        foreach (var (gpa, expected) in new (decimal?, bool)[] { (null, false), (-0.01m, false), (1.99m, false), (2m, true), (2.01m, true), (4m, true), (4.01m, false) }) {
            student.Gpa = gpa;
            c.That(rule.Assess(student, 7).CanRegister == expected, "Internship GPA boundary: " + (gpa?.ToString() ?? "missing"));
        }
        student.Gpa = 2m;
        foreach (var credits in new[] { 0, 60, 9999 }) {
            student.AccumulatedCredits = credits;
            c.That(rule.Allows(student, 7), "Accumulated credits do not replace or restrict internship eligibility: " + credits);
        }
        source.Value = null;
        c.That(!rule.Allows(student, 7) && rule.Assess(student, 7).DebtStatus == "Chưa xác minh", "GPA passed without debt evidence is not eligible");
        source.Value = valid with { HasOutstandingCourses = true };
        c.That(!rule.Allows(student, 7) && rule.Assess(student, 7).Reason.Contains("còn nợ môn"), "Verified outstanding course blocks internship registration");
        foreach (var bad in new[] { valid with { StudentId = 102 }, valid with { RoundId = 12 }, valid with { Module = "Thesis" },
            valid with { VerifiedAt = clock.GetUtcNow().AddHours(1) }, valid with { ValidUntil = clock.GetUtcNow() },
            valid with { EvidenceReference = "" }, valid with { VerifiedByUserId = 0 }, valid with { HistoryId = 0 }, valid with { Version = "" } }) {
            source.Value = bad;
            c.That(!rule.Allows(student, 7), "Invalid/scoped internship evidence never grants eligibility: " + bad);
        }
        source.Value = valid;
        student.StudentNavigation.IsActive = false;
        c.That(!rule.Allows(student, 7), "Inactive Student is blocked despite valid GPA and evidence");
        student.StudentNavigation.IsActive = true;
        c.That(!rule.Allows(student, 8), "Another department is blocked despite valid GPA and evidence");
        student.StudentNavigation.UserRoles.Clear();
        c.That(!rule.Allows(student, 7), "A Student profile without current Student role is blocked");
        c.That(new InternshipPolicy(configuration).ForRound(11).Assess(student, 7).DebtStatus == "Chưa xác minh", "Default production internship source never assumes absence of debt");

        using var app = new TestApp(); // No evidence enabled by default, including when thesis fixtures are verified.
        app.UseVerifiedThesisFixtures = true;
        app.AdditionalConfiguration["Internship:FileDirectory"] = Path.Combine(app.TempRoot, "internship");
        await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? Task.FromResult(0) : throw new InvalidOperationException("RAM only"));
        await app.SeedAsync();
        var f = await app.ReadAsync(async db => {
            var profile = await db.Students.Include(s => s.StudentNavigation).Include(s => s.Class).ThenInclude(cl => cl.Major)
                .SingleAsync(s => s.StudentNavigation.Email == "student@example.invalid");
            profile.Gpa = 2m; profile.AccumulatedCredits = 0;
            var employerId = await db.Companies.Select(co => co.CompanyId).SingleAsync();
            var now = app.Clock.GetUtcNow().UtcDateTime;
            var term = new AcademicTerm { TermName = "Synthetic internship academic term", AcademicYear = "2026-2027", Semester = 1,
                StartDate = DateOnly.FromDateTime(now.AddDays(-30)), EndDate = DateOnly.FromDateTime(now.AddDays(90)) };
            var round = new InternshipRound { Term = term, DepartmentId = profile.Class.Major.DepartmentId,
                RoundName = "Academic internship audit", Status = "Draft", RegistrationStart = now.AddDays(-1), RegistrationEnd = now.AddDays(3),
                InternshipStart = DateOnly.FromDateTime(now.AddDays(4)), InternshipEnd = DateOnly.FromDateTime(now.AddDays(40)) };
            var position = new InternshipPosition { InternshipRound = round, CompanyId = employerId, Title = "Academic audit position", Description = "Synthetic",
                Requirements = "Synthetic", Quota = 3, Deadline = now.AddDays(2), ApprovalStatus = "Approved", CreatedAt = now };
            db.InternshipPositions.Add(position); await db.SaveChangesAsync();
            return (Student: profile.StudentId, Round: round.InternshipRoundId, Position: position.PositionId, Department: round.DepartmentId,
                Admin: await db.Users.Where(u => u.Email == "admin@example.invalid").Select(u => u.UserId).SingleAsync(), Class: profile.ClassId, Employer: employerId);
        });
        var checks = new Checks(app, c);
        using var admin = await checks.Login("admin"); using var client = await checks.Login("student"); using var employer = await checks.Login("employer");
        using var guest = app.Client();
        var overview = "/Admin/RoundReadiness?module=Internship&id=" + f.Round;
        var preview = await Use<RoundReadinessService, RoundReadinessViewModel>(app, s => s.PreviewAsync("Internship", f.Round, new(f.Admin, AppRoles.Admin)));
        c.That(preview.CanOpen && preview.OfficiallyEligible == 0 && preview.PendingVerification > 0, "A valid round can open while student academic verification is pending");
        c.That(Checks.Denied(await client.GetAsync(overview)) && Checks.Denied(await employer.GetAsync(overview)) && Checks.Denied(await guest.GetAsync(overview)), "Academic roster is Admin-only");
        var row = (await Use<InternshipRoundService, InternshipPage<InternshipRoundRow>>(app, s => s.ListAsync(new(f.Admin, AppRoles.Admin), "Academic internship audit", 1))).Rows.Single();
        c.That(Checks.Denied(await client.PostAsync("/Admin/InternshipRounds/SetStatus/" + f.Round, Checks.Form())), "Student cannot open a round");
        c.That(Checks.Redirect(await Checks.Post(admin, "/Admin/InternshipRounds", "/Admin/InternshipRounds/SetStatus/" + f.Round,
            new() { ["Version"] = row.Version, ["Decision"] = "Open" })), "Admin opens a valid round without old GPA/credit configuration");
        var notices = await app.ReadAsync(db => db.Notifications.Where(n => n.RecipientUserId == f.Student && n.TargetUrl == "/Student/Internships?roundId=" + f.Round).Select(n => n.Message).ToArrayAsync());
        c.That(notices.Length == 1 && notices[0].Contains("chưa phải xác nhận đủ điều kiện"), "Pending-verification Student receives an informative schedule, never an eligibility certification");
        c.That((await Use<NotificationRecipientResolver, int[]>(app, s => s.EligibleInternshipStudentsAsync(f.Round, null, app.Clock.GetUtcNow().UtcDateTime))).Length == 0,
            "Unverified students are excluded from eligible application/deadline notifications");

        var apply = "/Student/Internships/Apply/" + f.Position;
        async Task<HttpResponseMessage> Submit(string? tokenPage = null)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(Checks.Token(await client.GetStringAsync(tokenPage ?? apply))), "__RequestVerificationToken");
            form.Add(new StringContent("false"), "HasOutstandingCourses"); form.Add(new StringContent("true"), "CanRegister");
            form.Add(new StringContent("4"), "Gpa"); form.Add(new StringContent("99999"), "AccumulatedCredits");
            var cv = new ByteArrayContent("%PDF-1.7\nSynthetic internship audit\n%%EOF"u8.ToArray());
            cv.Headers.ContentType = new MediaTypeHeaderValue("application/pdf"); form.Add(cv, "Cv", "synthetic.pdf");
            return await client.PostAsync(apply, form);
        }
        var denied = await Submit();
        c.That(denied.StatusCode == HttpStatusCode.UnprocessableEntity && Checks.Decode(await denied.Content.ReadAsStringAsync()).Contains("Chưa có xác minh"), "Direct forged POST cannot substitute GPA/credits or claim no debt");
        c.That(await app.ReadAsync(db => db.InternshipApplications.CountAsync()) == 0, "Unknown evidence creates no application even when thesis fixture evidence exists");
        var evidence = new InternshipAcademicVerification(f.Student, f.Round, true, "Synthetic internship-only evidence", f.Admin,
            app.Clock.GetUtcNow().AddDays(-1), app.Clock.GetUtcNow().AddDays(10), 1, "audit-v1");
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = evidence;
        c.That((await Submit()).StatusCode == HttpStatusCode.UnprocessableEntity, "POST rejects verified outstanding courses");
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = evidence with { HasOutstandingCourses = false, Module = "Thesis" };
        c.That((await Submit()).StatusCode == HttpStatusCode.UnprocessableEntity, "Thesis-labelled evidence cannot authorize internship registration");
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = evidence with { HasOutstandingCourses = false };
        foreach (var beforeStart in new[] { true, false }) {
            var now = app.Clock.GetUtcNow().UtcDateTime;
            await app.ReadAsync(async db => { var r = (await db.InternshipRounds.FindAsync(f.Round))!;
                r.RegistrationStart = now.AddDays(beforeStart ? 1 : -3); r.RegistrationEnd = beforeStart ? now.AddDays(3) : now.AddMinutes(-1);
                await db.SaveChangesAsync(); return 0; });
            try {
                try {
                    await Use<InternshipRecruitmentService, int>(app, s => s.ApplyAsync(f.Position, new(), new(f.Student, AppRoles.Student)));
                    c.That(false, "Registration outside its window must be rejected");
                } catch (InternshipRuleException error) {
                    c.That(error.Status == 422 && error.Message.Contains("hết hạn"), "Service rejects application outside the registration window: beforeStart=" + beforeStart);
                }
                c.That((await Submit("/Student/Internships")).StatusCode == HttpStatusCode.NotFound,
                    "HTTP does not expose the application form for a round outside its registration window: beforeStart=" + beforeStart);
            } finally {
                await app.ReadAsync(async db => { var r = (await db.InternshipRounds.FindAsync(f.Round))!;
                    r.RegistrationStart = now.AddDays(-1); r.RegistrationEnd = now.AddDays(3); await db.SaveChangesAsync(); return 0; });
            }
        }
        c.That(Checks.Redirect(await Submit()), "GPA exactly 2.0, zero credits and verified absence of debt allow application");
        c.That(await app.ReadAsync(db => db.Students.AnyAsync(s => s.StudentId == f.Student && s.Gpa == 2m && s.AccumulatedCredits == 0)), "Forged application fields never change academic profile data");
        var application = await app.ReadAsync(db => db.InternshipApplications.Select(a => a.ApplicationId).SingleAsync());
        var applicationUrl = "/Employer/Internships/Applications";
        var decision = "/Employer/Internships/Decide/" + application;
        async Task<HttpResponseMessage> Accept() => await Checks.Post(employer, applicationUrl, decision,
            new() { ["Version"] = (await Use<InternshipRecruitmentService, InternshipPage<InternshipApplicationRow>>(app,
                s => s.ApplicationsAsync(new(f.Employer, AppRoles.Employer), null, null, 1))).Rows.Single().Version, ["Decision"] = "Confirmed" });
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = null;
        c.That((await Accept()).StatusCode == HttpStatusCode.UnprocessableEntity, "Employer acceptance rechecks current evidence after application");
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = evidence;
        c.That((await Accept()).StatusCode == HttpStatusCode.UnprocessableEntity, "Newly recorded outstanding courses prevent acceptance");
        c.That(await app.ReadAsync(db => db.InternshipPlacements.CountAsync()) == 0, "Rejected acceptance creates no placement");
        app.InternshipAcademicEvidence[(f.Student, f.Round)] = evidence with { HasOutstandingCourses = false };
        c.That(Checks.Redirect(await Accept()), "Verified current internship evidence permits the existing acceptance workflow");

        await app.ReadAsync(async db => {
            var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Student);
            for (var i = 0; i < 21; i++) db.Users.Add(new() { FullName = "Academic roster " + i.ToString("D2"), Email = "academic-roster-" + i + "@example.invalid",
                PasswordHash = "synthetic-not-a-login", IsActive = i != 20, CreatedAt = app.Clock.GetUtcNow().UtcDateTime,
                UserRoles = [new() { Role = role }], Student = new() { StudentCode = "ACADEMIC" + i.ToString("D2"), ClassId = f.Class, Gpa = 2m, AccumulatedCredits = 0 } });
            await db.SaveChangesAsync(); return 0;
        });
        var first = await Use<RoundReadinessService, RoundReadinessViewModel>(app, s => s.PreviewAsync("Internship", f.Round, new(f.Admin, AppRoles.Admin), "Pending", 1, "ACADEMIC"));
        var second = await Use<RoundReadinessService, RoundReadinessViewModel>(app, s => s.PreviewAsync("Internship", f.Round, new(f.Admin, AppRoles.Admin), "Pending", 2, "ACADEMIC"));
        c.That(first.AcademicTotal == 21 && first.InternshipAcademicRows.Count == 20 && second.InternshipAcademicRows.Count == 1, "Academic search/filter/paging runs on the server and preserves all matching profiles");
        c.That(second.InternshipAcademicRows.Single().Assessment.Reason.Contains("đang hoạt động"), "Inactive profile remains visible with its blocking reason");
        var roster = Checks.Decode(await admin.GetStringAsync(overview + "&academic=Pending&search=ACADEMIC"));
        c.That(roster.Contains("Chưa xác minh nợ môn") && roster.Contains("search=ACADEMIC") && roster.Contains("Trang sau"), "Roster HTML explains debt and retains search/filter in pagination links");
        c.That((await admin.GetAsync(overview + "&academic=forged")).StatusCode == HttpStatusCode.BadRequest, "Unknown academic filters are rejected by the server");
    }
}

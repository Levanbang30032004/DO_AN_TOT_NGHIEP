using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Stage1Checks;

// Synthetic rows only verify the dashboards already present in Stage 1; no workflow implementation.
internal static class DataScopes
{
    public static async Task Run(Checks c)
    {
        var lecturer = await c.Id("lecturer"); var otherLecturer = await c.Id("new-lecturer");
        var student = await c.Id("student"); var otherStudent = await c.Id("student2");
        var company = await c.Id("employer"); var otherCompany = await c.Id("pending-approve");
        await c.App.ReadAsync(async db => {
            var term = await db.AcademicTerms.OrderBy(t => t.TermId).FirstAsync();
            var dept = await db.Departments.Where(d => d.DepartmentCode == "DA").SingleAsync();
            var now = DateTime.UtcNow;
            var thesis = new ThesisRound { TermId = term.TermId, DepartmentId = dept.DepartmentId, RoundName = "Scope fixture thesis",
                MaxGroupSize = 3, TopicProposalEnd = now.AddDays(1), RegistrationStart = now.AddDays(2), RegistrationEnd = now.AddDays(3), Status = "Open" };
            db.ThesisGroups.AddRange(
                new ThesisGroup { ThesisRound = thesis, GroupName = "OWN_GUIDE_GROUP", GroupType = "Group", Status = "Forming", SupervisorLecturerId = lecturer, ReviewerLecturerId = otherLecturer, CreatedAt = now },
                new ThesisGroup { ThesisRound = thesis, GroupName = "OWN_REVIEW_GROUP", GroupType = "Group", Status = "Forming", SupervisorLecturerId = otherLecturer, ReviewerLecturerId = lecturer, CreatedAt = now },
                new ThesisGroup { ThesisRound = thesis, GroupName = "UNRELATED_GROUP", GroupType = "Group", Status = "Forming", SupervisorLecturerId = otherLecturer, CreatedAt = now });
            var internship = new InternshipRound { TermId = term.TermId, DepartmentId = dept.DepartmentId, RoundName = "Scope fixture internship",
                RegistrationStart = now, RegistrationEnd = now.AddDays(7), InternshipStart = DateOnly.FromDateTime(now.AddDays(8)),
                InternshipEnd = DateOnly.FromDateTime(now.AddDays(30)), Status = "Open" };
            var own = new InternshipPosition { InternshipRound = internship, CompanyId = company, Title = "OWN_VACANCY", Description = "Fixture", Requirements = "Fixture", Quota = 1, Deadline = now.AddDays(7), ApprovalStatus = "Approved", CreatedAt = now };
            var other = new InternshipPosition { InternshipRound = internship, CompanyId = otherCompany, Title = "OTHER_VACANCY", Description = "Fixture", Requirements = "Fixture", Quota = 1, Deadline = now.AddDays(7), ApprovalStatus = "Approved", CreatedAt = now };
            db.InternshipApplications.AddRange(new InternshipApplication { Position = own, StudentId = student, CvFileUrl = "fixture-only.pdf", AppliedAt = now, Status = "Pending" },
                new InternshipApplication { Position = other, StudentId = otherStudent, CvFileUrl = "fixture-only.pdf", AppliedAt = now, Status = "Pending" });
            await db.SaveChangesAsync(); return 0;
        });
        using var lect = await c.Login("lecturer");
        var lecturerPage = await lect.GetStringAsync("/Lecturer?userId=" + otherLecturer);
        c.That(lecturerPage.Contains("OWN_GUIDE_GROUP") && lecturerPage.Contains("OWN_REVIEW_GROUP") && !lecturerPage.Contains("UNRELATED_GROUP"),
            "Lecturer dashboard shows only assigned supervision/review groups even with another ID in the URL");
        using (var scope = c.App.Services.CreateScope())
        {
            var model = await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(AppRoles.Lecturer, lecturer);
            c.That(model.Metrics.Single(metric => metric.Label == "Nhóm được hướng dẫn").Value == 1 &&
                model.Metrics.Single(metric => metric.Label == "Nhóm được phản biện").Value == 1, "Lecturer counts follow actual assignment IDs");
        }
        using var employer = await c.Login("employer");
        var employerPage = await employer.GetStringAsync("/Employer?companyId=" + otherCompany);
        c.That(employerPage.Contains("OWN_VACANCY") && !employerPage.Contains("OTHER_VACANCY"), "Employer cannot use a query-string company ID to see another company's applicants");
        using var stud = await c.Login("student");
        var studentPage = await stud.GetStringAsync("/Student?userId=" + otherStudent);
        c.That(studentPage.Contains("OWN_VACANCY") && !studentPage.Contains("OTHER_VACANCY"), "Student dashboard shows only its own applications");
    }
}

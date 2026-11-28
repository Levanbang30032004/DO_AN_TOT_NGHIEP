using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Student.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Student.Services;

public sealed class AcademicEligibilityService(DoAnDbContext db, InternshipPolicy internship, ThesisEligibilityPolicy thesis, TimeProvider clock)
{
    public async Task<AcademicEligibilityViewModel> LoadAsync(int userId, string module, int? roundId)
    {
        await InternshipSupport.AuthorizeAsync(db, new(userId, AppRoles.Student), AppRoles.Student);
        InternshipSupport.Require(module is "Internship" or "Thesis", "Không tìm thấy học phần.", 404);
        var student = await db.Students.AsNoTracking().Include(s => s.Class).ThenInclude(c => c.Major)
            .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .SingleAsync(s => s.StudentId == userId);
        var departmentId = student.Class.Major.DepartmentId;
        var rounds = module == "Internship"
            ? await db.InternshipRounds.AsNoTracking().Where(r => r.DepartmentId == departmentId && r.Status != "Draft")
                .OrderByDescending(r => r.InternshipRoundId).Select(r => new AcademicRoundChoice(r.InternshipRoundId, r.RoundName)).ToArrayAsync()
            : await db.ThesisRounds.AsNoTracking().Where(r => r.DepartmentId == departmentId && r.Status != "Draft")
                .OrderByDescending(r => r.ThesisRoundId).Select(r => new AcademicRoundChoice(r.ThesisRoundId, r.RoundName)).ToArrayAsync();
        InternshipSupport.Require(roundId is null || rounds.Any(r => r.Id == roundId), "Không tìm thấy đợt trong phạm vi được phép.", 404);
        var selected = roundId.HasValue ? rounds.Single(r => r.Id == roundId) : null;
        var now = clock.GetUtcNow().UtcDateTime;
        var open = selected is not null && (module == "Internship"
            ? await db.InternshipRounds.AnyAsync(r => r.InternshipRoundId == selected.Id && r.Status == "Open" && r.RegistrationStart <= now && r.RegistrationEnd >= now)
            : await db.ThesisRounds.AnyAsync(r => r.ThesisRoundId == selected.Id && r.Status == "Open" && r.RegistrationStart <= now && r.RegistrationEnd >= now));
        var assessment = selected is null ? null : module == "Internship"
            ? internship.ForRound(selected.Id).Assess(student, departmentId) : thesis.ForRound(selected.Id).Assess(student, departmentId);
        var currentProgram=db.Stage3Enabled?await db.Students.AsNoTracking().Where(s=>s.StudentId==userId&&s.TrainingProgramVersionId!=null)
            .Select(s=>new StudentTrainingProgram(s.TrainingProgramVersion!.Cohort.CohortCode+" · "+s.TrainingProgramVersion.ProgramCode+" · phiên bản "+s.TrainingProgramVersion.VersionNumber,
                s.TrainingProgramVersion.InternshipCredits,s.TrainingProgramVersion.ThesisCredits)).SingleOrDefaultAsync():null;
        return new(module, roundId, selected?.Name, student.StudentCode, student.StudentNavigation.FullName, student.Class.ClassName, assessment, open, rounds){CurrentProgram=currentProgram};
    }
}

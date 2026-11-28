using DoAnTotNghiep.Data;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

// Request-scoped round snapshots: Assess loops share one query, never one query per student.
public sealed class SqlCourseEnrollmentSource(DoAnDbContext db) : ICourseEnrollmentSource
{
    private readonly Dictionary<(string,int),Dictionary<int,OfficialCourseEnrollment[]>> rounds = new();
    public void Invalidate() => rounds.Clear();
    public CourseEnrollmentLookup Read(int studentId, string module, int roundId)
    {
        if (!db.Stage3Enabled) return new(false,[]);
        if (!rounds.TryGetValue((module,roundId),out var students))
        {
            var rows=db.CourseEnrollments.AsNoTracking().Where(e=>module=="Internship" ? e.InternshipRoundId==roundId : e.ThesisRoundId==roundId)
                .Select(e=>new {e.EnrollmentId,e.StudentId,e.ScopeId,e.BatchId,e.RegistrationStatus,e.RowVersion,
                    Department=e.Scope.ProgramVersion.Major.DepartmentId,
                    Cohort=e.Student.TrainingProgramVersion==null?"":e.Student.TrainingProgramVersion.Cohort.CohortCode,
                    ScopeCohort=e.Scope.ProgramVersion.Cohort.CohortCode,
                    StudentProgram=e.Student.TrainingProgramVersionId,
                    ScopeProgram=e.Scope.ProgramVersionId,e.Scope.ProgramVersion.MajorId,e.Scope.ProgramVersion.ProgramCode,
                    e.Scope.ProgramVersion.VersionNumber,e.Scope.ProgramVersion.InternshipCredits,e.Scope.ProgramVersion.ThesisCredits,
                    e.Batch.SourceReference,e.Batch.ConfirmedByUserId,e.Batch.ConfirmedAt}).ToArray();
            students=rows.GroupBy(r=>r.StudentId).ToDictionary(g=>g.Key,g=>g.Select(r=>new OfficialCourseEnrollment(
                r.EnrollmentId,r.StudentId,module,roundId,r.Department,r.Cohort,[r.ScopeCohort],true,r.BatchId,r.SourceReference,
                r.ConfirmedByUserId,new DateTimeOffset(DateTime.SpecifyKind(r.ConfirmedAt,DateTimeKind.Utc)),
                Convert.ToHexString(r.RowVersion)+":"+r.StudentProgram,r.RegistrationStatus) {
                    Program=new(r.StudentProgram??0,r.ScopeProgram,r.MajorId,r.ProgramCode,r.VersionNumber,r.InternshipCredits??0,r.ThesisCredits??0)
                }).ToArray());
            rounds[(module,roundId)]=students;
        }
        return new(true,students.GetValueOrDefault(studentId)??[]);
    }
}

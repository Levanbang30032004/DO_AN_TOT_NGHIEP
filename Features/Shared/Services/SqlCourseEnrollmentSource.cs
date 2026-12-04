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
            // Fetch narrow, bounded round data rather than one join across both
            // student/scope program graphs plus cohort, major and accepted batch.
            // The original query required an ~8 MiB SQL memory grant on main.
            var rows=db.CourseEnrollments.AsNoTracking()
                .Where(e=>module=="Internship" ? e.InternshipRoundId==roundId : e.ThesisRoundId==roundId)
                .Select(e=>new {e.EnrollmentId,e.StudentId,e.ScopeId,e.BatchId,e.RegistrationStatus,e.RowVersion,
                    StudentProgram=e.Student.TrainingProgramVersionId}).ToArray();
            if(rows.Length==0){students=new();rounds[(module,roundId)]=students;return new(true,[]);}
            var scopeIds=rows.Select(r=>r.ScopeId).Distinct().ToArray();
            var scopes=db.RoundTrainingScopes.AsNoTracking().Where(s=>scopeIds.Contains(s.ScopeId))
                .Select(s=>new{s.ScopeId,s.ProgramVersionId}).ToDictionary(s=>s.ScopeId);
            var programIds=rows.Where(r=>r.StudentProgram.HasValue).Select(r=>r.StudentProgram!.Value)
                .Concat(scopes.Values.Select(s=>s.ProgramVersionId)).Distinct().ToArray();
            var programs=db.TrainingProgramVersions.AsNoTracking()
                .Where(p=>programIds.Contains(p.ProgramVersionId)).Select(p=>new{
                    p.ProgramVersionId,p.MajorId,p.ProgramCode,p.VersionNumber,p.InternshipCredits,p.ThesisCredits,
                    p.Major.DepartmentId,p.Cohort.CohortCode}).ToDictionary(p=>p.ProgramVersionId);
            var batchIds=rows.Select(r=>r.BatchId).Distinct().ToArray();
            var batches=db.CourseEnrollmentBatches.AsNoTracking().Where(b=>batchIds.Contains(b.BatchId))
                .Select(b=>new{b.BatchId,b.SourceReference,b.ConfirmedByUserId,b.ConfirmedAt}).ToDictionary(b=>b.BatchId);
            students=rows.GroupBy(r=>r.StudentId).ToDictionary(g=>g.Key,g=>g.Select(r=>{
                var scope=scopes[r.ScopeId];var program=programs[scope.ProgramVersionId];var batch=batches[r.BatchId];
                var cohort=r.StudentProgram is int studentProgram&&programs.TryGetValue(studentProgram,out var mapped)?mapped.CohortCode:"";
                return new OfficialCourseEnrollment(
                    r.EnrollmentId,r.StudentId,module,roundId,program.DepartmentId,cohort,[program.CohortCode],true,r.BatchId,batch.SourceReference,
                    batch.ConfirmedByUserId,new DateTimeOffset(DateTime.SpecifyKind(batch.ConfirmedAt,DateTimeKind.Utc)),
                    Convert.ToHexString(r.RowVersion)+":"+r.StudentProgram,r.RegistrationStatus){
                        Program=new(r.StudentProgram??0,scope.ProgramVersionId,program.MajorId,program.ProgramCode,program.VersionNumber,program.InternshipCredits??0,program.ThesisCredits??0)
                    };
            }).ToArray());
            rounds[(module,roundId)]=students;
        }
        return new(true,students.GetValueOrDefault(studentId)??[]);
    }
}

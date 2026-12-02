using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class CourseEnrollmentPreparationService
{
    private sealed record Evaluation(CoursePreparationRow[] Rows,CourseEnrollmentIssue[] Errors,string Fingerprint);
    private async Task<Evaluation> EvaluateAsync(string module,int roundId,int scopeId,IReadOnlyList<CourseEnrollmentInput> input,(string Name,int DepartmentId,string Department)? knownRound=null)
    {
        var round=knownRound??await RoundAsync(module,roundId);
        CourseEnrollmentScope scope=new(module,roundId,round.DepartmentId,[],IsApproved:false);
        string scopeVersion="unavailable";
        if(db.Stage3Enabled) {
            var selected=await db.RoundTrainingScopes.AsNoTracking().Where(s=>s.ScopeId==scopeId)
                .Select(s=>new{s.ScopeId,s.InternshipRoundId,s.ThesisRoundId,s.ProgramVersionId,s.ProgramVersion.MajorId,s.ProgramVersion.Major.DepartmentId,
                    s.ProgramVersion.Cohort.CohortCode,s.ProgramVersion.Cohort.IsActive,s.ProgramVersion.Status,ScopeVersion=s.RowVersion,ProgramVersion=s.ProgramVersion.RowVersion,
                    CohortVersion=s.ProgramVersion.Cohort.RowVersion,
                    RoundStatus=s.InternshipRoundId!=null?s.InternshipRound!.Status:s.ThesisRound!.Status,
                    Start=s.InternshipRoundId!=null?s.InternshipRound!.RegistrationStart:s.ThesisRound!.RegistrationStart,
                    End=s.InternshipRoundId!=null?s.InternshipRound!.RegistrationEnd:s.ThesisRound!.RegistrationEnd}).SingleOrDefaultAsync();
            InternshipSupport.Require(selected!=null,"Chọn phạm vi chương trình đã duyệt đúng học phần và đợt.");
            var scopeRound=module=="Internship"?selected!.InternshipRoundId:selected!.ThesisRoundId;
            InternshipSupport.Require(scopeRound==roundId,$"Phạm vi #{scopeId} không thuộc đợt #{roundId} của học phần đang chọn. Hãy chọn lại phạm vi đúng đợt.");
            InternshipSupport.Require(selected.IsActive&&selected.Status=="Approved"&&selected.DepartmentId==round.DepartmentId,"Phạm vi cần có chương trình đã duyệt còn hoạt động và cùng khoa với đợt.");
            scope=new(module,roundId,round.DepartmentId,[selected!.CohortCode],true,selected.MajorId,selected.ProgramVersionId);
            scopeVersion=ManagementSupport.Version(selected);
        }
        var references=new List<PreparationReference>();
        var codes=input.Select(r=>r.StudentCode?.Trim().ToUpperInvariant()).Where(c=>!string.IsNullOrEmpty(c)&&c.Length<=20).Distinct().ToArray();
        foreach(var batch in codes.Chunk(500)) {
            var query=db.Students.AsNoTracking().Where(s=>batch.Contains(s.StudentCode.ToUpper()));
            references.AddRange(db.Stage3Enabled
                ?await query.Select(s=>new PreparationReference(new CourseEnrollmentStudentReference(s.StudentId,s.StudentCode,s.Class.Major.DepartmentId,
                    s.TrainingProgramVersion==null?null:s.TrainingProgramVersion.Cohort.CohortCode,s.StudentNavigation.IsActive,
                    s.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==DoAnTotNghiep.Security.AppRoles.Student),s.Gpa,s.Class.MajorId,s.TrainingProgramVersionId),s.StudentNavigation.FullName,s.Class.ClassName)).ToArrayAsync()
                :await query.Select(s=>new PreparationReference(new CourseEnrollmentStudentReference(s.StudentId,s.StudentCode,s.Class.Major.DepartmentId,
                    null,s.StudentNavigation.IsActive,s.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==DoAnTotNghiep.Security.AppRoles.Student),s.Gpa,s.Class.MajorId,null),s.StudentNavigation.FullName,s.Class.ClassName)).ToArrayAsync());
        }
        var existing=db.Stage3Enabled?await db.CourseEnrollments.AsNoTracking().Where(e=>module=="Internship"?e.InternshipRoundId==roundId:e.ThesisRoundId==roundId)
            .Select(e=>new CourseEnrollmentKey(e.StudentId,module,roundId)).ToArrayAsync():[];
        var result=validator.Validate(scope,input,references.Select(r=>r.Student).ToArray(),existing);
        var byId=references.DistinctBy(r=>r.Student.StudentId).ToDictionary(r=>r.Student.StudentId);
        var rows=result.Rows.Select(r=> {var reference=r.StudentId.HasValue?byId.GetValueOrDefault(r.StudentId.Value):null;return new CoursePreparationRow(r,reference?.Name,reference?.ClassName);}).ToArray();
        var errors=db.Stage3Enabled?result.Errors.ToArray():result.Errors.Append(new CourseEnrollmentIssue("StorageUnavailable","Chưa tích hợp nguồn danh sách học phần chính thức và phạm vi chương trình đã duyệt. Kết quả này chỉ chuẩn bị dữ liệu; chưa xác nhận tiếp nhận và chưa cấp quyền đăng ký.")).ToArray();
        var fingerprint=ManagementSupport.Version(new{Scope=scopeVersion,References=references.Select(r=>r.Student).OrderBy(s=>s.StudentId),Existing=existing.OrderBy(e=>e.StudentId)});
        return new(rows,errors,fingerprint);
    }
    public async Task<CoursePreparationSnapshot> RevalidateAsync(Guid token,int actorId)
    {
        var snapshot=await SnapshotAsync(token,actorId);
        InternshipSupport.Require(db.Stage3Enabled&&snapshot.CanConfirm,"Kết quả chưa đủ dữ liệu để xác nhận tiếp nhận.");
        if(snapshot.InputKind=="Existing") {
            var selected=await ExistingStudentQuery.ResolveAsync(db,new(){StudentIds=snapshot.SelectedStudentIds});
            InternshipSupport.Require(ManagementSupport.Version(selected.OrderBy(s=>s.Id))==snapshot.SelectionFingerprint,"Hồ sơ trong danh sách đã chọn đã thay đổi. Hãy xem trước lại.",409);
        }
        Evaluation current;
        try {current=await EvaluateAsync(snapshot.Module,snapshot.RoundId,snapshot.ScopeId,snapshot.InputRows);}
        catch(InternshipRuleException e)when(e.Status==422){throw new InternshipRuleException("Phạm vi chương trình đã thay đổi. Hãy xem trước lại.",409);}
        InternshipSupport.Require(current.Fingerprint==snapshot.ReferenceFingerprint&&current.Errors.Length==0&&current.Rows.All(r=>r.Validation.IsValidData),"Dữ liệu sinh viên, GPA, chương trình, đợt hoặc danh sách đã thay đổi. Hãy xem trước lại.",409);
        return snapshot;
    }
}

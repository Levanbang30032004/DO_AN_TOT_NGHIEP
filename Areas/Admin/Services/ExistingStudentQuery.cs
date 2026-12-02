using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Shared read query; callers must authorize Admin before using it. Never infers enrollment from accounts.
internal static class ExistingStudentQuery
{
    private static IQueryable<Student> Query(DoAnDbContext db,ExistingStudentFilter f,int? programId=null)
    {
        InternshipSupport.Validate(f);
        InternshipSupport.Require(f.MappingStatus is null or "" or "Mapped" or "Unmapped","Trạng thái đối chiếu không hợp lệ.",400);
        var q=db.Students.AsNoTracking().AsQueryable();
        // Only trusted service callers supply this restriction, never a posted program ID.
        if(programId.HasValue)q=q.Where(s=>s.TrainingProgramVersionId==programId.Value);
        var search=InternshipSupport.Search(f.Search); var cohort=f.Cohort?.Trim();
        if(search is not null)q=q.Where(s=>s.StudentCode.Contains(search)||s.StudentNavigation.FullName.Contains(search)||s.Class.ClassName.Contains(search));
        if(!string.IsNullOrEmpty(cohort))q=q.Where(s=>s.Class.CohortYear==cohort);
        if(f.DepartmentId.HasValue)q=q.Where(s=>s.Class.Major.DepartmentId==f.DepartmentId);
        if(f.MajorId.HasValue)q=q.Where(s=>s.Class.MajorId==f.MajorId);
        if(f.ClassId.HasValue)q=q.Where(s=>s.ClassId==f.ClassId);
        if(f.MappingStatus=="Mapped")q=q.Where(s=>s.TrainingProgramVersionId!=null);
        if(f.MappingStatus=="Unmapped")q=q.Where(s=>s.TrainingProgramVersionId==null);
        return q;
    }
    private static IQueryable<ExistingStudentRow> Rows(IQueryable<Student> q)=>q.OrderBy(s=>s.StudentCode).ThenBy(s=>s.StudentId)
        .Select(s=>new ExistingStudentRow(s.StudentId,s.StudentCode,s.StudentNavigation.FullName,s.ClassId,s.Class.ClassName,s.Class.CohortYear,
            s.Class.MajorId,s.Class.Major.MajorName,s.Class.Major.DepartmentId,s.Class.Major.Department.DepartmentName,
            s.TrainingProgramVersionId,s.TrainingProgramVersion==null?null:s.TrainingProgramVersion.ProgramCode+" v"+s.TrainingProgramVersion.VersionNumber,
            s.Gpa,s.StudentNavigation.IsActive,s.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Student")));
    public static async Task<ExistingStudentPage> PageAsync(DoAnDbContext db,ExistingStudentFilter filter,int page,string endpoint,int? programId=null)
    {
        var q=Query(db,filter,programId);var total=await q.CountAsync();page=InternshipSupport.Page(page,total);
        return new(filter,page,total,await Rows(q).Skip((page-1)*20).Take(20).ToArrayAsync(),
            await db.Classes.AsNoTracking().Where(c=>c.CohortYear!=null&&c.CohortYear!="").Select(c=>c.CohortYear!).Distinct().OrderBy(c=>c).ToArrayAsync(),
            await db.Departments.AsNoTracking().OrderBy(d=>d.DepartmentName).Select(d=>new TrainingChoice(d.DepartmentId,d.DepartmentName)).ToArrayAsync(),
            await db.Majors.AsNoTracking().OrderBy(m=>m.MajorName).Select(m=>new TrainingChoice(m.MajorId,m.MajorName)).ToArrayAsync(),
            await db.Classes.AsNoTracking().OrderBy(c=>c.ClassName).Select(c=>new TrainingChoice(c.ClassId,c.ClassName)).ToArrayAsync()){Endpoint=endpoint};
    }
    public static async Task<ExistingStudentRow[]> ResolveAsync(DoAnDbContext db,ExistingStudentSelection selection,int? programId=null)
    {
        var q=Query(db,selection.Filter,programId);
        InternshipSupport.Require(selection.StudentIds.Length<=10000&&selection.ExcludedIds.Length<=10000,"Lựa chọn vượt giới hạn 10.000 sinh viên.");
        InternshipSupport.Require(selection.StudentIds.All(i=>i>0)&&selection.ExcludedIds.All(i=>i>0)&&
            selection.StudentIds.Distinct().Count()==selection.StudentIds.Length&&selection.ExcludedIds.Distinct().Count()==selection.ExcludedIds.Length,"Lựa chọn sinh viên có mã không hợp lệ hoặc trùng.");
        if(selection.AllMatching) {
            InternshipSupport.Require(selection.StudentIds.Length==0,"Chọn toàn bộ theo bộ lọc hoặc chọn từng sinh viên, không kết hợp hai cách.");
            InternshipSupport.Require(await q.CountAsync()<=10000,"Bộ lọc vượt 10.000 sinh viên; hãy thu hẹp phạm vi.");
            var all=await Rows(q).ToArrayAsync();
            var matchingIds=all.Select(s=>s.Id).ToHashSet();
            InternshipSupport.Require(selection.ExcludedIds.All(matchingIds.Contains),"Sinh viên bị bỏ chọn không còn thuộc bộ lọc. Hãy tải lại danh sách.");
            var excluded=selection.ExcludedIds.ToHashSet();var result=all.Where(s=>!excluded.Contains(s.Id)).ToArray();
            InternshipSupport.Require(result.Length>0,"Chọn ít nhất một sinh viên.");return result;
        }
        InternshipSupport.Require(selection.StudentIds.Length>0&&selection.ExcludedIds.Length==0,"Chọn ít nhất một sinh viên trước khi xem trước.");
        var rows=new List<ExistingStudentRow>();
        foreach(var batch in selection.StudentIds.Chunk(500))rows.AddRange(await Rows(q.Where(s=>batch.Contains(s.StudentId))).ToArrayAsync());
        InternshipSupport.Require(rows.Count==selection.StudentIds.Length,"Có sinh viên ngoài bộ lọc hoặc hồ sơ đã thay đổi. Hãy chọn lại.");
        return rows.OrderBy(s=>s.Code,StringComparer.OrdinalIgnoreCase).ThenBy(s=>s.Id).ToArray();
    }
}

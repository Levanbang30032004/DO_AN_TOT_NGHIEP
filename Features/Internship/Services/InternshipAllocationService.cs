using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

using Lecturer=global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed partial class InternshipAllocationService(DoAnDbContext db,InternshipPartnerService partners,ICourseEnrollmentSource enrollmentSource,SupervisionDraftStore drafts,InternshipAllocationStore previews,TimeProvider clock,
    InternshipPreferenceService preferenceService,InternshipPreferenceStore preferenceStore,IConfiguration configuration)
{
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private static void Require(bool ok,string message,int status=422)=>InternshipSupport.Require(ok,message,status);
    private async Task Admin(int actor){Require(db.Stage3Enabled,"GV-04 chưa được bật trên môi trường này.",409);await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);}
    private sealed record Snapshot(InternshipRound Round,Models.Entities.Student[] Students,CourseEnrollment[] Enrollments,InternshipPlacement[] Placements,Lecturer[] Lecturers,IReadOnlyList<AllocationPosition> Positions,SchoolSupervisionPlan? Draft,string Version);
    private async Task<Snapshot> Read(int round,bool includeDraft=true)
    {
        var r=await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.InternshipRoundId==round);Require(r!=null,"Chọn đúng đợt thực tập.",404);
        if(enrollmentSource is SqlCourseEnrollmentSource sql)sql.Invalidate();
        var students=await db.Students.AsNoTracking().Include(s=>s.Class).ThenInclude(c=>c.Major).Include(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(x=>x.Role).OrderBy(s=>s.StudentCode).ToArrayAsync();
        var es=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round).ToArrayAsync();
        var ps=await db.InternshipPlacements.AsNoTracking().Where(p=>p.InternshipRoundId==round).Include(p=>p.Company).Include(p=>p.AllocationPosition).Include(p=>p.Application).ThenInclude(a=>a!.Position).ToArrayAsync();
        var ls=await db.Lecturers.AsNoTracking().Include(l=>l.LecturerNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(x=>x.Role).ToArrayAsync();
        var positions=await partners.PositionsAsync(round,null,true);var plan=includeDraft?drafts.Read():null;
        var stamp=Version(new{Round=InternshipSupport.Version(r!),Students=students.Select(s=>new{s.StudentId,s.Gpa,s.ClassId,s.Skills,s.TrainingProgramVersionId,s.StudentNavigation.IsActive,Roles=s.StudentNavigation.UserRoles.Select(x=>x.Role.RoleCode).Order().ToArray()}),
            Enrollments=es.OrderBy(e=>e.EnrollmentId).Select(e=>new{e.EnrollmentId,Version=Convert.ToHexString(e.RowVersion)}),Placements=ps.OrderBy(p=>p.PlacementId).Select(p=>new{p.PlacementId,Version=Convert.ToHexString(p.RowVersion)}),
            Lecturers=ls.Select(l=>new{l.LecturerId,l.DepartmentId,l.LecturerNavigation.IsActive,Roles=l.LecturerNavigation.UserRoles.Select(x=>x.Role.RoleCode).Order().ToArray()}),Positions=positions,Draft=plan});
        return new(r!,students,es,ps,ls,positions,plan,stamp);
    }
    private (int? Supervisor,int? Enrollment,string? Error) Assess(Snapshot s,Models.Entities.Student student,bool demo)
    {
        if(student.Class.Major.DepartmentId!=s.Round.DepartmentId)return(null,null,"Sinh viên ngoài khoa của đợt.");
        if(!student.StudentNavigation.IsActive||!student.StudentNavigation.UserRoles.Any(x=>x.Role.RoleCode==AppRoles.Student))return(null,null,"Cần tài khoản Student đang hoạt động.");
        if(s.Placements.Any(p=>p.StudentId==student.StudentId&&p.Status!="Dropped"))return(null,null,"Đã có bố trí thực tập còn hiệu lực; giữ nguyên kết quả đã có.");
        if(!InternshipSupport.Working(s.Round,Now))return(null,null,"Đợt thực tập chưa mở hoặc đã kết thúc.");
        var e=s.Enrollments.SingleOrDefault(e=>e.StudentId==student.StudentId);int? supervisor;
        if(demo){
            var plan=s.Draft;var row=plan?.Rows.SingleOrDefault(r=>r.StudentId==student.StudentId);
            if(plan?.Modules?.Contains("Internship")!=true||row?.LecturerId==null)return(null,null,"Chưa có GVHD dự kiến đã liên kết; giữ nguyên trường hợp chờ đối chiếu GV-03.");
            supervisor=row.LecturerId;
        }else{
            var a=CourseEnrollmentEligibility.Assess(student,"Internship",s.Round.InternshipRoundId,s.Round.DepartmentId,enrollmentSource,clock);
            if(!a.CanRegister)return(e?.SupervisorLecturerId,e?.EnrollmentId,a.Reason);
            if(e?.SupervisorLecturerId==null)return(null,e?.EnrollmentId,"Chưa có giảng viên hướng dẫn chính thức theo GV-03.");
            supervisor=e.SupervisorLecturerId;
        }
        var l=s.Lecturers.SingleOrDefault(l=>l.LecturerId==supervisor);
        if(l==null||l.DepartmentId!=s.Round.DepartmentId||!l.LecturerNavigation.IsActive||!l.LecturerNavigation.UserRoles.Any(x=>x.Role.RoleCode==AppRoles.Lecturer))return(supervisor,e?.EnrollmentId,"GVHD phải hoạt động, cùng khoa và đúng vai trò Lecturer.");
        return(supervisor,e?.EnrollmentId,null);
    }
    public static int SkillScore(string? skills,string? requirements)
    {
        if(string.IsNullOrWhiteSpace(skills)||string.IsNullOrWhiteSpace(requirements))return 0;
        var tokens=Regex.Split(skills.ToUpperInvariant(),@"[^\p{L}\p{N}+#.]+").Where(t=>t.Length>=2).Distinct();
        var required=Regex.Split(requirements.ToUpperInvariant(),@"[^\p{L}\p{N}+#.]+").ToHashSet();return tokens.Count(required.Contains);
    }
    public static int? Choose(IReadOnlyList<AllocationPosition> positions,IReadOnlyDictionary<int,int> positionLoads,IReadOnlyDictionary<int,int> companyLoads,int major,string? skills,bool demo)
    {
        var options=positions.Where(p=>(demo||p.CanConfirm)&&(p.MajorId==null||p.MajorId==major)&&positionLoads.GetValueOrDefault(p.Id)<p.Quota).ToArray();
        if(options.Length==0)return null;
        var exact=options.Max(p=>p.MajorId==major?1:0);options=options.Where(p=>(p.MajorId==major?1:0)==exact).ToArray();
        var score=options.Max(p=>SkillScore(skills,p.Requirements));options=options.Where(p=>SkillScore(skills,p.Requirements)==score).ToArray();
        var min=options.Min(p=>companyLoads.GetValueOrDefault(p.CompanyId));options=options.Where(p=>companyLoads.GetValueOrDefault(p.CompanyId)==min).ToArray();
        return options[RandomNumberGenerator.GetInt32(options.Length)].Id;
    }
    public async Task<AllocationPage> ListAsync(int round,string? search,string? filter,int? company,int? classId,int? lecturer,int page,int actor,bool allRows=false)
    {
        await Admin(actor);var rounds=await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Select(r=>new InternshipChoice(r.InternshipRoundId,r.RoundName)).ToArrayAsync();
        var classes=await db.Classes.AsNoTracking().OrderBy(c=>c.ClassName).Select(c=>new InternshipChoice(c.ClassId,c.ClassName)).ToArrayAsync();
        var teachers=await db.Lecturers.AsNoTracking().OrderBy(l=>l.LecturerNavigation.FullName).Select(l=>new InternshipChoice(l.LecturerId,l.LecturerNavigation.FullName)).ToArrayAsync();
        var companies=await db.Companies.AsNoTracking().OrderBy(c=>c.CompanyName).Select(c=>new InternshipChoice(c.CompanyId,c.CompanyName)).ToArrayAsync();
        var rows=new List<AllocationStudent>();IReadOnlyList<AllocationPosition> positions=[];var eligible=0;var waiting=0;var accepted=0;var rejected=0;var unassigned=0;string? course=null;
        if(round>0){
            var s=await Read(round);positions=s.Positions;course=s.Draft?.CourseReference;
            foreach(var student in s.Students){
                var a=Assess(s,student,false);var e=s.Enrollments.SingleOrDefault(e=>e.StudentId==student.StudentId);
                var current=s.Placements.Where(p=>p.StudentId==student.StudentId).OrderByDescending(p=>p.Status!="Dropped").ThenByDescending(p=>p.PlacementId).FirstOrDefault();
                var formal=e?.SupervisorLecturerId;var instructor=s.Lecturers.SingleOrDefault(l=>l.LecturerId==formal);
                if(a.Error==null)eligible++;if(current?.Status=="PendingApproval")waiting++;if(current?.Status is "Active" or "Completed")accepted++;if(current?.EmployerDecision=="Rejected")rejected++;
                if(current==null||current.Status=="Dropped")unassigned++;
                if(company.HasValue&&current?.CompanyId!=company)continue;
                rows.Add(new(student.StudentId,student.StudentCode,student.StudentNavigation.FullName,student.Class.ClassName,formal,instructor?.LecturerNavigation.FullName,a.Error??"Đủ điều kiện phân bổ chính thức",a.Error==null,current?.PlacementId,
                    current?.Company?.CompanyName??current?.ExternalCompanyName,current?.AllocationPosition?.Title??current?.Application?.Position.Title,current?.Status??"Unassigned",current?.EmployerDecision,current==null?"":InternshipSupport.Version(current),current?.AllocationReason,current?.EmployerDecisionReason));
            }
            if(classId.HasValue){var ids=s.Students.Where(x=>x.ClassId==classId).Select(x=>x.StudentId).ToHashSet();rows=rows.Where(r=>ids.Contains(r.Id)).ToList();}
        }
        var totalStudents=await db.Students.CountAsync();search=InternshipSupport.Search(search);IEnumerable<AllocationStudent> q=rows;
        if(search!=null)q=q.Where(r=>r.Code.Contains(search,StringComparison.OrdinalIgnoreCase)||r.Name.Contains(search,StringComparison.OrdinalIgnoreCase));
        if(lecturer.HasValue)q=q.Where(r=>r.SupervisorId==lecturer);
        if(filter=="Eligible")q=q.Where(r=>r.Eligible);else if(filter=="Unassigned")q=q.Where(r=>r.Status is "Unassigned" or "Dropped");else if(filter=="Rejected")q=q.Where(r=>r.Decision=="Rejected");else if(filter is "PendingApproval" or "Active" or "Completed")q=q.Where(r=>r.Status==filter);
        var result=q.ToArray();page=InternshipSupport.Page(page,result.Length);
        return new(round,search,filter,company,classId,lecturer,page,result.Length,rounds,companies,classes,teachers,allRows?result:result.Skip((page-1)*20).Take(20).ToArray(),positions,totalStudents,eligible,unassigned,waiting,accepted,rejected,positions.Sum(p=>p.Remaining),course);
    }
    public async Task<Guid> PreviewAsync(AllocationForm form,int actor,IReadOnlyDictionary<int,int?>? overrides=null)
    {
        if(form.Mode=="Preferences")return await PreferencePreviewAsync(form,actor);
        await Admin(actor);InternshipSupport.Validate(form);Require(form.Mode is "Manual" or "Auto","Hình thức phân bổ không hợp lệ.");Require(form.StudentIds.Length<=10000,"Danh sách quá lớn.");
        var s=await Read(form.RoundId);var candidates=form.StudentIds.Length>0?s.Students.Where(x=>form.StudentIds.Contains(x.StudentId)).ToArray():s.Students.Where(x=>x.Class.Major.DepartmentId==s.Round.DepartmentId).ToArray();
        if(form.Mode=="Manual")Require(form.StudentIds.Length>0&&form.PositionId.HasValue,"Chọn sinh viên và vị trí thực tập.");
        Require(form.StudentIds.Distinct().Count()==form.StudentIds.Length&&form.StudentIds.All(id=>s.Students.Any(x=>x.StudentId==id)),"Trùng sinh viên hoặc mã không tồn tại.");
        var positionLoads=s.Positions.ToDictionary(p=>p.Id,p=>p.Taken);var companyLoads=s.Placements.Where(p=>p.Status!="Dropped"&&p.CompanyId!=null).GroupBy(p=>p.CompanyId!.Value).ToDictionary(g=>g.Key,g=>g.Count());
        var rows=new List<AllocationChoice>();
        foreach(var student in candidates.OrderBy(_=>form.Mode=="Auto"?RandomNumberGenerator.GetInt32(int.MaxValue):0)){
            var a=Assess(s,student,form.Demo);var error=a.Error;int? id=overrides?.GetValueOrDefault(student.StudentId);
            if(overrides==null||!overrides.ContainsKey(student.StudentId))id=form.Mode=="Manual"?form.PositionId:error==null?Choose(s.Positions,positionLoads,companyLoads,student.Class.MajorId,student.Skills,form.Demo):null;
            var p=s.Positions.SingleOrDefault(p=>p.Id==id);
            if(error==null){
                if(p==null)error="Chưa có đối tác/vị trí phù hợp hoặc không còn chỉ tiêu.";
                else if(p.MajorId.HasValue&&p.MajorId!=student.Class.MajorId)error="Vị trí không phù hợp ngành đào tạo.";
                else if(!form.Demo&&!p.CanConfirm)error="Doanh nghiệp cần tài khoản Employer hoạt động để xác nhận tiếp nhận.";
                else if(positionLoads[p.Id]>=p.Quota)error="Vị trí đã hết chỉ tiêu, gồm cả chỗ đang chờ xác nhận.";
                else{positionLoads[p.Id]++;companyLoads[p.CompanyId]=companyLoads.GetValueOrDefault(p.CompanyId)+1;}
            }
            var teacher=s.Lecturers.SingleOrDefault(l=>l.LecturerId==a.Supervisor);
            rows.Add(new(student.StudentId,student.StudentCode,student.StudentNavigation.FullName,student.Class.ClassName,a.Supervisor,teacher?.LecturerNavigation.FullName,a.Enrollment,id,p?.Company,p?.Title,error));
        }
        Require(rows.Count>0,"Không có sinh viên trong phạm vi đang chọn.");var token=Guid.NewGuid();
        previews.Save(new(token,actor,form.RoundId,form.Demo,form.Mode,form.Reason.Trim(),form.Reference.Trim(),s.Version,clock.GetUtcNow().AddMinutes(15),rows,s.Positions));return token;
    }
    public async Task<AllocationPreview> PreviewAsync(Guid token,int actor){await Admin(actor);var p=previews.Read(token,actor);Require(p!=null&&p.Expires>clock.GetUtcNow(),"Phương án đã hết hạn hoặc không thuộc tài khoản này.",404);return p!;}
    public async Task<Guid> AdjustAsync(Guid token,IReadOnlyList<AllocationOverride> changes,int actor)
    {
        var p=await PreviewAsync(token,actor);Require(changes.Select(c=>c.StudentId).Distinct().Count()==changes.Count&&changes.All(c=>p.Rows.Any(r=>r.StudentId==c.StudentId)),"Danh sách điều chỉnh không hợp lệ.");
        if(p.Mode=="Preferences")return await AdjustPreferencesAsync(p,changes,actor);
        var selected=p.Rows.ToDictionary(r=>r.StudentId,r=>r.PositionId);foreach(var change in changes)selected[change.StudentId]=change.PositionId;
        return await PreviewAsync(new(){RoundId=p.RoundId,Mode="Auto",Demo=p.Demo,StudentIds=p.Rows.Select(r=>r.StudentId).ToArray(),Reason=p.Reason,Reference=p.Reference},actor,selected);
    }
}

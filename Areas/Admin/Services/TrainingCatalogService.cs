using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class TrainingCatalogService(DoAnDbContext db,TimeProvider clock,BulkTrainingMappingStore? bulkStore=null)
{
    public async Task AuthorizeAsync(int actor) {
        await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);
        InternshipSupport.Require(db.Stage3Enabled,"Chức năng đào tạo chính thức chưa được bật trên môi trường này.",503);
    }
    private async Task<int> Write(int actor,Func<Task<int>> change) {
        await AuthorizeAsync(actor);
        return await InternshipSupport.WriteAsync(db,new(actor,AppRoles.Admin),[AppRoles.Admin],change);
    }
    private static void Current(byte[] version,string? submitted) => InternshipSupport.Current(Convert.ToBase64String(version),submitted);
    private static bool Credit(decimal? value)=>value is null||value is >0 and <=999.99m&&decimal.Round(value.Value,2)==value;
    public async Task<TrainingCatalogPage> ListAsync(string category,string? search,int page,int actor) {
        await AuthorizeAsync(actor); search=InternshipSupport.Search(search);
        InternshipSupport.Require(category is "Cohorts" or "Programs" or "Scopes" or "Mappings","Danh mục không hợp lệ.",404);
        async Task<TrainingCatalogPage> Page<T>(IQueryable<T> query,System.Linq.Expressions.Expression<Func<T,TrainingRow>> projection) {
            var total=await query.CountAsync();var selectedPage=InternshipSupport.Page(page,total);
            return new(category,search,selectedPage,total,await query.Skip((selectedPage-1)*20).Take(20).Select(projection).ToArrayAsync());
        }
        if(category=="Cohorts") {
            var q=db.TrainingCohorts.AsNoTracking();if(search!=null)q=q.Where(x=>x.CohortCode.Contains(search)||x.CohortName.Contains(search));
            return await Page(q.OrderByDescending(x=>x.CohortId),x=>new TrainingRow(x.CohortId,x.CohortCode+" · "+x.CohortName,"",x.IsActive?"Active":"Inactive",Convert.ToBase64String(x.RowVersion)));
        }
        if(category=="Programs") {
            var q=db.TrainingProgramVersions.AsNoTracking();if(search!=null)q=q.Where(x=>x.ProgramCode.Contains(search)||x.ProgramName.Contains(search)||x.Cohort.CohortCode.Contains(search)||x.Major.MajorName.Contains(search));
            return await Page(q.OrderByDescending(x=>x.ProgramVersionId),x=>new TrainingRow(x.ProgramVersionId,x.ProgramCode+" · "+x.ProgramName,x.Cohort.CohortCode+" · "+x.Major.MajorName+" · v"+x.VersionNumber+" · TC "+x.InternshipCredits+" + "+x.ThesisCredits+" = "+x.TotalCredits,x.Status,Convert.ToBase64String(x.RowVersion)));
        }
        if(category=="Scopes") {
            var q=db.RoundTrainingScopes.AsNoTracking();if(search!=null)q=q.Where(x=>x.ProgramVersion.ProgramCode.Contains(search)||x.ProgramVersion.Cohort.CohortCode.Contains(search)||(x.InternshipRound!=null&&x.InternshipRound.RoundName.Contains(search))||(x.ThesisRound!=null&&x.ThesisRound.RoundName.Contains(search)));
            return await Page(q.OrderByDescending(x=>x.ScopeId),x=>new TrainingRow(x.ScopeId,x.InternshipRoundId!=null?"Thực tập: "+x.InternshipRound!.RoundName:"Khóa luận: "+x.ThesisRound!.RoundName,x.ProgramVersion.Cohort.CohortCode+" · "+x.ProgramVersion.ProgramCode+" v"+x.ProgramVersion.VersionNumber,"Approved",Convert.ToBase64String(x.RowVersion)));
        }
        var students=db.Students.AsNoTracking();if(search!=null)students=students.Where(x=>x.StudentCode.Contains(search)||x.StudentNavigation.FullName.Contains(search)||x.Class.ClassName.Contains(search)||(x.TrainingProgramVersion!=null&&x.TrainingProgramVersion.ProgramCode.Contains(search)));
        return await Page(students.OrderByDescending(x=>x.StudentId),x=>new TrainingRow(x.StudentId,x.StudentCode+" · "+x.StudentNavigation.FullName,x.Class.ClassName+" · "+(x.TrainingProgramVersion==null?"Chưa đối chiếu":x.TrainingProgramVersion.Cohort.CohortCode+" · "+x.TrainingProgramVersion.ProgramCode+" v"+x.TrainingProgramVersion.VersionNumber),x.TrainingProgramVersionId==null?"Unmapped":"Mapped",""){StudentCode=x.StudentCode});
    }
    public async Task<CohortForm> CohortAsync(int id,int actor) {
        await AuthorizeAsync(actor); if(id==0)return new();
        var row=await db.TrainingCohorts.AsNoTracking().SingleOrDefaultAsync(x=>x.CohortId==id);
        InternshipSupport.Require(row!=null,"Không tìm thấy khóa.",404);
        return new(){Id=id,Code=row!.CohortCode,Name=row.CohortName,IsActive=row.IsActive,Version=Convert.ToBase64String(row.RowVersion)};
    }
    public Task<int> SaveCohortAsync(CohortForm form,int actor)=>Write(actor,async()=> {
        InternshipSupport.Validate(form);
        var row=form.Id==0?new TrainingCohort {CreatedByUserId=actor,CreatedAt=clock.GetUtcNow().UtcDateTime}:await db.TrainingCohorts.SingleOrDefaultAsync(x=>x.CohortId==form.Id);
        InternshipSupport.Require(row!=null,"Không tìm thấy khóa.",404);
        if(form.Id>0) { Current(row!.RowVersion,form.Version); InternshipSupport.Require(row.CohortCode==form.Code.Trim()||!await db.TrainingProgramVersions.AnyAsync(p=>p.CohortId==form.Id),"Khóa đã có chương trình không được đổi mã."); }
        row!.CohortCode=form.Code.Trim();row.CohortName=form.Name.Trim();row.IsActive=form.IsActive;
        if(form.Id==0)db.Add(row);
        await db.SaveChangesAsync();ManagementSupport.Log(db,actor,"Stage3.CohortSaved","TrainingCohort",row.CohortId);
        return row.CohortId;
    });
    public async Task PopulateProgramAsync(TrainingProgramForm form,int actor) {
        await AuthorizeAsync(actor);
        form.Cohorts=await db.TrainingCohorts.AsNoTracking().Where(c=>c.IsActive||c.CohortId==form.CohortId).OrderBy(c=>c.CohortCode).Select(c=>new TrainingChoice(c.CohortId,c.CohortCode+" · "+c.CohortName)).ToArrayAsync();
        form.Majors=await db.Majors.AsNoTracking().OrderBy(m=>m.MajorName).Select(m=>new TrainingChoice(m.MajorId,m.MajorName)).ToArrayAsync();
    }
    public async Task<TrainingProgramForm> ProgramAsync(int id,int actor) {
        await AuthorizeAsync(actor); if(id==0)return new();
        var row=await db.TrainingProgramVersions.AsNoTracking().SingleOrDefaultAsync(x=>x.ProgramVersionId==id);
        InternshipSupport.Require(row!=null,"Không tìm thấy chương trình.",404);InternshipSupport.Require(row!.Status=="Draft","Chương trình đã duyệt chỉ đọc. Hãy tạo phiên bản mới.",409);
        return new(){Id=id,Code=row.ProgramCode,Name=row.ProgramName,CohortId=row.CohortId,MajorId=row.MajorId,VersionNumber=row.VersionNumber,InternshipCredits=row.InternshipCredits,ThesisCredits=row.ThesisCredits,SourceReference=row.SourceReference,Version=Convert.ToBase64String(row.RowVersion)};
    }
    public Task<int> SaveProgramAsync(TrainingProgramForm form,int actor)=>Write(actor,async()=> {
        InternshipSupport.Validate(form);InternshipSupport.Require(Credit(form.InternshipCredits)&&Credit(form.ThesisCredits),"Tín chỉ cần lớn hơn 0, tối đa 999,99 và hai chữ số thập phân; bản nháp có thể để trống.");
        InternshipSupport.Require(await db.TrainingCohorts.AnyAsync(c=>c.CohortId==form.CohortId&&c.IsActive)&&await db.Majors.AnyAsync(m=>m.MajorId==form.MajorId),"Khóa/ngành chưa hợp lệ.");
        var row=form.Id==0?new TrainingProgramVersion{CreatedByUserId=actor,CreatedAt=clock.GetUtcNow().UtcDateTime}:await db.TrainingProgramVersions.SingleOrDefaultAsync(x=>x.ProgramVersionId==form.Id);
        InternshipSupport.Require(row!=null,"Không tìm thấy chương trình.",404);
        if(form.Id>0){Current(row!.RowVersion,form.Version);InternshipSupport.Require(row.Status=="Draft","Nội dung đã duyệt bất biến; tạo phiên bản mới.",409);}
        row!.ProgramCode=form.Code.Trim();row.ProgramName=form.Name.Trim();row.CohortId=form.CohortId;row.MajorId=form.MajorId;row.VersionNumber=form.VersionNumber;
        row.InternshipCredits=form.InternshipCredits;row.ThesisCredits=form.ThesisCredits;row.SourceReference=ManagementSupport.Clean(form.SourceReference);
        if(form.Id==0)db.Add(row);await db.SaveChangesAsync();ManagementSupport.Log(db,actor,"Stage3.ProgramSaved","TrainingProgramVersion",row.ProgramVersionId);
        return row.ProgramVersionId;
    });
    public Task<int> SetProgramStatusAsync(int id,string decision,string version,int actor)=>Write(actor,async()=> {
        var row=await db.TrainingProgramVersions.Include(x=>x.Cohort).SingleOrDefaultAsync(x=>x.ProgramVersionId==id);
        InternshipSupport.Require(row!=null,"Không tìm thấy chương trình.",404);Current(row!.RowVersion,version);
        InternshipSupport.Require(decision is "Approved" or "Retired","Trạng thái chưa hợp lệ.");
        if(decision=="Approved") {
            InternshipSupport.Require(row.Status=="Draft"&&row.Cohort.IsActive&&row.InternshipCredits>0&&row.ThesisCredits>0&&!string.IsNullOrWhiteSpace(row.SourceReference),"Cần bản nháp có tín chỉ, nguồn và khóa hoạt động trước khi duyệt.");
            row.ApprovedByUserId=actor;row.ApprovedAt=clock.GetUtcNow().UtcDateTime;
        }else InternshipSupport.Require(row.Status=="Approved","Chỉ ngừng sử dụng chương trình đã duyệt.");
        row.Status=decision;ManagementSupport.Log(db,actor,"Stage3.Program"+decision,"TrainingProgramVersion",id);return id;
    });
    public async Task<IReadOnlyList<TrainingChoice>> ApprovedProgramsAsync(int actor) {
        await AuthorizeAsync(actor);
        return await db.TrainingProgramVersions.AsNoTracking().Where(p=>p.Status=="Approved"&&p.Cohort.IsActive).OrderBy(p=>p.Cohort.CohortCode).ThenBy(p=>p.ProgramCode).ThenBy(p=>p.VersionNumber)
            .Select(p=>new TrainingChoice(p.ProgramVersionId,p.Cohort.CohortCode+" · "+p.Major.MajorName+" · "+p.ProgramCode+" v"+p.VersionNumber)).ToArrayAsync();
    }
    public Task<int> SaveScopeAsync(TrainingScopeForm form,int actor)=>Write(actor,async()=> {
        InternshipSupport.Validate(form);InternshipSupport.Require(form.Module is "Internship" or "Thesis","Học phần không hợp lệ.");
        var program=await db.TrainingProgramVersions.Include(p=>p.Cohort).Include(p=>p.Major).SingleOrDefaultAsync(p=>p.ProgramVersionId==form.ProgramVersionId);
        InternshipSupport.Require(program is not null&&program.Status=="Approved"&&program.Cohort.IsActive,"Chọn chương trình đã duyệt và khóa hoạt động.");
        var department=form.Module=="Internship"?await db.InternshipRounds.Where(r=>r.InternshipRoundId==form.RoundId).Select(r=>(int?)r.DepartmentId).SingleOrDefaultAsync():await db.ThesisRounds.Where(r=>r.ThesisRoundId==form.RoundId).Select(r=>(int?)r.DepartmentId).SingleOrDefaultAsync();
        InternshipSupport.Require(department==program!.Major.DepartmentId,"Chương trình và đợt phải cùng khoa.");
        var scope=new RoundTrainingScope {ProgramVersionId=form.ProgramVersionId,InternshipRoundId=form.Module=="Internship"?form.RoundId:null,ThesisRoundId=form.Module=="Thesis"?form.RoundId:null,SourceReference=form.SourceReference.Trim(),ApprovedByUserId=actor,ApprovedAt=clock.GetUtcNow().UtcDateTime};
        db.Add(scope);await db.SaveChangesAsync();ManagementSupport.Log(db,actor,"Stage3.ScopeApproved","RoundTrainingScope",scope.ScopeId);return scope.ScopeId;
    });
    private static string MappingVersion(Student s)=>ManagementSupport.Version(new{s.StudentId,s.ClassId,s.TrainingProgramVersionId});
    public async Task<TrainingMappingForm> MappingAsync(string? code,int actor) {
        await AuthorizeAsync(actor); var result=new TrainingMappingForm {StudentCode=code};
        if(!string.IsNullOrWhiteSpace(code)) {
            var row=await db.Students.AsNoTracking().Include(s=>s.StudentNavigation).Include(s=>s.TrainingProgramVersion).SingleOrDefaultAsync(s=>s.StudentCode==code.Trim());
            InternshipSupport.Require(row!=null,"Không tìm thấy sinh viên.",404);
            result.StudentId=row!.StudentId;result.StudentName=row.StudentNavigation.FullName;result.ProgramVersionId=row.TrainingProgramVersionId??0;
            result.CurrentProgram=row.TrainingProgramVersion?.ProgramCode??"Chưa đối chiếu";result.Version=MappingVersion(row);
        }
        result.Programs=await ApprovedProgramsAsync(actor);return result;
    }
    public Task<int> SaveMappingAsync(TrainingMappingForm form,int actor)=>Write(actor,async()=> {
        InternshipSupport.Validate(form);
        var student=await db.Students.Include(s=>s.Class).SingleOrDefaultAsync(s=>s.StudentId==form.StudentId);
        InternshipSupport.Require(student!=null,"Không tìm thấy sinh viên.",404);InternshipSupport.Current(MappingVersion(student!),form.Version);
        var program=await db.TrainingProgramVersions.Include(p=>p.Cohort).SingleOrDefaultAsync(p=>p.ProgramVersionId==form.ProgramVersionId);
        InternshipSupport.Require(program!=null&&program.Status=="Approved"&&program.Cohort.IsActive&&program.MajorId==student!.Class.MajorId,"Chương trình đã duyệt phải đúng ngành của sinh viên.");
        var old=student!.TrainingProgramVersionId;student.TrainingProgramVersionId=form.ProgramVersionId;
        ManagementSupport.Log(db,actor,"Stage3.StudentMapped","Student",student.StudentId,System.Text.Json.JsonSerializer.Serialize(new{Before=old,After=form.ProgramVersionId,Source=form.SourceReference.Trim()}));return student.StudentId;
    });
}

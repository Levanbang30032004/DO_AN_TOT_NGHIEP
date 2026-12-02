using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DoAnTotNghiep.Areas.Admin.Services;
public sealed partial class TrainingCatalogService
{
    public async Task<ExistingStudentPage> MappingCandidatesAsync(ExistingStudentFilter filter,int page,int actor)
    { await AuthorizeAsync(actor);return await ExistingStudentQuery.PageAsync(db,filter,page,"/Admin/Training/BulkMapping/Candidates"); }
    public async Task PopulateBulkMappingAsync(BulkTrainingMappingForm form,int actor,int page=1)
    {
        await AuthorizeAsync(actor);form.Programs=await ApprovedProgramsAsync(actor);
        form.Candidates=(await MappingCandidatesAsync(form.Selection.Filter,page,actor)) with {SelectionState=form.Selection};
    }
    private async Task<(BulkMappingRow[] Rows,string Fingerprint,string Label)> EvaluateMappingAsync(int programId,ExistingStudentRow[] students)
    {
        var p=await db.TrainingProgramVersions.AsNoTracking().Include(p=>p.Cohort).Include(p=>p.Major).SingleOrDefaultAsync(p=>p.ProgramVersionId==programId);
        InternshipSupport.Require(p is not null&&p.Status=="Approved"&&p.Cohort.IsActive&&p.ApprovedByUserId!=null&&p.ApprovedAt!=null&&p.InternshipCredits>0&&p.ThesisCredits>0,
            "Chọn chương trình đã được phê duyệt, có đủ tín chỉ và khóa hoạt động.");
        var program=p!;
        static bool Equal(string? a,string b)=>!string.IsNullOrWhiteSpace(a)&&string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
        var rows=students.Select(s=> {
            string? error=!s.Active||!s.StudentRole?"Tài khoản Student chưa hoạt động.":
                s.MajorId!=program.MajorId||s.DepartmentId!=program.Major.DepartmentId?"Ngành/khoa không phù hợp với chương trình.":
                !Equal(s.Cohort,program.Cohort.CohortCode)&&!Equal(s.Cohort,program.Cohort.CohortName)?"Khóa trong hồ sơ lớp chưa khớp mã hoặc tên khóa của chương trình; cần đối chiếu lại nguồn.":
                s.ProgramId.HasValue&&s.ProgramId!=programId?"Đã có ánh xạ chương trình khác; luồng hàng loạt không ghi đè.":null;
            return new BulkMappingRow(s,error,s.ProgramId==programId);
        }).ToArray();
        var fingerprint=ManagementSupport.Version(new { Program=new {program.ProgramVersionId,program.RowVersion,Cohort=program.Cohort.RowVersion,program.MajorId,program.Major.DepartmentId}, Students=students.OrderBy(s=>s.Id) });
        return(rows,fingerprint,program.Cohort.CohortCode+" · "+program.Major.MajorName+" · "+program.ProgramCode+" v"+program.VersionNumber);
    }
    public async Task<Guid> PreviewBulkMappingAsync(BulkTrainingMappingForm form,int actor)
    {
        await AuthorizeAsync(actor);InternshipSupport.Validate(form);
        InternshipSupport.Require(bulkStore is not null,"Kho xem trước chưa sẵn sàng.",503);
        var selected=await ExistingStudentQuery.ResolveAsync(db,form.Selection);
        var result=await EvaluateMappingAsync(form.ProgramVersionId,selected);
        var token=Guid.NewGuid();bulkStore!.Save(new(token,actor,form.ProgramVersionId,result.Label,form.SourceReference.Trim(),clock.GetUtcNow(),result.Fingerprint,result.Rows));return token;
    }
    public async Task<BulkMappingPreview> BulkMappingPreviewAsync(Guid token,int actor)
    {
        await AuthorizeAsync(actor);var p=bulkStore?.Read(actor,token);
        InternshipSupport.Require(p is not null,"Xem trước đã hết hạn, bị thay thế hoặc không thuộc Admin hiện tại. Hãy chọn và xem trước lại.",404);return p!;
    }
    public Task<int> ConfirmBulkMappingAsync(Guid token,bool confirm,int actor)=>Write(actor,async()=> {
        InternshipSupport.Require(confirm,"Cần xác nhận căn cứ và toàn bộ danh sách trước khi lưu.");
        var preview=await BulkMappingPreviewAsync(token,actor);
        InternshipSupport.Require(preview.CanConfirm,"Danh sách còn lỗi hoặc không có ánh xạ mới để lưu.");
        var key=token.ToString("D");
        InternshipSupport.Require(!await db.AuditLogs.AnyAsync(l=>l.EntityName=="BulkTrainingMapping"&&l.EntityId==key&&l.ActionType=="Stage3.BulkMapped"),"Danh sách đã được xác nhận, không lặp lại.",409);
        // Freeze the selected identities at preview; never expand a filter during confirmation.
        var current=await ExistingStudentQuery.ResolveAsync(db,new(){StudentIds=preview.Rows.Select(r=>r.Student.Id).ToArray()});
        var evaluated=await EvaluateMappingAsync(preview.ProgramId,current);
        InternshipSupport.Require(evaluated.Fingerprint==preview.Fingerprint&&evaluated.Rows.All(r=>r.Error is null),"Hồ sơ hoặc chương trình đã thay đổi sau xem trước. Hãy đối chiếu và xem trước lại.",409);
        InternshipSupport.Require(bulkStore?.Read(actor,token)!=null,"Xem trước đã hết hạn.",409);
        var ids=preview.Rows.Where(r=>!r.KeepExisting).Select(r=>r.Student.Id).ToArray();
        foreach(var batch in ids.Chunk(500)) {
            var students=await db.Students.Where(s=>batch.Contains(s.StudentId)).ToArrayAsync();
            foreach(var s in students) {
                InternshipSupport.Require(s.TrainingProgramVersionId is null,"Ánh xạ đã thay đổi; không ghi đè.",409);
                s.TrainingProgramVersionId=preview.ProgramId;
                ManagementSupport.Log(db,actor,"Stage3.StudentMapped","Student",s.StudentId,JsonSerializer.Serialize(new{Before=(int?)null,After=preview.ProgramId,Source=preview.SourceReference,BulkToken=token}));
            }
        }
        db.AuditLogs.Add(new(){ActorUserId=actor,ActionType="Stage3.BulkMapped",EntityName="BulkTrainingMapping",EntityId=key,CreatedAt=clock.GetUtcNow().UtcDateTime,
            DetailDescription=JsonSerializer.Serialize(new{preview.ProgramId,preview.SourceReference,Count=ids.Length,Kept=preview.Rows.Count(r=>r.KeepExisting),preview.Fingerprint,StudentIds=preview.Rows.Select(r=>r.Student.Id)})});
        return ids.Length;
    });
}

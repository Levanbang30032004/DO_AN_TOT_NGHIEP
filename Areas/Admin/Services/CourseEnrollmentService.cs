using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class CourseEnrollmentService(DoAnDbContext db,TrainingCatalogService catalog,CourseEnrollmentPreparationService preparation,
    CourseEnrollmentPreparationStore store,SqlCourseEnrollmentSource source,TimeProvider clock)
{
    public async Task<CourseEnrollmentReceipt> ConfirmAsync(Guid token,int actor)
    {
        await catalog.AuthorizeAsync(actor);
        await using var transaction=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        await catalog.AuthorizeAsync(actor);
        InternshipSupport.Require(!await db.CourseEnrollmentBatches.AnyAsync(b=>b.ConfirmationKey==token),"Lần xác nhận này đã được tiếp nhận; không tạo thêm bản ghi.",409);
        var snapshot=await preparation.RevalidateAsync(token,actor);
        InternshipSupport.Require(store.Read(actor,token)!=null,"Kết quả xem trước đã hết hạn hoặc được thay thế.",409);
        var now=clock.GetUtcNow().UtcDateTime;
        var batch=new CourseEnrollmentBatch {ScopeId=snapshot.ScopeId,InputKind=snapshot.InputKind=="Existing"?"Manual":snapshot.InputKind,SourceReference=snapshot.SourceReference,
            SourceHash=snapshot.SourceHash,ConfirmationKey=token,ReferenceFingerprint=Convert.FromHexString(snapshot.ReferenceFingerprint!),
            ReceivedByUserId=actor,ReceivedAt=snapshot.PreparedAt.UtcDateTime,ConfirmedByUserId=actor,ConfirmedAt=now};
        db.Add(batch); await db.SaveChangesAsync();
        db.CourseEnrollments.AddRange(snapshot.Rows.Select(r=>new CourseEnrollment {StudentId=r.Validation.StudentId!.Value,ScopeId=snapshot.ScopeId,
            BatchId=batch.BatchId,InternshipRoundId=snapshot.Module=="Internship"?snapshot.RoundId:null,ThesisRoundId=snapshot.Module=="Thesis"?snapshot.RoundId:null}));
        await db.SaveChangesAsync();
        ManagementSupport.Log(db,actor,"Stage3.CourseListAccepted","CourseEnrollmentBatch",batch.BatchId,
            System.Text.Json.JsonSerializer.Serialize(new{snapshot.Module,snapshot.RoundId,snapshot.ScopeId,Rows=snapshot.Rows.Count,SourceHash=Convert.ToHexString(snapshot.SourceHash),InputOrigin=snapshot.InputKind,snapshot.SelectedStudentIds}));
        await db.SaveChangesAsync();await transaction.CommitAsync();store.Remove(actor,token);source.Invalidate();return new(batch.BatchId,snapshot.Module,snapshot.RoundId);
    }
    private IQueryable<OfficialEnrollmentRow> Query(string module,int roundId,string? search,string? status)
    {
        InternshipSupport.Require(module is "Internship" or "Thesis","Học phần không hợp lệ.",404);
        InternshipSupport.Require(status is null or "" or "Enrolled" or "Withdrawn" or "GpaPassed" or "GpaFailed","Bộ lọc không hợp lệ.",400);
        var query=db.CourseEnrollments.AsNoTracking().Where(e=>module=="Internship"?e.InternshipRoundId==roundId:e.ThesisRoundId==roundId);
        if(!string.IsNullOrWhiteSpace(search)){search=InternshipSupport.Search(search);query=query.Where(e=>e.Student.StudentCode.Contains(search!)||e.Student.StudentNavigation.FullName.Contains(search!));}
        if(status is "Enrolled" or "Withdrawn")query=query.Where(e=>e.RegistrationStatus==status);
        if(status=="GpaPassed")query=query.Where(e=>e.Student.Gpa>=2&&e.Student.Gpa<=4);
        if(status=="GpaFailed")query=query.Where(e=>e.Student.Gpa==null||e.Student.Gpa<2||e.Student.Gpa>4);
        return query.OrderBy(e=>e.Student.StudentCode).Select(e=>new OfficialEnrollmentRow(e.EnrollmentId,e.Student.StudentCode,e.Student.StudentNavigation.FullName,
            e.Student.Class.ClassName,e.Scope.ProgramVersion.Cohort.CohortCode,e.Scope.ProgramVersion.ProgramCode+" v"+e.Scope.ProgramVersion.VersionNumber,
            e.Scope.ProgramVersion.InternshipCredits,e.Scope.ProgramVersion.ThesisCredits,e.Student.Gpa,e.RegistrationStatus,e.BatchId,e.Batch.SourceReference,e.Batch.ConfirmedAt));
    }
    public async Task<OfficialEnrollmentPage> ListAsync(string module,int roundId,string? search,string? status,int page,int actor)
    {
        await catalog.AuthorizeAsync(actor);var form=new CourseEnrollmentPreparationForm{Module=module};await preparation.PopulateAsync(form,actor);
        InternshipSupport.Require(roundId==0||form.Rounds.Any(r=>r.Id==roundId),"Không tìm thấy đợt.",404);
        var query=Query(module,roundId,search,status);var total=await query.CountAsync();page=InternshipSupport.Page(page,total);
        return new(module,roundId,InternshipSupport.Search(search),status,page,total,await query.Skip((page-1)*20).Take(20).ToArrayAsync(),form.Rounds);
    }
    public async Task<byte[]> ExportAsync(string module,int roundId,string? search,string? status,int actor)
    {
        await catalog.AuthorizeAsync(actor);
        var form=new CourseEnrollmentPreparationForm{Module=module};await preparation.PopulateAsync(form,actor);
        InternshipSupport.Require(form.Rounds.Any(r=>r.Id==roundId),"Chọn đợt hợp lệ để xuất.");
        var rows=await Query(module,roundId,search,status).ToArrayAsync();
        using var book=new XLWorkbook();var sheet=book.AddWorksheet("DanhSachChinhThuc");
        var headers=new[]{"MaSinhVien","HoTen","Lop","KhoaDaoTao","ChuongTrinh","GPA","TrangThaiHocPhan","MaBatch","Nguon","TiepNhanUTC"};
        static void Text(IXLCell cell,string value){cell.Value=value;cell.Style.IncludeQuotePrefix=true;}
        for(var i=0;i<headers.Length;i++)Text(sheet.Cell(1,i+1),headers[i]);
        for(var i=0;i<rows.Length;i++) {
            var r=rows[i];var line=i+2;Text(sheet.Cell(line,1),r.Code);Text(sheet.Cell(line,2),r.Name);Text(sheet.Cell(line,3),r.ClassName);
            Text(sheet.Cell(line,4),r.Cohort);Text(sheet.Cell(line,5),r.Program);if(r.Gpa.HasValue)sheet.Cell(line,6).Value=r.Gpa.Value;
            Text(sheet.Cell(line,7),r.Status);sheet.Cell(line,8).Value=r.BatchId;Text(sheet.Cell(line,9),r.Source);Text(sheet.Cell(line,10),DateTime.SpecifyKind(r.AcceptedAt,DateTimeKind.Utc).ToString("O"));
        }
        sheet.Row(1).Style.Font.Bold=true;sheet.Columns(1,10).Width=25;
        var note=book.AddWorksheet("PhamVi");Text(note.Cell(1,1),module+" · đợt "+roundId);Text(note.Cell(2,1),"Danh sách đã được tiếp nhận. GPA là dữ liệu hiện tại; GPA dưới 2.0 vẫn giữ trong danh sách và chưa được tham gia.");
        Text(note.Cell(3,1),"Bộ lọc: "+(status??"Tất cả")+" · tìm kiếm: "+(search??""));note.Column(1).Width=100;
        using var bytes=new MemoryStream();book.SaveAs(bytes);return bytes.ToArray();
    }
}

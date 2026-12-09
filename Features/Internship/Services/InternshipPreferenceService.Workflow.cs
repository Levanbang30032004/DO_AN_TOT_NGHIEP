using System.Data;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Internship.Services.InternshipSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class InternshipPreferenceService
{
    internal async Task<IReadOnlyDictionary<int,(PreferenceRevision? Current,string Hash,string Eligibility)>> ReadAllocationHistoriesLockedAsync(int round,int admin)
    {
        await Authorize(new(admin,AppRoles.Admin));RequireEnabled();var contexts=await Contexts(round);var result=new Dictionary<int,(PreferenceRevision?,string,string)>();
        // The caller holds the round file lock and the SQL transaction, in the
        // same lock order as Student save and the Admin preference snapshot.
        foreach(var context in contexts.Values.OrderBy(c=>c.Id)){await using var handle=await store.LockAsync(round,context.Id);var history=store.Read(round,context.Id);result[context.Id]=(history.Current,history.Hash,EligibilityVersion(context));}
        return result;
    }
    private void RequireEnabled(){var ready=Readiness;Require(ready.Enabled,ready.Message,409);}
    private async Task<string> SourceVersion(PreferenceStudentContext context,PreferencePosition[] positions)
    {
        var source=await db.CourseEnrollments.AsNoTracking().Where(e=>e.StudentId==context.Id&&e.InternshipRoundId==context.RoundId)
            .Select(e=>new{e.EnrollmentId,e.ScopeId,e.BatchId,e.RegistrationStatus,e.RowVersion,e.Student.TrainingProgramVersionId,e.Scope.ProgramVersionId,e.Batch.ConfirmedAt,e.Batch.ConfirmedByUserId}).ToArrayAsync();
        return ManagementSupport.Version(new{Context=context,Source=source,Positions=positions.OrderBy(p=>p.Id).Select(p=>new{p.Id,p.CompanyId,p.Version,p.Taken}).ToArray()});
    }
    private async Task<PreferencePosition[]> StudentPositions(int round,int student)
    {
        var major=await db.Students.Where(s=>s.StudentId==student).Select(s=>s.Class.MajorId).SingleAsync();
        return await Positions(ValidPositions(round).Where(p=>p.TargetMajorId==null||p.TargetMajorId==major));
    }
    private string[] Issues(PreferenceStudentContext context,PreferenceRevision? saved,PreferencePosition[] positions)
    {
        if(saved==null)return [];
        var issues=new List<string>();if(!context.Academic.CanRegister)issues.Add(context.Academic.Reason);if(context.SupervisorId==null||context.BlockReason?.StartsWith("Chờ phân công GVHD",StringComparison.Ordinal)==true)issues.Add("Cần GVHD chính thức hợp lệ trước khi sử dụng nguyện vọng để phân bổ.");
        if(saved.EligibilityVersion!=EligibilityVersion(context))issues.Add("Học phần, GPA hoặc thông tin hướng dẫn đã thay đổi; cần đối chiếu lại nguồn chính thức.");
        foreach(var choice in saved.Choices){var p=positions.FirstOrDefault(p=>p.Id==choice.PositionId);
            if(p==null)issues.Add($"Nguyện vọng {choice.Priority}: vị trí không còn hợp lệ trong phạm vi hiện tại.");
            else{if(p.CompanyId!=choice.CompanyId||p.Version!=choice.PositionVersion)issues.Add($"Nguyện vọng {choice.Priority}: thông tin vị trí đã đổi; cần đối chiếu.");if(p.Remaining==0)issues.Add($"Nguyện vọng {choice.Priority}: vị trí hiện đã đủ chỉ tiêu.");}
        }
        return issues.Distinct().ToArray();
    }
    private string EligibilityVersion(PreferenceStudentContext context)=>ManagementSupport.Version(new{context.Academic,context.SupervisorId,Source=enrollmentSource.Read(context.Id,"Internship",context.RoundId).Enrollments});
    public async Task<PreferenceEditor> EditorAsync(int round,int? position,int student)
    {
        await Authorize(new(student,AppRoles.Student));var context=await Context(round,student);var positions=await StudentPositions(round,student);PreferenceHistory history=new([],"");
        if(Readiness.Enabled){await using var handle=await store.LockAsync(round,student);history=store.Read(round,student);}
        var saved=history.Current;var choices=saved?.Choices.Select(c=>new PreferenceSaveChoice{Priority=c.Priority,PositionId=c.PositionId}).ToList()??[];
        if(position!=null){var p=positions.FirstOrDefault(p=>p.Id==position);Require(p!=null,"Không tìm thấy vị trí hợp lệ.",404);if(!choices.Any(c=>c.PositionId==p!.Id)&&!savedCompanies(choices).Contains(p!.CompanyId))choices.Add(new(){Priority=choices.Count+1,PositionId=p.Id});}
        IEnumerable<int> savedCompanies(List<PreferenceSaveChoice> selected)=>selected.Select(c=>positions.FirstOrDefault(p=>p.Id==c.PositionId)?.CompanyId??saved?.Choices.FirstOrDefault(p=>p.PositionId==c.PositionId)?.CompanyId??int.MinValue);
        return new(context,Readiness,new(){RoundId=round,ExpectedVersion=saved?.Version??0,RequestId=Guid.NewGuid(),SourceVersion=await SourceVersion(context,positions),Choices=choices},positions,saved,Issues(context,saved,positions),history.Revisions.Reverse().ToArray(),position);
    }
    public async Task<PreferenceRevision> SaveAsync(PreferenceSaveForm form,int student)
    {
        RequireEnabled();Require(form.RoundId>0&&form.ExpectedVersion>=0&&form.RequestId!=Guid.Empty,"Biểu mẫu không hợp lệ. Hãy tải lại trang.",400);
        Require(form.Choices is{Count:>0}&&form.Choices.All(c=>c!=null),"Chọn ít nhất một nguyện vọng hợp lệ.");
        var choices=form.Choices!;Require(choices.Select(c=>c.Priority).SequenceEqual(Enumerable.Range(1,choices.Count))&&choices.All(c=>c.PositionId>0)&&choices.Select(c=>c.PositionId).Distinct().Count()==choices.Count,"Thứ tự phải liên tục từ 1, không trùng vị trí.");
        await Authorize(new(student,AppRoles.Student));Require(await db.CourseEnrollments.AnyAsync(e=>e.StudentId==student&&e.InternshipRoundId==form.RoundId&&e.RegistrationStatus=="Enrolled"),"Không có đăng ký học phần hợp lệ trong đợt này.",404);
        await using var roundLock=await store.LockRoundAsync(form.RoundId);await using var handle=await store.LockAsync(form.RoundId,student);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);await Authorize(new(student,AppRoles.Student));
        // Fresh source snapshot within the SQL transaction; no cached enrollment
        // from a previous view can authorize a write.
        if(enrollmentSource is SqlCourseEnrollmentSource sql)sql.Invalidate();
        var context=await Context(form.RoundId,student);var positions=await StudentPositions(form.RoundId,student);var history=store.Read(form.RoundId,student);
        var previous=history.Revisions.FirstOrDefault(r=>r.RequestId==form.RequestId);
        if(previous!=null){Require(previous.Choices.Select(c=>c.PositionId).SequenceEqual(choices.Select(c=>c.PositionId)),"Mã thao tác đã được dùng cho nội dung khác.",409);await transaction.CommitAsync();return previous;}
        Require(context.BlockReason==null,context.BlockReason??"Không thể đăng ký.",409);
        Require((history.Current?.Version??0)==form.ExpectedVersion,"Nguyện vọng đã thay đổi ở phiên khác. Tải lại và đối chiếu trước khi lưu.",409);
        var version=await SourceVersion(context,positions);Current(version,form.SourceVersion);
        var selected=choices.Select(c=>positions.FirstOrDefault(p=>p.Id==c.PositionId)).ToArray();Require(selected.All(p=>p!=null),"Có vị trí không còn hợp lệ hoặc sai đợt/ngành.",409);
        Require(selected.Select(p=>p!.CompanyId).Distinct().Count()==selected.Length,"Mỗi doanh nghiệp chỉ được chọn một lần.");
        Require(selected.All(p=>p!.Deadline>clock.GetUtcNow().UtcDateTime),"Có vị trí đã hết hạn đăng ký.",409);
        Require(selected.All(p=>p!.Remaining>0),"Có vị trí đã đủ chỉ tiêu. Vui lòng chọn vị trí còn chỗ.",409);
        var enrollment=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==form.RoundId&&e.StudentId==student&&e.RegistrationStatus=="Enrolled").Select(e=>e.EnrollmentId).SingleAsync();
        // SQL is read-only here. Keep its locks through the durable atomic append;
        // a later SQL change is displayed as a review issue, never silently applied.
        var row=store.Append(history,new(form.ExpectedVersion+1,enrollment,form.RoundId,student,form.RequestId,student,clock.GetUtcNow(),version,history.Hash,
            selected.Select((p,i)=>new PreferenceChoiceSnapshot(i+1,p!.Id,p.CompanyId,p.Company,p.Title,p.Version)).ToArray(),EligibilityVersion(context)));
        await transaction.CommitAsync();return row;
    }
    public async Task<PreferenceRegistrations> RegistrationsAsync(int? roundId,string? search,string? state,int? companyId,int? priority,int page,int admin,bool all=false)
    {
        await Authorize(new(admin,AppRoles.Admin));search=Search(search);state=ManagementSupport.Clean(state);Require(state is null or "Registered" or "Unregistered" or "Review" or "Withdrawn","Trạng thái lọc không hợp lệ.",400);Require(priority is null or >0,"Thứ tự lọc phải là số nguyên dương.",400);
        var rounds=await Rounds(new(admin,AppRoles.Admin));var round=roundId??rounds.FirstOrDefault()?.Id??0;Require(round==0||rounds.Any(r=>r.Id==round),"Không tìm thấy đợt.",404);var ready=Readiness;
        await using var roundLock=ready.Enabled&&round>0?await store.LockRoundAsync(round):null;
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);
        var entries=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round).OrderBy(e=>e.Student.StudentCode)
            .Select(e=>new{e.StudentId,e.RegistrationStatus,e.Student.StudentCode,Name=e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.Student.Class.MajorId,e.Student.Gpa,Supervisor=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.FullName}).ToArrayAsync();
        var positions=await Positions(ValidPositions(round));var contexts=ready.Enabled?await Contexts(round):[];var result=new List<PreferenceAdminStudent>();
        foreach(var e in entries){PreferenceRevision? saved=null;string[] issues=[];
            if(ready.Enabled){await using var handle=await store.LockAsync(round,e.StudentId);saved=store.Read(round,e.StudentId).Current;if(saved!=null)issues=Issues(contexts[e.StudentId],saved,positions.Where(p=>p.MajorId==null||p.MajorId==e.MajorId).ToArray());}
            result.Add(new(e.StudentId,e.StudentCode,e.Name,e.ClassName,e.Supervisor,e.Gpa,e.RegistrationStatus,saved,issues));
        }
        var demand=positions.Select(p=>p.CompanyId).Concat(result.SelectMany(r=>r.Saved?.Choices??[]).Select(c=>c.CompanyId)).Distinct().Select(id=>{
            var ps=positions.Where(p=>p.CompanyId==id).ToArray();var history=result.SelectMany(r=>r.Saved?.Choices??[]).Where(c=>c.CompanyId==id).ToArray();var wishes=result.Where(r=>r.RegistrationStatus=="Enrolled").SelectMany(r=>r.Saved?.Choices??[]).Where(c=>c.CompanyId==id).ToArray();var priorities=wishes.GroupBy(c=>c.Priority).OrderBy(g=>g.Key).Select(g=>new PreferencePriorityDemand(g.Key,g.Count())).ToArray();return new PreferenceDemand(id,ps.FirstOrDefault()?.Company??history.First().Company,priorities,ps.Sum(p=>p.Quota),ps.Sum(p=>p.Taken),ps.Sum(p=>p.Remaining));}).OrderByDescending(d=>d.Total).ThenBy(d=>d.Company).ToArray();
        var filtered=result.Where(r=>(search==null||new[]{r.Code,r.Name,r.ClassName,r.Supervisor}.Any(s=>s?.Contains(search,StringComparison.OrdinalIgnoreCase)==true))&&
            (state switch{"Registered"=>r.Saved!=null&&r.RegistrationStatus=="Enrolled","Unregistered"=>r.Saved==null&&r.RegistrationStatus=="Enrolled","Review"=>r.Issues.Count>0,"Withdrawn"=>r.RegistrationStatus=="Withdrawn",_=>true})&&
            (companyId==null&&priority==null||r.Saved?.Choices.Any(c=>(companyId==null||c.CompanyId==companyId)&&(priority==null||c.Priority==priority))==true)).ToArray();
        var priorityOptions=result.SelectMany(r=>r.Saved?.Choices??[]).Select(c=>c.Priority).Distinct().Order().ToArray();
        await transaction.CommitAsync();page=Math.Clamp(page,1,Math.Max(1,(filtered.Length+19)/20));return new(round,rounds.FirstOrDefault(r=>r.Id==round)?.Label??"Chưa có đợt",search,state,companyId,priority,page,filtered.Length,entries.Count(e=>e.RegistrationStatus=="Enrolled"),result.Count(r=>r.Saved!=null&&r.RegistrationStatus=="Enrolled"),result.Count(r=>r.Issues.Count>0),ready,rounds,all?filtered:filtered.Skip((page-1)*20).Take(20).ToArray(),demand,priorityOptions);
    }
    public async Task<PreferenceEditor> AdminDetailsAsync(int round,int student,int admin)
    {
        await Authorize(new(admin,AppRoles.Admin));RequireEnabled();var context=await Context(round,student);var positions=await StudentPositions(round,student);await using var handle=await store.LockAsync(round,student);var history=store.Read(round,student);
        return new(context,Readiness,new(){RoundId=round},positions,history.Current,Issues(context,history.Current,positions),history.Revisions.Reverse().ToArray());
    }
    public async Task<byte[]> ExportPreferencesAsync(int? round,string? search,string? state,int? company,int? priority,int admin)
    {
        RequireEnabled();var data=await RegistrationsAsync(round,search,state,company,priority,1,admin,true);using var book=new XLWorkbook();var sheet=book.AddWorksheet("NguyenVong");
        var headers=new[]{"MaSinhVien","HoTen","Lop","GVHD","PhienBan","ThuTu","DoanhNghiep","ViTri","CanDoiChieu"};for(var c=0;c<headers.Length;c++)sheet.Cell(1,c+1).Value=headers[c];var line=2;
        foreach(var student in data.Rows){var choices=student.Saved?.Choices??[];foreach(var choice in choices.Cast<PreferenceChoiceSnapshot?>().DefaultIfEmpty(null)){
            var values=new[]{student.Code,student.Name,student.ClassName,student.Supervisor??"Chưa phân công",student.Saved?.Version.ToString()??"",choice?.Priority.ToString()??"",choice?.Company??"Chưa đăng ký",choice?.Title??"",string.Join("; ",student.Issues)};
            for(var c=0;c<values.Length;c++){sheet.Cell(line,c+1).Value=values[c];sheet.Cell(line,c+1).Style.IncludeQuotePrefix=true;}line++;
        }}
        sheet.Row(1).Style.Font.Bold=true;sheet.Columns().Width=25;var stats=book.AddWorksheet("NhuCauToanDot");var hs=new[]{"DoanhNghiep","TongNguyenVong","ChiTieu","DangSuDung","ConLai"};for(var c=0;c<hs.Length;c++)stats.Cell(1,c+1).Value=hs[c];for(var i=0;i<data.Demand.Count;i++){var d=data.Demand[i];stats.Cell(i+2,1).Value=d.Company;var numbers=new[]{d.Total,d.Quota,d.Taken,d.Remaining};for(var c=0;c<numbers.Length;c++)stats.Cell(i+2,c+2).Value=numbers[c];}stats.Columns().Width=24;
        var byPriority=book.AddWorksheet("NhuCauTheoThuTu");var ph=new[]{"DoanhNghiep","ThuTu","SoNguyenVong"};for(var c=0;c<ph.Length;c++)byPriority.Cell(1,c+1).Value=ph[c];var n=2;foreach(var d in data.Demand)foreach(var p in d.ByPriority){byPriority.Cell(n,1).Value=d.Company;byPriority.Cell(n,2).Value=p.Priority;byPriority.Cell(n++,3).Value=p.Count;}byPriority.Columns().Width=28;
        var note=book.AddWorksheet("PhamVi");note.Cell(1,1).Value=data.Round;note.Cell(2,1).Value=$"NguyenVong: toàn bộ {data.Total} sinh viên thỏa bộ lọc trước phân trang; giữ toàn bộ lựa chọn của mỗi sinh viên, mỗi lựa chọn một dòng, chưa đăng ký một dòng trống. NhuCauToanDot và NhuCauTheoThuTu: toàn đợt, không chịu bộ lọc.";note.Cell(3,1).Value=$"Tìm: {search}; trạng thái: {state}; doanh nghiệp: {company}; ưu tiên: {priority}. Nguyện vọng không giữ chỗ, chưa là phân bổ hoặc tiếp nhận.";note.Column(1).Width=120;
        using var output=new MemoryStream();book.SaveAs(output);return output.ToArray();
    }
    public async Task<byte[]> ExportAllocationInputAsync(int round,int admin)
    {
        RequireEnabled();var data=await RegistrationsAsync(round,null,null,null,null,1,admin,true);
        return JsonSerializer.SerializeToUtf8Bytes(new{Format="FIXLAB06.PreferenceInput.v2",RoundId=round,GeneratedAt=clock.GetUtcNow(),AllocationPerformed=false,MustRevalidateSqlAndPreferences=true,
            Students=data.Rows.Select(s=>new{s.StudentId,s.Code,s.RegistrationStatus,PreferenceVersion=s.Saved?.Version??0,s.Saved?.EnrollmentId,s.Saved?.SourceVersion,s.Saved?.EligibilityVersion,s.Saved?.SavedAt,Choices=s.Saved?.Choices??[],ReviewIssues=s.Issues}),Capacity=data.Demand,PriorityDemand=data.PriorityTotals},new JsonSerializerOptions{WriteIndented=true});
    }
}

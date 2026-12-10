using System.Data;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

// One official enrollment-based projection shared by all four roles. Draft plans
// never enter this query. Appraisal is an audited receipt of this exact snapshot,
// separate from placement/group completion, grading and result publication.
public sealed partial class ExecutionProgressService(DoAnDbContext db,ICourseEnrollmentSource enrollmentSource,TimeProvider clock)
{
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private static void Require(bool ok,string message,int status=422)=>InternshipSupport.Require(ok,message,status);
    private Task Authorize(int actor,string role)=>InternshipSupport.AuthorizeAsync(db,new(actor,role),AppRoles.All);
    private static string Entity(string module)=>"GV05."+module+"Progress";
    private sealed record Receipt(string Fingerprint,string Reason);
    private static Receipt? ReadReceipt(AuditLog? log){try{return log?.DetailDescription is string json?JsonSerializer.Deserialize<Receipt>(json):null;}catch(JsonException){return null;}}
    private async Task<List<ExecutionRow>> ReadAsync(int actor,string role,ExecutionFilter f,IReadOnlyCollection<int>? gradingPlacements=null,int? detailId=null)
    {
        await Authorize(actor,role);
        Require(f.Module is "All" or "Internship" or "Thesis","Học phần không hợp lệ.");
        Require(f.Status==null||ExecutionText.States.Contains(f.Status),"Trạng thái tiến độ không hợp lệ.");
        Require(!f.RoundId.HasValue||f.RoundId>0&&f.Module!="All","Chọn học phần cụ thể trước khi lọc đợt.");
        Require(!f.CompanyId.HasValue||f.CompanyId!=0,"Mã doanh nghiệp không hợp lệ.");
        if(!db.Stage3Enabled)return [];
        if(enrollmentSource is SqlCourseEnrollmentSource source)source.Invalidate();
        var q=db.CourseEnrollments.AsNoTracking().Where(e=>e.RegistrationStatus=="Enrolled");
        if(detailId.HasValue)q=f.Module=="Internship"?q.Where(e=>db.InternshipPlacements.Any(p=>p.PlacementId==detailId&&p.StudentId==e.StudentId&&p.InternshipRoundId==e.InternshipRoundId)):q.Where(e=>db.ThesisGroupMembers.Any(m=>m.GroupId==detailId&&m.StudentId==e.StudentId&&m.ThesisRoundId==e.ThesisRoundId&&m.MemberStatus=="Active"));
        if(gradingPlacements!=null)q=q.Where(e=>db.InternshipPlacements.Any(p=>gradingPlacements.Contains(p.PlacementId)&&p.StudentId==e.StudentId&&p.InternshipRoundId==e.InternshipRoundId));
        if(role==AppRoles.Student)q=q.Where(e=>e.StudentId==actor);
        if(role==AppRoles.Lecturer)q=q.Where(e=>e.SupervisorLecturerId==actor);
        if(role==AppRoles.Employer)q=q.Where(e=>e.InternshipRoundId!=null&&db.InternshipPlacements.Any(p=>p.StudentId==e.StudentId&&p.InternshipRoundId==e.InternshipRoundId&&(p.Status=="Active"||p.Status=="Completed")&&(p.PlacementSource!="School"||p.EmployerDecision=="Accepted")&&p.Company!.CompanyNavigation.UserId==actor));
        if(f.Module=="Internship")q=q.Where(e=>e.InternshipRoundId!=null);if(f.Module=="Thesis")q=q.Where(e=>e.ThesisRoundId!=null);
        if(f.RoundId.HasValue)q=f.Module=="Internship"?q.Where(e=>e.InternshipRoundId==f.RoundId):q.Where(e=>e.ThesisRoundId==f.RoundId);
        if(f.DepartmentId.HasValue)q=q.Where(e=>e.Student.Class.Major.DepartmentId==f.DepartmentId);
        if(f.MajorId.HasValue)q=q.Where(e=>e.Student.Class.MajorId==f.MajorId);
        if(f.ClassId.HasValue)q=q.Where(e=>e.Student.ClassId==f.ClassId);
        if(f.LecturerId.HasValue)q=q.Where(e=>e.SupervisorLecturerId==f.LecturerId);
        // This read model needs eligibility/name fields only. Loading full Users,
        // roles and lecturer entities produces a wide collection join and a large
        // sort/hash memory grant on every dashboard request.
        var data=await q
            .Select(e=>new {
                e.EnrollmentId,e.StudentId,e.InternshipRoundId,e.ThesisRoundId,e.SupervisorLecturerId,e.RowVersion,
                e.Student.StudentCode,e.Student.Gpa,e.Student.ClassId,e.Student.TrainingProgramVersionId,
                e.Student.Class.ClassName,e.Student.Class.CohortYear,e.Student.Class.MajorId,e.Student.Class.Major.DepartmentId,
                e.Student.StudentNavigation.FullName,e.Student.StudentNavigation.IsActive,
                HasStudentRole=e.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student),
                LecturerName=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.FullName,
                LecturerEmail=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.Email
            }).ToArrayAsync();
        var es=data.Select(e=>new CourseEnrollment{
            EnrollmentId=e.EnrollmentId,StudentId=e.StudentId,InternshipRoundId=e.InternshipRoundId,
            ThesisRoundId=e.ThesisRoundId,SupervisorLecturerId=e.SupervisorLecturerId,RowVersion=e.RowVersion,
            Student=new(){StudentId=e.StudentId,StudentCode=e.StudentCode,Gpa=e.Gpa,ClassId=e.ClassId,TrainingProgramVersionId=e.TrainingProgramVersionId,
                Class=new(){ClassId=e.ClassId,ClassName=e.ClassName,CohortYear=e.CohortYear,MajorId=e.MajorId,Major=new(){MajorId=e.MajorId,DepartmentId=e.DepartmentId}},
                StudentNavigation=new(){UserId=e.StudentId,FullName=e.FullName,IsActive=e.IsActive,
                    UserRoles=e.HasStudentRole?[new(){Role=new(){RoleCode=AppRoles.Student}}]:[]}},
            SupervisorLecturer=e.SupervisorLecturerId is int lecturer?new(){LecturerId=lecturer,LecturerNavigation=new(){FullName=e.LecturerName!,Email=e.LecturerEmail!}}:null
        }).ToArray();
        var rows=new List<ExecutionRow>();
        await InternshipRows(es.Where(e=>e.InternshipRoundId!=null).ToArray(),actor,role,f,rows);
        if(role!=AppRoles.Employer&&!f.CompanyId.HasValue)await ThesisRows(es.Where(e=>e.ThesisRoundId!=null).ToArray(),actor,role,rows);
        return rows;
    }
    private async Task<Dictionary<string,AuditLog>> AppraisalReceipts(string module,IEnumerable<int> ids)
    {
        var entity=Entity(module);var result=new Dictionary<string,AuditLog>();
        foreach(var keys in ids.Where(id=>id>0).Distinct().Select(id=>id.ToString()).Chunk(500)){
            var logs=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==entity&&keys.Contains(l.EntityId!)&&(l.ActionType=="GV05.Appraised"||l.ActionType=="GV05.AppraisalRevoked"))
                .Where(l=>!db.AuditLogs.Any(n=>n.EntityName==entity&&n.EntityId==l.EntityId&&(n.ActionType=="GV05.Appraised"||n.ActionType=="GV05.AppraisalRevoked")&&n.LogId>l.LogId)).ToArrayAsync();
            foreach(var log in logs)result.Add(log.EntityId!,log);
        }
        return result;
    }
    private Task<ExecutionRow> Finish(ExecutionRow row,object snapshot,IReadOnlyDictionary<string,AuditLog> receipts)
    {
        var fingerprint=ManagementSupport.Version(snapshot);lastFingerprints[(row.Module,row.Id)]=fingerprint;var entity=Entity(row.Module);var id=row.Id.ToString();
        var latest=receipts.GetValueOrDefault(id);
        var appraised=latest?.ActionType=="GV05.Appraised"&&ReadReceipt(latest)?.Fingerprint==fingerprint&&row.Ready;
        var state=appraised?"Appraised":row.Ready?"Ready":row.Revisions>0?"NeedsRevision":row.Overdue>0?"Overdue":row.Waiting>0?"Waiting":row.Status;
        return Task.FromResult(row with{Status=state,Appraised=appraised,Version=ManagementSupport.Version(new{fingerprint,Receipt=latest?.LogId}),Reason=appraised?"Đã thẩm định nội dung thực hiện; chưa xác nhận điểm hoặc kết quả bảo vệ.":row.Reason});
    }
    public async Task<ExecutionPage> ListAsync(ExecutionFilter f,int actor,string role,bool all=false,bool summaryOnly=false)
    {
        var rows=await ReadAsync(actor,role,f);
        var search=ManagementSupport.Clean(f.Search);if(search?.Length>150)search=search[..150];f.Search=search;
        IEnumerable<ExecutionRow> result=rows;
        if(search!=null)result=result.Where(r=>(r.Code+" "+r.Name+" "+r.Company+" "+r.Topic).Contains(search,StringComparison.OrdinalIgnoreCase));
        if(f.Status!=null)result=result.Where(r=>r.Status==f.Status);
        var selected=result.OrderBy(r=>r.Module).ThenBy(r=>r.Code).ToArray();f.Page=Math.Clamp(f.Page,1,Math.Max(1,(selected.Length+19)/20));
        ExecutionPage Page(IReadOnlyList<ExecutionRow> pageRows,IReadOnlyList<ExecutionChoice> departments,IReadOnlyList<ExecutionChoice> majors,IReadOnlyList<ExecutionChoice> classes,IReadOnlyList<ExecutionChoice> lecturers,IReadOnlyList<ExecutionChoice> companies,IReadOnlyList<ExecutionChoice> rounds)=>
            new(f,role,pageRows,selected.Length,rows.SelectMany(r=>r.Students).Distinct().Count(),selected.Count(r=>r.Status is "InProgress" or "Waiting" or "NeedsRevision" or "Overdue"),selected.Count(r=>r.Status=="NotStarted"),selected.Sum(r=>r.Waiting),selected.Count(r=>r.Revisions>0),selected.Count(r=>r.Overdue>0),selected.Count(r=>r.Appraised),departments,majors,classes,lecturers,companies,rounds){ScopeRecords=rows.Count,FilteredStudents=selected.SelectMany(r=>r.Students).Distinct().Count(),Groups=selected.Count(r=>r.Module=="Thesis"&&r.Id>0),Ready=selected.Count(r=>r.Ready&&!r.Appraised),WaitingRecords=selected.Count(r=>r.Waiting>0),Reports=selected.Sum(r=>r.Module=="Internship"?r.ReportsSubmitted:r.SubmittedUnits)};
        // Dashboard uses the exact same assessed rows/counters, without loading
        // filter catalogs and table details that its compact summary never shows.
        if(summaryOnly)return Page([],[],[],[],[],[],[]);
        var departments=await db.Departments.AsNoTracking().OrderBy(d=>d.DepartmentName).Select(d=>new ExecutionChoice(d.DepartmentId,d.DepartmentName)).ToArrayAsync();
        var majors=await db.Majors.AsNoTracking().OrderBy(d=>d.MajorName).Select(d=>new ExecutionChoice(d.MajorId,d.MajorName)).ToArrayAsync();
        var classes=await db.Classes.AsNoTracking().OrderBy(d=>d.ClassName).Select(d=>new ExecutionChoice(d.ClassId,d.ClassName)).ToArrayAsync();
        var lecturers=role==AppRoles.Admin?await db.Lecturers.OrderBy(l=>l.LecturerNavigation.FullName).Select(l=>new ExecutionChoice(l.LecturerId,l.LecturerNavigation.FullName)).ToArrayAsync():[];
        var companies=role==AppRoles.Admin?await db.Companies.OrderBy(c=>c.CompanyName).Select(c=>new ExecutionChoice(c.CompanyId,c.CompanyName)).ToArrayAsync():[];
        var rounds=f.Module=="Internship"?await db.InternshipRounds.OrderByDescending(r=>r.InternshipRoundId).Select(r=>new ExecutionChoice(r.InternshipRoundId,r.RoundName)).ToArrayAsync():f.Module=="Thesis"?await db.ThesisRounds.OrderByDescending(r=>r.ThesisRoundId).Select(r=>new ExecutionChoice(r.ThesisRoundId,r.RoundName)).ToArrayAsync():[];
        return Page(all?selected:selected.Skip((f.Page-1)*20).Take(20).ToArray(),departments,majors,classes,lecturers,companies,rounds);
    }
    // A grading list needs the same appraisal snapshots as DetailsAsync, but
    // loads their enrollment, diaries and reports together rather than per row.
    internal Task<List<ExecutionRow>> InternshipGradingRowsAsync(int admin,IReadOnlyCollection<int> placements)=>
        ReadAsync(admin,AppRoles.Admin,new(){Module="Internship"},placements);
    public async Task<ExecutionRow> DetailsAsync(string module,int id,int actor,string role){
        Require(module is "Internship" or "Thesis","Học phần không hợp lệ.");
        var row=(await ReadAsync(actor,role,new(){Module=module},detailId:id)).SingleOrDefault(r=>r.Id==id&&id>0);Require(row!=null,"Không tìm thấy hồ sơ chính thức trong phạm vi được giao.",404);return row!;
    }
    public async Task<int> AppraiseAsync(string module,int id,ProgressAppraisalForm form,int actor,string role,bool revoke=false){
        Require(role==AppRoles.Lecturer,"Chỉ GVHD chính thức được thẩm định nội dung.",403);InternshipSupport.Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try{
            await ManagementSupport.LockAsync(db);
            if(module=="Thesis"&&db.Database.IsSqlServer())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT r.ThesisRoundId FROM dbo.ThesisRounds r WITH (UPDLOCK,HOLDLOCK) JOIN dbo.ThesisGroups g ON g.ThesisRoundId=r.ThesisRoundId WHERE g.GroupId={id}");
            var row=await DetailsAsync(module,id,actor,role);Require(row.Version==form.Version,"Tiến độ/phân công đã đổi; tải lại trước khi thẩm định.",409);
            var open=module=="Internship"
                ? await db.InternshipRounds.AnyAsync(r=>r.InternshipRoundId==row.RoundId&&(r.Status=="Open"||r.Status=="InProgress"))
                : await db.ThesisRounds.AnyAsync(r=>r.ThesisRoundId==row.RoundId&&(r.Status=="InProgress"||r.Status=="Defense"));
            Require(open,"Đợt đã đóng hoặc chưa thực hiện; không thay đổi thẩm định.",409);
            Require(revoke?row.Appraised:row.Ready&&!row.Appraised,revoke?"Hồ sơ chưa có thẩm định hiện hành.":"Chưa đủ nội dung đã được xác nhận/duyệt để thẩm định hoặc đã thẩm định.",409);
            var entity=Entity(module);var key=id.ToString();var previous=await db.AuditLogs.Where(l=>l.EntityName==entity&&l.EntityId==key&&(l.ActionType=="GV05.Appraised"||l.ActionType=="GV05.AppraisalRevoked")).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
            // The snapshot hash is available from the same projection used by Finish.
            var snapshot=lastFingerprints[(module,id)];
            ManagementSupport.Log(db,actor,revoke?"GV05.AppraisalRevoked":"GV05.Appraised",entity,id,JsonSerializer.Serialize(new Receipt(snapshot,form.Reason.Trim())));
            var recipients=row.Students.Concat(await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Admin)).Select(u=>u.UserId).ToArrayAsync());
            if(module=="Internship"){var company=await db.InternshipPlacements.Where(p=>p.PlacementId==id).Select(p=>p.CompanyId).SingleAsync();if(company.HasValue)recipients=recipients.Concat(await InternshipCapacity.OwnersAsync(db,company.Value));}
            foreach(var recipient in recipients.Distinct())NotificationWriter.Add(db,Now,[recipient],revoke?"Thẩm định cần đối chiếu lại":"Đã thẩm định nội dung thực hiện",revoke?"GVHD đã thu hồi thẩm định có lý do; xem tiến độ để tiếp tục.":"GVHD đã xác nhận mức độ hoàn thành nội dung. Đây không phải điểm hoặc kết quả bảo vệ.","/"+(row.Students.Contains(recipient)?"Student":await db.Lecturers.AnyAsync(l=>l.LecturerId==recipient)?"Lecturer":await db.Companies.AnyAsync(c=>c.EmployerUserId==recipient)?"Employer":"Admin")+"/Progress");
            await db.SaveChangesAsync();await tx.CommitAsync();return id;
        }catch{db.ChangeTracker.Clear();throw;}
    }
    private readonly Dictionary<(string,int),string> lastFingerprints=[];
    public async Task<byte[]> ExportAsync(ExecutionFilter filter,int actor,string role){
        var p=await ListAsync(filter,actor,role,true);using var book=new XLWorkbook();var sheet=book.AddWorksheet("TienDoChinhThuc");
        var headers=new[]{"Học phần","Mã sinh viên","Sinh viên / nhóm","Lớp","Đợt","GVHD","Doanh nghiệp","Vị trí","Trạng thái nội dung","Nhật ký thiếu","Nội dung chờ phản hồi","Cần sửa","Quá hạn nộp thực tế","Đối chiếu","Đơn vị tiến độ","Đã nộp","Đã xác nhận / duyệt","Tổng cần hoàn thành","Phần trăm nội dung","Đề tài","Đã thẩm định","Báo cáo TT đã duyệt / tổng"};
        for(var c=0;c<headers.Length;c++)sheet.Cell(1,c+1).Value=headers[c];
        for(var i=0;i<p.Rows.Count;i++){var r=p.Rows[i];var values=new[]{ExecutionText.Module(r.Module),r.Code,r.Name,r.Class,r.Round,r.Lecturer??"",r.Company??"",r.Position??"",ExecutionText.State(r.Status),r.MissingDiaries.ToString(),r.Waiting.ToString(),r.Revisions.ToString(),r.Overdue.ToString(),r.Reason,r.Module=="Internship"?"Tuần nhật ký được doanh nghiệp xác nhận":"Mốc được GVHD duyệt",r.SubmittedUnits.ToString(),r.ConfirmedUnits.ToString(),r.TotalUnits.ToString(),r.Percent?.ToString()??"Chưa có kế hoạch",r.Topic??"",r.Appraised?"Có":"Chưa",r.Module=="Internship"?$"{r.ReportsApproved}/{r.ReportTotal}":""};
            for(var j=0;j<values.Length;j++){sheet.Cell(i+2,j+1).Value=values[j];sheet.Cell(i+2,j+1).Style.IncludeQuotePrefix=true;}}
        var scope=book.AddWorksheet("PhamVi");scope.Cell(1,1).Value="Toàn bộ kết quả đúng bộ lọc, trước phân trang. Một dòng thực tập/sinh viên hoặc đồ án/nhóm; không phải bảng điểm.";scope.Cell(2,1).Value=$"Học phần: {filter.Module}; đợt: {filter.RoundId}; khoa: {filter.DepartmentId}; ngành: {filter.MajorId}; lớp: {filter.ClassId}; GVHD: {filter.LecturerId}; doanh nghiệp: {filter.CompanyId}; trạng thái: {filter.Status}; tìm: {filter.Search}";scope.Cell(2,1).Style.IncludeQuotePrefix=true;scope.Cell(3,1).Value=$"{p.Total} hồ sơ; {p.FilteredStudents} sinh viên không trùng; {p.Groups} nhóm đồ án. Thời điểm UTC+7: {InternshipSupport.Local(Now):dd/MM/yyyy HH:mm}";scope.Column(1).Width=120;scope.Column(1).Style.Alignment.WrapText=true;
        sheet.Columns().Width=26;sheet.SheetView.FreezeRows(1);using var stream=new MemoryStream();book.SaveAs(stream);return stream.ToArray();
    }
}

using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class SupervisionService(DoAnDbContext db,ICourseEnrollmentSource enrollmentSource,SupervisionDraftStore drafts,
    SupervisionPreviewStore previews,TimeProvider clock,SupervisionWorkflowStore workflow,ISupervisionWorkflowFaults workflowFaults,SupervisionWorkflowDeployment deployment)
{
    private sealed record Snapshot(int Department,string Status,Models.Entities.Student[] Students,CourseEnrollment[] Enrollments,SupervisorRow[] Lecturers,string Fingerprint);
    private static void Require(bool ok,string message,int status=422)=>InternshipSupport.Require(ok,message,status);
    private async Task AdminAsync(int actor)
    { Require(db.Stage3Enabled,"Giai đoạn 3 chưa được bật.",409); Require(await IsAdminAsync(db,actor),"Cần Admin đang hoạt động.",403); }
    private IQueryable<CourseEnrollment> Enrollments(string module,int round)=>db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round);
    private IQueryable<RoundLecturerQuota> Quotas(string module,int round)=>db.RoundLecturerQuotas.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round);
    private async Task<(int Department,string Status)> RoundAsync(string module,int round)
    {
        Require(module is "Internship" or "Thesis","Chọn đúng học phần.");
        if(module=="Internship") { var r=await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.InternshipRoundId==round); Require(r!=null,"Không tìm thấy đợt.",404);return(r!.DepartmentId,r.Status); }
        var t=await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.ThesisRoundId==round);Require(t!=null,"Không tìm thấy đợt.",404);return(t!.DepartmentId,t.Status);
    }
    private async Task<Snapshot> ReadAsync(string module,int round)
    {
        if(enrollmentSource is SqlCourseEnrollmentSource sqlSource)sqlSource.Invalidate();
        var r=await RoundAsync(module,round);
        var students=await db.Students.AsNoTracking().Include(s=>s.Class).ThenInclude(c=>c.Major)
            .Include(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(ur=>ur.Role)
            .Where(s=>s.Class.Major.DepartmentId==r.Department).OrderBy(s=>s.StudentCode).ToArrayAsync();
        var enrollments=await Enrollments(module,round).AsNoTracking().Include(e=>e.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).ToArrayAsync();
        var qs=await Quotas(module,round).AsNoTracking().ToArrayAsync();
        var ls=await db.Lecturers.AsNoTracking().Where(l=>l.DepartmentId==r.Department && l.LecturerNavigation.IsActive &&
            l.LecturerNavigation.UserRoles.Any(ur=>ur.Role.RoleCode==AppRoles.Lecturer)).OrderBy(l=>l.LecturerCode)
            .Select(l=>new{l.LecturerId,l.LecturerCode,l.LecturerNavigation.FullName,l.Department.DepartmentName,l.Specialization}).ToArrayAsync();
        var lecturers=ls.Select(l=>{var q=qs.SingleOrDefault(q=>q.LecturerId==l.LecturerId);return new SupervisorRow(l.LecturerId,l.LecturerCode,l.FullName,l.DepartmentName,l.Specialization,q?.StudentLimit,
            enrollments.Count(e=>e.SupervisorLecturerId==l.LecturerId&&e.RegistrationStatus=="Enrolled"),q==null?"new":Convert.ToHexString(q.RowVersion));}).ToArray();
        var fingerprint=Version(new{r,SchoolSource=drafts.Read(),Students=students.Select(s=>new{s.StudentId,s.StudentCode,s.Gpa,s.Skills,s.ClassId,s.Class.CohortYear,s.Class.MajorId,s.Class.Major.DepartmentId,s.TrainingProgramVersionId,
            s.StudentNavigation.IsActive,Roles=s.StudentNavigation.UserRoles.Select(x=>x.Role.RoleCode).Order().ToArray()}),
            Enrollments=enrollments.OrderBy(e=>e.EnrollmentId).Select(e=>new{e.EnrollmentId,Version=Convert.ToHexString(e.RowVersion)}),Lecturers=lecturers});
        return new(r.Department,r.Status,students,enrollments,lecturers,fingerprint);
    }
    private CourseEligibilityAssessment Assess(Models.Entities.Student s,string module,int round,int dept)=>CourseEnrollmentEligibility.Assess(s,module,round,dept,enrollmentSource,clock);
    public async Task<int> DefaultRoundAsync(string module,int actor)
    {
        await AdminAsync(actor);Require(module is "Internship" or "Thesis","Học phần không hợp lệ.");
        var enrolled=db.CourseEnrollments.AsNoTracking().Where(e=>e.RegistrationStatus=="Enrolled");
        return module=="Internship"
            ?await enrolled.Where(e=>e.InternshipRoundId!=null&&db.InternshipRounds.Any(r=>r.InternshipRoundId==e.InternshipRoundId&&r.Status!="Closed")).Select(e=>e.InternshipRoundId!.Value).Distinct().OrderByDescending(id=>id).FirstOrDefaultAsync()
            :await enrolled.Where(e=>e.ThesisRoundId!=null&&db.ThesisRounds.Any(r=>r.ThesisRoundId==e.ThesisRoundId&&r.Status!="Closed")).Select(e=>e.ThesisRoundId!.Value).Distinct().OrderByDescending(id=>id).FirstOrDefaultAsync();
    }
    public Task<SupervisionPage> ListAsync(string module,int round,string? search,string? filter,int? lecturerId,int page,int actor)=>
        ReadListAsync(module,round,search,filter,lecturerId,page,actor,false);
    private async Task<SupervisionPage> ReadListAsync(string module,int round,string? search,string? filter,int? lecturerId,int page,int actor,bool allRows)
    {
        await AdminAsync(actor);Require(module is "Internship" or "Thesis","Học phần không hợp lệ.");
        var rounds=module=="Internship"?await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Select(r=>new SupervisionRound(r.InternshipRoundId,r.RoundName)).ToArrayAsync():
            await db.ThesisRounds.AsNoTracking().OrderByDescending(r=>r.ThesisRoundId).Select(r=>new SupervisionRound(r.ThesisRoundId,r.RoundName)).ToArrayAsync();
        var plan=drafts.Read();if(plan?.Modules?.Contains(module)!=true)plan=null;
        var school=plan?.Rows.ToDictionary(x=>x.StudentId)??[];
        var eligibleIds=new HashSet<int>();
        var rows=new List<SupervisionStudent>();SupervisorRow[] lecturers=[];var assigned=0;var eligible=0;var officialStudents=0;var pdfStudents=0;string? roundStatus=null;
        if(round>0) {
            var snapshot=await ReadAsync(module,round);lecturers=snapshot.Lecturers;roundStatus=snapshot.Status;
            var registered=snapshot.Enrollments.Where(e=>e.RegistrationStatus=="Enrolled").Select(e=>e.StudentId).ToHashSet();
            officialStudents=registered.Count;pdfStudents=school.Values.Count(r=>r.Source=="School"&&registered.Contains(r.StudentId));
            foreach(var s in snapshot.Students.Where(s=>registered.Contains(s.StudentId))) {
                var es=snapshot.Enrollments.Where(e=>e.StudentId==s.StudentId).ToArray();var e=es.Length==1?es[0]:null;
                var assessment=Assess(s,module,round,snapshot.Department);if(assessment.CanRegister){eligible++;eligibleIds.Add(s.StudentId);}
                var official=e?.SupervisorLecturerId!=null&&e.RegistrationStatus=="Enrolled";if(official)assigned++;
                var draft=school.GetValueOrDefault(s.StudentId);
                var name=official?e!.SupervisorLecturer?.LecturerNavigation.FullName:draft?.LecturerSourceName;
                var reason=official?"Đã phân công chính thức":!assessment.CanRegister?assessment.Reason:draft?.Issue!=null?"Cần đối chiếu: "+draft.Issue:draft?.Source=="School"?"Giảng viên theo nguồn PDF; chưa xác nhận phân công cho đợt này.":"Chờ phân công giảng viên theo định mức của đợt.";
                rows.Add(new(s.StudentId,e?.EnrollmentId??0,s.StudentCode,s.StudentNavigation.FullName,s.Class.ClassName,s.Gpa,
                    official?e!.SupervisorLecturerId:draft?.LecturerId,name,official?"Official":draft!=null?"Draft":"Unassigned",
                    reason,e==null?"":Convert.ToHexString(e.RowVersion),official?e!.AssignmentSource:draft?.Source));
            }
        } else if(plan!=null) {
            var ids=school.Keys.ToArray();var students=await db.Students.AsNoTracking().Include(s=>s.Class).Include(s=>s.StudentNavigation).Where(s=>ids.Contains(s.StudentId)).OrderBy(s=>s.StudentCode).ToArrayAsync();
            rows.AddRange(students.Select(s=>{var d=school[s.StudentId];return new SupervisionStudent(s.StudentId,0,s.StudentCode,s.StudentNavigation.FullName,s.Class.ClassName,s.Gpa,d.LecturerId,d.LecturerSourceName,d.LecturerId.HasValue||d.Source=="School"?"Draft":"Unassigned",DraftReason(d),"",d.Source);}));
            var qs=await db.RoundLecturerQuotas.AsNoTracking().Where(q=>q.DemoCourseReference==plan.CourseReference).Include(q=>q.Lecturer).ThenInclude(l=>l.LecturerNavigation).Include(q=>q.Lecturer.Department).ToArrayAsync();
            lecturers=qs.Select(q=>new SupervisorRow(q.LecturerId,q.Lecturer.LecturerCode,q.Lecturer.LecturerNavigation.FullName,q.Lecturer.Department.DepartmentName,q.Lecturer.Specialization,q.StudentLimit,
                school.Values.Count(r=>r.LecturerId==q.LecturerId),Convert.ToHexString(q.RowVersion))).OrderBy(l=>l.Code).ToArray();
        }
        var unassigned=rows.Count-assigned;search=InternshipSupport.Search(search);IEnumerable<SupervisionStudent> query=rows;
        if(search!=null)query=query.Where(r=>r.Code.Contains(search,StringComparison.OrdinalIgnoreCase)||r.Name.Contains(search,StringComparison.OrdinalIgnoreCase));
        if(lecturerId.HasValue)query=query.Where(r=>r.LecturerId==lecturerId);
        if(filter is "Official" or "Draft" or "Unassigned")query=query.Where(r=>r.Status==filter);
        if(filter=="Eligible")query=query.Where(r=>eligibleIds.Contains(r.Id));
        var result=query.ToArray();page=InternshipSupport.Page(page,result.Length);
        return new(module,round,search,filter,lecturerId,page,result.Length,rounds,lecturers,allRows?result:result.Skip((page-1)*20).Take(20).ToArray(),assigned,eligible,unassigned,school.Values.Count(r=>r.Source=="School"),plan?.CourseReference){OfficialStudents=officialStudents,PdfStudents=pdfStudents,RoundStatus=roundStatus,
            Balance=round>0?SupervisionBalancer.Summarize(lecturers,rows):[]};
    }
    private static string DraftReason(SchoolSupervisionRow d)=>(d.RegistrationStatus=="Reserved"?"Đăng ký giữ chỗ · không chuyển thành đăng ký chính thức. ":"")+
        (d.Issue!=null?"Cần đối chiếu: "+d.Issue+". ":"")+(d.Source=="School"?"Giảng viên theo nguồn PDF":d.Source=="Existing"?"Giữ thông tin phân công cũ":"Gợi ý phân công đã lưu")+
        ". Bản đối chiếu nguồn chưa thay phân công chính thức của từng đợt học phần.";
    private async Task LockAsync()
    {
        await ManagementSupport.LockAsync(db);
        await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='GV03.Supervision',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51201,'GV03 lock unavailable.',1;");
    }
    public async Task<int> SaveQuotaAsync(SupervisorQuotaForm form,int actor)
    {
        await AdminAsync(actor);Require(form.StudentLimit>=0,"Định mức phải không âm.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();await AdminAsync(actor);
        if(form.RoundId==0) {
            var plan=drafts.Read();Require(plan!=null,"Chưa có đợt trình diễn.");
            var quota=await db.RoundLecturerQuotas.SingleOrDefaultAsync(q=>q.DemoCourseReference==plan!.CourseReference&&q.LecturerId==form.LecturerId);
            Require(quota!=null&&Convert.ToHexString(quota.RowVersion)==form.Version,"Định mức đã thay đổi. Tải lại trang.",409);
            Require(form.StudentLimit>=plan!.Rows.Count(r=>r.LecturerId==form.LecturerId),"Không hạ định mức dưới tải dự kiến đã lưu.",409);
            var previous=quota!.StudentLimit;quota.StudentLimit=form.StudentLimit;quota.UpdatedByUserId=actor;quota.UpdatedAt=clock.GetUtcNow().UtcDateTime;
            Log(db,actor,"GV03.DemoQuotaConfigured","Lecturer",form.LecturerId,JsonSerializer.Serialize(new{plan.CourseReference,Old=previous,New=form.StudentLimit,Purpose="Owner demonstration; not school policy"}));
            await db.SaveChangesAsync();await tx.CommitAsync();return 0;
        }
        var snapshot=await ReadAsync(form.Module,form.RoundId);Require(snapshot.Status is "Open" or "InProgress" or "Defense","Đợt không còn cho phép cấu hình.",409);
        var lecturer=snapshot.Lecturers.SingleOrDefault(l=>l.Id==form.LecturerId);Require(lecturer!=null,"Giảng viên phải hoạt động và cùng khoa.");
        Require(lecturer!.Version==form.Version,"Định mức đã thay đổi. Tải lại trang.",409);Require(form.StudentLimit>=lecturer.Load,"Không hạ định mức dưới số đã phân công.",409);
        var q=await Quotas(form.Module,form.RoundId).SingleOrDefaultAsync(q=>q.LecturerId==form.LecturerId);
        var old=q?.StudentLimit;
        if(q==null){q=new(){LecturerId=form.LecturerId,InternshipRoundId=form.Module=="Internship"?form.RoundId:null,ThesisRoundId=form.Module=="Thesis"?form.RoundId:null};db.Add(q);}
        q.StudentLimit=form.StudentLimit;q.UpdatedByUserId=actor;q.UpdatedAt=clock.GetUtcNow().UtcDateTime;
        Log(db,actor,"GV03.QuotaConfigured","Lecturer",form.LecturerId,JsonSerializer.Serialize(new{form.Module,form.RoundId,Old=old,New=form.StudentLimit}));
        await db.SaveChangesAsync();await tx.CommitAsync();return form.RoundId;
    }
    // Compatibility helper for existing callers without GPA input. Stable ties.
    public static int? ChooseLecturer(IReadOnlyList<SupervisorRow> lecturers,IReadOnlyDictionary<int,int> loads,string? skills)
    {
        var candidates=lecturers.Where(l=>l.Limit.HasValue&&loads.GetValueOrDefault(l.Id)<l.Limit.Value).ToArray();
        if(candidates.Length==0)return null;
        var suitable=candidates.Where(l=>!string.IsNullOrWhiteSpace(skills)&&!string.IsNullOrWhiteSpace(l.Specialization)&&
            Regex.Split(l.Specialization!,@"[,;/\s]+").Any(t=>t.Length>=3&&skills.Contains(t,StringComparison.OrdinalIgnoreCase))).ToArray();
        if(suitable.Length>0)candidates=suitable;
        var min=candidates.Min(l=>loads.GetValueOrDefault(l.Id));var ties=candidates.Where(l=>loads.GetValueOrDefault(l.Id)==min).ToArray();
        return ties.OrderBy(l=>l.Code,StringComparer.Ordinal).ThenBy(l=>l.Id).First().Id;
    }
    public async Task<Guid> PreviewAsync(SupervisionPreviewForm form,int actor)
    {
        await AdminAsync(actor);Require(form.Mode is "Manual" or "Auto" or "School" or "SchoolPlan","Hình thức không hợp lệ.");
        form.Reason=form.Reason?.Trim()??"";form.Reference=form.Reference?.Trim()??"";
        Require(form.Reason.Length is >=3 and <=500&&form.Reference.Length is >0 and <=300,"Cần lý do và nguồn hợp lệ.");
        var snapshot=await ReadAsync(form.Module,form.RoundId);Require(snapshot.Status is "Open" or "InProgress" or "Defense","Đợt đã đóng.",409);
        var school=drafts.Read();var candidates=new List<(int Student,int Lecturer,string? Error)>();
        var explanations=new Dictionary<int,string>();
        if(form.Mode=="School") {
            Require(form.File!=null&&form.File.Length is >0 and <=10*1024*1024,"Chọn Excel tối đa 10 MiB.");
            using var stream=new MemoryStream();await form.File!.CopyToAsync(stream);stream.Position=0;using var wb=new XLWorkbook(stream);var ws=wb.Worksheets.First();
            Require(ws.LastRowUsed()?.RowNumber() is >=2 and <=10001,"Excel phải có 1–10000 dòng.");
            var headers=new[]{"StudentCode","LecturerCodeOrName","Module","RoundId","RegistrationStatus"};
            Require(headers.Select((h,i)=>ws.Cell(1,i+1).GetString()==h).All(x=>x),"Dùng mẫu Excel phân công đúng cột.");
            for(var line=2;line<=ws.LastRowUsed()!.RowNumber();line++) {
                Require(Enumerable.Range(1,5).All(i=>!ws.Cell(line,i).HasFormula),"Không nhận công thức Excel.");
                var code=ws.Cell(line,1).GetString().Trim();var label=ws.Cell(line,2).GetString().Trim();
                var student=snapshot.Students.SingleOrDefault(s=>s.StudentCode==code);
                var matches=snapshot.Lecturers.Where(l=>string.Equals(l.Code,label,StringComparison.OrdinalIgnoreCase)).ToArray();
                if(matches.Length==0) matches=snapshot.Lecturers.Where(l=>NormalizeName(l.Name)==NormalizeName(label)).ToArray();
                var error=student==null?"Không tìm thấy mã sinh viên trong khoa.":matches.Length!=1?"Cần đối chiếu mã/tên giảng viên duy nhất.":
                    ws.Cell(line,3).GetString()!=form.Module||ws.Cell(line,4).GetString()!=form.RoundId.ToString()?"Học phần/đợt không khớp.":
                    ws.Cell(line,5).GetString()!="Enrolled"?"Giữ chỗ hoặc trạng thái chưa chính thức.":null;
                candidates.Add((student?.StudentId??0,matches.Length==1?matches[0].Id:0,error));
            }
            form.Reference=form.Reference.Trim()+" · SHA256 "+Convert.ToHexString(SHA256.HashData(stream.ToArray()));Require(form.Reference.Length<=300,"Nguồn quá dài sau khi bổ sung hash.");
        } else if(form.Mode=="SchoolPlan") {
            Require(school!=null,"Chưa có phương án nhà trường.");
            Require(school!.Modules?.Contains(form.Module)==true,"Nguồn PDF chưa được xác nhận cho học phần này.");
            foreach(var r in school.Rows.Where(r=>r.Source=="School")) candidates.Add((r.StudentId,r.LecturerId??0,r.RegistrationStatus!="Enrolled"?"Đăng ký giữ chỗ":r.LecturerId==null?"Chưa xác nhận đúng tài khoản Lecturer":r.Issue));
        } else if(form.Mode=="Manual") {
            Require(form.StudentIds.Length is >0 and <=10000,"Chọn sinh viên.");candidates.AddRange(form.StudentIds.Select(id=>(id,form.LecturerId,(string?)null)));
        } else {
            form.ReplaceExisting=false;
            var enrolled=snapshot.Enrollments.Where(e=>e.RegistrationStatus=="Enrolled").ToDictionary(e=>e.StudentId);
            var input=snapshot.Students.Where(s=>enrolled.ContainsKey(s.StudentId)).Select(s=>{
                var e=enrolled[s.StudentId];var a=Assess(s,form.Module,form.RoundId,snapshot.Department);
                var pendingSchool=school?.Modules?.Contains(form.Module)==true&&school.Rows.Any(r=>r.StudentId==s.StudentId&&r.Source=="School");
                return new SupervisionBalancer.Student(s.StudentId,s.StudentCode,s.Gpa,s.Skills,e.SupervisorLecturerId,
                    !a.CanRegister?a.Reason:pendingSchool?"Giữ nguyên nguồn nhà trường; xác nhận phân công PDF trước.":null);
            }).ToArray();
            var official=input.Where(s=>s.ExistingLecturerId.HasValue).Select(s=>s.Id).ToHashSet();
            foreach(var decision in SupervisionBalancer.Allocate(snapshot.Lecturers,input).Where(d=>!official.Contains(d.StudentId))){
                candidates.Add((decision.StudentId,decision.LecturerId??0,decision.Error));
                explanations[decision.StudentId]=decision.Explanation;
            }
        }
        var preview=BuildPreview(snapshot,form,candidates,actor,school,explanations);
        previews.Save(preview);
        return preview.Token;
    }

    private SupervisionPreview BuildPreview(Snapshot snapshot,SupervisionPreviewForm form,
        IReadOnlyList<(int Student,int Lecturer,string? Error)> candidates,int actor,
        SchoolSupervisionPlan? school=null,IReadOnlyDictionary<int,string>? explanations=null)
    {
        var duplicate=candidates.GroupBy(x=>x.Student).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        var projected=snapshot.Lecturers.ToDictionary(l=>l.Id,l=>l.Load);var choices=new List<SupervisionChoice>();
        foreach(var row in candidates) {
            var s=snapshot.Students.SingleOrDefault(s=>s.StudentId==row.Student);var e=snapshot.Enrollments.SingleOrDefault(e=>e.StudentId==row.Student);
            var l=snapshot.Lecturers.SingleOrDefault(l=>l.Id==row.Lecturer);var error=row.Error;
            if(duplicate.Contains(row.Student))error="Trùng sinh viên trong yêu cầu.";
            if(s==null)error??="Sinh viên ngoài khoa của đợt.";
            else {var a=Assess(s,form.Module,form.RoundId,snapshot.Department);if(!a.CanRegister)error??=a.Reason;}
            if(l==null)error??="Lecturer chưa hoạt động/cùng khoa/đối chiếu.";
            if(e?.SupervisorLecturerId!=null&&(!form.ReplaceExisting||form.Mode=="Auto"))error??="Đã có phân công; không tự ghi đè.";
            if(e?.SupervisorLecturerId==row.Lecturer)error??="Đã có đúng giảng viên này.";
            if(error==null&&l!=null) {
                if(!l.Limit.HasValue||projected[l.Id]>=l.Limit.Value)error="Chưa cấu hình hoặc hết định mức sinh viên.";
                else {projected[l.Id]++;if(e?.SupervisorLecturerId is int old&&projected.ContainsKey(old))projected[old]--;}
            }
            choices.Add(new(row.Student,e?.EnrollmentId??0,row.Lecturer,s?.StudentCode??"",s?.StudentNavigation.FullName??"",l?.Name??"Chưa đối chiếu",
                e==null?"":Convert.ToHexString(e.RowVersion),e?.SupervisorLecturerId,error){Gpa=s?.Gpa,ClassName=s?.Class.ClassName??"",OriginalLecturerId=row.Lecturer>0?row.Lecturer:null,
                    CanAdjust=form.Mode=="Auto"&&s!=null&&e?.SupervisorLecturerId==null&&Assess(s,form.Module,form.RoundId,snapshot.Department).CanRegister&&
                        !(school?.Modules?.Contains(form.Module)==true&&school.Rows.Any(r=>r.StudentId==s.StudentId&&r.Source=="School")),
                    Explanation=explanations?.GetValueOrDefault(row.Student)??(error==null?"Theo lựa chọn và căn cứ của Admin; kiểm định mức trước khi xác nhận.":"")});
        }
        Require(choices.Count>0,"Không có sinh viên cần phân công.");
        var officialRows=OfficialRows(snapshot);
        return new(Guid.NewGuid(),actor,form.Module,form.RoundId,form.Mode,form.Reason.Trim(),form.Reference.Trim(),clock.GetUtcNow().AddMinutes(15),snapshot.Fingerprint,form.ReplaceExisting,choices){
            Balance=SupervisionBalancer.Summarize(snapshot.Lecturers,officialRows,choices),Preserved=officialRows.Count(r=>!choices.Any(c=>c.StudentId==r.Id&&c.Error==null)),Policy=form.Mode=="Auto"?SupervisionBalancer.Policy:"Admin"};
    }
    public async Task<SupervisionPreview> GetPreviewAsync(Guid token,int actor)
    {await AdminAsync(actor);var p=previews.Read(token,actor);Require(p!=null&&p.Expires>clock.GetUtcNow(),"Xem trước đã hết hạn hoặc không thuộc tài khoản này.",404);return p!;}
    public async Task<int> ConfirmAsync(Guid token,int actor,bool confirmSchoolMapping)
    {
        await AdminAsync(actor);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try {
            await LockAsync();var p=await GetPreviewAsync(token,actor);
            Require(!WorkflowEnabled,"Lưu và gửi phương án để giảng viên phản hồi trước khi chốt trong quy trình đang áp dụng.",409);
            await ApplyConfirmationAsync(p,actor,confirmSchoolMapping,false);
            await tx.CommitAsync();previews.Remove(token);return p.RoundId;
        }catch{db.ChangeTracker.Clear();throw;}
    }
    private static string AssignmentSource(SupervisionPreview preview,SupervisionChoice row,bool durable)
    {
        if(row.ManuallyAdjusted || durable && preview.IsThesisExcel) return "Manual";
        return preview.Mode.StartsWith("School",StringComparison.Ordinal) ? "School" : preview.Mode;
    }

    // Caller holds the SQL supervision lock and Serializable transaction.
    // Used by both the accepted cache flow and the durable, consented workflow.
    private async Task ApplyConfirmationAsync(SupervisionPreview p,int actor,bool confirmSchoolMapping,bool durable)
    {
        Require(p.Mode is not ("School" or "SchoolPlan")||confirmSchoolMapping,"Admin cần xác nhận mapping đúng tài khoản và phạm vi nguồn.");
        var s=await ReadAsync(p.Module,p.RoundId);Require(s.Fingerprint==p.Fingerprint,"Dữ liệu/định mức đã thay đổi; xem trước lại.",409);
        Require(s.Status is "Open" or "InProgress" or "Defense","Đợt đã đóng.",409);
        var valid=p.Rows.Where(r=>r.Error==null).ToArray();Require(valid.Length>0,"Không có dòng đạt điều kiện.");
        Require(p.Mode!="Auto"||valid.All(r=>r.PreviousLecturerId==null),"Tự động không được thay phân công chính thức.",409);
        foreach(var r in valid) {
            var student=s.Students.Single(x=>x.StudentId==r.StudentId);Require(Assess(student,p.Module,p.RoundId,s.Department).CanRegister,"Điều kiện học vụ đã thay đổi.",409);
            var e=s.Enrollments.Single(x=>x.EnrollmentId==r.EnrollmentId);Require(Convert.ToHexString(e.RowVersion)==r.Version&&e.SupervisorLecturerId==r.PreviousLecturerId,"Phân công đã thay đổi.",409);
        }
        var now=clock.GetUtcNow().UtcDateTime;
        foreach(var group in valid.GroupBy(r=>new{r.LecturerId,Source=AssignmentSource(p,r,durable)})) {
            var ids=group.Select(r=>r.EnrollmentId).ToArray();
            var count=await db.CourseEnrollments.Where(e=>ids.Contains(e.EnrollmentId)).ExecuteUpdateAsync(set=>set
                .SetProperty(e=>e.SupervisorLecturerId,group.Key.LecturerId).SetProperty(e=>e.AssignedByUserId,actor).SetProperty(e=>e.AssignedAt,now)
                .SetProperty(e=>e.AssignmentSource,group.Key.Source).SetProperty(e=>e.AssignmentReason,p.Reason).SetProperty(e=>e.AssignmentReference,p.Reference));
            Require(count==ids.Length,"Danh sách đã thay đổi.",409);
        }
        foreach(var r in valid)Log(db,actor,"GV03.SupervisorAssigned","CourseEnrollment",r.EnrollmentId,
            JsonSerializer.Serialize(new{p.Module,p.RoundId,Previous=r.PreviousLecturerId,New=r.LecturerId,Source=AssignmentSource(p,r,durable),p.Reason,p.Reference,Preview=p.Token}));
        NotificationWriter.Add(db,now,valid.Select(r=>r.StudentId),"Phân công giảng viên hướng dẫn","Nhà trường đã cập nhật phân công hướng dẫn chính thức. Xem thông tin tại Giảng viên hướng dẫn.","/Student/Supervision");
        if(durable)NotificationWriter.Add(db,now,valid.Select(r=>r.LecturerId),"Danh sách hướng dẫn đã chốt","Nhà trường đã chốt danh sách hướng dẫn chính thức. Xem Sinh viên được phân công hướng dẫn.","/Lecturer/Supervision");
        await db.SaveChangesAsync();
    }
    public static string NormalizeName(string value)=>Regex.Replace(Regex.Replace(value.Normalize(NormalizationForm.FormC).Trim(),@"^(thầy|cô)\s+","",RegexOptions.IgnoreCase),@"\s+"," ").ToUpperInvariant();
    public async Task<IReadOnlyList<MySupervisionRow>> MineAsync(int actor,string role)
    {
        await InternshipSupport.AuthorizeAsync(db,new(actor,role),role);Require(db.Stage3Enabled,"Giai đoạn 3 chưa bật.",409);
        var query=db.CourseEnrollments.AsNoTracking().Where(e=>e.RegistrationStatus=="Enrolled"&&(role==AppRoles.Student?e.StudentId==actor:e.SupervisorLecturerId==actor));
        var es=await query.Include(e=>e.Student).ThenInclude(s=>s.StudentNavigation).Include(e=>e.Student).ThenInclude(s=>s.Class)
            .Include(e=>e.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).ToArrayAsync();
        var ir=await db.InternshipRounds.ToDictionaryAsync(r=>r.InternshipRoundId,r=>r.RoundName);var tr=await db.ThesisRounds.ToDictionaryAsync(r=>r.ThesisRoundId,r=>r.RoundName);
        var rows=es.Select(e=>new MySupervisionRow(e.InternshipRoundId.HasValue?"Thực tập":"Đồ án",e.InternshipRoundId.HasValue?ir[e.InternshipRoundId.Value]:tr[e.ThesisRoundId!.Value],
            e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.SupervisorLecturer?.LecturerNavigation.FullName,
            e.SupervisorLecturer?.LecturerNavigation.Email,e.SupervisorLecturer?.LecturerNavigation.PhoneNumber,e.SupervisorLecturerId.HasValue?"Đã phân công chính thức":"Chưa phân công",true)).ToList();
        var plan=drafts.Read();var draft=plan?.Rows.Where(r=>role==AppRoles.Student?r.StudentId==actor:r.LecturerId==actor).ToArray()??[];
        var ids=draft.Select(r=>r.StudentId).ToArray();var students=await db.Students.AsNoTracking().Include(s=>s.StudentNavigation).Include(s=>s.Class).Where(s=>ids.Contains(s.StudentId)).ToDictionaryAsync(s=>s.StudentId);
        foreach(var r in draft)if(students.TryGetValue(r.StudentId,out var student))rows.Add(new("Thực tập và Đồ án · phạm vi trình diễn",plan!.CourseReference,student.StudentCode,student.StudentNavigation.FullName,student.Class.ClassName,
            r.LecturerSourceName,null,null,DraftReason(r),false));
        return rows;
    }
    public async Task<byte[]> ExportAsync(string module,int round,int? lecturer,int actor,string? search=null,string? filter=null)
    {
        // Read/filter once, before pagination, so Excel and Index share the same
        // conditions and all exported rows come from one application snapshot.
        var first=await ReadListAsync(module,round,search,filter,lecturer,1,actor,true);var rows=first.Rows;
        using var book=new XLWorkbook();var ws=book.AddWorksheet("PhanCong");var headers=new[]{"StudentCode","FullName","Class","Lecturer","Status","Source","Reason","GPA"};
        for(var i=0;i<headers.Length;i++)Text(ws.Cell(1,i+1),headers[i]);
        for(var i=0;i<rows.Count;i++){var r=rows[i];var v=new[]{r.Code,r.Name,r.ClassName,r.LecturerName??"",r.Status,r.Source??"",r.Reason};for(var j=0;j<v.Length;j++)Text(ws.Cell(i+2,j+1),v[j]);if(r.Gpa.HasValue)ws.Cell(i+2,8).Value=r.Gpa.Value;}
        var summary=book.AddWorksheet("TaiVaGPA_ToanDot");var columns=new[]{"MaGV","GiangVien","DinhMuc","DaPhanCong","ConLai","GpaTrungBinh","GpaThapNhat","GpaCaoNhat","ThieuGpaHopLe"};
        for(var i=0;i<columns.Length;i++)Text(summary.Cell(1,i+1),columns[i]);
        var line=2;foreach(var item in first.Balance){Text(summary.Cell(line,1),item.Lecturer.Code);Text(summary.Cell(line,2),item.Lecturer.Name);
            if(item.Lecturer.Limit.HasValue)summary.Cell(line,3).Value=item.Lecturer.Limit.Value;summary.Cell(line,4).Value=item.Count;
            if(item.Remaining.HasValue)summary.Cell(line,5).Value=item.Remaining.Value;
            if(item.Average.HasValue)summary.Cell(line,6).Value=item.Average.Value;if(item.Minimum.HasValue)summary.Cell(line,7).Value=item.Minimum.Value;if(item.Maximum.HasValue)summary.Cell(line,8).Value=item.Maximum.Value;
            summary.Cell(line,9).Value=item.Missing;line++;}
        Text(summary.Cell(line+1,1),$"Phạm vi thống kê: toàn đợt #{round}, học phần {module}; không thay đổi theo bộ lọc danh sách sinh viên.");
        summary.Range(line+1,1,line+1,9).Merge().Style.Alignment.WrapText=true;summary.Row(line+1).Height=32;
        Text(summary.Cell(line+2,1),$"Sheet PhanCong: {rows.Count} kết quả; tìm kiếm: {first.Search??"Tất cả"}; trạng thái: {filter??"Tất cả"}; giảng viên: {lecturer?.ToString()??"Tất cả"}.");
        summary.Range(line+2,1,line+2,9).Merge().Style.Alignment.WrapText=true;summary.Row(line+2).Height=32;
        summary.Row(1).Style.Font.Bold=true;summary.SheetView.FreezeRows(1);summary.Columns().Width=22;summary.Columns(6,8).Style.NumberFormat.Format="0.00";
        ws.Row(1).Style.Font.Bold=true;ws.SheetView.FreezeRows(1);ws.Columns().Width=26;using var stream=new MemoryStream();book.SaveAs(stream);return stream.ToArray();
    }
    public static byte[] Template(string module,int round)
    {
        using var wb=new XLWorkbook();var ws=wb.AddWorksheet("Assignments");var headers=new[]{"StudentCode","LecturerCodeOrName","Module","RoundId","RegistrationStatus"};
        for(var i=0;i<headers.Length;i++)Text(ws.Cell(1,i+1),headers[i]);ws.Columns().Width=25;ws.Column(1).Style.NumberFormat.Format="@";
        var note=wb.AddWorksheet("HuongDan");Text(note.Cell(1,1),$"Phạm vi: {module}, đợt {round}. Mỗi dòng ghi đúng Module/RoundId, trạng thái Enrolled hoặc Reserved; Reserved không được xác nhận chính thức. Không tự nhân đôi học phần kết hợp.");
        Text(note.Cell(2,1),"Ưu tiên mã giảng viên. Tên chỉ gợi ý mapping; Admin phải xác nhận đúng tài khoản trước khi ghi. Không chứa công thức.");note.Column(1).Width=110;
        using var stream=new MemoryStream();wb.SaveAs(stream);return stream.ToArray();
    }
    private static void Text(IXLCell cell,string value){cell.Value=value;cell.Style.IncludeQuotePrefix=true;}
    public async Task<IReadOnlyList<AuditLog>> HistoryAsync(int enrollment,int actor)
    {await AdminAsync(actor);var id=enrollment.ToString();return await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="CourseEnrollment"&&l.EntityId==id&&l.ActionType=="GV03.SupervisorAssigned").OrderByDescending(l=>l.LogId).Take(100).ToArrayAsync();}
}

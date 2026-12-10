using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Internship.Services.InternshipSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

// Preferences never create applications, reserve seats or create placements.
public sealed partial class InternshipPreferenceService(DoAnDbContext db,InternshipPolicy policy,TimeProvider clock,
    InternshipPreferenceDeployment deployment,InternshipPreferenceStore store,ICourseEnrollmentSource enrollmentSource)
{
    public PreferenceReadiness Readiness=>deployment.Check(db.Database.GetDbConnection());
    public async Task<(int Round,string Name,int Registered)?> DashboardSummaryAsync(int admin)
    {
        await Authorize(new(admin,AppRoles.Admin));if(!Readiness.Enabled)return null;
        var round=await db.InternshipRounds.AsNoTracking().Where(r=>r.Status=="Open"||r.Status=="InProgress").OrderByDescending(r=>r.InternshipRoundId).Select(r=>new{r.InternshipRoundId,r.RoundName}).FirstOrDefaultAsync();
        if(round==null)return null;
        var students=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round.InternshipRoundId&&e.RegistrationStatus=="Enrolled").Select(e=>e.StudentId).ToArrayAsync();
        var count=0;await using var scope=await store.LockRoundAsync(round.InternshipRoundId);
        foreach(var student in students){await using var handle=await store.LockAsync(round.InternshipRoundId,student);if(store.Read(round.InternshipRoundId,student).Current!=null)count++;}
        return(round.InternshipRoundId,round.RoundName,count);
    }
    private async Task Authorize(InternshipActor actor){await AuthorizeAsync(db,actor,AppRoles.Admin,AppRoles.Student);Require(db.Stage3Enabled,"Cần tích hợp danh sách học phần chính thức.",409);}
    private async Task<InternshipChoice[]> Rounds(InternshipActor actor)
    {
        var query=db.InternshipRounds.AsNoTracking();if(actor.Role==AppRoles.Student)query=query.Where(r=>db.CourseEnrollments.Any(e=>e.StudentId==actor.UserId&&e.InternshipRoundId==r.InternshipRoundId));
        return await query.OrderByDescending(r=>r.InternshipRoundId).Select(r=>new InternshipChoice(r.InternshipRoundId,r.RoundName)).ToArrayAsync();
    }
    private IQueryable<InternshipPosition> ValidPositions(int round)=>db.InternshipPositions.AsNoTracking().Where(p=>p.InternshipRoundId==round&&
        p.AllocationEnabled&&p.ApprovalStatus=="Approved"&&p.Company.PartnershipStatus=="Active"&&p.Company.VerificationStatus=="Approved"&&
        p.Company.CompanyNavigation.IsActive&&p.Company.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer)&&
        (p.TargetMajorId==null||db.Majors.Any(m=>m.MajorId==p.TargetMajorId&&m.DepartmentId==p.InternshipRound.DepartmentId)));
    private async Task<PreferenceStudentContext> Context(int round,int studentId)
    {
        var contexts=await Contexts(round,studentId);Require(contexts.ContainsKey(studentId),"Không có đăng ký học phần trong đợt này.",404);return contexts[studentId];
    }
    private async Task<Dictionary<int,PreferenceStudentContext>> Contexts(int round,int? studentId=null)
    {
        var entries=await db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round&&(studentId==null||e.StudentId==studentId))
            .Select(e=>new{e.StudentId,e.Student.StudentCode,Name=e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.Student.Gpa,e.Student.ClassId,
                e.Student.Class.CohortYear,e.Student.Class.MajorId,e.Student.Class.Major.DepartmentId,e.Student.StudentNavigation.IsActive,
                StudentRole=e.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student),e.SupervisorLecturerId,
                Supervisor=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.FullName,Email=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.Email,
                ValidSupervisor=e.SupervisorLecturer!=null&&e.SupervisorLecturer.DepartmentId==e.Scope.InternshipRound!.DepartmentId&&e.SupervisorLecturer.LecturerNavigation.IsActive&&e.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Lecturer)}).ToArrayAsync();
        if(entries.Length==0)return [];var r=await db.InternshipRounds.AsNoTracking().SingleAsync(r=>r.InternshipRoundId==round);
        var placedStudents=(await db.InternshipPlacements.Where(p=>p.InternshipRoundId==round&&p.Status!="Dropped"&&(studentId==null||p.StudentId==studentId)).Select(p=>p.StudentId).ToArrayAsync()).ToHashSet();
        return entries.ToDictionary(e=>e.StudentId,e=>{
        var student=new Models.Entities.Student{StudentId=e.StudentId,Gpa=e.Gpa,ClassId=e.ClassId,Class=new(){ClassId=e.ClassId,ClassName=e.ClassName,CohortYear=e.CohortYear,MajorId=e.MajorId,Major=new(){MajorId=e.MajorId,DepartmentId=e.DepartmentId}},StudentNavigation=new(){IsActive=e.IsActive,UserRoles=e.StudentRole?[new(){Role=new(){RoleCode=AppRoles.Student}}]:[]}};
        var academic=policy.ForRound(round).Assess(student,r.DepartmentId);var now=clock.GetUtcNow().UtcDateTime;
        var placed=placedStudents.Contains(e.StudentId);
        var block=!academic.CanRegister?academic.Reason:!e.ValidSupervisor?"Chờ phân công GVHD chính thức hợp lệ trước khi đăng ký nguyện vọng.":
            r.Status!="Open"||now<r.RegistrationStart||now>=r.RegistrationEnd?"Đợt chưa mở hoặc đã ngoài thời gian đăng ký nguyện vọng.":placed?"Bạn đã có bố trí thực tập còn hiệu lực. Giữ nguyên kết quả đã có.":null;
        return new PreferenceStudentContext(e.StudentId,e.StudentCode,e.Name,e.ClassName,round,r.RoundName,r.Status,r.RegistrationStart,r.RegistrationEnd,e.SupervisorLecturerId,e.Supervisor,e.Email,academic,block);});
    }
    private async Task<PreferencePosition[]> Positions(IQueryable<InternshipPosition> query)
    {
        var seats=InternshipCapacity.Seats(db);var rows=await query.OrderBy(p=>p.Company.CompanyName).ThenBy(p=>p.Title).ThenBy(p=>p.PositionId)
            .Select(p=>new{p.PositionId,p.CompanyId,p.Company.CompanyName,p.Company.Industry,p.Company.Address,p.Company.Website,p.Title,p.Description,p.Requirements,p.WorkLocation,p.TargetMajorId,
                Major=db.Majors.Where(m=>m.MajorId==p.TargetMajorId).Select(m=>m.MajorName).FirstOrDefault(),p.Quota,p.Deadline,p.RowVersion,
                Taken=seats.Count(s=>s.PositionId==p.PositionId),Waiting=seats.Count(s=>s.PositionId==p.PositionId&&s.Status=="PendingApproval"),Accepted=seats.Count(s=>s.PositionId==p.PositionId&&(s.Status=="Active"||s.Status=="Completed"))}).ToArrayAsync();
        return rows.Select(p=>new PreferencePosition(p.PositionId,p.CompanyId,p.CompanyName,p.Industry,p.Address,p.Website,p.Title,p.Description,p.Requirements,p.WorkLocation,p.TargetMajorId,p.Major,p.Quota,p.Taken,p.Waiting,p.Accepted,Math.Max(0,p.Quota-p.Taken),p.Deadline,Convert.ToHexString(p.RowVersion),p.Deadline>clock.GetUtcNow().UtcDateTime&&p.Quota>p.Taken)).ToArray();
    }
    public async Task<PreferenceCatalog> CatalogAsync(InternshipActor actor,int? roundId,string? search,int? companyId,string? industry,string? capacity,int page)
    {
        await Authorize(actor);search=Search(search);industry=Search(industry);capacity=ManagementSupport.Clean(capacity);Require(capacity is null or "Available" or "Full","Bộ lọc chỉ tiêu không hợp lệ.",400);
        var rounds=await Rounds(actor);roundId??=rounds.FirstOrDefault()?.Id;Require(roundId==null||rounds.Any(r=>r.Id==roundId),"Không tìm thấy đợt trong phạm vi của bạn.",404);
        PreferenceStudentContext? student=null;var query=ValidPositions(roundId??0);
        if(actor.Role==AppRoles.Student&&roundId!=null){student=await Context(roundId.Value,actor.UserId);var major=await db.Students.Where(s=>s.StudentId==actor.UserId).Select(s=>s.Class.MajorId).SingleAsync();query=query.Where(p=>p.TargetMajorId==null||p.TargetMajorId==major);}
        var positions=await Positions(query);var companies=positions.GroupBy(p=>p.CompanyId).Select(g=>new InternshipChoice(g.Key,g.First().Company)).OrderBy(c=>c.Label).ToArray();var industries=positions.Select(p=>p.Industry).Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().Order().Cast<string>().ToArray();
        var filtered=positions.Where(p=>(companyId==null||p.CompanyId==companyId)&&(industry==null||p.Industry==industry)&&
            (capacity==null||capacity=="Available"&&p.Remaining>0||capacity=="Full"&&p.Remaining==0)&&
            (search==null||new[]{p.Company,p.Title,p.Industry,p.Address,p.Location,p.Requirements}.Any(t=>t?.Contains(search,StringComparison.OrdinalIgnoreCase)==true))).ToArray();
        page=Math.Clamp(page,1,Math.Max(1,(filtered.Length+11)/12));return new(actor.Role,roundId,search,companyId,industry,capacity,page,filtered.Length,companies.Length,positions.Length,positions.Sum(p=>p.Quota),positions.Sum(p=>p.Taken),positions.Sum(p=>p.Remaining),rounds,companies,industries,filtered.Skip((page-1)*12).Take(12).ToArray(),student);
    }
    public async Task<PreferencePositionDetails> PositionAsync(InternshipActor actor,int id)
    {
        await Authorize(actor);var round=await db.InternshipPositions.Where(p=>p.PositionId==id).Select(p=>(int?)p.InternshipRoundId).SingleOrDefaultAsync();Require(round!=null,"Không tìm thấy vị trí.",404);
        var rounds=await Rounds(actor);Require(rounds.Any(r=>r.Id==round),"Không tìm thấy vị trí thuộc đợt học phần của bạn.",404);
        var query=ValidPositions(round!.Value).Where(p=>p.PositionId==id);PreferenceStudentContext? student=null;
        if(actor.Role==AppRoles.Student){student=await Context(round.Value,actor.UserId);var major=await db.Students.Where(s=>s.StudentId==actor.UserId).Select(s=>s.Class.MajorId).SingleAsync();query=query.Where(p=>p.TargetMajorId==null||p.TargetMajorId==major);}
        var position=(await Positions(query)).SingleOrDefault();Require(position!=null,"Vị trí không thuộc danh mục hợp lệ trong phạm vi của bạn.",404);return new(actor.Role,round.Value,rounds.Single(r=>r.Id==round).Label,position!,student);
    }
    public async Task<PreferenceRoster> RosterAsync(int? roundId,string? search,string? state,int? lecturerId,int page,int admin,bool allRows=false)
    {
        var actor=new InternshipActor(admin,AppRoles.Admin);await Authorize(actor);search=Search(search);state=ManagementSupport.Clean(state);Require(state is null or "Assigned" or "Unassigned" or "GpaPassed" or "GpaMissing" or "Placed","Bộ lọc sinh viên không hợp lệ.",400);
        var rounds=await Rounds(actor);var round=roundId??rounds.FirstOrDefault()?.Id??0;Require(round==0||rounds.Any(r=>r.Id==round),"Không tìm thấy đợt.",404);
        var source=db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==round&&e.RegistrationStatus=="Enrolled");
        var placements=await db.InternshipPlacements.AsNoTracking().Where(p=>p.InternshipRoundId==round&&p.Status!="Dropped").Select(p=>new{p.StudentId,p.Status,Company=p.Company==null?p.ExternalCompanyName:p.Company.CompanyName}).ToArrayAsync();
        var entries=await source.OrderBy(e=>e.Student.StudentCode).Select(e=>new{e.EnrollmentId,e.StudentId,e.Student.StudentCode,Name=e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.Student.Gpa,e.SupervisorLecturerId,Supervisor=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.FullName,Email=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.Email}).ToArrayAsync();
        var rows=entries.Where(e=>(lecturerId==null||e.SupervisorLecturerId==lecturerId)&&(search==null||new[]{e.StudentCode,e.Name,e.ClassName,e.Supervisor}.Any(t=>t?.Contains(search,StringComparison.OrdinalIgnoreCase)==true))&&
            (state switch{"Assigned"=>e.SupervisorLecturerId!=null,"Unassigned"=>e.SupervisorLecturerId==null,"GpaPassed"=>e.Gpa is >=2m and <=4m,"GpaMissing"=>e.Gpa==null,"Placed"=>placements.Any(p=>p.StudentId==e.StudentId),_=>true}))
            .Select(e=>new PreferenceEnrollment(e.EnrollmentId,e.StudentCode,e.Name,e.ClassName,e.Gpa,e.Supervisor,e.Email,e.Gpa is >=2m and <=4m?"GPA đạt · đã tiếp nhận học phần":"Chưa đủ GPA · đã tiếp nhận học phần",placements.FirstOrDefault(p=>p.StudentId==e.StudentId)?.Status??"Chưa bố trí",placements.FirstOrDefault(p=>p.StudentId==e.StudentId)?.Company)).ToArray();
        page=Math.Clamp(page,1,Math.Max(1,(rows.Length+19)/20));var lecturers=entries.Where(e=>e.SupervisorLecturerId!=null).GroupBy(e=>e.SupervisorLecturerId).Select(g=>new InternshipChoice(g.Key!.Value,g.First().Supervisor!)).OrderBy(l=>l.Label).ToArray();
        return new(round,rounds.FirstOrDefault(r=>r.Id==round)?.Label??"Chưa có đợt",search,state,lecturerId,page,rows.Length,entries.Length,entries.Count(e=>e.SupervisorLecturerId!=null),entries.Count(e=>e.Gpa is >=2m and <=4m),placements.Select(p=>p.StudentId).Distinct().Count(),rounds,lecturers,allRows?rows:rows.Skip((page-1)*20).Take(20).ToArray());
    }
    public async Task<byte[]> ExportRosterAsync(int? round,string? search,string? state,int? lecturer,int admin)
    {
        var first=await RosterAsync(round,search,state,lecturer,1,admin,true);var rows=first.Rows;
        using var book=new XLWorkbook();var sheet=book.AddWorksheet("HocPhanVaGVHD");var headers=new[]{"MaSinhVien","HoTen","Lop","GPA","GVHD","HocVu","BoTri","CoSo"};for(var i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
        for(var i=0;i<rows.Count;i++){var r=rows[i];var values=new[]{r.Code,r.Name,r.ClassName,"",r.Supervisor??"Chưa phân công",r.Academic,r.Placement,r.Company??""};for(var j=0;j<values.Length;j++){sheet.Cell(i+2,j+1).Value=values[j];sheet.Cell(i+2,j+1).Style.IncludeQuotePrefix=true;}if(r.Gpa!=null)sheet.Cell(i+2,4).Value=r.Gpa.Value;}
        sheet.Row(1).Style.Font.Bold=true;sheet.Columns().Width=26;var note=book.AddWorksheet("PhamVi");note.Cell(1,1).Value=first.Round;note.Cell(2,1).Value="Danh sách học phần/GVHD đã lọc, toàn bộ kết quả trước phân trang. Danh sách nguyện vọng được xuất ở màn hình riêng.";note.Cell(3,1).Value="Tìm: "+search+" · trạng thái: "+state+" · GVHD: "+lecturer;note.Column(1).Width=110;
        using var stream=new MemoryStream();book.SaveAs(stream);return stream.ToArray();
    }
}

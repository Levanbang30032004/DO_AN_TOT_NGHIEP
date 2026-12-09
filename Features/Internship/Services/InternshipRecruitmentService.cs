using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Student.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed partial class InternshipRecruitmentService(DoAnDbContext db, InternshipPolicy policy, TimeProvider clock, PrivateInternshipFiles files)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private IQueryable<InternshipPosition> Positions(InternshipActor actor)
    {
        var query = db.InternshipPositions.AsQueryable();
        if(db.Stage3Enabled&&actor.Role==AppRoles.Student)query=query.Where(p=>p.Company.PartnershipStatus!="Suspended"&&(p.TargetMajorId==null||db.Students.Any(s=>s.StudentId==actor.UserId&&s.Class.MajorId==p.TargetMajorId)));
        if (actor.Role == AppRoles.Employer) return query.Where(p => p.Company.CompanyNavigation.UserId == actor.UserId);
        if (actor.Role == AppRoles.Student)
        {
            var now = Now;
            return query.Where(p => p.ApprovalStatus == "Approved" && p.Company.VerificationStatus == "Approved" && p.Company.CompanyNavigation.IsActive &&
                p.Company.CompanyNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer) && p.InternshipRound.Status == "Open" &&
                p.InternshipRound.RegistrationStart <= now && p.InternshipRound.RegistrationEnd >= now && p.Deadline >= now &&
                db.Students.Any(s => s.StudentId == actor.UserId && s.Class.Major.DepartmentId == p.InternshipRound.DepartmentId));
        }
        return actor.Role == AppRoles.Admin ? query : query.Where(p => false);
    }
    private static InternshipPositionRow Row(InternshipPosition p, string company, string round, int taken) => new(p.PositionId, p.InternshipRoundId, p.Title,
        company, round, p.WorkLocation, p.Quota, taken,
        p.Deadline, p.ApprovalStatus, InternshipSupport.Version(p));
    public Task<InternshipPage<InternshipPositionRow>> ListAsync(InternshipActor actor,string? search,int? roundId,int page,int? companyId=null,string? location=null,string? status=null,string? capacity=null)
        => CatalogAsync(actor,search,roundId,page,companyId,location,status,capacity);
    private async Task<Student> StudentAsync(int id)
    {
        // Only the identity fields used by the shared academic policy, never password hashes.
        var s = await db.Students.AsNoTracking().Where(s=>s.StudentId==id).Select(s=>new {
            s.StudentId,s.Gpa,s.ClassId,s.Class.CohortYear,s.Class.MajorId,s.Class.Major.DepartmentId,
            s.StudentNavigation.IsActive,HasRole=s.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student)
        }).SingleAsync();
        return new Student {StudentId=s.StudentId,Gpa=s.Gpa,ClassId=s.ClassId,
            Class=new(){ClassId=s.ClassId,CohortYear=s.CohortYear,MajorId=s.MajorId,Major=new(){MajorId=s.MajorId,DepartmentId=s.DepartmentId}},
            StudentNavigation=new(){UserId=s.StudentId,IsActive=s.IsActive,UserRoles=s.HasRole?[new(){Role=new(){RoleCode=AppRoles.Student}}]:[]}};
    }
    public async Task<InternshipPositionDetails> DetailsAsync(int id, InternshipActor actor)
    {
        policy.Refresh();
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin, AppRoles.Student, AppRoles.Employer);
        var accessible=Positions(actor);
        if(actor.Role==AppRoles.Student){var visible=accessible.Select(p=>p.PositionId);accessible=db.InternshipPositions.Where(p=>visible.Contains(p.PositionId)||p.InternshipApplications.Any(a=>a.StudentId==actor.UserId));}
        var p = await accessible.AsNoTracking().Include(p => p.Company).Include(p => p.InternshipRound).SingleOrDefaultAsync(p => p.PositionId == id);
        InternshipSupport.Require(p is not null, "Không tìm thấy vị trí trong phạm vi được phép.", 404);
        var taken = await InternshipCapacity.Seats(db).CountAsync(x => x.PositionId == id);
        string? reviewNote = null;
        if (actor.Role is AppRoles.Admin or AppRoles.Employer)
        {
            var key = id.ToString();
            var decision = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == "InternshipPosition" && l.EntityId == key && l.ActionType == "Internship.PositionReviewed")
                .OrderByDescending(l => l.LogId).Select(l => l.DetailDescription).FirstOrDefaultAsync();
            var separator = decision?.IndexOf(": ", StringComparison.Ordinal) ?? -1;
            if (separator >= 0) reviewNote = ManagementSupport.Clean(decision![(separator + 2)..]);
        }
        DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment? academic = null;
        string? applicationBlockReason = null;
        if (actor.Role == AppRoles.Student)
        {
            var student = await StudentAsync(actor.UserId);
            academic = policy.ForRound(p!.InternshipRoundId).Assess(student, p.InternshipRound.DepartmentId);
            applicationBlockReason = !await Positions(actor).AnyAsync(x=>x.PositionId==id)?"Tin không còn nhận hồ sơ mới; thông tin được giữ để bạn đối chiếu hồ sơ đã gửi.":!academic.CanRegister ? academic.Reason : taken>=p.Quota ? "Vị trí đã đủ chỉ tiêu." :
                await db.InternshipPlacements.AnyAsync(x=>x.StudentId==actor.UserId && x.InternshipRoundId==p.InternshipRoundId && x.Status!="Dropped") ? "Bạn đã có phân công thực tập trong đợt này." :
                await db.InternshipApplications.AnyAsync(x=>x.StudentId==actor.UserId && x.PositionId==id) ? "Bạn đã ứng tuyển vị trí này. Xem Hồ sơ ứng tuyển để theo dõi kết quả." : null;
        }
        var ownApplication=actor.Role==AppRoles.Student?await db.InternshipApplications.Where(a=>a.StudentId==actor.UserId&&a.PositionId==id).Select(a=>a.Status).SingleOrDefaultAsync():null;
        var positionRow=Row(p!,p!.Company.CompanyName,p.InternshipRound.RoundName,taken) with{Industry=p.Company.Industry,ApplicationStatus=ownApplication,CanEdit=p.InternshipRound.Status=="Open"&&p.InternshipRound.RegistrationEnd>=Now&&(!db.Stage3Enabled||p.Company.PartnershipStatus!="Suspended"),EditBlockReason="Chỉ sửa và gửi lại trong thời gian đăng ký hợp lệ. Tin đã có hồ sơ phải giữ đợt và không giảm chỉ tiêu dưới tải dùng chung."};
        return new(positionRow, p.Description, p.Requirements, p.Benefits, reviewNote, policy.ForRound(p.InternshipRoundId).Label, policy.ForRound(p.InternshipRoundId).Configured) { Academic = academic, ApplicationBlockReason = applicationBlockReason,Industry=p.Company.Industry,CompanyDescription=p.Company.Description,CompanyWebsite=p.Company.Website,CompanyContact=p.Company.ContactEmail };
    }
    public async Task PopulateAsync(InternshipPositionForm form)
    {
        var now = Now;
        form.Rounds = await db.InternshipRounds.AsNoTracking().Where(r => r.Status == "Open" && r.RegistrationEnd >= now)
            .OrderByDescending(r => r.InternshipRoundId).Select(r => new InternshipChoice(r.InternshipRoundId, r.RoundName)).ToListAsync();
        if(db.Stage3Enabled)form.Majors=await db.Majors.AsNoTracking().Where(m=>db.InternshipRounds.Any(r=>r.Status=="Open"&&r.RegistrationEnd>=now&&r.DepartmentId==m.DepartmentId)).OrderBy(m=>m.MajorName).Select(m=>new InternshipChoice(m.MajorId,m.MajorName)).ToListAsync();
    }
    public async Task<InternshipPositionForm> EditAsync(int id, InternshipActor actor)
    {
        var details = await DetailsAsync(id, actor);
        InternshipSupport.Require(actor.Role == AppRoles.Employer, "Chỉ doanh nghiệp sở hữu được sửa tin.", 403);
        var p = await Positions(actor).AsNoTracking().SingleAsync(p => p.PositionId == id);
        var form = new InternshipPositionForm { Id = id, Version = details.Position.Version, Title = p.Title, RoundId = p.InternshipRoundId,
            Description = p.Description, Requirements = p.Requirements, Benefits = p.Benefits, Location = p.WorkLocation,
            Quota = p.Quota, Deadline = InternshipSupport.Local(p.Deadline),TargetMajorId=db.Stage3Enabled?p.TargetMajorId:null };
        await PopulateAsync(form); return form;
    }
    public Task<int> SaveAsync(int id, InternshipPositionForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Employer], async () =>
    {
        InternshipSupport.Validate(form);
        await RequireRecruitingCompany(actor.UserId);
        var round = await db.InternshipRounds.SingleOrDefaultAsync(r => r.InternshipRoundId == form.RoundId);
        InternshipSupport.Require(round is not null && round.Status == "Open" && round.RegistrationEnd >= Now, "Đợt chưa mở hoặc đã hết hạn đăng ký.");
        var deadline = InternshipSupport.Utc(form.Deadline);
        InternshipSupport.Require(deadline >= Now && deadline <= round!.RegistrationEnd && deadline >= round.RegistrationStart, "Hạn ứng tuyển phải nằm trong thời gian đăng ký của đợt.");
        if(form.TargetMajorId.HasValue){InternshipSupport.Require(db.Stage3Enabled,"Phạm vi ngành chưa khả dụng trên môi trường này.");InternshipSupport.Require(await db.Majors.AnyAsync(m=>m.MajorId==form.TargetMajorId&&m.DepartmentId==round!.DepartmentId),"Ngành phải thuộc khoa của đợt thực tập.");}
        var p = id == 0 ? new InternshipPosition { CompanyId = await InternshipCapacity.CompanyAsync(db,actor.UserId), CreatedAt = Now } : await db.InternshipPositions.SingleOrDefaultAsync(p => p.PositionId == id && p.Company.CompanyNavigation.UserId == actor.UserId);
        InternshipSupport.Require(p is not null, "Không tìm thấy tin thuộc doanh nghiệp.", 404);
        if (id != 0)
        {
            InternshipSupport.Current(InternshipSupport.Version(p!), form.Version);
            var hasApplicants = await db.InternshipApplications.AnyAsync(a => a.PositionId == id) || (db.Stage3Enabled && await db.InternshipPlacements.AnyAsync(p=>p.PositionId==id));
            InternshipSupport.Require(!hasApplicants || p!.InternshipRoundId == form.RoundId, "Tin đã có hồ sơ không được chuyển sang đợt khác.");
            InternshipSupport.Require(form.Quota >= await InternshipCapacity.Seats(db).CountAsync(x => x.PositionId == id), "Chỉ tiêu không được thấp hơn số đã tiếp nhận.");
        }
        p!.InternshipRoundId = form.RoundId; p.Title = form.Title.Trim(); p.Description = form.Description.Trim();
        p.Requirements = form.Requirements.Trim(); p.Benefits = ManagementSupport.Clean(form.Benefits); p.WorkLocation = ManagementSupport.Clean(form.Location);
        p.Quota = form.Quota; p.Deadline = deadline; p.ApprovalStatus = "Pending";
        if(db.Stage3Enabled)p.TargetMajorId=form.TargetMajorId;
        if (id == 0) db.InternshipPositions.Add(p);
        await db.SaveChangesAsync();
        ManagementSupport.Log(db, actor.UserId, id == 0 ? "Internship.PositionCreated" : "Internship.PositionResubmitted", "InternshipPosition", p.PositionId);
        await NotificationEvents.PositionSubmittedAsync(db,p,Now);
        return p.PositionId;
    });
    public Task<int> ReviewAsync(int id, InternshipDecisionForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Admin], async () =>
    {
        InternshipSupport.Validate(form);
        var p = await db.InternshipPositions.Include(p => p.InternshipRound).SingleOrDefaultAsync(p => p.PositionId == id);
        InternshipSupport.Require(p is not null, "Không tìm thấy vị trí.", 404);
        InternshipSupport.Current(InternshipSupport.Version(p!), form.Version);
        InternshipSupport.Require((p!.ApprovalStatus == "Pending" && form.Decision is "Approved" or "Rejected") ||
            (p.ApprovalStatus == "Approved" && form.Decision == "Closed"), "Tin đã được xử lý hoặc quyết định không hợp lệ.", 409);
        if (form.Decision == "Rejected") InternshipSupport.Require(!string.IsNullOrWhiteSpace(form.Note), "Cần nhập lý do từ chối.");
        if (form.Decision == "Approved")
        {
            InternshipSupport.Require(p.InternshipRound.Status == "Open" && p.InternshipRound.RegistrationEnd >= Now && p.Deadline >= Now && p.Deadline <= p.InternshipRound.RegistrationEnd,
                "Đợt hoặc tin đã đóng/hết hạn, hoặc hạn tin vượt thời gian đăng ký của đợt.");
            await InternshipSupport.AuthorizeAsync(db, new(await InternshipCapacity.OwnerAsync(db,p.CompanyId), AppRoles.Employer), AppRoles.Employer);
            await RequireRecruitingCompany(await InternshipCapacity.OwnerAsync(db,p.CompanyId));
        }
        p.ApprovalStatus = form.Decision;
        await NotificationEvents.PositionReviewedAsync(db,p,policy,Now);
        ManagementSupport.Log(db, actor.UserId, "Internship.PositionReviewed", "InternshipPosition", id, form.Decision + ": " + ManagementSupport.Clean(form.Note));
        return id;
    });
    private async Task EligibleAsync(Student student, InternshipRound round)
    {
        policy.Refresh();
        InternshipSupport.Require(student.Class.Major.DepartmentId == round.DepartmentId, "Sinh viên không thuộc khoa của đợt.");
        var academic = policy.ForRound(round.InternshipRoundId).Assess(student, round.DepartmentId);
        InternshipSupport.Require(academic.CanRegister, academic.Reason);
        InternshipSupport.Require(!await db.InternshipPlacements.AnyAsync(p => p.StudentId == student.StudentId && p.InternshipRoundId == round.InternshipRoundId && p.Status != "Dropped"), "Sinh viên đã có phân công trong đợt này.", 409);
    }
    public async Task<int> ApplyAsync(int id, InternshipApplicationForm form, InternshipActor actor)
    {
        string? key = null;
        try
        {
            return await InternshipSupport.WriteAsync(db, actor, [AppRoles.Student], async () =>
            {
                InternshipSupport.Validate(form);
                await InternshipCapacity.LockAsync(db);
                var p = await db.InternshipPositions.Include(p => p.InternshipRound).SingleOrDefaultAsync(p => p.PositionId == id);
                InternshipSupport.Require(p is not null, "Không tìm thấy vị trí.", 404);
                if(form.PositionVersion!=null)InternshipSupport.Current(InternshipSupport.Version(p!),form.PositionVersion);
                InternshipSupport.Require(p!.ApprovalStatus == "Approved" && p.Deadline >= Now && InternshipSupport.RegistrationOpen(p.InternshipRound, Now), "Tin chưa được duyệt, đã đóng hoặc đã hết hạn.");
                await InternshipSupport.AuthorizeAsync(db, new(await InternshipCapacity.OwnerAsync(db,p.CompanyId), AppRoles.Employer), AppRoles.Employer);
                await RequireRecruitingCompany(await InternshipCapacity.OwnerAsync(db,p.CompanyId));
                var student = await db.Students.Include(s => s.Class).ThenInclude(c => c.Major)
                    .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role).SingleAsync(s => s.StudentId == actor.UserId);
                await EligibleAsync(student, p.InternshipRound);
                if(db.Stage3Enabled)InternshipSupport.Require(p.TargetMajorId==null||p.TargetMajorId==student.Class.MajorId,"Vị trí không đúng ngành đào tạo.");
                InternshipSupport.Require(!await db.InternshipApplications.AnyAsync(a => a.PositionId == id && a.StudentId == actor.UserId), "Bạn đã ứng tuyển vị trí này.", 409);
                InternshipSupport.Require(await InternshipCapacity.Seats(db).CountAsync(x => x.PositionId == id) < p.Quota, "Vị trí đã đủ chỉ tiêu.", 409);
                string applicationCv;
                if (form.UseDefaultCv)
                {
                    InternshipSupport.Require(form.Cv is null, "Chọn CV mặc định hoặc tải CV mới, chỉ dùng một lựa chọn.");
                    InternshipSupport.Current(StudentCvService.Version(student.DefaultCvUrl), form.DefaultCvVersion);
                    InternshipSupport.Require(PrivateInternshipFiles.IsOwnedCv(student.DefaultCvUrl), "Chưa có CV mặc định hợp lệ. Hãy tải CV mới.");
                    using var existing = files.Open(student.DefaultCvUrl!);
                    InternshipSupport.Require(existing is not null, "Không tìm thấy CV mặc định. Hãy tải CV mới.");
                    applicationCv = student.DefaultCvUrl!;
                }
                else
                {
                    InternshipSupport.Require(form.Cv is not null, "Hãy chọn CV PDF hoặc dùng CV mặc định.");
                    key = await files.SaveAsync(form.Cv!, "cv", 5 * 1024 * 1024);
                    applicationCv = key;
                }
                var application = new InternshipApplication { StudentId = actor.UserId, PositionId = id, CvFileUrl = applicationCv,
                    CoverLetter = ManagementSupport.Clean(form.CoverLetter), Status = "Pending", AppliedAt = Now };
                db.InternshipApplications.Add(application); await db.SaveChangesAsync();
                NotificationWriter.Add(db,Now,await InternshipCapacity.OwnersAsync(db,p.CompanyId),"Có hồ sơ ứng tuyển mới","Một sinh viên đã ứng tuyển vào tin tuyển của doanh nghiệp. Vui lòng kiểm tra hồ sơ và phản hồi.","/Employer/Internships/Applications");
                ManagementSupport.Log(db, actor.UserId, "Internship.Applied", "InternshipApplication", application.ApplicationId);
                return application.ApplicationId;
            });
        }
        catch { if(key!=null){try{if(!await db.InternshipApplications.AsNoTracking().AnyAsync(a=>a.CvFileUrl==key))files.DeleteOwned(key);}catch(Exception e)when(e is System.Data.Common.DbException or IOException or UnauthorizedAccessException){/* Keep the immutable CV until references can be verified. */}}throw; }
    }
    public Task<InternshipPage<InternshipApplicationRow>> ApplicationsAsync(InternshipActor actor,string? search,int? roundId,int page,int? companyId=null,int? positionId=null,string? status=null)
        => CandidateListAsync(actor,search,roundId,page,companyId,positionId,status);
    public Task<int> DecideApplicationAsync(int id, InternshipDecisionForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Employer, AppRoles.Student], async () =>
    {
        InternshipSupport.Validate(form);
        await InternshipCapacity.LockAsync(db);
        if(actor.Role==AppRoles.Employer)await RequireRecruitingCompany(actor.UserId);
        var a = await db.InternshipApplications.Include(a => a.Position).ThenInclude(p => p.InternshipRound)
            .Include(a => a.Student).ThenInclude(s => s.Class).ThenInclude(c => c.Major)
            .Include(a => a.Student).ThenInclude(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role).SingleOrDefaultAsync(a => a.ApplicationId == id &&
                (actor.Role == AppRoles.Student ? a.StudentId == actor.UserId : a.Position.Company.CompanyNavigation.UserId == actor.UserId));
        InternshipSupport.Require(a is not null, "Không tìm thấy hồ sơ trong phạm vi được phép.", 404);
        InternshipSupport.Current(InternshipSupport.Version(a!), form.Version);
        InternshipSupport.Require(a!.Status is "Pending" or "Interview" or "Offered", "Hồ sơ đã được xử lý.", 409);
        if (actor.Role == AppRoles.Student)
        {
            InternshipSupport.Require(form.Decision == "Withdrawn", "Sinh viên chỉ được rút hồ sơ chưa tiếp nhận.", 403);
            a.Status = "Withdrawn";
        }
        else
        {
            InternshipSupport.Require(form.Decision is "Confirmed" or "Rejected", "Quyết định không hợp lệ.");
            InternshipSupport.Require(InternshipSupport.Working(a.Position.InternshipRound, Now), "Đợt đã đóng hoặc kết thúc.");
            if (form.Decision == "Rejected") InternshipSupport.Require(!string.IsNullOrWhiteSpace(form.Note), "Cần nhập lý do từ chối.");
            if (form.Decision == "Confirmed")
            {
                InternshipSupport.Require(a.Position.ApprovalStatus == "Approved", "Vị trí chưa được duyệt hoặc đã đóng.");
                await InternshipSupport.AuthorizeAsync(db, new(a.StudentId, AppRoles.Student), AppRoles.Student);
                await EligibleAsync(a.Student, a.Position.InternshipRound);
                if(db.Stage3Enabled)InternshipSupport.Require(a.Position.TargetMajorId==null||a.Position.TargetMajorId==a.Student.Class.MajorId,"Vị trí không đúng ngành đào tạo.");
                InternshipSupport.Require(await InternshipCapacity.Seats(db).CountAsync(p => p.PositionId == a.PositionId) < a.Position.Quota, "Vị trí đã đủ chỉ tiêu.", 409);
                var enrollment=db.Stage3Enabled?await db.CourseEnrollments.SingleOrDefaultAsync(e=>e.StudentId==a.StudentId&&e.InternshipRoundId==a.Position.InternshipRoundId&&e.RegistrationStatus=="Enrolled"):null;
                db.InternshipPlacements.Add(new InternshipPlacement { InternshipRoundId = a.Position.InternshipRoundId, StudentId = a.StudentId,
                    CompanyId = a.Position.CompanyId, ApplicationId = id, Status = "Active",
                    PlacementSource=db.Stage3Enabled?"Application":null, PositionId=db.Stage3Enabled?a.PositionId:null,
                    CourseEnrollmentId=enrollment?.EnrollmentId,SupervisorLecturerId=enrollment?.SupervisorLecturerId });
                // Preserve other applications and wishes. Their next acceptance
                // is blocked by the shared effective-placement check.
            }
            a.Status = form.Decision; a.EmployerNote = ManagementSupport.Clean(form.Note);
            if(form.Decision=="Confirmed") NotificationWriter.Add(db,Now,[actor.UserId],"Đã tiếp nhận sinh viên thực tập","Hồ sơ đã được tiếp nhận và có phân công thực tập mới để theo dõi nhật ký, báo cáo và đánh giá.","/Employer/Internships/Placements");
            NotificationWriter.Add(db, Now, [a.StudentId], "Kết quả ứng tuyển thực tập",
                form.Decision == "Confirmed" ? "Bạn đã được tiếp nhận thực tập. Xem hồ sơ ứng tuyển để biết chi tiết." : "Hồ sơ ứng tuyển của bạn đã bị từ chối. Xem hồ sơ để biết chi tiết.", "/Student/Internships/Applications");
        }
        ManagementSupport.Log(db, actor.UserId, "Internship.ApplicationDecision", "InternshipApplication", id, form.Decision);
        return id;
    });
    private async Task RequireRecruitingCompany(int owner)
    {
        await InternshipSupport.AuthorizeAsync(db,new(owner,AppRoles.Employer),AppRoles.Employer);
        if(db.Stage3Enabled)InternshipSupport.Require(await db.Companies.AnyAsync(c=>c.EmployerUserId==owner&&c.PartnershipStatus!="Suspended"),"Doanh nghiệp đang tạm dừng, không thể đăng tin hoặc xử lý tuyển dụng.",409);
    }
}

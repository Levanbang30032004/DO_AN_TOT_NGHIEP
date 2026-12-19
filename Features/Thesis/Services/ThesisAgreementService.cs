using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

// A projection over the existing enrollment/topic/group/registration workflow.
// It is not a second topic registry and never stores draft payloads in audit/files.
public sealed partial class ThesisAgreementService(DoAnDbContext db,TimeProvider clock,ThesisEligibilityPolicy eligibility,SqlCourseEnrollmentSource? enrollmentSource=null)
{
    internal void RefreshForWrite(){db.ChangeTracker.Clear();enrollmentSource?.Invalidate();}
    private IQueryable<CourseEnrollment> Enrollments(ThesisActor actor)=>db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId!=null&&
        e.RegistrationStatus=="Enrolled"&&(actor.Role==AppRoles.Admin||actor.Role==AppRoles.Student&&e.StudentId==actor.UserId||
        actor.Role==AppRoles.Lecturer&&e.SupervisorLecturerId==actor.UserId));
    private static IQueryable<CourseEnrollment> Official(IQueryable<CourseEnrollment> query)=>query.Where(e=>e.Student.ThesisGroupMembers.Any(m=>
        m.ThesisRoundId==e.ThesisRoundId&&m.MemberStatus=="Active"&&m.ThesisGroup.ThesisRegistrations.Any(r=>r.Status=="Approved")));
    private IQueryable<CourseEnrollment> WithPeople(IQueryable<CourseEnrollment> query)=>query.Include(e=>e.Scope).ThenInclude(s=>s.ThesisRound)
        .Include(e=>e.Student).ThenInclude(s=>s.Class).ThenInclude(c=>c.Major)
        .Include(e=>e.Student).ThenInclude(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role)
        .Include(e=>e.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation);
    private static string State(CourseEnrollment e,ThesisGroup? group)
    {
        if(group?.ThesisRegistrations.Any(r=>r.Status=="Approved")==true)return "Official";
        if(e.SupervisorLecturerId==null)return "AwaitingSupervisor";
        if(group==null)return "NoGroup";
        if(group.SupervisorLecturerId!=e.SupervisorLecturerId)return "Conflict";
        var registrations=group.ThesisRegistrations.Where(r=>r.Status=="Pending").ToArray();
        if(registrations.Length==0)return "NoTopic";
        if(registrations.Length>1)return "LegacyPreferences";
        if(IsStudentProposal(registrations[0].ThesisTopic))return "AwaitingSupervisorReview";
        return registrations[0].ThesisTopic.LecturerId==e.SupervisorLecturerId?registrations[0].ThesisTopic.ApprovalStatus:"Conflict";
    }
    private static string Next(string state)=>state switch{
        "Official"=>"Theo dõi mốc và nộp báo cáo theo quy trình hiện có.",
        "AwaitingSupervisor"=>"Chờ Admin phân công giảng viên hướng dẫn chính thức.",
        "NoGroup"=>"Lập nhóm hoặc đăng ký hình thức cá nhân trong thời gian cho phép; chỉ ghép thành viên cùng GVHD.",
        "NoTopic"=>"Điền tên và nội dung đề xuất để GVHD xem xét và trao đổi.",
        "AwaitingSupervisorReview"=>"GVHD xem xét đề xuất trước khi chuyển nội dung đã thống nhất cho Admin.",
        "Pending"=>"Chờ Admin xét duyệt nội dung đề tài.",
        "Approved"=>"Chờ Admin chốt đề tài sau thời gian đăng ký; không cần đăng ký lại nguyện vọng.",
        "Rejected" or "RevisionRequired"=>"Xem lý do của Admin và trao đổi với GVHD để điều chỉnh trong hạn.",
        "LegacyPreferences"=>"Giữ các đăng ký hiện có; tiếp tục quy trình xét duyệt đang sử dụng.",
        _=>"Liên hệ Admin đối chiếu nhóm, học phần và phân công; không tự đổi GVHD."};
    private ThesisAgreementStudent Row(CourseEnrollment e,ThesisGroup? group)
    {
        var state=State(e,group);var topic=group?.ThesisRegistrations.FirstOrDefault(r=>r.Status=="Approved")?.ThesisTopic??
            group?.ThesisRegistrations.OrderBy(r=>r.PriorityOrder).FirstOrDefault(r=>r.Status=="Pending")?.ThesisTopic;
        var person=e.SupervisorLecturer?.LecturerNavigation;
        return new(e.StudentId,e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.Student.Gpa,
            e.ThesisRoundId!.Value,e.Scope.ThesisRound!.RoundName,e.Scope.ThesisRound.Status,e.SupervisorLecturerId,person?.FullName,person?.Email,person?.PhoneNumber,
            group?.GroupId,group?.GroupName,group?.GroupType,topic?.Title,state,Next(state)){Academic=eligibility.ForRound(e.ThesisRoundId.Value).Assess(e.Student,e.Scope.ThesisRound!.DepartmentId)};
    }
    public async Task<ThesisAgreementPage> ListAsync(ThesisActor actor,int? roundId,string? search,string? state,int? lecturerId,int page)
    {
        await AuthorizeAsync(db,actor,AppRoles.Admin,AppRoles.Student,AppRoles.Lecturer);Require(db.Stage3Enabled,"Chức năng cần danh sách học phần chính thức đã tích hợp.",409);
        search=ManagementSupport.Clean(search);if(search?.Length>150)search=search[..150];state=ManagementSupport.Clean(state);
        Require(state==null||ThesisAgreementText.States.Contains(state),"Trạng thái lọc không hợp lệ.",400);
        var source=Enrollments(actor);var roundRows=await source.Select(e=>new{Id=e.ThesisRoundId!.Value,Label=e.Scope.ThesisRound!.RoundName}).Distinct().OrderByDescending(r=>r.Id).ToArrayAsync();var rounds=roundRows.Select(r=>new ThesisChoice(r.Id,r.Label)).ToArray();
        if(actor.Role==AppRoles.Admin)rounds=await db.ThesisRounds.AsNoTracking().OrderByDescending(r=>r.ThesisRoundId).Select(r=>new ThesisChoice(r.ThesisRoundId,r.RoundName)).ToArrayAsync();
        roundId??=rounds.FirstOrDefault()?.Id;Require(roundId==null||rounds.Any(r=>r.Id==roundId),"Không tìm thấy đợt trong phạm vi của bạn.",404);
        if(roundId!=null)source=source.Where(e=>e.ThesisRoundId==roundId);
        var participants=await source.CountAsync();var assigned=await source.CountAsync(e=>e.SupervisorLecturerId!=null);var official=await Official(source).CountAsync();
        var lecturerRows=await source.Where(e=>e.SupervisorLecturerId!=null).Select(e=>new{Id=e.SupervisorLecturerId!.Value,Label=e.SupervisorLecturer!.LecturerNavigation.FullName}).Distinct().OrderBy(r=>r.Label).ToArrayAsync();var lecturers=lecturerRows.Select(r=>new ThesisChoice(r.Id,r.Label)).ToArray();
        if(lecturerId.HasValue)source=source.Where(e=>e.SupervisorLecturerId==lecturerId);
        if(search!=null)source=source.Where(e=>e.Student.StudentCode.Contains(search)||e.Student.StudentNavigation.FullName.Contains(search)||e.SupervisorLecturer!=null&&e.SupervisorLecturer.LecturerNavigation.FullName.Contains(search)||e.Student.ThesisGroupMembers.Any(m=>m.ThesisRoundId==e.ThesisRoundId&&m.MemberStatus=="Active"&&(m.ThesisGroup.GroupName.Contains(search)||m.ThesisGroup.ThesisRegistrations.Any(r=>r.ThesisTopic.Title.Contains(search)))));
        // State is computed from the same small, round-scoped relation used by Details.
        // Filter before pagination so totals and pages always describe the visible scope.
        var enrollments=await WithPeople(source).OrderBy(e=>e.Student.StudentCode).ToArrayAsync();var ids=enrollments.Select(e=>e.StudentId).ToArray();
        var groups=await ThesisGroupRules.Query(db).AsNoTracking().Include(g=>g.ThesisRegistrations).ThenInclude(r=>r.ThesisTopic)
            .Where(g=>g.ThesisRoundId==roundId&&g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active"&&ids.Contains(m.StudentId))).ToArrayAsync();
        var rows=enrollments.Select(e=>Row(e,groups.SingleOrDefault(g=>g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active"&&m.StudentId==e.StudentId)))).Where(r=>state==null||r.State==state).ToArray();
        page=Math.Clamp(page,1,Math.Max(1,(rows.Length+19)/20));return new(actor.Role,roundId,search,state,lecturerId,page,rows.Length,participants,assigned,official,participants-official,rounds,lecturers,rows.Skip((page-1)*20).Take(20).ToArray());
    }
    internal async Task<string> VersionAsync(ThesisGroup group)
    {
        var ids=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
        var topicIds=group.ThesisRegistrations.Select(r=>r.TopicId.ToString()).ToArray();
        return ManagementSupport.Version(new{
            Group=await GroupVersionAsync(db,group),Topics=group.ThesisRegistrations.OrderBy(r=>r.RegistrationId).Select(r=>new{r.ThesisTopic.TopicId,r.ThesisTopic.LecturerId,r.ThesisTopic.ProposedByStudentId,r.ThesisTopic.Title,r.ThesisTopic.Description,r.ThesisTopic.Requirements,r.ThesisTopic.Technologies,r.ThesisTopic.ApprovalStatus,r.ThesisTopic.DepartmentHeadNote}).ToArray(),
            TopicRevision=await db.AuditLogs.Where(a=>a.EntityName=="ThesisTopic"&&topicIds.Contains(a.EntityId!)).MaxAsync(a=>(long?)a.LogId)??0,
            Enrollments=await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId==group.ThesisRoundId&&ids.Contains(e.StudentId)).OrderBy(e=>e.StudentId).Select(e=>new{e.EnrollmentId,e.SupervisorLecturerId,e.RegistrationStatus,e.RowVersion}).ToArrayAsync()});
    }
    internal static bool IsStudentProposal(ThesisTopic? topic) =>
        topic is { LecturerId: null, ProposedByStudentId: not null, ApprovalStatus: "Pending" };
    internal async Task<ThesisGroup> GroupAsync(int id,ThesisActor actor)
    {
        var group=await ThesisWorkflowSupport.GroupAsync(db,id,actor);
        if(actor.Role==AppRoles.Lecturer){var ids=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();Require(group.SupervisorLecturerId==actor.UserId&&ids.Length>0&&await db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==group.ThesisRoundId&&e.RegistrationStatus=="Enrolled"&&ids.Contains(e.StudentId)&&e.SupervisorLecturerId==actor.UserId)==ids.Length,"Không tìm thấy nhóm thuộc hướng dẫn chính thức của bạn.",404);}
        return group;
    }
    internal async Task<string?> AlignmentAsync(ThesisGroup group)
    {
        try{ThesisGroupRules.Ready(group);}catch(ThesisGroupRuleException e){return e.Message;}
        var members=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").ToArray();var ids=members.Select(m=>m.StudentId).ToArray();
        var enrollments=await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId==group.ThesisRoundId&&ids.Contains(e.StudentId)&&e.RegistrationStatus=="Enrolled").ToArrayAsync();
        if(enrollments.Length!=ids.Length||enrollments.Any(e=>e.SupervisorLecturerId==null)||enrollments.Select(e=>e.SupervisorLecturerId).Distinct().Count()!=1||enrollments[0].SupervisorLecturerId!=group.SupervisorLecturerId)return "Mọi thành viên phải có đăng ký học phần và cùng GVHD chính thức; không tự đổi giảng viên để ghép nhóm.";
        if(!members.All(m=>eligibility.ForRound(group.ThesisRoundId).Allows(m.Student,group.ThesisRound.DepartmentId)))return "Có thành viên chưa đủ GPA hoặc đăng ký học phần đúng phạm vi.";
        if(!await db.Lecturers.AnyAsync(l=>l.LecturerId==group.SupervisorLecturerId&&l.DepartmentId==group.ThesisRound.DepartmentId&&l.LecturerNavigation.IsActive&&l.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Lecturer)))return "Giảng viên hướng dẫn chưa hợp lệ trong khoa của đợt.";
        return null;
    }
}

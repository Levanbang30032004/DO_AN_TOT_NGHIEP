using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public static class NotificationEventTypes
{
    public const string Broadcast = "Notification.BroadcastSent";
    public const string Reminder = "Notification.DeadlineReminder";
    public const string Cursor = "Notification.ReminderCursor";
    public const string LedgerEntity = "NotificationDispatch";
}

// Event methods only stage records. Call inside the existing business transaction, after validation.
internal static class NotificationEvents
{
    public static async Task AdminsAsync(DoAnDbContext db, DateTime now, string title, string message, string url)
        => NotificationWriter.Add(db, now, await new NotificationRecipientResolver(db).RoleAsync(AppRoles.Admin),title,message,url);
    public static async Task InternshipOpenedAsync(DoAnDbContext db, InternshipRound round, InternshipPolicy policy, DateTime now)
    {
        var resolver = new NotificationRecipientResolver(db,policy);
        var upcoming = now < round.RegistrationStart;
        NotificationWriter.Add(db,now,await resolver.InternshipAnnouncementStudentsAsync(round,policy.ForRound(round.InternshipRoundId),now),
            upcoming ? "Lịch đăng ký đợt thực tập" : "Đợt thực tập đã mở",
            upcoming ? $"Đợt thực tập dự kiến bắt đầu nhận đăng ký lúc {InternshipSupport.Local(round.RegistrationStart):dd/MM/yyyy HH:mm} (giờ Việt Nam). Cần GPA từ 2.0/4 và có tên trong danh sách học phần chính thức đúng khoa, khóa đào tạo và đợt; không yêu cầu tín chỉ tối thiểu. Thông báo lịch chưa phải xác nhận đủ điều kiện."
                : "Khoa của bạn có đợt thực tập mở đăng ký. Cần GPA từ 2.0/4 và có tên trong danh sách học phần chính thức đúng khoa, khóa đào tạo và đợt; không yêu cầu tín chỉ tối thiểu. Nhận thông báo chưa phải xác nhận đủ điều kiện.", "/Student/Internships?roundId="+round.InternshipRoundId);
        NotificationWriter.Add(db,now,await resolver.LecturersAsync(round.DepartmentId),"Đợt thực tập của khoa đã mở","Đợt thực tập của khoa đã mở. Hồ sơ riêng chỉ hiển thị khi bạn có phân công.","/Lecturer/Internships");
        NotificationWriter.Add(db,now,await resolver.RoleAsync(AppRoles.Employer),"Đợt thực tập nhận tin tuyển","Nhà trường đã mở đợt thực tập. Doanh nghiệp được duyệt có thể xem đợt và gửi tin tuyển để xét duyệt.","/Employer/Internships");
    }
    public static async Task ThesisOpenedAsync(DoAnDbContext db, ThesisRound round, DateTime now)
    {
        var resolver = new NotificationRecipientResolver(db);
        NotificationWriter.Add(db,now,await resolver.StudentsAsync(round.DepartmentId),"Đợt khóa luận đã mở", "Đợt khóa luận của khoa đã mở. Xem đề tài đã duyệt, lập nhóm và thời gian đăng ký nguyện vọng.","/Student/ThesisGroups?roundId="+round.ThesisRoundId);
        NotificationWriter.Add(db,now,await resolver.LecturersAsync(round.DepartmentId),"Đợt khóa luận của khoa đã mở","Đợt khóa luận của khoa đã mở đăng ký. Chỉ các nhóm được phân công mới hiện trong phạm vi của bạn.","/Lecturer/ThesisTopics");
    }
    public static async Task PositionSubmittedAsync(DoAnDbContext db, InternshipPosition position, DateTime now)
    {
        await AdminsAsync(db,now,"Tin tuyển thực tập chờ duyệt","Doanh nghiệp đã gửi tin tuyển cần xét duyệt. Vui lòng kiểm tra nội dung trước khi công khai.","/Admin/InternshipRounds/Position/"+position.PositionId);
        NotificationWriter.Add(db,now,await DoAnTotNghiep.Features.Internship.Services.InternshipCapacity.OwnersAsync(db,position.CompanyId),"Tin tuyển đang chờ duyệt","Tin tuyển của doanh nghiệp đã được gửi nhà trường xét duyệt.","/Employer/Internships/Position/"+position.PositionId);
    }
    public static async Task PositionReviewedAsync(DoAnDbContext db, InternshipPosition position, InternshipPolicy policy, DateTime now)
    {
        var resolver=new NotificationRecipientResolver(db,policy);
        NotificationWriter.Add(db,now,await resolver.ForRoleAsync(await DoAnTotNghiep.Features.Internship.Services.InternshipCapacity.OwnersAsync(db,position.CompanyId),AppRoles.Employer),"Kết quả xét duyệt tin tuyển",
            position.ApprovalStatus=="Approved"?"Tin tuyển đã được nhà trường duyệt.":position.ApprovalStatus=="Rejected"?"Tin tuyển bị từ chối. Vui lòng xem lý do xét duyệt.":"Tin tuyển đã đóng theo quyết định của nhà trường.","/Employer/Internships/Position/"+position.PositionId);
        if(position.ApprovalStatus=="Approved" && position.Deadline>=now &&
            await DoAnTotNghiep.Features.Internship.Services.InternshipCapacity.Seats(db).CountAsync(p=>p.PositionId==position.PositionId)<position.Quota)
            NotificationWriter.Add(db,now,await resolver.EligibleInternshipStudentsAsync(position.InternshipRound,policy.ForRound(position.InternshipRoundId),position.PositionId,now),
                "Có tin tuyển thực tập mới phù hợp","Một tin tuyển đã được duyệt trong đợt thuộc khoa của bạn đang nhận ứng tuyển. Xem chi tiết trước khi nộp hồ sơ.","/Student/Internships/Position/"+position.PositionId);
    }
    public static async Task PlacementWorkAsync(DoAnDbContext db, InternshipPlacement placement, DateTime now, string title, string message)
    {
        var resolver=new NotificationRecipientResolver(db);
        if(placement.CompanyId is int company) NotificationWriter.Add(db,now,await resolver.ForRoleAsync(await DoAnTotNghiep.Features.Internship.Services.InternshipCapacity.OwnersAsync(db,company),AppRoles.Employer),title,message,"/Employer/Internships/Placement/"+placement.PlacementId);
        if(placement.SupervisorLecturerId is int teacher) NotificationWriter.Add(db,now,await resolver.ForRoleAsync([teacher],AppRoles.Lecturer),title,message,"/Lecturer/Internships/Placement/"+placement.PlacementId);
    }
    public static async Task GroupAssignmentAsync(DoAnDbContext db, ThesisGroup group, DateTime now)
    {
        var resolver=new NotificationRecipientResolver(db);
        var ids=new[] {group.SupervisorLecturerId,group.ReviewerLecturerId}.Where(x=>x!=null).Select(x=>x!.Value);
        NotificationWriter.Add(db,now,await resolver.ForRoleAsync(ids,AppRoles.Lecturer),"Phân công khóa luận được cập nhật","Bạn được phân công hướng dẫn hoặc phản biện nhóm khóa luận. Vui lòng xem trách nhiệm và tiến độ hiện tại.","/Lecturer/Thesis/Reports/"+group.GroupId);
    }
    public static async Task MilestoneAsync(DoAnDbContext db, int roundId, DateTime now, bool created)
    {
        var students=await db.ThesisGroupMembers.AsNoTracking().Where(m=>m.ThesisRoundId==roundId && m.MemberStatus=="Active" && m.Student.StudentNavigation.IsActive &&
            m.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student) && m.Student.Class.Major.DepartmentId==m.ThesisGroup.ThesisRound.DepartmentId &&
            m.ThesisGroup.Status!="Forming" && m.ThesisGroup.ThesisRegistrations.Any(r=>r.Status=="Approved"))
            .Select(m=>new {m.StudentId,m.GroupId}).ToArrayAsync();
        foreach(var group in students.GroupBy(m=>m.GroupId)) NotificationWriter.Add(db,now,group.Select(m=>m.StudentId),created?"Có mốc báo cáo khóa luận mới":"Mốc báo cáo khóa luận được cập nhật",
            "Nhà trường đã cập nhật mốc tiến độ hoặc hạn nộp. Vui lòng kiểm tra lịch của nhóm.","/Student/Thesis/Reports/"+group.Key);
        var lecturers=await db.ThesisGroups.AsNoTracking().Where(g=>g.ThesisRoundId==roundId && g.Status!="Forming" && g.ThesisRegistrations.Any(r=>r.Status=="Approved"))
            .Select(g=>new {g.SupervisorLecturerId,g.ReviewerLecturerId}).ToArrayAsync();
        var ids=lecturers.SelectMany(g=>new[] {g.SupervisorLecturerId,g.ReviewerLecturerId}).Where(id=>id!=null).Select(id=>id!.Value);
        NotificationWriter.Add(db,now,await new NotificationRecipientResolver(db).ForRoleAsync(ids,AppRoles.Lecturer),"Mốc báo cáo của nhóm được cập nhật","Nhà trường đã cập nhật mốc hoặc hạn nộp của các nhóm được phân công.","/Lecturer/Thesis?roundId="+roundId);
    }
    public static async Task RubricAvailableAsync(DoAnDbContext db,RubricTemplate template,DateTime now)
    {
        int[] ids;
        if(template.ModuleType=="Internship") {
            var enterprise=template.EvaluatorType=="Enterprise";
            ids=await db.InternshipPlacements.AsNoTracking().Where(p=>(p.Status=="Active" || p.Status=="Completed") &&
                (enterprise?p.CompanyId!=null && p.Company!.CompanyNavigation.UserId!=p.StudentId:p.SupervisorLecturerId!=null && p.SupervisorLecturerId!=p.StudentId) &&
                !p.Evaluations.Any(e=>e.EvaluationTarget=="InternshipStudent" && e.Template.EvaluatorType==template.EvaluatorType && e.EvaluatorUserId==(enterprise?(int?)p.Company!.CompanyNavigation.UserId:p.SupervisorLecturerId)))
                .Select(p=>enterprise?p.Company!.CompanyNavigation.UserId:p.SupervisorLecturerId!.Value).Distinct().ToArrayAsync();
            ids=await new NotificationRecipientResolver(db).ForRoleAsync(ids,enterprise?AppRoles.Employer:AppRoles.Lecturer);
            NotificationWriter.Add(db,now,ids,"Có hoạt động đánh giá thực tập cần thực hiện","Nhà trường đã bật mẫu đánh giá phù hợp cho các phân công chưa có phiếu thành phần của bạn.",enterprise?"/Employer/Evaluations":"/Lecturer/Evaluations");
        } else {
            var supervisor=template.EvaluatorType=="ThesisSupervisor";
            ids=await db.ThesisGroups.AsNoTracking().Where(g=>g.Status!="Forming" && g.SupervisorLecturerId!=null && g.ReviewerLecturerId!=null && g.SupervisorLecturerId!=g.ReviewerLecturerId &&
                g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active") && !g.ThesisGroupMembers.Any(m=>m.MemberStatus=="Active" && m.StudentId==(supervisor?g.SupervisorLecturerId:g.ReviewerLecturerId)) &&
                !g.Evaluations.Any(e=>e.EvaluationTarget=="ThesisGroup" && e.Template.EvaluatorType==template.EvaluatorType && e.EvaluatorUserId==(supervisor?g.SupervisorLecturerId:g.ReviewerLecturerId)))
                .Select(g=>supervisor?g.SupervisorLecturerId!.Value:g.ReviewerLecturerId!.Value).Distinct().ToArrayAsync();
            NotificationWriter.Add(db,now,await new NotificationRecipientResolver(db).ForRoleAsync(ids,AppRoles.Lecturer),"Có hoạt động đánh giá khóa luận cần thực hiện","Nhà trường đã bật mẫu đánh giá cho các nhóm được phân công còn thiếu phiếu thành phần của bạn.","/Lecturer/Evaluations");
        }
    }
}

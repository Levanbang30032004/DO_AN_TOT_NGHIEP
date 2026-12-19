using System.Text.Json;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed partial class DashboardService
{
    public async Task<DashboardViewModel> GetAsync(string role,int userId)
    {
        await InternshipSupport.AuthorizeAsync(db,new(userId,role),AppRoles.All);
        if(!db.Stage3Enabled){
            var legacy=await LegacyOverviewAsync(role,userId);var legacyRoot="/"+role;
            string Url(string label)=>label.Contains("Sinh viên")&&role==AppRoles.Admin?"/Admin/Students":label.Contains("Giảng viên")&&role==AppRoles.Admin?"/Admin/Accounts":label.Contains("Doanh nghiệp")&&role==AppRoles.Admin?"/Admin/Registrations":label.Contains("Đề tài")&&role==AppRoles.Admin?"/Admin/ThesisTopics":label.Contains("ứng tuyển")?legacyRoot+"/Internships/Applications":label.Contains("thực tập")||label.Contains("Nhật ký")?legacyRoot+"/Internships/Placements":legacyRoot+"/Thesis";
            return legacy with{Metrics=legacy.Metrics.Select(m=>m with{Url=Url(m.Label)}).ToArray(),Recent=[],Messages=["Nhà trường chưa mở tiếp nhận học phần trên môi trường này. Các hồ sơ đang có vẫn được theo dõi theo quyền hiện hành."]};
        }
        var now=clock.GetUtcNow().UtcDateTime;var today=InternshipCalendar.Today(clock);var root="/"+role;
        var metrics=new List<DashboardMetric>();var tasks=new List<DashboardTask>();var courses=new List<DashboardCourse>();var messages=new List<string>();
        void Metric(string label,int value,string url,string scope,string icon="tasks")=>metrics.Add(new(label,value,icon){Url=url,Scope=scope});
        void Task(string title,string detail,string url,string action="Mở danh sách")=>tasks.Add(new(title,detail,url,action));
        var placements=db.InternshipPlacements.AsNoTracking();var enrollments=db.CourseEnrollments.AsNoTracking().Where(e=>e.RegistrationStatus=="Enrolled");
        var groups=db.ThesisGroups.AsNoTracking();
        if(role==AppRoles.Student){placements=placements.Where(p=>p.StudentId==userId);enrollments=enrollments.Where(e=>e.StudentId==userId);groups=groups.Where(g=>g.ThesisGroupMembers.Any(m=>m.StudentId==userId&&m.MemberStatus=="Active"));}
        if(role==AppRoles.Lecturer){placements=placements.Where(p=>p.SupervisorLecturerId==userId);enrollments=enrollments.Where(e=>e.SupervisorLecturerId==userId);groups=groups.Where(g=>g.SupervisorLecturerId==userId);}
        if(role==AppRoles.Employer){placements=placements.Where(p=>p.Company!.EmployerUserId==userId);groups=groups.Where(g=>false);}
        var accepted=placements.Where(p=>(p.Status=="Active"||p.Status=="Completed")&&(p.PlacementSource!="School"||p.EmployerDecision=="Accepted"));
        var active=accepted.Where(p=>p.Status=="Active"&&(p.InternshipRound.Status=="Open"||p.InternshipRound.Status=="InProgress"));
        var activeGroups=groups.Where(g=>(g.ThesisRound.Status=="InProgress"||g.ThesisRound.Status=="Defense")&&(g.Status=="Registered"||g.Status=="InProgress"||g.Status=="DefenseAllowed"));
        var reports=db.InternshipReports.AsNoTracking().Where(r=>active.Any(p=>p.PlacementId==r.PlacementId)&&!db.InternshipReports.Any(n=>n.PlacementId==r.PlacementId&&n.ReportType==r.ReportType&&n.VersionNumber>r.VersionNumber));
        var submissions=db.ThesisSubmissions.AsNoTracking().Where(s=>activeGroups.Any(g=>g.GroupId==s.GroupId)&&!db.ThesisSubmissions.Any(n=>n.GroupId==s.GroupId&&n.MilestoneId==s.MilestoneId&&n.VersionNumber>s.VersionNumber));
        var diaries=db.InternshipDiaries.AsNoTracking().Where(d=>active.Any(p=>p.PlacementId==d.PlacementId));
        if(role==AppRoles.Admin){
            Metric("Sinh viên",await db.Students.CountAsync(),"/Admin/Students","Toàn bộ hồ sơ sinh viên","users");
            Metric("Giảng viên",await db.Lecturers.CountAsync(),"/Admin/Accounts","Toàn bộ hồ sơ giảng viên","graduation-cap");
            Metric("Doanh nghiệp",await db.Companies.CountAsync(),"/Admin/Partners","Toàn bộ hồ sơ doanh nghiệp","building-o");
            var activeRounds=await db.InternshipRounds.CountAsync(r=>(r.Status=="Open"||r.Status=="InProgress")&&r.InternshipEnd>=today);
            var thesisRounds=await db.ThesisRounds.CountAsync(r=>r.Status=="Open"||r.Status=="InProgress"||r.Status=="Defense");
            Metric("Đợt thực tập đang mở",activeRounds,"/Admin/InternshipRounds","Đang đăng ký/thực hiện, chưa hết thực tập","calendar");Metric("Đợt khóa luận đang mở",thesisRounds,"/Admin/ThesisRounds","Đang đăng ký, thực hiện hoặc bảo vệ","calendar");
            if(db.Stage3Enabled){var withSupervisor=await enrollments.CountAsync(e=>e.SupervisorLecturerId!=null);var missing=await enrollments.CountAsync(e=>e.SupervisorLecturerId==null);
                Metric("Đăng ký đã có giảng viên",withSupervisor,"/Admin/Supervision","Số đăng ký học phần, có thể cùng sinh viên","user-plus");Metric("Đăng ký chưa có giảng viên",missing,"/Admin/Supervision?filter=Unassigned","Số đăng ký học phần chính thức","user-o");}
            if (db.SelfFoundTrialEnabled)
            {
                var academicRound = await db.InternshipRounds.Where(r => r.Status == "Open" || r.Status == "InProgress")
                    .OrderByDescending(r => r.InternshipRoundId).Select(r => new { r.InternshipRoundId, r.RoundName }).FirstOrDefaultAsync();
                if (academicRound != null)
                {
                    var data = await InternshipPlacementSummary.ReadAsync(db, academicRound.InternshipRoundId);
                    var target = $"/Admin/SelfFoundInternships?roundId={academicRound.InternshipRoundId}";
                    Metric("Sinh viên học phần thực tập",data.Enrolled,target,academicRound.RoundName,"graduation-cap");
                    Metric("Sinh viên có nơi thực tập",data.Official,"/Admin/InternshipRounds/Placements",academicRound.RoundName,"building-o");
                    Metric("Sinh viên chưa có nơi thực tập",data.Enrolled-data.Official,target,academicRound.RoundName,"user-o");
                    Metric("Tự tìm đã phê duyệt",data.SelfFound,target+"&status=Approved",academicRound.RoundName,"map-marker");
                    Metric("Tự tìm chờ xét duyệt",data.PendingSelfFound,target+"&status=PendingApproval",academicRound.RoundName,"inbox");
                    Task("Nguồn nơi thực tập", $"Ứng tuyển {data.Applications} · Phân bổ theo nguyện vọng {data.Preferences} · Tự tìm {data.SelfFound} · Nguồn khác {data.Other}.",
                        target);
                }
            }
            var pending=await db.InternshipPositions.CountAsync(p=>p.ApprovalStatus=="Pending");Metric("Tin tuyển chờ xét duyệt",pending,"/Admin/InternshipRounds/Positions?status=Pending","Tất cả đợt, trạng thái chờ","briefcase");
            Task("Xét duyệt tin tuyển",$"{pending} tin đang chờ nhà trường xem xét.","/Admin/InternshipRounds/Positions?status=Pending");
            Task("Theo dõi tiếp nhận thực tập",$"{await placements.CountAsync(p=>p.Status=="PendingApproval")} bố trí đang chờ doanh nghiệp tiếp nhận; {await active.CountAsync()} đang thực hiện trong các đợt mở.","/Admin/InternshipRounds/Placements");
            Task("Đề tài khóa luận",$"{await db.ThesisTopics.CountAsync(t=>t.ApprovalStatus=="Pending")} đề tài chờ xét nội dung. Chỉ thực hiện khi đã chốt hợp lệ.","/Admin/ThesisAgreement");
        }else if(role==AppRoles.Student){
            Metric("Học phần đã tiếp nhận",db.Stage3Enabled?await enrollments.CountAsync():0,"/Student/Supervision","Số đăng ký của chính bạn","graduation-cap");
            Metric("Nơi thực tập đã tiếp nhận",await accepted.CountAsync(),"/Student/Allocations?status=Accepted","Bố trí hợp lệ, có cả lịch sử","building-o");
            Metric("Nhóm khóa luận của tôi",await groups.CountAsync(),"/Student/ThesisAgreement","Chỉ thành viên hoạt động","users");
            Metric("Hồ sơ ứng tuyển",await db.InternshipApplications.CountAsync(a=>a.StudentId==userId),"/Student/Internships/Applications","Chỉ hồ sơ bạn đã gửi","file-text-o");
            Task("Kết quả từng học phần","Kết quả thực tập và đồ án được công bố riêng khi đủ điều kiện.","/Student/Results","Xem kết quả đã công bố");
        }else if(role==AppRoles.Lecturer){
            Metric("Sinh viên được hướng dẫn",db.Stage3Enabled?await enrollments.Select(e=>e.StudentId).Distinct().CountAsync():await placements.Select(p=>p.StudentId).Distinct().CountAsync(),root+"/Supervision","Sinh viên không trùng, đúng phân công","users");
            Metric("Nhóm khóa luận hướng dẫn",await groups.CountAsync(),root+"/Thesis","Nhóm thuộc phạm vi GVHD","users");
            var council=db.ThesisDefenseSchedules.AsNoTracking().Where(s=>s.Status!="Cancelled"&&s.Council.Members.Any(m=>m.LecturerId==userId&&m.IsActive));
            if(db.Stage3Enabled)Metric("Hồ sơ hội đồng được giao",await council.CountAsync(),root+"/Defense","Lịch chưa hủy, là thành viên hoạt động","graduation-cap");
            Task("Phiếu đánh giá được giao","Mở đúng học phần và đối tượng theo phân công, không lấy tiến độ thay điểm.",root+"/Evaluations");
        }else if(role==AppRoles.Employer){
            var positions=db.InternshipPositions.AsNoTracking().Where(p=>p.Company.EmployerUserId==userId);
            var receiving=positions.Where(p=>p.ApprovalStatus=="Approved"&&p.Deadline>=now&&(p.InternshipRound.Status=="Open"||p.InternshipRound.Status=="InProgress")&&p.Company.VerificationStatus=="Approved"&&p.Company.PartnershipStatus!="Suspended"&&p.Company.CompanyNavigation.IsActive);
            Metric("Tin đang nhận hồ sơ",await receiving.CountAsync(),root+"/Internships","Tin duyệt, chưa hết hạn, doanh nghiệp hợp lệ","briefcase");
            Metric("Tin chờ xét duyệt",await positions.CountAsync(p=>p.ApprovalStatus=="Pending"),root+"/Internships?status=Pending","Chỉ tin của đơn vị","clock-o");
            Metric("Hồ sơ ứng tuyển nhận được",await db.InternshipApplications.CountAsync(a=>a.Position.Company.EmployerUserId==userId),root+"/Internships/Applications","Chỉ ứng viên gửi đến đơn vị","inbox");
            Metric("Sinh viên chờ tiếp nhận",await placements.CountAsync(p=>p.Status=="PendingApproval"),root+"/Allocations?status=PendingApproval","Nhà trường giới thiệu, chưa mở thực hiện","user-o");
            Metric("Sinh viên đang thực tập",await active.CountAsync(),root+"/Internships/Placements","Đã tiếp nhận hợp lệ, đợt còn mở","users");
            var seats=await InternshipCapacity.Seats(db).Where(s=>s.PositionId!=null&&receiving.Any(p=>p.PositionId==s.PositionId)).GroupBy(s=>s.PositionId).Select(g=>new{Id=g.Key,Count=g.Count()}).ToArrayAsync();
            var capacities=await receiving.Select(p=>new{p.PositionId,p.Quota}).ToArrayAsync();
            Metric("Chỗ còn trên tin tuyển",capacities.Sum(p=>Math.Max(0,p.Quota-(seats.SingleOrDefault(s=>s.Id==p.PositionId)?.Count??0))),root+"/Internships","Cùng phạm vi tin đang nhận hồ sơ; trừ bố trí giữ chỗ","pie-chart");
            Task("Tiếp nhận sinh viên nhà trường giới thiệu","Xem hồ sơ, xác nhận hoặc từ chối có lý do. Nhật ký chỉ mở sau tiếp nhận.",root+"/Allocations");
            Task("Đánh giá theo phân công","Phiếu và kết quả thực tập được quản lý theo học phần của sinh viên.",root+"/Evaluations");
        }
        if(role!=AppRoles.Student){
            var waiting=await reports.CountAsync(r=>r.Status=="Submitted")+await submissions.CountAsync(s=>s.Status=="Submitted")+await diaries.CountAsync(d=>!d.IsConfirmedByEnterprise&&!d.EnterpriseRevisionRequired&&!d.LecturerRevisionRequired);
            var revision=await reports.CountAsync(r=>r.Status=="RevisionRequired")+await submissions.CountAsync(s=>s.Status=="NeedsRevision")+await diaries.CountAsync(d=>d.EnterpriseRevisionRequired||d.LecturerRevisionRequired);
            Metric("Nội dung chờ phản hồi",waiting,root+"/Progress?Status=Waiting","Nhật ký và bản báo cáo hiện hành, đợt mở","comments-o");
            Metric("Nội dung cần chỉnh sửa",revision,root+"/Progress?Status=NeedsRevision","Nhật ký và bản báo cáo hiện hành","pencil-square-o");
            Task(role==AppRoles.Employer?"Nhật ký và phản hồi":"Tiến độ và thẩm định",$"{waiting} nội dung chờ phản hồi; {revision} nội dung cần chỉnh sửa. "+(role==AppRoles.Employer?"Mở đúng sinh viên đã tiếp nhận để nhận xét và xác nhận nhật ký.":"Mở hồ sơ để đối chiếu điều kiện thẩm định."),root+"/Progress","Xem tiến độ");
        }
        if(db.Stage3Enabled&&role==AppRoles.Student){
            var mine=await enrollments.OrderByDescending(e=>e.EnrollmentId).Take(6).Select(e=>new{e.EnrollmentId,e.InternshipRoundId,e.ThesisRoundId,Round=e.InternshipRoundId!=null?e.Scope.InternshipRound!.RoundName:e.Scope.ThesisRound!.RoundName,Supervisor=e.SupervisorLecturer==null?null:e.SupervisorLecturer.LecturerNavigation.FullName,Status=e.InternshipRoundId!=null?e.Scope.InternshipRound!.Status:e.Scope.ThesisRound!.Status}).ToArrayAsync();
            var myPlacements=await placements.OrderByDescending(p=>p.PlacementId).Take(12).Select(p=>new{p.PlacementId,p.InternshipRoundId,p.Status,p.PlacementSource,p.EmployerDecision,p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd,Company=p.Company==null?p.ExternalCompanyName:p.Company.CompanyName,Position=p.AllocationPosition!=null?p.AllocationPosition.Title:p.Application!=null?p.Application.Position.Title:null}).ToArrayAsync();
            var myGroups=await groups.OrderByDescending(g=>g.GroupId).Take(6).Select(g=>new{g.GroupId,g.ThesisRoundId,g.Status,Topic=g.ThesisRegistrations.Where(r=>r.Status=="Approved").Select(r=>r.ThesisTopic.Title).FirstOrDefault()}).ToArrayAsync();
            var thesisRounds=mine.Where(e=>e.ThesisRoundId!=null).Select(e=>e.ThesisRoundId!.Value).ToArray();
            var upcoming=await db.ThesisMilestones.AsNoTracking().Where(m=>thesisRounds.Contains(m.ThesisRoundId)&&m.DueDate>=now).GroupBy(m=>m.ThesisRoundId).Select(g=>new{Round=g.Key,Due=g.Min(m=>m.DueDate)}).ToArrayAsync();
            foreach(var entry in mine){
                var p=myPlacements.FirstOrDefault(p=>p.InternshipRoundId==entry.InternshipRoundId);var g=myGroups.FirstOrDefault(g=>g.ThesisRoundId==entry.ThesisRoundId);
                var module=entry.InternshipRoundId!=null?"Internship":"Thesis";var acceptedPlace=p!=null&&InternshipCalendar.Accepted(p.Status,p.PlacementSource,p.EmployerDecision);
                var next=entry.Supervisor==null?"Chờ nhà trường xác nhận phân công giảng viên hướng dẫn.":module=="Internship"?!acceptedPlace?"Theo dõi nguyện vọng, bố trí và kết quả tiếp nhận.":today<p!.InternshipStart?"Chưa bắt đầu thực tập; xem lịch và chuẩn bị kế hoạch.":today>p!.InternshipEnd?"Xem báo cáo, phản hồi và kết quả theo quy trình của đợt.":"Mở timeline để ghi nhật ký và theo dõi báo cáo.":g?.Topic==null?"Trao đổi đề tài với GVHD; chờ xét duyệt và chốt chính thức.":"Theo dõi các mốc báo cáo chung, phản hồi và lịch bảo vệ.";
                var url=module=="Internship"&&acceptedPlace?$"/Student/Progress/Internship/{p!.PlacementId}":module=="Thesis"&&g?.Topic!=null?$"/Student/Progress/Thesis/{g.GroupId}":module=="Internship"?"/Student/Allocations":"/Student/ThesisAgreement";
                courses.Add(new(module,entry.Round,StatusLabel(entry.Status),entry.Supervisor,p?.Company,p?.Position,g?.Topic,next,url){Schedule=module=="Internship"&&p!=null?$"Thực tập: {p.InternshipStart:dd/MM/yyyy} – {p.InternshipEnd:dd/MM/yyyy}":upcoming.FirstOrDefault(m=>m.Round==entry.ThesisRoundId) is {} milestone?$"Hạn mốc sắp tới: {InternshipSupport.Local(milestone.Due):dd/MM/yyyy HH:mm} (UTC+7)":null});
            }
        }
        if(db.Stage3Enabled&&role is AppRoles.Admin or AppRoles.Lecturer&&supervision.WorkflowEnabled){
            try{var pending=role==AppRoles.Admin?(await supervision.PlansAsync(userId)).Count(p=>p.Status=="Sent"):(await supervision.PendingWorkflowCountAsync(userId));
                if(pending.HasValue)Metric("Phương án chờ phản hồi",pending.Value,role==AppRoles.Admin?"/Admin/Supervision/Plans":"/Lecturer/Supervision/Plans",role==AppRoles.Admin?"Phương án đã gửi, chưa chốt":"Chỉ phương án đang cần bạn phản hồi","comments-o");else messages.Add("Chưa đọc được phương án; mở danh sách để kiểm tra trạng thái.");}
            catch(Exception e)when(e is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or JsonException){messages.Add("Chưa đọc được phương án phân công. Các số liệu SQL khác vẫn được hiển thị.");}
        }
        if(db.Stage3Enabled&&role==AppRoles.Admin){
            try{var summary=await preferences.DashboardSummaryAsync(userId);if(summary.HasValue)Metric("Đã đăng ký nguyện vọng",summary.Value.Registered,$"/Admin/InternshipPreferences?roundId={summary.Value.Round}","Đợt mở mới nhất: "+summary.Value.Name,"list-ol");else messages.Add("Nhà trường chưa mở tiếp nhận nguyện vọng hoặc chưa có đợt phù hợp.");}
            catch(Exception e)when(e is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or JsonException){messages.Add("Chưa đọc được số đăng ký nguyện vọng; không thay số thiếu bằng0.");}
        }
        var notices=await db.Notifications.AsNoTracking().Where(n=>n.RecipientUserId==userId).OrderByDescending(n=>n.NotificationId).Take(4).Select(n=>new{n.Title,n.CreatedAt,n.TargetUrl}).ToArrayAsync();
        var recent=new List<DashboardEntry>();
        if(role==AppRoles.Admin){var rows=await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Take(4).Select(r=>new{r.InternshipRoundId,r.RoundName,r.Status,r.InternshipStart,r.InternshipEnd}).ToArrayAsync();recent.AddRange(rows.Select(r=>new DashboardEntry(r.RoundName,$"{r.InternshipStart:dd/MM/yyyy} – {r.InternshipEnd:dd/MM/yyyy}",StatusLabel(r.Status)){Url=$"/Admin/Progress?Module=Internship&RoundId={r.InternshipRoundId}"}));}
        var noticeRows=notices.Select(n=>new DashboardNotice(n.Title,n.CreatedAt,NotificationService.SafeUrl(n.TargetUrl,[role])??"/Notifications")).ToArray();
        return new(role,role==AppRoles.Admin?"Điều phối đào tạo và theo dõi các công việc cần xử lý.":role==AppRoles.Student?"Theo dõi học phần, phân công và bước tiếp theo của bạn.":role==AppRoles.Lecturer?"Hướng dẫn, phản hồi và đánh giá trong phạm vi được phân công.":"Quản lý tuyển dụng, tiếp nhận và quá trình thực tập tại đơn vị.",metrics,"Các đợt thực tập gần đây",recent){Courses=courses,Tasks=tasks,Notices=noticeRows,Messages=messages,Scope=role==AppRoles.Admin?"Hồ sơ toàn hệ thống. Đăng ký học phần được đếm riêng theo học phần/đợt; các nội dung chờ chỉ lấy bản hiện hành trong đợt mở.":"Chỉ dữ liệu thuộc tài khoản đang đăng nhập. Hồ sơ/nhóm, đăng ký và báo cáo là các đơn vị thống kê riêng."};
    }
}

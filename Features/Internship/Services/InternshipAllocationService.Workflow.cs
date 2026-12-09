using System.Data;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class InternshipAllocationService
{
    public async Task<int> ConfirmAsync(Guid token,int actor)
    {
        var requested=await PreviewAsync(token,actor);if(requested.Mode=="Preferences")return await ConfirmPreferencesAsync(requested,actor);
        await Admin(actor);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try{
            await InternshipCapacity.LockAsync(db);var p=await PreviewAsync(token,actor);
            Require(!p.Demo,"Phương án trình diễn chưa xác nhận học vụ; chỉ xem trước/xuất, không tạo placement chính thức.",409);
            var s=await Read(p.RoundId);Require(s.Version==p.Fingerprint,"Dữ liệu học vụ, GVHD, chỉ tiêu hoặc phân bổ đã đổi. Xem trước lại.",409);
            var valid=p.Rows.Where(r=>r.Error==null).ToArray();Require(valid.Length>0,"Chưa có dòng đủ điều kiện.");
            var placements=new List<InternshipPlacement>();
            foreach(var row in valid){
                var student=s.Students.Single(x=>x.StudentId==row.StudentId);var a=Assess(s,student,false);
                Require(a.Error==null&&a.Supervisor==row.SupervisorId&&a.Enrollment==row.EnrollmentId,"Điều kiện/GVHD đã thay đổi.",409);
                var position=s.Positions.Single(x=>x.Id==row.PositionId);
                var placement=new InternshipPlacement{InternshipRoundId=p.RoundId,StudentId=row.StudentId,CompanyId=position.CompanyId,PositionId=position.Id,
                    CourseEnrollmentId=a.Enrollment,SupervisorLecturerId=a.Supervisor,PlacementSource="School",AllocatedByUserId=actor,AllocatedAt=Now,
                    AllocationReason=p.Reason,EmployerDecision="Pending",Status="PendingApproval"};
                placements.Add(placement);db.InternshipPlacements.Add(placement);
            }
            await db.SaveChangesAsync();
            foreach(var placement in placements){
                Log(db,actor,"GV04.Allocated","InternshipPlacement",placement.PlacementId,JsonSerializer.Serialize(new{p.Reason,p.Reference,Source="School",p.RoundId,placement.PositionId,placement.CompanyId,Preview=token}));
                NotificationWriter.Add(db,Now,[placement.StudentId],"Nhà trường giới thiệu vị trí thực tập","Bạn đã được phân bổ vị trí thực tập, đang chờ doanh nghiệp xác nhận.","/Student/Allocations");
                NotificationWriter.Add(db,Now,await InternshipCapacity.OwnersAsync(db,placement.CompanyId!.Value),"Sinh viên được nhà trường giới thiệu","Có sinh viên được nhà trường phân bổ, vui lòng xác nhận tiếp nhận hoặc từ chối có lý do.","/Employer/Allocations");
                if(placement.SupervisorLecturerId is int lecturer)NotificationWriter.Add(db,Now,[lecturer],"Sinh viên được phân bổ thực tập","Sinh viên trong phạm vi hướng dẫn đã được giới thiệu vị trí thực tập.","/Lecturer/Allocations");
            }
            await db.SaveChangesAsync();await tx.CommitAsync();previews.Remove(token);return p.RoundId;
        }catch{db.ChangeTracker.Clear();throw;}
    }
    public async Task<int> DecideAsync(int id,AllocationDecisionForm form,int actor,string role)
    {
        Require(db.Stage3Enabled,"GV-04 chưa bật.",409);InternshipSupport.Validate(form);
        Require(role is AppRoles.Admin or AppRoles.Employer,"Không có quyền xử lý phân bổ.",403);
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try{
            await InternshipCapacity.LockAsync(db);await InternshipSupport.AuthorizeAsync(db,new(actor,role),role);
            var q=db.InternshipPlacements.Include(p=>p.Company).Include(p=>p.InternshipRound).Where(p=>p.PlacementId==id&&(role==AppRoles.Admin||p.PlacementSource=="School"));
            if(role==AppRoles.Employer)q=q.Where(p=>p.Company!.CompanyNavigation.UserId==actor);
            var placement=await q.SingleOrDefaultAsync();Require(placement!=null,"Không tìm thấy phân bổ trong phạm vi được phép.",404);
            InternshipSupport.Current(InternshipSupport.Version(placement!),form.Version);var p=placement!;
            if(role==AppRoles.Admin){
                Require(form.Decision=="Cancelled","Admin chỉ hủy phân bổ hợp lệ, không xác nhận thay doanh nghiệp.",403);
                Require(p.Status is "PendingApproval" or "Active","Phân bổ đã kết thúc hoặc bị hủy.",409);
                Require(!string.IsNullOrWhiteSpace(form.Reason)&&form.Reason.Trim().Length>=3,"Cần lý do hủy phân bổ.");
                Require(p.FinalScore==null&&!await db.Evaluations.AnyAsync(e=>e.InternshipPlacementId==id)&&!await db.InternshipDiaries.AnyAsync(d=>d.PlacementId==id)&&!await db.InternshipReports.AnyAsync(r=>r.PlacementId==id),"Đã có thực hiện/đánh giá; không hủy để phân bổ lại.",409);
                p.Status="Dropped";p.EmployerDecision="Cancelled";
            }else{
                Require(form.Decision is "Accepted" or "Rejected" or "UpdateSupervisor","Quyết định không hợp lệ.");
                if(form.Decision=="UpdateSupervisor")Require(p.Status=="Active"&&p.EmployerDecision=="Accepted","Chỉ cập nhật người hướng dẫn khi đã tiếp nhận và còn hoạt động.",409);
                else{
                    Require(p.Status=="PendingApproval"&&p.EmployerDecision=="Pending","Phân bổ đã được xử lý.",409);
                    if(form.Decision=="Accepted"){
                        var s=await Read(p.InternshipRoundId);var person=s.Students.Single(x=>x.StudentId==p.StudentId);
                        // This placement owns the reserved seat; it must not reject itself.
                        s=s with{Placements=s.Placements.Where(x=>x.PlacementId!=p.PlacementId).ToArray()};
                        var assessment=Assess(s,person,false);Require(assessment.Error==null&&assessment.Supervisor==p.SupervisorLecturerId,"Học vụ/GVHD đã thay đổi; liên hệ Admin đối chiếu trước tiếp nhận.",409);
                        var position=s.Positions.SingleOrDefault(x=>x.Id==p.PositionId);
                        Require(position!=null&&position.CanConfirm&&position.Taken<=position.Quota,"Đối tác/vị trí hoặc chỉ tiêu không còn hợp lệ.",409);
                        p.Status="Active";p.EmployerDecision="Accepted";
                    }else{
                        Require(!string.IsNullOrWhiteSpace(form.Reason)&&form.Reason.Trim().Length>=3,"Cần lý do từ chối.");p.Status="Dropped";p.EmployerDecision="Rejected";
                    }
                }
                p.EnterpriseSupervisorName=Clean(form.SupervisorName);p.EnterpriseSupervisorEmail=Clean(form.SupervisorEmail);p.EnterpriseSupervisorPhone=Clean(form.SupervisorPhone);
            }
            if(form.Decision!="UpdateSupervisor"){p.EmployerDecisionByUserId=actor;p.EmployerDecisionAt=Now;p.EmployerDecisionReason=Clean(form.Reason);}
            Log(db,actor,"GV04."+form.Decision,"InternshipPlacement",id,JsonSerializer.Serialize(new{Decision=form.Decision,Reason=Clean(form.Reason)}));
            NotificationWriter.Add(db,Now,[p.StudentId],"Cập nhật phân bổ thực tập",form.Decision=="Accepted"?"Doanh nghiệp đã tiếp nhận. Bạn có thể thực hiện nhật ký và báo cáo đúng lịch.":form.Decision=="Rejected"?"Doanh nghiệp từ chối tiếp nhận. Xem lý do và chờ nhà trường phân bổ lại.":form.Decision=="Cancelled"?"Phân bổ đã được Admin hủy có lý do. Nhà trường sẽ đối chiếu phương án tiếp theo.":"Doanh nghiệp đã cập nhật người hướng dẫn tại đơn vị.","/Student/Allocations");
            var admins=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(x=>x.Role.RoleCode==AppRoles.Admin)).Select(u=>u.UserId).ToArrayAsync();
            NotificationWriter.Add(db,Now,admins,"Cập nhật tiếp nhận thực tập","Doanh nghiệp/nhà trường đã cập nhật trạng thái phân bổ. Xem lịch sử để đối chiếu.","/Admin/InternshipAllocation?roundId="+p.InternshipRoundId);
            if(p.SupervisorLecturerId is int supervisor)NotificationWriter.Add(db,Now,[supervisor],"Cập nhật nơi thực tập","Phân bổ của sinh viên được hướng dẫn có cập nhật.","/Lecturer/Allocations");
            if(role==AppRoles.Admin&&p.CompanyId.HasValue)NotificationWriter.Add(db,Now,await InternshipCapacity.OwnersAsync(db,p.CompanyId.Value),"Phân bổ thực tập được hủy","Nhà trường đã hủy phân bổ có lý do; chỉ tiêu tương ứng được giải phóng.","/Employer/Allocations");
            await db.SaveChangesAsync();await tx.CommitAsync();return p.InternshipRoundId;
        }catch{db.ChangeTracker.Clear();throw;}
    }
    public async Task<AllocationInbox> InboxAsync(int actor,string role,string? search,string? status,int page)
    {
        Require(db.Stage3Enabled,"GV-04 chưa bật.",409);await InternshipSupport.AuthorizeAsync(db,new(actor,role),AppRoles.Student,AppRoles.Lecturer,AppRoles.Employer);
        search=InternshipSupport.Search(search);var q=db.InternshipPlacements.AsNoTracking();
        q=role switch{AppRoles.Student=>q.Where(p=>p.StudentId==actor),AppRoles.Lecturer=>q.Where(p=>p.SupervisorLecturerId==actor),_=>q.Where(p=>p.Company!.CompanyNavigation.UserId==actor)};
        if(search!=null)q=q.Where(p=>p.Student.StudentCode.Contains(search)||p.Student.StudentNavigation.FullName.Contains(search)||(p.Company!=null&&p.Company.CompanyName.Contains(search)));
        if(status=="Accepted")q=q.Where(p=>p.EmployerDecision=="Accepted"||(p.PlacementSource=="Application"&&(p.Status=="Active"||p.Status=="Completed")));
        else if(status is "Pending" or "Rejected" or "Cancelled")q=q.Where(p=>p.EmployerDecision==status);
        var all=await q.Include(p=>p.Student).ThenInclude(s=>s.StudentNavigation).Include(p=>p.Student).ThenInclude(s=>s.Class).Include(p=>p.Company).Include(p=>p.InternshipRound)
            .Include(p=>p.AllocationPosition).Include(p=>p.Application).ThenInclude(a=>a!.Position).Include(p=>p.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).OrderByDescending(p=>p.PlacementId).ToArrayAsync();
        var rows=all.Select(p=>new AllocationPlacementRow(p.PlacementId,p.StudentId,p.Student.StudentCode,p.Student.StudentNavigation.FullName,p.Student.Class.ClassName,p.Student.Gpa,p.Student.Skills,
            p.Company?.CompanyName??p.ExternalCompanyName??"Chưa có doanh nghiệp",p.AllocationPosition?.WorkLocation??p.Company?.Address??p.ExternalCompanyAddress,p.AllocationPosition?.Title??p.Application?.Position.Title??"Vị trí cũ",
            p.SupervisorLecturer?.LecturerNavigation.FullName,p.EnterpriseSupervisorName,p.EnterpriseSupervisorEmail,p.EnterpriseSupervisorPhone,p.Status,p.EmployerDecision,p.EmployerDecisionReason,p.PlacementSource??"Legacy",
            p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd,InternshipSupport.Version(p),p.AllocationReason,p.InternshipRoundId,p.InternshipRound.RoundName)).ToList();
        if(role==AppRoles.Lecturer&&string.IsNullOrEmpty(status)){
            var missing=await db.CourseEnrollments.AsNoTracking().Where(e=>e.SupervisorLecturerId==actor&&e.InternshipRoundId!=null&&e.RegistrationStatus=="Enrolled"&&!db.InternshipPlacements.Any(p=>p.StudentId==e.StudentId&&p.InternshipRoundId==e.InternshipRoundId&&p.Status!="Dropped"))
                .Include(e=>e.Student).ThenInclude(s=>s.StudentNavigation).Include(e=>e.Student).ThenInclude(s=>s.Class).ToArrayAsync();
            foreach(var e in missing.Where(e=>search==null||e.Student.StudentCode.Contains(search,StringComparison.OrdinalIgnoreCase)||e.Student.StudentNavigation.FullName.Contains(search,StringComparison.OrdinalIgnoreCase)))rows.Add(new(0,e.StudentId,e.Student.StudentCode,e.Student.StudentNavigation.FullName,e.Student.Class.ClassName,e.Student.Gpa,e.Student.Skills,"Chưa phân bổ",null,"Chưa có vị trí",null,null,null,null,"Unassigned",null,null,"OfficialSupervision",default,default,""));
        }
        AllocationStudentNotice? notice=null;
        if(role==AppRoles.Student&&PreferenceReadiness.Enabled){var round=await db.CourseEnrollments.Where(e=>e.StudentId==actor&&e.InternshipRoundId!=null).OrderByDescending(e=>e.InternshipRoundId).Select(e=>e.InternshipRoundId).FirstOrDefaultAsync();
            if(round is int id){var prefs=await preferenceService.EditorAsync(id,null,actor);var hasPlacement=await db.InternshipPlacements.AnyAsync(p=>p.StudentId==actor&&p.InternshipRoundId==id&&p.Status!="Dropped");var message=!prefs.Student.Academic.CanRegister?prefs.Student.Academic.Reason:prefs.Student.SupervisorId==null?"Chưa có GVHD chính thức; liên hệ nhà trường đối chiếu.":prefs.Saved==null?"Chưa có nguyện vọng đã lưu. Liên hệ nhà trường nếu đã hết hạn đăng ký.":hasPlacement?"Theo dõi kết quả và xác nhận tiếp nhận bên dưới. Nguyện vọng không thay đổi GVHD.":"Chưa có kết quả bố trí còn hiệu lực. Nguyện vọng được giữ nguyên để nhà trường đối chiếu; phương án nội bộ chưa phải kết quả chính thức.";notice=new(id,prefs.Student.Round,prefs.Student.Supervisor,prefs.Student.SupervisorEmail,prefs.Saved?.Choices.Length??0,message);}}
        page=InternshipSupport.Page(page,rows.Count);return new(rows.Skip((page-1)*20).Take(20).ToArray(),page,rows.Count,search,status,notice);
    }
    public async Task<IReadOnlyList<AuditLog>> HistoryAsync(int id,int actor){await Admin(actor);var key=id.ToString();return await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="InternshipPlacement"&&l.EntityId==key).OrderByDescending(l=>l.LogId).Take(100).ToArrayAsync();}
    private static void Cell(IXLCell cell,string? value){cell.Value=value??"";cell.Style.IncludeQuotePrefix=true;}
    public async Task<byte[]> ExportAsync(int round,int? company,int? classId,int? lecturer,int actor,string? search=null,string? filter=null)
    {
        var first=await ListAsync(round,search,filter,company,classId,lecturer,1,actor,true);var rows=first.Rows;
        using var wb=new XLWorkbook();var ws=wb.AddWorksheet("PhanBoThucTap");var headers=new[]{"Mã sinh viên","Họ tên","Lớp","GVHD","Doanh nghiệp","Vị trí","Trạng thái","Tiếp nhận","Học vụ","Lý do phân bổ","Lý do tiếp nhận / từ chối"};
        for(var i=0;i<headers.Length;i++)Cell(ws.Cell(1,i+1),headers[i]);
        for(var i=0;i<rows.Count;i++){var r=rows[i];var values=new[]{r.Code,r.Name,r.Class,r.Supervisor,r.Company,r.Position,r.Status,r.Decision,r.AcademicReason,r.AllocationReason,r.DecisionReason};for(var j=0;j<values.Length;j++)Cell(ws.Cell(i+2,j+1),values[j]);}
        ws.Columns().Width=26;ws.Row(1).Style.Font.Bold=true;ws.SheetView.FreezeRows(1);using var stream=new MemoryStream();wb.SaveAs(stream);return stream.ToArray();
    }
    public async Task<byte[]> ExportPreviewAsync(Guid token,int actor)
    {
        var p=await PreviewAsync(token,actor);using var wb=new XLWorkbook();var ws=wb.AddWorksheet(p.Demo?"DuKienTrinhDien":"XemTruocChinhThuc");
        var headers=new[]{"Mã sinh viên","Họ tên","Lớp","GVHD","Doanh nghiệp dự kiến","Vị trí","Kết quả","Nguồn","Trạng thái"};for(var i=0;i<headers.Length;i++)Cell(ws.Cell(1,i+1),headers[i]);
        for(var i=0;i<p.Rows.Count;i++){var r=p.Rows[i];var values=new[]{r.Code,r.Name,r.Class,r.Supervisor,r.Company,r.Position,r.Error??"Chờ Admin xác nhận",p.Reference,p.Demo?"Dự kiến trình diễn; chưa xác nhận học vụ":"Xem trước, chưa ghi placement"};for(var j=0;j<values.Length;j++)Cell(ws.Cell(i+2,j+1),values[j]);}
        ws.Columns().Width=28;ws.Row(1).Style.Font.Bold=true;using var stream=new MemoryStream();wb.SaveAs(stream);return stream.ToArray();
    }
}

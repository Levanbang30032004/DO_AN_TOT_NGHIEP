using System.Data;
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
    public const string PreferencePolicy="FIXLAB06-NV-GPA-CODE-v1";
    public PreferenceReadiness PreferenceReadiness{
        get{var ready=preferenceService.Readiness;return ready.Enabled&&bool.TryParse(configuration["Internship:PreferenceAllocation:Enabled"],out var enabled)&&enabled?ready:new(false,ready.Enabled?"Phân bổ theo nguyện vọng chưa được kích hoạt trên môi trường này.":ready.Message);}
    }
    private string? PreferenceWindow(InternshipRound round)=>!InternshipSupport.Working(round,Now)?"Đợt phải Open/InProgress và chưa quá ngày kết thúc thực tập.":Now<round.RegistrationEnd?"Chỉ phân bổ sau hạn đăng ký nguyện vọng. Hạn ứng tuyển vị trí không chặn phân bổ sau hạn.":null;
    private sealed record PreferenceSource(Snapshot Sql,AllocationPreview Data);
    private async Task<PreferenceSource> ReadPreferenceSource(int round,int actor)
    {
        var s=await Read(round,false);var histories=await preferenceService.ReadAllocationHistoriesLockedAsync(round,actor);
        var raw=await db.InternshipPositions.AsNoTracking().Where(p=>p.InternshipRoundId==round).Select(p=>new{p.PositionId,p.CompanyId,p.TargetMajorId,p.RowVersion,p.AllocationEnabled,p.ApprovalStatus,p.Company.PartnershipStatus,p.Company.VerificationStatus,
            OwnerActive=p.Company.CompanyNavigation!=null&&p.Company.CompanyNavigation.IsActive&&p.Company.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer)}).ToDictionaryAsync(p=>p.PositionId);
        var people=s.Students.ToDictionary(p=>p.StudentId);var rows=new List<AllocationChoice>();
        foreach(var e in s.Enrollments.OrderBy(e=>people[e.StudentId].StudentCode,StringComparer.Ordinal).ThenBy(e=>e.StudentId)){
            var student=people[e.StudentId];var official=s.Placements.FirstOrDefault(p=>p.StudentId==student.StudentId&&p.Status!="Dropped");var rejected=s.Placements.Any(p=>p.StudentId==student.StudentId&&p.EmployerDecision=="Rejected");var assessment=Assess(s,student,false);
            var history=histories.GetValueOrDefault(student.StudentId);var revision=history.Current;var wishes=new List<AllocationPreferenceChoice>();
            foreach(var choice in revision?.Choices??[]){string? problem=null;raw.TryGetValue(choice.PositionId,out var source);var position=s.Positions.FirstOrDefault(p=>p.Id==choice.PositionId);
                if(source==null)problem="Vị trí không thuộc đợt hoặc không còn tồn tại.";
                else if(source.VerificationStatus!="Approved"||source.PartnershipStatus!="Active"||!source.OwnerActive)problem="Doanh nghiệp chưa duyệt, không hoạt động hoặc không có Employer hợp lệ.";
                else if(!source.AllocationEnabled||source.ApprovalStatus!="Approved")problem="Vị trí không còn được duyệt hoặc không tham gia phân bổ.";
                else if(source.TargetMajorId!=null&&source.TargetMajorId!=student.Class.MajorId)problem="Vị trí không đúng ngành đào tạo.";
                else if(source.CompanyId!=choice.CompanyId||Convert.ToHexString(source.RowVersion)!=choice.PositionVersion)problem="Thông tin hoặc phiên bản vị trí đã thay đổi; cần đối chiếu nguyện vọng.";
                else if(position==null||!position.CanConfirm)problem="Vị trí/doanh nghiệp không đáp ứng điều kiện tiếp nhận.";
                // Deadline is for registration/applications. The separately
                // approved allocation window is evaluated at the round level.
                wishes.Add(new(choice.Priority,choice.PositionId,choice.CompanyId,choice.Company,choice.Title,problem));
            }
            var state=official!=null?"Existing":student.Gpa==null||student.Gpa is <2m or >4m?"MissingGpa":e.RegistrationStatus!="Enrolled"?"InvalidCourse":e.SupervisorLecturerId==null?"MissingSupervisor":assessment.Error!=null?"InvalidCourse":rejected?"Rejected":revision==null?"Unregistered":
                revision.EnrollmentId!=e.EnrollmentId||revision.RoundId!=round||revision.StudentId!=student.StudentId||revision.EligibilityVersion!=history.Eligibility?"InvalidPreferences":wishes.All(w=>w.Problem!=null)?"NoValidPreference":"Ready";
            var error=state switch{"Existing"=>"Đã có bố trí còn hiệu lực; giữ nguyên kết quả và chỉ tiêu đang sử dụng.","MissingGpa"=>"GPA thiếu hoặc ngoài khoảng hợp lệ 2.0–4.0.","MissingSupervisor"=>"Chưa có GVHD chính thức.","InvalidCourse"=>assessment.Error??"Đăng ký học phần không hợp lệ.","Rejected"=>"Doanh nghiệp đã từ chối; Admin cần đối chiếu và xử lý riêng theo quyền hiện có. Không tự xét phân bổ lại.","Unregistered"=>"Chưa đăng ký nguyện vọng.","InvalidPreferences"=>"Học phần/GVHD/GPA hoặc nguồn nguyện vọng đã đổi; cần đối chiếu lại.","NoValidPreference"=>"Không còn nguyện vọng hợp lệ trong phạm vi.",_=>"Đủ nguồn để xét theo nguyện vọng; chưa tạo phương án."};
            rows.Add(new(student.StudentId,student.StudentCode,student.StudentNavigation.FullName,student.Class.ClassName,assessment.Supervisor??e.SupervisorLecturerId,s.Lecturers.FirstOrDefault(l=>l.LecturerId==e.SupervisorLecturerId)?.LecturerNavigation.FullName,e.EnrollmentId,
                official?.PositionId,official?.Company?.CompanyName,official?.AllocationPosition?.Title,error,student.Gpa,null,revision?.Version,error,state,wishes));
        }
        var fingerprint=Version(new{Policy=PreferencePolicy,Sql=s.Version,Preferences=histories.OrderBy(p=>p.Key).Select(p=>new{Student=p.Key,p.Value.Hash,p.Value.Eligibility,Version=p.Value.Current?.Version})});
        var data=new AllocationPreview(Guid.Empty,actor,round,false,"Preferences","","",fingerprint,clock.GetUtcNow().AddMinutes(15),rows,s.Positions,
            new(PreferencePolicy,s.Round.RoundName,s.Enrollments.Count(e=>e.RegistrationStatus=="Enrolled"),s.Enrollments.Count(e=>e.RegistrationStatus=="Enrolled"&&histories.GetValueOrDefault(e.StudentId).Current!=null),rows.Count(r=>r.State=="Ready"),PreferenceWindow(s.Round)));
        return new(s,data);
    }
    // Rank rounds preserve the preference ordering. They are deterministic and
    // do not claim maximum-cardinality matching or global GPA optimality.
    public static AllocationChoice[] AllocatePreferences(IReadOnlyList<AllocationChoice> source,IReadOnlyList<AllocationPosition> positions,IReadOnlyDictionary<int,int?>? assignments=null)
    {
        var loads=positions.ToDictionary(p=>p.Id,p=>p.Taken);var byId=positions.ToDictionary(p=>p.Id);var results=source.ToDictionary(r=>r.StudentId,r=>r);
        var eligible=source.Where(r=>r.State=="Ready").ToArray();
        void Assign(AllocationChoice row,AllocationPreferenceChoice wish,bool adjusted){var position=byId[wish.PositionId];loads[position.Id]++;results[row.StudentId]=row with{PositionId=position.Id,Company=position.Company,Position=position.Title,Priority=wish.Priority,Error=null,State="Assigned",Explanation=$"{(adjusted?"Admin điều chỉnh trong nguyện vọng":"Xét theo lượt ưu tiên")}: đạt NV{wish.Priority}; nguyện vọng phiên bản {row.PreferenceVersion}. Tranh chỗ theo GPA, mã sinh viên, ID."};}
        if(assignments!=null){
            foreach(var row in source.OrderBy(r=>r.Code,StringComparer.Ordinal).ThenBy(r=>r.StudentId)){
                var target=assignments.GetValueOrDefault(row.StudentId);if(target==null){if(row.State=="Ready")results[row.StudentId]=row with{PositionId=null,Company=null,Position=null,State="Deferred",Error="Admin giữ lại để xử lý; chưa đề xuất vị trí.",Explanation="Điều chỉnh chỉ có hiệu lực trong phương án xem trước."};continue;}
                Require(row.State=="Ready","Không được điều chỉnh sinh viên chưa đủ điều kiện hoặc đã có bố trí.");var wish=row.Wishes?.SingleOrDefault(w=>w.PositionId==target&&w.Problem==null);Require(wish!=null&&byId.ContainsKey(target.Value),"Chỉ được chọn vị trí thuộc nguyện vọng còn hợp lệ của sinh viên.");Require(loads[target.Value]<byId[target.Value].Quota,"Phương án điều chỉnh vượt chỉ tiêu, gồm cả chỗ đang chờ tiếp nhận.",409);Assign(row,wish!,true);
            }
        }else{
            var ranks=eligible.SelectMany(r=>r.Wishes??[]).Select(w=>w.Priority).Distinct().Order();
            foreach(var rank in ranks)foreach(var group in eligible.Where(r=>results[r.StudentId].State!="Assigned").Select(r=>new{Row=r,Wish=r.Wishes!.SingleOrDefault(w=>w.Priority==rank&&w.Problem==null)}).Where(x=>x.Wish!=null).GroupBy(x=>x.Wish!.PositionId).OrderBy(g=>g.Key)){
                if(!byId.TryGetValue(group.Key,out var position))continue;
                foreach(var item in group.OrderByDescending(x=>x.Row.Gpa).ThenBy(x=>x.Row.Code,StringComparer.Ordinal).ThenBy(x=>x.Row.StudentId))if(loads[position.Id]<position.Quota)Assign(item.Row,item.Wish!,false);
            }
            foreach(var row in eligible.Where(r=>results[r.StudentId].State!="Assigned"))results[row.StudentId]=row with{PositionId=null,Company=null,Position=null,State="NoCapacity",Error="Đã xét hết nguyện vọng; các vị trí hợp lệ không còn chỉ tiêu sau các lượt ưu tiên.",Explanation="Không tự bố trí ngoài danh sách nguyện vọng. Admin cần đối chiếu với sinh viên và doanh nghiệp."};
        }
        return source.Select(r=>results[r.StudentId]).ToArray();
    }
    private void RequirePreferenceAllocation(){var ready=PreferenceReadiness;Require(ready.Enabled,ready.Message,409);}
    public async Task<Guid> PreferencePreviewAsync(AllocationForm form,int actor)
    {
        await Admin(actor);RequirePreferenceAllocation();InternshipSupport.Validate(form);Require(!form.Demo&&form.StudentIds.Length==0,"Phân bổ nguyện vọng xét toàn bộ học phần chính thức của đợt, không dùng hồ sơ trình diễn GVHD.");
        await using var roundLock=await preferenceStore.LockRoundAsync(form.RoundId);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await InternshipCapacity.LockAsync(db);var source=await ReadPreferenceSource(form.RoundId,actor);Require(source.Data.Preferences!.WindowError==null,source.Data.Preferences.WindowError??"Ngoài thời gian phân bổ.",409);
        var token=Guid.NewGuid();var data=source.Data with{Token=token,Reason=form.Reason.Trim(),Reference=form.Reference.Trim(),Rows=AllocatePreferences(source.Data.Rows,source.Data.Positions)};previews.Save(data);await tx.CommitAsync();return token;
    }
    private async Task<Guid> AdjustPreferencesAsync(AllocationPreview previous,IReadOnlyList<AllocationOverride> changes,int actor)
    {
        RequirePreferenceAllocation();await using var roundLock=await preferenceStore.LockRoundAsync(previous.RoundId);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await InternshipCapacity.LockAsync(db);var source=await ReadPreferenceSource(previous.RoundId,actor);Require(source.Data.Fingerprint==previous.Fingerprint,"Nguồn SQL hoặc phiên bản nguyện vọng đã thay đổi. Tạo lại phương án.",409);Require(source.Data.Preferences!.WindowError==null,"Ngoài thời gian phân bổ.",409);
        var selected=previous.Rows.Where(r=>r.State!="Existing").ToDictionary(r=>r.StudentId,r=>r.Error==null?r.PositionId:null);foreach(var change in changes){Require(selected.ContainsKey(change.StudentId),"Không điều chỉnh kết quả bố trí đã có.");selected[change.StudentId]=change.PositionId;}
        var next=previous with{Token=Guid.NewGuid(),Rows=AllocatePreferences(source.Data.Rows,source.Data.Positions,selected),Expires=clock.GetUtcNow().AddMinutes(15)};previews.Save(next);await tx.CommitAsync();return next.Token;
    }
    private async Task<int> ConfirmPreferencesAsync(AllocationPreview previous,int actor)
    {
        RequirePreferenceAllocation();await using var roundLock=await preferenceStore.LockRoundAsync(previous.RoundId);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try{
            await InternshipCapacity.LockAsync(db);await Admin(actor);var preview=await PreviewAsync(previous.Token,actor);var source=await ReadPreferenceSource(preview.RoundId,actor);Require(source.Data.Fingerprint==preview.Fingerprint,"Nguồn SQL, chỉ tiêu hoặc phiên bản nguyện vọng đã đổi. Chưa chốt; tạo lại phương án.",409);Require(source.Data.Preferences!.WindowError==null,"Ngoài thời gian phân bổ.",409);
            var chosen=preview.Rows.Where(r=>r.Error==null).ToArray();Require(chosen.Length>0,"Phương án chưa có sinh viên đủ điều kiện để chốt.");var selected=source.Data.Rows.Where(r=>r.State!="Existing").ToDictionary(r=>r.StudentId,r=>chosen.FirstOrDefault(c=>c.StudentId==r.StudentId)?.PositionId);var checkedRows=AllocatePreferences(source.Data.Rows,source.Data.Positions,selected).Where(r=>r.Error==null).ToArray();Require(checkedRows.Length==chosen.Length&&checkedRows.All(r=>chosen.Any(c=>c.StudentId==r.StudentId&&c.PositionId==r.PositionId&&c.SupervisorId==r.SupervisorId&&c.EnrollmentId==r.EnrollmentId&&c.PreferenceVersion==r.PreferenceVersion)),"Phương án không còn nhất quán với nguồn chính thức.",409);
            var placements=new List<InternshipPlacement>();
            foreach(var row in checkedRows){var position=source.Data.Positions.Single(p=>p.Id==row.PositionId);var reason=$"Phân bổ theo NV{row.Priority}, bản đăng ký {row.PreferenceVersion}. {preview.Reason}";Require(reason.Length<=500,"Lý do quá dài khi kèm giải thích nguyện vọng; rút gọn lý do và tạo lại phương án.");var placement=new InternshipPlacement{StudentId=row.StudentId,InternshipRoundId=preview.RoundId,CourseEnrollmentId=row.EnrollmentId,SupervisorLecturerId=row.SupervisorId,CompanyId=position.CompanyId,PositionId=position.Id,PlacementSource="School",AllocatedByUserId=actor,AllocatedAt=Now,AllocationReason=reason,Status="PendingApproval",EmployerDecision="Pending"};db.InternshipPlacements.Add(placement);placements.Add(placement);}
            await db.SaveChangesAsync();foreach(var placement in placements){Log(db,actor,"GV04.Allocated","InternshipPlacement",placement.PlacementId,"Nhà trường phân bổ theo nguyện vọng; "+preview.Reference);NotificationWriter.Add(db,Now,[placement.StudentId],"Kết quả phân bổ theo nguyện vọng","Nhà trường đã giới thiệu vị trí thực tập, đang chờ doanh nghiệp xác nhận tiếp nhận.","/Student/Allocations");NotificationWriter.Add(db,Now,await InternshipCapacity.OwnersAsync(db,placement.CompanyId!.Value),"Sinh viên được nhà trường giới thiệu","Có sinh viên chờ xác nhận tiếp nhận; xem vị trí và phản hồi theo phạm vi doanh nghiệp.","/Employer/Allocations");if(placement.SupervisorLecturerId is int lecturer)NotificationWriter.Add(db,Now,[lecturer],"Sinh viên được phân bổ thực tập","Sinh viên được hướng dẫn đã có vị trí chờ doanh nghiệp tiếp nhận.","/Lecturer/Allocations");}
            await db.SaveChangesAsync();await tx.CommitAsync();previews.Remove(preview.Token);return preview.RoundId;
        }catch{db.ChangeTracker.Clear();throw;}
    }
    private static AllocationChoice[] FilterPreferenceRows(AllocationPreview data,string? search,string? filter,int? company,int? priority)=>data.Rows.Where(r=>
        (string.IsNullOrWhiteSpace(search)||new[]{r.Code,r.Name,r.Class,r.Supervisor}.Any(t=>t?.Contains(search.Trim(),StringComparison.OrdinalIgnoreCase)==true))&&
        (string.IsNullOrWhiteSpace(filter)||filter=="Unassigned"&&r.Error!=null&&r.State!="Existing"||filter=="Assigned"&&r.Error==null||filter==r.State)&&
        (company==null||(r.PositionId!=null?data.Positions.Any(p=>p.Id==r.PositionId&&p.CompanyId==company):r.Wishes?.Any(w=>w.CompanyId==company)==true))&&(priority==null||r.Priority==priority)).ToArray();
    public async Task<AllocationPreferenceOverview> PreferenceOverviewAsync(int round,int actor,string? search=null,string? filter=null,int? company=null,int? priority=null,int page=1)
    {
        await Admin(actor);var rounds=await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Select(r=>new InternshipChoice(r.InternshipRoundId,r.RoundName)).ToArrayAsync();AllocationPreview? data=null;
        if(round>0&&PreferenceReadiness.Enabled){await using var roundLock=await preferenceStore.LockRoundAsync(round);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await InternshipCapacity.LockAsync(db);data=(await ReadPreferenceSource(round,actor)).Data;await tx.CommitAsync();}
        var filtered=data==null?[]:FilterPreferenceRows(data,search,filter,company,priority);page=InternshipSupport.Page(page,filtered.Length);return new(round,rounds,PreferenceReadiness,data,search,filter,company,priority,page,filtered.Length,filtered.Skip((page-1)*20).Take(20).ToArray());
    }
    public async Task<AllocationReviewPage> PreferenceReviewAsync(Guid token,int actor,string? search,string? filter,int? company,int? priority,int page)
    {
        var data=await PreviewAsync(token,actor);Require(data.Mode=="Preferences","Phương án không thuộc luồng nguyện vọng.",404);var rows=FilterPreferenceRows(data,search,filter,company,priority);page=InternshipSupport.Page(page,rows.Length);return new(data,search,filter,company,priority,page,rows.Length,rows.Skip((page-1)*20).Take(20).ToArray());
    }
    public async Task<byte[]> ExportPreferencePreviewAsync(Guid token,int actor,string? search,string? filter,int? company,int? priority)
    {
        var data=await PreviewAsync(token,actor);Require(data.Mode=="Preferences","Phương án không thuộc luồng nguyện vọng.",404);var rows=FilterPreferenceRows(data,search,filter,company,priority);using var wb=new XLWorkbook();var sheet=wb.AddWorksheet("PhuongAnDaLoc");var hs=new[]{"MaSinhVien","HoTen","GPA","GVHD","NguyenVongDat","DoanhNghiep","ViTri","PhienBanNguyenVong","LyDo","TrangThai"};for(var c=0;c<hs.Length;c++)Cell(sheet.Cell(1,c+1),hs[c]);for(var i=0;i<rows.Length;i++){var r=rows[i];var values=new[]{r.Code,r.Name,r.Gpa?.ToString(),r.Supervisor,r.Priority?.ToString(),r.Company,r.Position,r.PreferenceVersion?.ToString(),r.Error??r.Explanation,r.State=="Existing"?"DA CO BO TRI - GIU NGUYEN":"XEM TRUOC - CHUA CHOT"};for(var c=0;c<values.Length;c++)Cell(sheet.Cell(i+2,c+1),values[c]);}sheet.Columns().Width=28;
        var stats=wb.AddWorksheet("ThongKeToanPhuongAn");stats.Cell(1,1).Value="ThuTu";stats.Cell(1,2).Value="SoSinhVien";var n=2;foreach(var g in data.Rows.Where(r=>r.Error==null).GroupBy(r=>r.Priority).OrderBy(g=>g.Key)){stats.Cell(n,1).Value=g.Key;stats.Cell(n++,2).Value=g.Count();}
        var capacity=wb.AddWorksheet("ChiTieuToanPhuongAn");var cs=new[]{"DoanhNghiep","ViTri","ChiTieu","DangSuDung","DuKienThem","ConSauDuKien"};for(var c=0;c<cs.Length;c++)Cell(capacity.Cell(1,c+1),cs[c]);n=2;foreach(var p in data.Positions){var count=data.Rows.Count(r=>r.Error==null&&r.PositionId==p.Id);Cell(capacity.Cell(n,1),p.Company);Cell(capacity.Cell(n,2),p.Title);capacity.Cell(n,3).Value=p.Quota;capacity.Cell(n,4).Value=p.Taken;capacity.Cell(n,5).Value=count;capacity.Cell(n++,6).Value=p.Remaining-count;}capacity.Columns().Width=26;
        var scope=wb.AddWorksheet("PhamVi");scope.Cell(1,1).Value=$"{data.Preferences?.Round}; {data.Preferences?.Policy}. PhuongAnDaLoc: {rows.Length} kết quả trước phân trang. Hai sheet thống kê toàn phương án không chịu bộ lọc. Đây là preview chưa chốt, chưa có xác nhận doanh nghiệp.";scope.Column(1).Width=120;using var stream=new MemoryStream();wb.SaveAs(stream);return stream.ToArray();
    }
}

using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed class InternshipPartnerService(DoAnDbContext db,TimeProvider clock,IPasswordHasher<User> hasher,StudentHandoverStore handovers)
{
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private async Task Admin(int actor){InternshipSupport.Require(db.Stage3Enabled,"GV-04 chưa được bật trên môi trường này.",409);await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);}
    private static string Stamp(Company c)=>Version(new{c.CompanyId,c.EmployerUserId,c.CompanyName,c.TaxCode,c.Industry,c.Address,c.Website,c.ContactPerson,c.ContactEmail,c.ContactPhone,c.Description,c.PartnershipStatus,c.VerificationStatus});
    public async Task<PartnerPage> ListAsync(string? search,string? status,int page,int actor)
    {
        await Admin(actor);search=InternshipSupport.Search(search);InternshipSupport.Require(status is null or "" or "None" or "Active" or "Suspended","Trạng thái hợp tác không hợp lệ.");
        var q=db.Companies.AsNoTracking();if(search!=null)q=q.Where(c=>c.CompanyName.Contains(search)||(c.Industry!=null&&c.Industry.Contains(search))||(c.TaxCode!=null&&c.TaxCode.Contains(search)));
        if(!string.IsNullOrEmpty(status))q=q.Where(c=>c.PartnershipStatus==status);
        var total=await q.CountAsync();page=InternshipSupport.Page(page,total);
        var selected=await q.OrderBy(c=>c.CompanyName).ThenBy(c=>c.CompanyId).Skip((page-1)*20).Take(20).ToArrayAsync();
        var ids=selected.Select(c=>c.CompanyId).ToArray();
        var usage=await InternshipCapacity.Seats(db).Where(s=>s.CompanyId!=null&&ids.Contains(s.CompanyId.Value)).ToArrayAsync();
        return new(selected.Select(c=>new PartnerRow(c.CompanyId,c.CompanyName,c.Industry,c.Address,c.ContactPerson,c.ContactEmail,c.ContactPhone,c.PartnershipStatus,c.EmployerUserId,Stamp(c),usage.Count(s=>s.CompanyId==c.CompanyId&&s.Status=="PendingApproval"),usage.Count(s=>s.CompanyId==c.CompanyId&&s.Status is "Active" or "Completed"))).ToArray(),search,status,page,total);
    }
    public async Task<PartnerDetails> DetailsAsync(int id,int actor)
    {
        await Admin(actor);var c=await db.Companies.AsNoTracking().SingleOrDefaultAsync(c=>c.CompanyId==id);InternshipSupport.Require(c!=null,"Không tìm thấy doanh nghiệp.",404);
        var form=new PartnerForm{Id=id,Version=Stamp(c!),Name=c!.CompanyName,TaxCode=c.TaxCode,Industry=c.Industry,Address=c.Address,Website=c.Website,Contact=c.ContactPerson,ContactEmail=c.ContactEmail,ContactPhone=c.ContactPhone,Status=c.PartnershipStatus,Description=c.Description};
        var positions=await PositionsAsync(null,id,false);
        var rounds=await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Select(r=>new InternshipChoice(r.InternshipRoundId,r.RoundName)).ToArrayAsync();
        var majors=await db.Majors.AsNoTracking().OrderBy(m=>m.MajorName).Select(m=>new InternshipChoice(m.MajorId,m.MajorName)).ToArrayAsync();
        var key=id.ToString();var placementIds=db.InternshipPlacements.Where(p=>p.CompanyId==id).Select(p=>p.PlacementId.ToString());
        var history=await db.AuditLogs.AsNoTracking().Where(a=>(a.EntityName=="Company"&&a.EntityId==key)||(a.EntityName=="InternshipPlacement"&&placementIds.Contains(a.EntityId!))).OrderByDescending(a=>a.LogId).Take(50).ToArrayAsync();
        return new(form,positions,rounds,majors,history);
    }
    public async Task<IReadOnlyList<AllocationPosition>> PositionsAsync(int? round,int? company,bool availableOnly)
    {
        var q=db.InternshipPositions.AsNoTracking();if(round.HasValue)q=q.Where(p=>p.InternshipRoundId==round);if(company.HasValue)q=q.Where(p=>p.CompanyId==company);
        if(availableOnly)q=q.Where(p=>p.AllocationEnabled&&p.ApprovalStatus=="Approved"&&p.Company.PartnershipStatus=="Active"&&p.Company.VerificationStatus=="Approved");
        var positions=await q.Include(p=>p.Company).ThenInclude(c=>c.CompanyNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(p=>p.InternshipRound).OrderBy(p=>p.PositionId).ToArrayAsync();
        var ids=positions.Select(p=>p.PositionId).ToArray();var seats=await InternshipCapacity.Seats(db).Where(s=>s.PositionId!=null&&ids.Contains(s.PositionId.Value)).ToArrayAsync();
        return positions.Select(p=>new AllocationPosition(p.PositionId,p.CompanyId,p.Company.CompanyName,p.Title,p.Company.Industry,p.Requirements,p.WorkLocation??p.Company.Address,p.Quota,
            seats.Count(s=>s.PositionId==p.PositionId&&s.Status=="PendingApproval"),seats.Count(s=>s.PositionId==p.PositionId&&s.Status is "Active" or "Completed"),seats.Count(s=>s.PositionId==p.PositionId),p.TargetMajorId,
            p.Company.CompanyNavigation is {IsActive:true} owner&&owner.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer),InternshipSupport.Version(p),p.InternshipRoundId,p.InternshipRound.RoundName,p.ApprovalStatus,p.AllocationEnabled,Convert.ToHexString(p.RowVersion))).ToArray();
    }
    public async Task<PartnerSaved> SaveAsync(int id,PartnerForm form,int actor)
    {
        await Admin(actor);InternshipSupport.Validate(form);InternshipSupport.Require(form.Status is "None" or "Active" or "Suspended","Trạng thái hợp tác không hợp lệ.");
        if(form.Website is string website)InternshipSupport.Require(Uri.TryCreate(website,UriKind.Absolute,out var uri)&&uri.Scheme is "https" or "http","Website phải dùng http hoặc https.");
        string? handover=null;
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try{
            await InternshipCapacity.LockAsync(db);await Admin(actor);
            var c=id==0?new Company{VerificationStatus="Approved",VerifiedByUserId=actor}:await db.Companies.SingleOrDefaultAsync(c=>c.CompanyId==id);
            InternshipSupport.Require(c!=null,"Không tìm thấy doanh nghiệp.",404);if(id!=0)InternshipSupport.Current(Stamp(c!),form.Version);
            var name=form.Name.Trim();var tax=Clean(form.TaxCode);
            InternshipSupport.Require(!await db.Companies.AnyAsync(x=>x.CompanyId!=id&&(x.CompanyName==name||(tax!=null&&x.TaxCode==tax))),"Doanh nghiệp đã tồn tại theo tên hoặc mã số thuế. Hãy chọn hồ sơ hiện có.",409);
            c!.CompanyName=name;c.TaxCode=tax;c.Industry=Clean(form.Industry);c.Address=Clean(form.Address);c.Website=Clean(form.Website);c.ContactPerson=Clean(form.Contact);c.ContactEmail=Clean(form.ContactEmail);c.ContactPhone=Clean(form.ContactPhone);c.Description=Clean(form.Description);c.PartnershipStatus=form.Status;
            if(form.Status=="Active")InternshipSupport.Require(c.VerificationStatus=="Approved","Doanh nghiệp đăng ký cần được duyệt qua chức năng duyệt hiện có trước khi hợp tác.",409);
            if(form.CreateAccount||form.ExistingEmployerUserId.HasValue){
                InternshipSupport.Require(c.EmployerUserId==null,"Doanh nghiệp đã có tài khoản. Giữ nguyên tài khoản và mật khẩu.",409);
                if(form.ExistingEmployerUserId is int existing){
                    InternshipSupport.Require(await db.Users.AnyAsync(u=>u.UserId==existing&&u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer)&&u.CompanyCompanyNavigation==null),"Chọn đúng tài khoản Employer hoạt động, chưa liên kết doanh nghiệp.");
                    c.EmployerUserId=existing;
                }else{
                    var email=Clean(form.LoginEmail);InternshipSupport.Require(email!=null&&!email.Any(ch=>ch>127||char.IsWhiteSpace(ch)),"Cần email đăng nhập hợp lệ do Admin cung cấp.");
                    InternshipSupport.Require(!await db.Users.AnyAsync(u=>u.Email==email),"Email đã có tài khoản; không tạo trùng hoặc reset. Hãy đối chiếu và liên kết tài khoản hiện có.",409);
                    var password=TemporaryStudentPassword.Generate();var role=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Employer);
                    var user=new User{FullName=Clean(form.Contact)??name[..Math.Min(100,name.Length)],Email=email!,PhoneNumber=Clean(form.ContactPhone),IsActive=true,CreatedAt=Now,UserRoles=[new(){RoleId=role.RoleId,AssignedAt=Now}]};
                    user.PasswordHash=hasher.HashPassword(user,password);db.Users.Add(user);c.CompanyNavigation=user;
                    using var wb=new XLWorkbook();var ws=wb.AddWorksheet("TaiKhoanEmployer");var values=new[]{new[]{"Doanh nghiệp","Email đăng nhập","Mật khẩu ban đầu","Đổi mật khẩu"},new[]{name,email!,password,"Tự nguyện"}};
                    for(var r=0;r<2;r++)for(var k=0;k<4;k++){ws.Cell(r+1,k+1).Value=values[r][k];ws.Cell(r+1,k+1).Style.IncludeQuotePrefix=true;}
                    ws.Columns().Width=30;using var stream=new MemoryStream();wb.SaveAs(stream);handover=handovers.Save(actor,stream.ToArray());
                }
            }
            if(id==0)db.Companies.Add(c);await db.SaveChangesAsync();
            Log(db,actor,id==0?"GV04.PartnerCreated":"GV04.PartnerUpdated","Company",c.CompanyId,"Quản lý đối tác; giữ tài khoản và lịch sử hiện có.");
            if(form.CreateAccount||form.ExistingEmployerUserId.HasValue)Log(db,actor,"GV04.EmployerLinked","Company",c.CompanyId,"Liên kết Employer; mật khẩu tài khoản cũ giữ nguyên.");
            await db.SaveChangesAsync();await tx.CommitAsync();return new(c.CompanyId,handover);
        }catch{handovers.Discard(actor,handover);db.ChangeTracker.Clear();throw;}
    }
    public async Task<PartnerPositionForm> PositionAsync(int company,int id,int actor)
    {
        await Admin(actor);InternshipSupport.Require(await db.Companies.AnyAsync(c=>c.CompanyId==company),"Không tìm thấy doanh nghiệp.",404);
        if(id==0)return new(){CompanyId=company};
        var p=await db.InternshipPositions.AsNoTracking().SingleOrDefaultAsync(p=>p.PositionId==id&&p.CompanyId==company);InternshipSupport.Require(p!=null,"Không tìm thấy vị trí.",404);
        return new(){Id=id,CompanyId=company,Version=InternshipSupport.Version(p!),Title=p!.Title,Description=p.Description,Requirements=p.Requirements,Location=p.WorkLocation,RoundId=p.InternshipRoundId,Quota=p.Quota,Deadline=InternshipSupport.Local(p.Deadline),TargetMajorId=p.TargetMajorId,AllocationEnabled=p.AllocationEnabled,ApprovalStatus=p.ApprovalStatus};
    }
    public Task<int> SavePositionAsync(int company,int id,PartnerPositionForm form,int actor)=>InternshipSupport.WriteAsync(db,new(actor,AppRoles.Admin),[AppRoles.Admin],async()=>{
        await Admin(actor);await InternshipCapacity.LockAsync(db);InternshipSupport.Validate(form);
        var c=await db.Companies.SingleOrDefaultAsync(c=>c.CompanyId==company);InternshipSupport.Require(c!=null&&c.VerificationStatus=="Approved"&&c.PartnershipStatus=="Active","Chọn doanh nghiệp đối tác đã duyệt, đang hợp tác.");
        var round=await db.InternshipRounds.SingleOrDefaultAsync(r=>r.InternshipRoundId==form.RoundId);InternshipSupport.Require(round!=null&&InternshipSupport.Working(round,Now),"Đợt thực tập chưa mở hoặc đã kết thúc.");
        if(form.TargetMajorId.HasValue)InternshipSupport.Require(await db.Majors.AnyAsync(m=>m.MajorId==form.TargetMajorId&&m.DepartmentId==round!.DepartmentId),"Ngành phải thuộc khoa của đợt.");
        var deadline=InternshipSupport.Utc(form.Deadline);InternshipSupport.Require(deadline>=round!.RegistrationStart&&deadline<=round.RegistrationEnd,"Hạn tuyển dụng phải thuộc lịch đăng ký của đợt.");
        InternshipSupport.Require(form.ApprovalStatus is "Approved" or "Closed","Trạng thái vị trí không hợp lệ.");
        var p=id==0?new InternshipPosition{CompanyId=company,CreatedAt=Now}:await db.InternshipPositions.SingleOrDefaultAsync(p=>p.PositionId==id&&p.CompanyId==company);
        InternshipSupport.Require(p!=null,"Không tìm thấy vị trí.",404);if(id!=0)InternshipSupport.Current(InternshipSupport.Version(p!),form.Version);
        if(id!=0){InternshipSupport.Require(p!.InternshipRoundId==form.RoundId||(!await db.InternshipApplications.AnyAsync(a=>a.PositionId==id)&&!await db.InternshipPlacements.AnyAsync(x=>x.PositionId==id)),"Vị trí đã có lịch sử không được chuyển đợt.",409);}
        InternshipSupport.Require(form.Quota>=await InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==id),"Chỉ tiêu thấp hơn số chỗ đang sử dụng hoặc giữ hợp lệ.",409);
        p!.InternshipRoundId=form.RoundId;p.Title=form.Title.Trim();p.Description=form.Description.Trim();p.Requirements=form.Requirements.Trim();p.WorkLocation=Clean(form.Location);p.Quota=form.Quota;p.Deadline=deadline;p.AllocationEnabled=form.AllocationEnabled;p.TargetMajorId=form.TargetMajorId;p.ApprovalStatus=form.ApprovalStatus;
        if(id==0)db.InternshipPositions.Add(p);await db.SaveChangesAsync();Log(db,actor,"GV04.PositionConfigured","InternshipPosition",p.PositionId,"Chỉ tiêu dùng chung hai kênh; tính cả chỗ đang chờ tiếp nhận.");return p.PositionId;
    });
}

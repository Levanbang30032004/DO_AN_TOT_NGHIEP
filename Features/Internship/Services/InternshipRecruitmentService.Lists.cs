using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class InternshipRecruitmentService
{
    private async Task<InternshipPage<InternshipPositionRow>> CatalogAsync(InternshipActor actor,string? search,int? roundId,int page,int? companyId,string? location,string? status,string? capacity)
    {
        await InternshipSupport.AuthorizeAsync(db,actor,AppRoles.Admin,AppRoles.Student,AppRoles.Employer);
        policy.Refresh();search=InternshipSupport.Search(search);location=InternshipSupport.Search(location);
        InternshipSupport.Require(string.IsNullOrEmpty(status)||status is "Pending" or "Approved" or "Rejected" or "Closed" or "Expired","Trạng thái tin không hợp lệ.");
        InternshipSupport.Require(string.IsNullOrEmpty(capacity)||capacity is "Available" or "Full","Bộ lọc chỉ tiêu không hợp lệ.");
        var scope=Positions(actor).AsNoTracking();var companies=(await scope.Select(p=>new{Id=p.CompanyId,Label=p.Company.CompanyName}).Distinct().OrderBy(c=>c.Label).ToArrayAsync()).Select(c=>new InternshipChoice(c.Id,c.Label)).ToArray();
        var rounds=(await scope.Select(p=>new{Id=p.InternshipRoundId,Label=p.InternshipRound.RoundName}).Distinct().OrderByDescending(r=>r.Id).ToArrayAsync()).Select(r=>new InternshipChoice(r.Id,r.Label)).ToArray();
        if(roundId.HasValue)scope=scope.Where(p=>p.InternshipRoundId==roundId);
        var seats=InternshipCapacity.Seats(db);var now=Now;
        var counts=await scope.GroupBy(_=>1).Select(g=>new{Total=g.Count(),Pending=g.Count(p=>p.ApprovalStatus=="Pending"),Approved=g.Count(p=>p.ApprovalStatus=="Approved"),Rejected=g.Count(p=>p.ApprovalStatus=="Rejected")}).SingleOrDefaultAsync();
        var accepting=await scope.CountAsync(p=>p.ApprovalStatus=="Approved"&&p.Deadline>=now&&p.InternshipRound.Status=="Open"&&p.InternshipRound.RegistrationStart<=now&&p.InternshipRound.RegistrationEnd>=now&&p.Company.VerificationStatus=="Approved"&&p.Company.CompanyNavigation.IsActive&&p.Company.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Employer)&&(!db.Stage3Enabled||p.Company.PartnershipStatus!="Suspended"));
        var applications=db.InternshipApplications.Where(a=>scope.Select(p=>p.PositionId).Contains(a.PositionId));if(actor.Role==AppRoles.Student)applications=applications.Where(a=>a.StudentId==actor.UserId);
        var stats=new RecruitmentStatistics(counts?.Total??0,counts?.Pending??0,counts?.Approved??0,counts?.Rejected??0,accepting,await applications.CountAsync(),await applications.CountAsync(a=>a.Status=="Confirmed"),await seats.CountAsync(s=>s.Status=="PendingApproval"&&s.PositionId!=null&&scope.Select(p=>p.PositionId).Contains(s.PositionId.Value)));
        var query=scope;
        if(search!=null)query=query.Where(p=>p.Title.Contains(search)||p.Company.CompanyName.Contains(search)||(p.WorkLocation!=null&&p.WorkLocation.Contains(search)));
        if(companyId.HasValue)query=query.Where(p=>p.CompanyId==companyId);
        if(location!=null)query=query.Where(p=>p.WorkLocation!=null&&p.WorkLocation.Contains(location));
        if(status=="Expired")query=query.Where(p=>p.Deadline<now);else if(!string.IsNullOrEmpty(status))query=query.Where(p=>p.ApprovalStatus==status);
        if(capacity=="Available")query=query.Where(p=>seats.Count(s=>s.PositionId==p.PositionId)<p.Quota);
        if(capacity=="Full")query=query.Where(p=>seats.Count(s=>s.PositionId==p.PositionId)>=p.Quota);
        var total=await query.CountAsync();page=InternshipSupport.Page(page,total);
        var data=await query.OrderByDescending(p=>p.PositionId).Skip((page-1)*20).Take(20).Select(p=>new{Position=p,Company=p.Company.CompanyName,Industry=p.Company.Industry,Round=p.InternshipRound.RoundName,Taken=seats.Count(s=>s.PositionId==p.PositionId),Waiting=seats.Count(s=>s.PositionId==p.PositionId&&s.Status=="PendingApproval"),Applications=p.InternshipApplications.Count,CanEdit=p.InternshipRound.Status=="Open"&&p.InternshipRound.RegistrationEnd>=now&&(!db.Stage3Enabled||p.Company.PartnershipStatus!="Suspended")}).ToArrayAsync();
        var rows=data.Select(x=>Row(x.Position,x.Company,x.Round,x.Taken) with{Industry=x.Industry,Requirements=x.Position.Requirements,Applications=x.Applications,Waiting=x.Waiting,CanEdit=x.CanEdit,EditBlockReason="Chỉ sửa trong thời gian đăng ký; giữ đợt khi đã có hồ sơ, không giảm chỉ tiêu dưới tải dùng chung."}).ToArray();
        var academic=new List<InternshipRoundEligibility>();
        if(actor.Role==AppRoles.Student){
            var student=await StudentAsync(actor.UserId);var sourceRounds=await db.InternshipRounds.AsNoTracking().Where(r=>r.Status=="Open"&&r.DepartmentId==student.Class.Major.DepartmentId&&(!roundId.HasValue||r.InternshipRoundId==roundId)).Select(r=>new{r.InternshipRoundId,r.RoundName,r.DepartmentId,r.RegistrationStart,r.RegistrationEnd}).ToArrayAsync();
            foreach(var round in sourceRounds)academic.Add(new(round.InternshipRoundId,round.RoundName,policy.ForRound(round.InternshipRoundId).Assess(student,round.DepartmentId)){RegistrationStart=round.RegistrationStart,RegistrationEnd=round.RegistrationEnd});
            var ids=rows.Select(r=>r.Id).ToArray();var applied=await db.InternshipApplications.Where(a=>a.StudentId==actor.UserId&&ids.Contains(a.PositionId)).Select(a=>new{a.PositionId,a.Status}).ToArrayAsync();
            var placed=await seats.Where(s=>s.StudentId==actor.UserId).Select(s=>s.RoundId).ToArrayAsync();
            rows=rows.Select(r=>{var a=academic.Single(a=>a.RoundId==r.RoundId).Academic;var application=applied.FirstOrDefault(a=>a.PositionId==r.Id);var reason=!a.CanRegister?a.Reason:placed.Contains(r.RoundId)?"Bạn đã có bố trí trong đợt, gồm cả chỗ nhà trường đang chờ tiếp nhận.":application!=null?"Đã gửi hồ sơ: "+InternshipText.Status(application.Status)+". Xem Hồ sơ ứng tuyển của tôi.":r.Taken>=r.Quota?"Vị trí đã đủ chỉ tiêu.":null;return r with{CanApply=reason==null,ApplicationBlockReason=reason,ApplicationStatus=application?.Status};}).ToArray();
        }
        return new(rows,total,page,search,roundId){CompanyId=companyId,Location=location,Filter=status,Capacity=capacity,Companies=companies,Rounds=rounds,Statistics=stats,PendingPositions=stats.Pending,AcademicRounds=academic};
    }

    private async Task<InternshipPage<InternshipApplicationRow>> CandidateListAsync(InternshipActor actor,string? search,int? roundId,int page,int? companyId,int? positionId,string? status)
    {
        await InternshipSupport.AuthorizeAsync(db,actor,AppRoles.Admin,AppRoles.Student,AppRoles.Employer);policy.Refresh();search=InternshipSupport.Search(search);
        InternshipSupport.Require(string.IsNullOrEmpty(status)||status is "Pending" or "Interview" or "Offered" or "Confirmed" or "Rejected" or "Withdrawn","Trạng thái hồ sơ không hợp lệ.");
        var scope=db.InternshipApplications.AsNoTracking();if(actor.Role==AppRoles.Student)scope=scope.Where(a=>a.StudentId==actor.UserId);if(actor.Role==AppRoles.Employer)scope=scope.Where(a=>a.Position.Company.CompanyNavigation.UserId==actor.UserId);
        var companies=(await scope.Select(a=>new{Id=a.Position.CompanyId,Label=a.Position.Company.CompanyName}).Distinct().OrderBy(c=>c.Label).ToArrayAsync()).Select(c=>new InternshipChoice(c.Id,c.Label)).ToArray();
        var rounds=(await scope.Select(a=>new{Id=a.Position.InternshipRoundId,Label=a.Position.InternshipRound.RoundName}).Distinct().OrderByDescending(r=>r.Id).ToArrayAsync()).Select(r=>new InternshipChoice(r.Id,r.Label)).ToArray();
        if(roundId.HasValue)scope=scope.Where(a=>a.Position.InternshipRoundId==roundId);
        var positions=(await scope.Select(a=>new{Id=a.PositionId,Label=a.Position.Title}).Distinct().OrderBy(p=>p.Label).ToArrayAsync()).Select(p=>new InternshipChoice(p.Id,p.Label)).ToArray();
        var query=scope;
        if(search!=null)query=query.Where(a=>a.Student.StudentCode.Contains(search)||a.Student.StudentNavigation.FullName.Contains(search)||a.Position.Title.Contains(search)||a.Position.Company.CompanyName.Contains(search));
        if(companyId.HasValue)query=query.Where(a=>a.Position.CompanyId==companyId);if(positionId.HasValue)query=query.Where(a=>a.PositionId==positionId);if(!string.IsNullOrEmpty(status))query=query.Where(a=>a.Status==status);
        var total=await query.CountAsync();page=InternshipSupport.Page(page,total);
        var data=await query.OrderByDescending(a=>a.ApplicationId).Skip((page-1)*20).Take(20).Include(a=>a.InternshipPlacement).Include(a=>a.Position).ThenInclude(p=>p.Company).Include(a=>a.Position).ThenInclude(p=>p.InternshipRound).Include(a=>a.Student).ThenInclude(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(a=>a.Student).ThenInclude(s=>s.Class).ThenInclude(c=>c.Major).ToArrayAsync();
        var students=data.Select(a=>a.StudentId).Distinct().ToArray();var effective=await InternshipCapacity.Seats(db).Where(p=>students.Contains(p.StudentId)).ToArrayAsync();var counts=await scope.GroupBy(_=>1).Select(g=>new{Total=g.Count(),Pending=g.Count(a=>a.Status=="Pending"||a.Status=="Interview"||a.Status=="Offered"),Accepted=g.Count(a=>a.Status=="Confirmed"),Rejected=g.Count(a=>a.Status=="Rejected")}).SingleOrDefaultAsync();
        var positionIds=data.Select(a=>a.PositionId).Distinct().ToArray();
        var occupancy=await InternshipCapacity.Seats(db).Where(p=>p.PositionId!=null&&positionIds.Contains(p.PositionId.Value)).Select(p=>new{Position=p.PositionId!.Value,p.PlacementId}).ToArrayAsync();
        var loads=occupancy.GroupBy(p=>p.Position).ToDictionary(g=>g.Key,g=>g.Count());
        var rows=new List<InternshipApplicationRow>();foreach(var a in data){
            var assessment=policy.ForRound(a.Position.InternshipRoundId).Assess(a.Student,a.Position.InternshipRound.DepartmentId);var own=a.InternshipPlacement is {Status:not "Dropped"} placement?(int?)placement.PlacementId:null;
            var error=!assessment.CanRegister?assessment.Reason:effective.Any(p=>p.StudentId==a.StudentId&&p.RoundId==a.Position.InternshipRoundId)?"Sinh viên đã có bố trí còn hiệu lực trong đợt; giữ nguyên hồ sơ, không tiếp nhận trùng.":!InternshipSupport.Working(a.Position.InternshipRound,Now)?"Đợt đã đóng hoặc kết thúc.":a.Position.ApprovalStatus!="Approved"?"Tin chưa được duyệt hoặc đã đóng.":db.Stage3Enabled&&a.Position.TargetMajorId!=null&&a.Position.TargetMajorId!=a.Student.Class.MajorId?"Vị trí không đúng ngành đào tạo.":null;
            if(db.Stage3Enabled&&a.Position.Company.PartnershipStatus=="Suspended")error="Doanh nghiệp đang tạm dừng tuyển dụng.";
            if(loads.GetValueOrDefault(a.PositionId)>=a.Position.Quota)error??="Vị trí đã đủ chỉ tiêu dùng chung.";
            rows.Add(new(a.ApplicationId,a.Student.StudentNavigation.FullName,a.Student.StudentCode,a.Student.Gpa,a.Student.AccumulatedCredits,a.Position.Title,a.Position.Company.CompanyName,a.Position.InternshipRound.RoundName,a.Status,a.EmployerNote,a.AppliedAt,InternshipSupport.Version(a),a.CoverLetter){Academic=assessment,PositionId=a.PositionId,PlacementId=own,DecisionBlockReason=error,CanProcess=InternshipSupport.Working(a.Position.InternshipRound,Now)&&(!db.Stage3Enabled||a.Position.Company.PartnershipStatus!="Suspended")});
        }
        return new(rows,total,page,search,roundId){CompanyId=companyId,PositionId=positionId,Filter=status,Companies=companies,Rounds=rounds,Positions=positions,Statistics=new(counts?.Total??0,counts?.Pending??0,0,counts?.Rejected??0,0,counts?.Total??0,counts?.Accepted??0,0)};
    }
}

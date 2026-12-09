using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task RecruitmentConsistencyChecks()
    {
        var receipt=Path.Combine(RecruitmentFolder,"consistency.json");if(File.Exists(receipt)){Console.WriteLine("FIXLAB07 consistency receipt already exists; preserve its writes");return;}
        var f=RecruitmentFixtureRead();var connection=AgreementConnection();using var app=RecruitmentApp(connection,f.BusinessUtc);var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB07 CONSISTENCY "+label);}
        Task<T> Use<T>(Func<InternshipRecruitmentService,Task<T>> work)=>RecruitmentUse(app,work);
        var position=await app.ReadAsync(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.Title=="[TEST FIXLAB-07] Chờ nhà trường và ứng tuyển").Select(p=>(int?)p.PositionId).SingleOrDefaultAsync());
        position??=await Use(s=>s.SaveAsync(0,new(){RoundId=f.Round,Title="[TEST FIXLAB-07] Chờ nhà trường và ứng tuyển",Description="Kiểm chỉ tiêu dùng chung với một chỗ đang chờ doanh nghiệp xác nhận.",Requirements="Kiến thức phần mềm và SQL",Location="Hà Nội",Quota=2,Deadline=f.BusinessUtc.AddDays(7).ToOffset(TimeSpan.FromHours(7)).DateTime,TargetMajorId=f.Major},new(f.Employer,"Employer")));var id=position.Value;
        var details=await Use(s=>s.DetailsAsync(id,new(f.Admin,"Admin")));if(details.Position.Status=="Pending")await Use(s=>s.ReviewAsync(id,new(){Decision="Approved",Version=details.Position.Version},new(f.Admin,"Admin")));
        var applicationIds=new List<int>();foreach(var student in new[]{f.NativeStudents[6],f.NativeStudents[7]}){var existing=await app.ReadAsync(db=>db.InternshipApplications.Where(a=>a.PositionId==id&&a.StudentId==student).Select(a=>(int?)a.ApplicationId).SingleOrDefaultAsync());if(existing==null){var d=await Use(s=>s.DetailsAsync(id,new(student,"Student")));existing=await Use(s=>s.ApplyAsync(id,new(){Cv=RecruitmentPdf(),PositionVersion=d.Position.Version},new(student,"Student")));}applicationIds.Add(existing.Value);}
        var form=await RecruitmentUse<InternshipPartnerService,PartnerPositionForm>(app,s=>s.PositionAsync(f.Company,id,f.Admin));if(!form.AllocationEnabled){form.AllocationEnabled=true;await RecruitmentUse<InternshipPartnerService,int>(app,s=>s.SavePositionAsync(f.Company,id,form,f.Admin));}
        if(!await app.ReadAsync(db=>db.InternshipPlacements.AnyAsync(p=>p.PositionId==id&&p.StudentId==f.NativeStudents[5]))){var preview=await RecruitmentUse<InternshipAllocationService,Guid>(app,s=>s.PreviewAsync(new AllocationForm{Mode="Manual",RoundId=f.Round,PositionId=id,StudentIds=[f.NativeStudents[5]],Reference="FIXLAB07 scoped synthetic shared seats",Reason="Check a pending school seat alongside genuine applications"},f.Admin));await RecruitmentUse<InternshipAllocationService,int>(app,s=>s.ConfirmAsync(preview,f.Admin));}
        Check(await app.ReadAsync(db=>InternshipCapacity.Seats(db).CountAsync(p=>p.PositionId==id&&p.Status=="PendingApproval"))==1,"school placement awaiting Employer reserves one shared seat");
        async Task Reject(Func<Task> action,string label){try{await action();throw new InvalidOperationException("Expected business rejection");}catch(InternshipRuleException e)when(e.Status is 409 or 422){Check(true,label);}}
        var before=await Use(s=>s.DetailsAsync(id,new(f.NativeStudents[5],"Student")));await Reject(()=>Use(s=>s.ApplyAsync(id,new(){Cv=RecruitmentPdf(),PositionVersion=before.Position.Version},new(f.NativeStudents[5],"Student"))),"Student awaiting school reception cannot submit another application in the same round");
        var applicant=await Use(s=>s.ApplicationsAsync(new(f.Employer,"Employer"),null,f.Round,1,null,id,null));var first=applicant.Rows.Single(a=>a.Id==applicationIds[0]);if(first.Status!="Confirmed")await Use(s=>s.DecideApplicationAsync(first.Id,new(){Decision="Confirmed",Version=first.Version},new(f.Employer,"Employer")));
        var after=await Use(s=>s.DetailsAsync(id,new(f.Admin,"Admin")));Check(after.Position.Taken==2,"one pending school placement and one accepted application consume the same quota");
        applicant=await Use(s=>s.ApplicationsAsync(new(f.Employer,"Employer"),null,f.Round,1,null,id,null));var last=applicant.Rows.Single(a=>a.Id==applicationIds[1]);Check(!last.CanConfirm,"candidate list blocks a further acceptance when shared quota is full");await Reject(()=>Use(s=>s.DecideApplicationAsync(last.Id,new(){Decision="Confirmed",Version=last.Version},new(f.Employer,"Employer"))),"server refuses the further acceptance while keeping the pending application");
        var edit=await Use(s=>s.EditAsync(id,new(f.Employer,"Employer")));edit.Quota=1;await Reject(()=>Use(s=>s.SaveAsync(id,edit,new(f.Employer,"Employer"))),"Employer cannot reduce quota below school-pending plus recruitment occupancy");
        Check(await app.ReadAsync(db=>db.InternshipApplications.AnyAsync(a=>a.ApplicationId==last.Id&&a.Status=="Pending"))&&await app.ReadAsync(db=>db.InternshipPlacements.AnyAsync(p=>p.PositionId==id&&p.StudentId==f.NativeStudents[5]&&p.Status=="PendingApproval")),"business rejection preserves both the pending application and school placement");
        await VerifyExistingAsync(connection,JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(RecruitmentFolder,"existing-protected.json")))!);Check(true,"all original business data including round216 remains preserved");
        File.WriteAllText(receipt,JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Round=f.Round,Position=id,ApplicationAccepted=applicationIds[0],ApplicationPending=applicationIds[1]},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static async Task RecruitmentReviewChecks()
    {
        var f=RecruitmentFixtureRead();var connection=AgreementConnection();using var app=RecruitmentApp(connection,f.BusinessUtc);using var state=JsonDocument.Parse(File.ReadAllText(Path.Combine(RecruitmentFolder,"browser-state.json")));var position=state.RootElement.GetProperty("Position").GetInt32();var pending=state.RootElement.GetProperty("ApplicationB").GetInt32();
        var checks=new List<string>();void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB07 REVIEW "+name);}
        var snapshot=await CaptureExistingAsync(connection);
        var rows=await RecruitmentUse<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(new(f.Employer,"Employer"),null,f.Round,1,null,position,null));
        Check(rows.Rows.Count==2,"review reads both existing Chrome applications without resubmitting");
        var candidate=rows.Rows.Single(a=>a.Id==pending);Check(!candidate.CanConfirm&&candidate.DecisionBlockReason!.Contains("đủ chỉ tiêu",StringComparison.Ordinal),"the remaining pending candidate has no acceptance action when the shared seat is full");
        Check(rows.Rows.Count(a=>a.Status=="Confirmed")==1,"the saved acceptance remains unchanged");
        var catalog=await RecruitmentUse<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(app,s=>s.ListAsync(new(f.Admin,"Admin"),null,f.Round,1));
        var activeJobs=await app.ReadAsync(db=>db.InternshipPositions.CountAsync(p=>p.InternshipRoundId==f.Round&&p.ApprovalStatus=="Approved"&&p.Deadline>=f.BusinessUtc.UtcDateTime&&p.Company.VerificationStatus=="Approved"&&p.Company.PartnershipStatus!="Suspended"&&p.Company.CompanyNavigation.IsActive));
        Check(catalog.Statistics?.Accepting==activeJobs,"accepting-job statistic excludes the suspended company while preserving its history");
        var inactivePosition=await app.ReadAsync(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.Company.PartnershipStatus=="Suspended").Select(p=>p.PositionId).SingleAsync());
        var detail=await RecruitmentUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(inactivePosition,new(f.Admin,"Admin")));Check(!detail.Position.CanEdit,"suspended-company detail does not offer a resubmission action");
        await VerifyExistingAsync(connection,snapshot);Check(true,"read-only review changes no SQL row");
        File.WriteAllText(Path.Combine(RecruitmentFolder,"review-readonly.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks},new JsonSerializerOptions{WriteIndented=true}));
    }
}

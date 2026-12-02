using System.Text;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Student.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static IFormFile DemoPdf(string label)
    {
        // A real, one-page PDF so the owner can open the synthetic evidence in a browser.
        var content=$"BT /F1 16 Tf 50 750 Td (SYNTHETIC DEMO - {label}) Tj ET";
        var objects=new[]{"<< /Type /Catalog /Pages 2 0 R >>","<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",$"<< /Length {content.Length} >>\nstream\n{content}\nendstream"};
        var pdf=new StringBuilder("%PDF-1.4\n");var offsets=new List<int>{0};
        for(var i=0;i<objects.Length;i++){offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));pdf.Append($"{i+1} 0 obj\n{objects[i]}\nendobj\n");}
        var xref=Encoding.ASCII.GetByteCount(pdf.ToString());pdf.Append("xref\n0 6\n0000000000 65535 f \n");
        foreach(var offset in offsets.Skip(1))pdf.Append($"{offset:0000000000} 00000 n \n");
        pdf.Append($"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        var bytes=Encoding.ASCII.GetBytes(pdf.ToString());return new FormFile(new MemoryStream(bytes),0,bytes.Length,"File","DEMO.pdf"){Headers=new HeaderDictionary(),ContentType="application/pdf"};
    }
    private static async Task Internships(DemoFactory app,State state)
    {
        if(state.Completed.ContainsKey("internships")){Console.WriteLine("Already complete: internship placements");return;}
        app.Clock.Set("registration");
        if(state.Company==0){
            var partner=await app.Read(db=>db.Companies.Where(c=>c.VerificationStatus=="Approved" && c.PartnershipStatus=="Active" && c.CompanyNavigation.IsActive && c.CompanyNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Employer"))
                .OrderBy(c=>c.CompanyId).Select(c=>new{c.CompanyId,Employer=c.CompanyNavigation.UserId}).FirstAsync());
            state.Company=partner.CompanyId;state.Employer=partner.Employer;Save(app,state);
        }
        var title="[DEMO 22/321] Thực tập phát triển hệ thống phần mềm";
        var position=await app.Read(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==state.InternshipRound && p.CompanyId==state.Company && p.Title==title).Select(p=>(int?)p.PositionId).SingleOrDefaultAsync());
        position??=await app.Use<InternshipRecruitmentService,int>(s=>s.SaveAsync(0,new(){RoundId=state.InternshipRound,Title=title,Description=Reference,
            Requirements="Web, C#, SQL, phân tích nghiệp vụ, kiểm thử và làm việc nhóm. Nội dung minh họa.",Quota=318,Deadline=new(2026,12,5,23,59,0)},new(state.Employer,"Employer")));
        var details=await app.Use<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(position.Value,new(state.Admin,"Admin")));
        if(details.Position.Status=="Pending")await app.Use<InternshipRecruitmentService,int>(s=>s.ReviewAsync(position.Value,new(){Version=details.Position.Version,Decision="Approved",Note=Reference},new(state.Admin,"Admin")));
        // Employer-created listings retain their existing allocation setting. Admin explicitly opts this new listing in.
        var positionForm=await app.Use<InternshipPartnerService,PartnerPositionForm>(s=>s.PositionAsync(state.Company,position.Value,state.Admin));
        if(!positionForm.AllocationEnabled){positionForm.AllocationEnabled=true;await app.Use<InternshipPartnerService,int>(s=>s.SavePositionAsync(state.Company,position.Value,positionForm,state.Admin));}
        state.PositionIds=[position.Value];Save(app,state);
        var exampleStudents=state.AddedStudents.Take(2).ToArray();
        foreach(var student in exampleStudents){
            var application=await app.Read(db=>db.InternshipApplications.Where(a=>a.StudentId==student && a.PositionId==position).Select(a=>(int?)a.ApplicationId).SingleOrDefaultAsync());
            if(application is null){
                var cv=await app.Use<StudentCvService,DoAnTotNghiep.Features.Student.ViewModels.StudentCvForm>(s=>s.LoadAsync(student));
                if(!cv.HasCv){cv.Cv=DemoPdf("CV - synthetic student");await app.Use<StudentCvService,int>(async s=>{await s.SaveAsync(student,cv);return 0;});cv=await app.Use<StudentCvService,DoAnTotNghiep.Features.Student.ViewModels.StudentCvForm>(s=>s.LoadAsync(student));}
                application=await app.Use<InternshipRecruitmentService,int>(s=>s.ApplyAsync(position.Value,new(){UseDefaultCv=true,DefaultCvVersion=cv.Version,CoverLetter="Ứng tuyển minh họa theo năng lực web/SQL; tài khoản và nội dung tổng hợp."},new(student,"Student")));
            }
            var row=await app.Read(db=>db.InternshipApplications.AsNoTracking().SingleAsync(a=>a.ApplicationId==application));
            if(row.Status=="Pending"){
                var code=await app.Read(db=>db.Students.Where(s=>s.StudentId==student).Select(s=>s.StudentCode).SingleAsync());
                var applications=await app.Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(s=>s.ApplicationsAsync(new(state.Employer,"Employer"),code,state.InternshipRound,1));
                var version=applications.Rows.Single(a=>a.Id==row.ApplicationId).Version;
                await app.Use<InternshipRecruitmentService,int>(s=>s.DecideApplicationAsync(row.ApplicationId,new(){Version=version,Decision=student==exampleStudents[0]?"Confirmed":"Rejected",Note=student==exampleStudents[0]?"Tiếp nhận hồ sơ minh họa qua tuyển dụng.":"Ví dụ từ chối có lý do; nhà trường sẽ giới thiệu lại vị trí."},new(state.Employer,"Employer")));
            }
        }
        var remaining=await app.Read(db=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==state.InternshipRound && e.SupervisorLecturerId!=null && !db.InternshipPlacements.Any(p=>p.InternshipRoundId==state.InternshipRound && p.StudentId==e.StudentId && p.Status!="Dropped")).Select(e=>e.StudentId).ToArrayAsync());
        if(remaining.Length>0){
            var token=await app.Use<InternshipAllocationService,Guid>(s=>s.PreviewAsync(new AllocationForm{RoundId=state.InternshipRound,Mode="Auto",StudentIds=remaining,Demo=false,Reason="Giới thiệu hồ sơ tổng hợp đã tiếp nhận học phần và có GVHD chính thức; giữ ứng tuyển đã xác nhận.",Reference=Reference},state.Admin));
            var preview=await app.Use<InternshipAllocationService,AllocationPreview>(s=>s.PreviewAsync(token,state.Admin));
            if(preview.Rows.Any(r=>r.Error!=null || r.PositionId!=position))throw new InvalidOperationException("Synthetic allocation preview must have no unreviewed errors");
            await app.Use<InternshipAllocationService,int>(s=>s.ConfirmAsync(token,state.Admin));
        }
        var pendingIds=await app.Read(db=>db.InternshipPlacements.Where(p=>p.InternshipRoundId==state.InternshipRound && p.EmployerDecision=="Pending").Select(p=>p.PlacementId).ToArrayAsync());
        var pending=new List<AllocationPlacementRow>();
        for(var page=1;;page++){
            var inbox=await app.Use<InternshipAllocationService,AllocationInbox>(s=>s.InboxAsync(state.Employer,"Employer",null,"Pending",page));
            pending.AddRange(inbox.Rows.Where(r=>pendingIds.Contains(r.Id)));
            if(page>=inbox.Pages)break;
        }
        var count=0;
        foreach(var placement in pending){
            await app.Use<InternshipAllocationService,int>(s=>s.DecideAsync(placement.Id,new(){Version=placement.Version,Decision="Accepted",Reason="Doanh nghiệp xác nhận tiếp nhận dữ liệu tổng hợp.",SupervisorName="[DEMO] Người hướng dẫn doanh nghiệp",SupervisorEmail="demo.supervisor@example.invalid"},state.Employer,"Employer"));
            if(++count%50==0)Console.WriteLine($"DEMO employer acceptance checkpoint: {count}/{pending.Count}");
        }
        var placements=await app.Read(db=>db.InternshipPlacements.Where(p=>p.InternshipRoundId==state.InternshipRound).Select(p=>new{p.PlacementId,p.Status,p.SupervisorLecturerId,Consistent=db.CourseEnrollments.Any(e=>e.InternshipRoundId==p.InternshipRoundId && e.StudentId==p.StudentId && e.SupervisorLecturerId==p.SupervisorLecturerId && e.Student.Gpa>=2)}).ToArrayAsync());
        if(placements.Length!=318 || placements.Any(p=>p.Status!="Active" || !p.Consistent))throw new InvalidOperationException("318 eligible placements and official supervisor consistency required");
        state.PlacementIds=placements.Select(p=>p.PlacementId).ToArray();state.Completed["internships"]="318 active placements (1 recruitment +317 school allocations); employer accepted; 3 missing GPA excluded; CV/applications include reasoned rejection";Save(app,state);
        await Handover(app,state);Console.WriteLine("PASS DEMO "+state.Completed["internships"]);
    }
}

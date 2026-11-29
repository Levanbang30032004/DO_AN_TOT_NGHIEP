using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv04Checks;

internal static partial class Entry
{
    private static async Task Invariants()
    {
        using var app=App(SharedConnection());var passed=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);passed++;Console.WriteLine("PASS GV04 invariants: "+label);}
        await Stage3SchemaVerifier.VerifyAsync(SharedConnection());
        Check(true,"startup verifier accepts the rehearsed full GV04 schema");
        var f=await app.ReadAsync(async db=>{
            var dept=await db.Departments.Where(d=>d.DepartmentCode.StartsWith("G4")).OrderByDescending(d=>d.DepartmentId).FirstAsync();var tag=dept.DepartmentCode;
            var students=await db.Students.Where(s=>s.Class.Major.DepartmentId==dept.DepartmentId).OrderBy(s=>s.StudentCode).Select(s=>s.StudentId).ToArrayAsync();
            var round=await db.InternshipRounds.Where(r=>r.DepartmentId==dept.DepartmentId).Select(r=>r.InternshipRoundId).SingleAsync();
            var positions=await db.InternshipPositions.Where(p=>p.InternshipRoundId==round).OrderBy(p=>p.PositionId).Select(p=>new{p.PositionId,p.CompanyId}).ToArrayAsync();
            var rejected=await db.InternshipPlacements.Where(p=>p.InternshipRoundId==round&&p.EmployerDecision=="Rejected").Select(p=>p.PlacementId).SingleAsync();
            var cancelled=await db.InternshipPlacements.Where(p=>p.InternshipRoundId==round&&p.StudentId==students[1]&&p.Status=="Dropped").Select(p=>p.PlacementId).SingleAsync();
            var accepted=await db.InternshipPlacements.Where(p=>p.InternshipRoundId==round&&p.StudentId==students[0]&&p.Status=="Active").Select(p=>p.PlacementId).SingleAsync();
            var enrollment=await db.CourseEnrollments.Where(e=>e.InternshipRoundId==round&&e.StudentId==students[4]).Select(e=>new{e.EnrollmentId,e.SupervisorLecturerId}).SingleAsync();
            var admin=await db.Users.Where(u=>u.Email==tag+"admin@example.invalid").Select(u=>u.UserId).SingleAsync();
            return new{Students=students,Round=round,Positions=positions,Rejected=rejected,Cancelled=cancelled,Accepted=accepted,Enrollment=enrollment,Admin=admin};
        });
        await using var c=new SqlConnection(SharedConnection());await c.OpenAsync();
        async Task Block(string sql,int[] numbers,string label){
            await using var tx=(SqlTransaction)await c.BeginTransactionAsync();
            try{await using var command=new SqlCommand(sql,c,tx){CommandTimeout=15};await command.ExecuteNonQueryAsync();throw new InvalidOperationException(label+" was unexpectedly accepted");}
            catch(SqlException e){Check(numbers.Contains(e.Number),label+" (SQL "+e.Number+")");}
            finally{try{await tx.RollbackAsync();}catch(InvalidOperationException){}}
        }
        string Insert(int student,int company,int position)=>$"INSERT dbo.InternshipPlacements(InternshipRoundId,StudentId,CompanyId,PositionId,CourseEnrollmentId,SupervisorLecturerId,PlacementSource,AllocatedByUserId,AllocatedAt,AllocationReason,EmployerDecision,Status) VALUES({f.Round},{student},{company},{position},{f.Enrollment.EnrollmentId},{f.Enrollment.SupervisorLecturerId},'School',{f.Admin},SYSUTCDATETIME(),N'Synthetic SQL integrity check','Pending','PendingApproval')";
        await Block(Insert(f.Students[4],f.Positions[1].CompanyId,f.Positions[1].PositionId),[51303],"direct SQL cannot overbook a shared position");
        await Block($"UPDATE dbo.InternshipPositions SET Quota=Quota+1 WHERE PositionId={f.Positions[1].PositionId}; "+Insert(f.Students[4],f.Positions[0].CompanyId,f.Positions[1].PositionId),[51306],"direct SQL cannot mix company and position even when capacity is available");
        await Block(Insert(f.Students[0],f.Positions[1].CompanyId,f.Positions[1].PositionId),[2601,2627],"filtered unique key prevents a second effective placement");
        await Block($"DELETE dbo.InternshipPlacements WHERE PlacementId={f.Rejected}",[51304],"rejected placement history cannot be deleted");
        await Block($"UPDATE dbo.InternshipPlacements SET Status='PendingApproval',EmployerDecision='Pending',EmployerDecisionByUserId=NULL,EmployerDecisionAt=NULL,EmployerDecisionReason=NULL WHERE PlacementId={f.Rejected}",[2601,2627],"effective unique key also prevents revival while a replacement exists");
        await Block($"UPDATE dbo.InternshipPlacements SET Status='Active' WHERE PlacementId={f.Cancelled}",[51305],"cancelled placement cannot be revived even without a replacement");
        await Block($"UPDATE dbo.InternshipPositions SET Quota=1 WHERE PositionId={f.Positions[1].PositionId}",[51303],"direct SQL cannot lower quota below held and accepted seats");
        // A later academic change must not block the existing workplace workflow.
        await using(var tx=(SqlTransaction)await c.BeginTransactionAsync()){
            await using var cmd=new SqlCommand($"UPDATE dbo.Students SET Gpa=1.99 WHERE StudentId={f.Students[0]}; UPDATE dbo.InternshipPlacements SET EnterpriseSupervisorName=N'Synthetic later mentor' WHERE PlacementId={f.Accepted}",c,tx);
            await cmd.ExecuteNonQueryAsync();await tx.RollbackAsync();Check(true,"mentor updates remain possible after reception when academic data later changes");
        }
        using var scope=app.Services.CreateScope();var p=await scope.ServiceProvider.GetRequiredService<InternshipPartnerService>().PositionsAsync(f.Round,null,true);
        using(var fileScope=app.Services.CreateScope()){
            var db=fileScope.ServiceProvider.GetRequiredService<DoAnDbContext>();
            var files=fileScope.ServiceProvider.GetRequiredService<InternshipPlacementService>();
            var application=await db.InternshipApplications.AsNoTracking().Where(a=>a.StudentId==f.Students[1]&&a.Position.InternshipRoundId==f.Round)
                .Select(a=>new{a.ApplicationId,a.CvFileUrl,Owner=a.Position.Company.EmployerUserId!.Value}).SingleAsync();
            var owner=await db.InternshipPlacements.Where(x=>x.PlacementId==f.Accepted).Select(x=>x.Company!.EmployerUserId!.Value).SingleAsync();
            async Task Denied(string kind,int id,int actor,string label){
                try{await files.DownloadKeyAsync(kind,id,actor,[AppRoles.Employer]);throw new InvalidOperationException(label);}
                catch(InternshipRuleException error)when(error.Status==404){Check(true,label);}
            }
            Check(await files.DownloadKeyAsync("cv",application.ApplicationId,application.Owner,[AppRoles.Employer])==application.CvFileUrl,"linked Employer can download their applicant CV after company/account IDs diverge");
            await Denied("cv",application.ApplicationId,owner,"another Employer cannot download the applicant CV");
            await using var fileTx=await db.Database.BeginTransactionAsync();
            var report=new InternshipReport{PlacementId=f.Accepted,ReportType="Final",VersionNumber=1,FileUrl="synthetic-gv04-report.pdf",SubmittedAt=DateTime.UtcNow,Status="Submitted"};
            db.Add(report);await db.SaveChangesAsync();
            Check(await files.DownloadKeyAsync("report",report.ReportId,owner,[AppRoles.Employer])==report.FileUrl,"linked Employer can download their accepted student's report");
            await Denied("report",report.ReportId,application.Owner,"another Employer cannot download the student's report");
            Check(await files.DownloadKeyAsync("report",report.ReportId,f.Enrollment.SupervisorLecturerId!.Value,[AppRoles.Lecturer])==report.FileUrl,"official supervisor retains report download access");
            await fileTx.RollbackAsync();
        }
        var balanced=p.Select(x=>x with{Quota=20,MajorId=null,Requirements="SQL"}).ToArray();var loads=balanced.ToDictionary(x=>x.Id,_=>0);var companies=balanced.ToDictionary(x=>x.CompanyId,_=>0);
        for(var i=0;i<10;i++){var chosen=InternshipAllocationService.Choose(balanced,loads,companies,0,"SQL",false)!.Value;loads[chosen]++;companies[balanced.Single(x=>x.Id==chosen).CompanyId]++;}
        Check(companies.Values.Max()-companies.Values.Min()<=1,"automatic allocation balances equally suitable company loads");
        var skilled=balanced.Select((x,i)=>x with{Requirements=i==0?"SQL C#":"Java"}).ToArray();
        Check(InternshipAllocationService.Choose(skilled,new Dictionary<int,int>(),new Dictionary<int,int>(),0,"SQL C#",false)==skilled[0].Id,"provided skills take priority over random tie breaking");
        Check(InternshipAllocationService.Choose(balanced.Select(x=>x with{MajorId=123456}).ToArray(),loads,companies,0,null,false)==null,"incompatible major is never allocated automatically");
        Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
    }
}

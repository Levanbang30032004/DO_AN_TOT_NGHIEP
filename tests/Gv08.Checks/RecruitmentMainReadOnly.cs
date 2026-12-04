using System.Diagnostics;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task RecruitmentMainReadOnly()
    {
        using var app=new Gv04Checks.Gv04MainFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var checks=new List<string>();void Verify(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS RECRUITMENT MAIN READONLY "+label);}
        var service=scope.ServiceProvider.GetRequiredService<InternshipRecruitmentService>();var announcements=scope.ServiceProvider.GetRequiredService<RecruitmentAnnouncementService>();
        var policy=scope.ServiceProvider.GetRequiredService<InternshipPolicy>();
        var admin=await db.UserRoles.Where(r=>r.Role.RoleCode==AppRoles.Admin&&r.User.IsActive).OrderBy(r=>r.UserId).Select(r=>r.UserId).FirstAsync();
        var records=await db.InternshipPositions.AsNoTracking().OrderBy(p=>p.PositionId).Select(p=>new{p.PositionId,p.Title,p.CompanyId,Employer=p.Company.EmployerUserId,p.InternshipRoundId,p.Deadline,p.ApprovalStatus}).ToArrayAsync();
        var timings=new List<object>();
        foreach(var p in records){
            var watch=Stopwatch.StartNew();var detail=await service.DetailsAsync(p.PositionId,new(admin,AppRoles.Admin));
            Verify(detail.Position.Title==p.Title&&detail.Position.Status==p.ApprovalStatus,"Position "+p.PositionId+" retains its actual title/state");
            var preview=await announcements.PreviewAsync(admin,p.PositionId);
            Verify(preview.NewRecipients==0&&preview.Token.Length==0&&preview.BlockReason!=null,"Position "+p.PositionId+" expired/closed advertisement cannot send supplemental notices");
            if(p.Employer is int owner){var own=await service.ListAsync(new(owner,AppRoles.Employer),p.Title,p.InternshipRoundId,1);Verify(own.Rows.Any(x=>x.Id==p.PositionId),"Position "+p.PositionId+" visible to owning Employer");}
            timings.Add(new{PositionId=p.PositionId,ReadMs=watch.ElapsedMilliseconds});
        }
        var students=await db.Students.AsNoTracking().Include(s=>s.Class).ThenInclude(c=>c.Major).Include(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role)
            .Where(s=>db.CourseEnrollments.Any(e=>e.StudentId==s.StudentId&&e.InternshipRoundId==5&&e.RegistrationStatus=="Enrolled")).ToArrayAsync();
        var department=await db.InternshipRounds.Where(r=>r.InternshipRoundId==5).Select(r=>r.DepartmentId).SingleAsync();
        var eligible=students.Count(s=>policy.ForRound(5).Assess(s,department).CanRegister);
        Verify(students.Length==321&&eligible==318,"Shared policy confirms 321 official enrollments, 318 academically eligible, three blocked");
        var sample=students.First(s=>policy.ForRound(5).Assess(s,department).CanRegister);
        var list=await service.ListAsync(new(sample.StudentId,AppRoles.Student),null,5,1);
        Verify(list.Total==0&&list.AcademicRounds.Single().Academic.CanRegister,"Eligible Student still cannot see expired recruitment; course eligibility remains intact");
        var notices=scope.ServiceProvider.GetRequiredService<NotificationService>();var summary=await notices.SummaryAsync(sample.StudentId,[AppRoles.Student]);
        Verify(summary.Unread==await db.Notifications.CountAsync(n=>n.RecipientUserId==sample.StudentId&&!n.IsRead),"Bell summary equals SQL unread count");
        Verify(NotificationService.SafeUrl("/Student/Internships/Position/2",[AppRoles.Student])!=null&&NotificationService.SafeUrl("/Student/Internships/Position/2",[AppRoles.Employer])==null,"Notification URLs preserve role boundaries");
        Verify(app.Guard.Blocked==0,"All main queries stayed SELECT-only; no business data or notifications written");
        Directory.CreateDirectory(".qa/test-results/recruitment-20261203");
        File.WriteAllText(".qa/test-results/recruitment-20261203/main-readonly.json",JsonSerializer.Serialize(new{Passed=checks.Count,Checks=checks,Timings=timings,SqlWrites=0},new JsonSerializerOptions{WriteIndented=true}));
    }
}

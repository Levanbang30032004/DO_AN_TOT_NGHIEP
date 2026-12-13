using System.Text;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Notifications.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task RecruitmentMainAudience()
    {
        Directory.CreateDirectory(RealtimeFolder);using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        using var factory=new AcceptanceFactory(main.Connection,false);
        using var app=factory.WithWebHostBuilder(b=>b.ConfigureTestServices(s=>s.AddDataProtection().UseEphemeralDataProtectionProvider()));
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var resolver=scope.ServiceProvider.GetRequiredService<NotificationRecipientResolver>();var announcements=scope.ServiceProvider.GetRequiredService<RecruitmentAnnouncementService>();
        var admin=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
        var results=new List<object>();
        foreach(var id in new[]{3,4}){
            var p=await db.InternshipPositions.AsNoTracking().Include(p=>p.InternshipRound).SingleAsync(p=>p.PositionId==id);
            var preview=await announcements.PreviewAsync(admin,id);var now=DateTime.UtcNow;
            var potentialAt=p.InternshipRound.RegistrationStart>now?p.InternshipRound.RegistrationStart.AddSeconds(1):now;
            var eligible=await resolver.EligibleInternshipStudentsAsync(p.InternshipRoundId,id,potentialAt);
            var target="/Student/Internships/Position/"+id;
            var notified=await db.Notifications.Where(n=>n.TargetUrl==target).Select(n=>n.RecipientUserId).Distinct().ToArrayAsync();
            var audience=await db.Students.AsNoTracking().Where(s=>eligible.Contains(s.StudentId)).OrderBy(s=>s.StudentCode).Select(s=>new{s.StudentId,s.StudentCode,s.StudentNavigation.FullName,s.Gpa}).ToArrayAsync();
            var csv=new StringBuilder("StudentId,StudentCode,FullName,GPA,AlreadyNotified\r\n");
            foreach(var s in audience)csv.AppendLine(string.Join(",",new[]{s.StudentId.ToString(),'"'+s.StudentCode.Replace("\"","\"\"")+'"','"'+s.FullName.Replace("\"","\"\"")+'"',s.Gpa?.ToString(System.Globalization.CultureInfo.InvariantCulture),notified.Contains(s.StudentId).ToString()}));
            var path=Path.GetFullPath("../../.qa/recruitment-audience-20261213");Directory.CreateDirectory(path);await File.WriteAllTextAsync(Path.Combine(path,"position-"+id+".csv"),csv.ToString(),new UTF8Encoding(true));
            results.Add(new{Position=id,p.Title,p.ApprovalStatus,p.Quota,p.Deadline,RegistrationStartUtc=p.InternshipRound.RegistrationStart,ReadUtc=now,CurrentEligible=preview.Eligible,CurrentFresh=preview.NewRecipients,preview.BlockReason,PotentialAtUtc=potentialAt,PotentialEligible=eligible.Length,AlreadyNotified=eligible.Intersect(notified).Count(),PotentialFresh=eligible.Except(notified).Count(),Student115WouldReceive=eligible.Contains(115)&&!notified.Contains(115),HypotheticalIfDataUnchanged=potentialAt>now,MainWritten=false});
        }
        await File.WriteAllTextAsync(Path.Combine(RealtimeFolder,"main-audience.json"),JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(results));
    }
}

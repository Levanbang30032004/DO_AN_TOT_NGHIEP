using System.Net;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Security;
using Gv04Checks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task MainReadOnly08()
    {
        using var app=new Gv04MainFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);Check(true,"main full schema fingerprint unchanged");
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        // The owner explicitly approved removing one inactive duplicate lecturer on 02/12.
        var before=await db.AuditLogs.CountAsync();Check(await db.Users.CountAsync()==366&&await db.Students.CountAsync()==339&&await db.Lecturers.CountAsync()==22,"main account/profile counts match the approved duplicate removal");
        Check(!await db.CourseEnrollments.AnyAsync()&&!await db.AuditLogs.AnyAsync(l=>l.EntityName=="GV08.CombinedResult"),"no artificial official enrollments or combined publications added to main");
        foreach(var role in AppRoles.All){
            var user=await db.Users.Include(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(u=>u.Student).Include(u=>u.Lecturer).Include(u=>u.CompanyCompanyNavigation)
                .Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==role)&&(role!="Employer"||u.CompanyCompanyNavigation!.VerificationStatus=="Approved")).OrderBy(u=>u.UserId).FirstAsync();
            using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
            var cookie=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
            var principal=scope.ServiceProvider.GetRequiredService<AccountService>().Principal(user);
            client.DefaultRequestHeaders.Add("Cookie",cookie.Cookie.Name+"="+cookie.TicketDataFormat.Protect(new AuthenticationTicket(principal,new(){IssuedUtc=DateTimeOffset.UtcNow,ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},CookieAuthenticationDefaults.AuthenticationScheme)));
            if(role=="Admin")foreach(var url in new[]{"/Admin/CombinedResults","/Admin/CombinedResults/Export","/Admin/CombinedResults/"+await db.Students.OrderBy(s=>s.StudentId).Select(s=>s.StudentId).FirstAsync(),"/Admin/FinalResults","/Admin/ThesisDefense/Grading"})Check((await client.GetAsync(url)).StatusCode==HttpStatusCode.OK,"main Admin authorized read renders");
            if(role=="Admin")foreach(var url in new[]{"/Admin/InternshipRounds","/Admin/InternshipRounds/AdjustSchedule/5","/Admin/ThesisRounds/AdjustSchedule/2","/Admin/CourseEnrollments?module=Internship&roundId=5","/Admin/CourseEnrollments?module=Thesis&roundId=2"})Check((await client.GetAsync(url)).StatusCode==HttpStatusCode.OK,"main approved rounds and schedule forms render read-only");
            else Check((await client.GetAsync("/Admin/CombinedResults")).StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden,"main "+role+" cannot administer combined results");
            if(role=="Student"){
                Check((await client.GetAsync("/Student/Results")).StatusCode==HttpStatusCode.OK,"main Student results integration renders");
                Check((await client.GetAsync("/Student/CombinedResults")).StatusCode==HttpStatusCode.OK,"main Student incomplete combined status renders");
                Check((await client.GetAsync("/Student/CombinedResults/"+user.UserId+"/Download")).StatusCode==HttpStatusCode.NotFound,"main missing official source cannot download an invented result");
            }
            if(role is "Lecturer" or "Employer")Check((await client.GetAsync("/Student/CombinedResults")).StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden,"main "+role+" cannot read Student aggregate");
        }
        Check(await db.AuditLogs.CountAsync()==before&&app.Guard.Blocked==0,"main TestServer executed only SELECT and added no audit data");
        Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
    }
}

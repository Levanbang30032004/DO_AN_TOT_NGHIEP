using System.Data.Common;
using System.Net;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Gv04Checks;

internal static partial class Entry
{
    private static async Task MainReadOnly()
    {
        using var app=new Gv04MainFactory(Directory.GetCurrentDirectory());var passed=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);passed++;Console.WriteLine("PASS GV04 main read-only: "+label);}
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);Check(true,"full startup metadata matches rehearsed main schema");
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        Check(await db.Students.CountAsync()==339&&await db.Lecturers.CountAsync()==23&&await db.Users.CountAsync()==367,"all existing student, lecturer and user counts remain intact");
        Check(!await db.CourseEnrollments.AnyAsync()&&!await db.InternshipPlacements.AnyAsync(p=>p.PlacementSource=="School"),"missing official enrollments were not replaced with fixtures or school placements");
        var rounds=await db.InternshipRounds.Select(r=>r.InternshipRoundId).ToArrayAsync();
        var companies=await db.Companies.Select(c=>c.CompanyId).ToArrayAsync();
        foreach(var role in AppRoles.All){
            var user=await db.Users.AsNoTracking().Include(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(u=>u.Student).Include(u=>u.Lecturer).Include(u=>u.CompanyCompanyNavigation)
                .Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==role)&&(role!=AppRoles.Employer||u.CompanyCompanyNavigation!.VerificationStatus=="Approved"))
                .OrderBy(u=>u.UserId).FirstAsync();
            using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
            var cookie=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
            // Create an in-process test ticket from the existing account. No login,
            // password change, account creation, public listener or SQL write.
            var principal=scope.ServiceProvider.GetRequiredService<AccountService>().Principal(user);
            var ticket=new AuthenticationTicket(principal,new AuthenticationProperties{IssuedUtc=DateTimeOffset.UtcNow,ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},CookieAuthenticationDefaults.AuthenticationScheme);
            client.DefaultRequestHeaders.Add("Cookie",cookie.Cookie.Name+"="+cookie.TicketDataFormat.Protect(ticket));
            var urls=role==AppRoles.Admin?new[]{"/Admin/Partners","/Admin/Partners/Create","/Admin/InternshipAllocation"}
                .Concat(companies.Select(id=>"/Admin/Partners/"+id)).Concat(rounds.Select(id=>"/Admin/InternshipAllocation?roundId="+id)).ToArray()
                :new[]{"/"+role+"/Allocations","/"+role};
            var gradingUrls=role==AppRoles.Admin?new[]{"/Admin/InternshipGrading","/Admin/FinalResults","/Admin/Evaluations","/Admin/Rubrics","/Admin/ThesisDefense","/Admin/ThesisDefense/Council/0","/Admin/ThesisDefense/Grading"}
                .Concat(rounds.Select(id=>"/Admin/InternshipGrading/Policy/"+id)).ToArray():role==AppRoles.Student?new[]{"/Student/Results"}:new[]{"/"+role+"/Evaluations"};
            foreach(var url in urls.Concat(new[]{"/"+role+"/Progress","/"+role+"/Defense"}).Concat(gradingUrls)){using var response=await client.GetAsync(url);Check(response.StatusCode==HttpStatusCode.OK,role+" authorized Razor page renders including GV05/GV06/GV07");}
            if(role!=AppRoles.Admin){using var denied=await client.GetAsync("/Admin/InternshipAllocation");Check(denied.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden,role+" cannot access Admin allocation");}
        }
        Check(app.Guard.Blocked==0,"all exercised pages issued SELECT commands only");
        Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
    }
}

internal sealed class Gv04MainFactory(string root):WebApplicationFactory<global::Program>
{
    public Gv04ReadGuard Guard{get;}=new();
    public string Connection{get;}=ReadConnection(root);
    private static string ReadConnection(string root){
        var config=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").Build();
        var text=config.GetConnectionString("DefaultConnection")!;var target=new SqlConnectionStringBuilder(text);
        if(target.InitialCatalog!="DO_AN_TOT_NGHIEP"||!target.IntegratedSecurity)throw new InvalidOperationException("Expected authorized main target.");
        return text;
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder){
        builder.UseEnvironment("Development").UseContentRoot(root);
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=Connection,["Stage3:Enabled"]="true",
            ["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail"
        }));
        builder.ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(Connection).AddInterceptors(Guard));
            // Read the existing encrypted GV03 plan with the existing keys; never
            // generate or rotate keys during the read-only main verification.
            services.Configure<KeyManagementOptions>(o=>o.AutoGenerateKeys=false);
        });
    }
}
internal sealed class Gv04ReadGuard:DbCommandInterceptor
{
    public int Blocked{get;private set;}
    private void Read(DbCommand c){if(!c.CommandText.TrimStart().StartsWith("SELECT",StringComparison.OrdinalIgnoreCase)){Blocked++;throw new InvalidOperationException("Main read-only verification blocked a SQL write.");}}
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand c,CommandEventData d,InterceptionResult<DbDataReader> r){Read(c);return r;}
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand c,CommandEventData d,InterceptionResult<DbDataReader> r,CancellationToken ct=default){Read(c);return ValueTask.FromResult(r);}
    public override InterceptionResult<int> NonQueryExecuting(DbCommand c,CommandEventData d,InterceptionResult<int> r){Read(c);return r;}
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand c,CommandEventData d,InterceptionResult<int> r,CancellationToken ct=default){Read(c);return ValueTask.FromResult(r);}
    public override InterceptionResult<object> ScalarExecuting(DbCommand c,CommandEventData d,InterceptionResult<object> r){Read(c);return r;}
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand c,CommandEventData d,InterceptionResult<object> r,CancellationToken ct=default){Read(c);return ValueTask.FromResult(r);}
}

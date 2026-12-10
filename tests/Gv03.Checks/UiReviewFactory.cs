using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;

// Presentation review uses existing approved SQL/private stores. Both HTTP and
// SQL block business writes, including accidental writes from GET actions.
internal sealed class UiReviewFactory(string connection,DateTimeOffset now,bool stage3=true):WebApplicationFactory<global::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var sql=new SqlConnectionStringBuilder(connection);if(sql.InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only approved shared SQL allowed");
        var workflow=WorkflowFactory.Folder;var preference=Path.GetFullPath(".qa/test-results/fixlab05");
        var config=new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=connection,["Stage3:Enabled"]="true",["Acceptance:ReadOnly"]="true",
            ["Supervision:Workflow:Enabled"]="true",["Supervision:DraftDirectory"]=WorkflowFactory.Private,
            ["Supervision:Workflow:Mode"]="Trial",["Supervision:Workflow:DeploymentId"]="fixlab03-shared-20261208",
            ["Supervision:Workflow:ExpectedServer"]=sql.DataSource,["Supervision:Workflow:ExpectedDatabase"]=sql.InitialCatalog,
            ["Supervision:Workflow:ExpectedEnvironment"]="Development",["Supervision:Workflow:ProtectionApplication"]="DoAnTotNghiep.FIXLAB03.Trial",
            ["Account:DataProtectionApplicationName"]="DoAnTotNghiep.FIXLAB03.Trial",["Account:DataProtectionKeyDirectory"]=Path.Combine(workflow,"private-keys"),
            ["Internship:FileDirectory"]=Path.Combine(preference,"private-files"),["Internship:Preferences:Enabled"]="true",
            ["Internship:Preferences:Mode"]="Trial",["Internship:Preferences:DeploymentId"]="fixlab05-shared-20261208",
            ["Internship:Preferences:ExpectedServer"]=sql.DataSource,["Internship:Preferences:ExpectedDatabase"]=sql.InitialCatalog,
            ["Internship:Preferences:ExpectedEnvironment"]="Development",["Internship:Preferences:KeyDirectory"]=Path.Combine(preference,"private-keys"),
            ["Internship:PreferenceAllocation:Enabled"]="true",["Thesis:FileDirectory"]=Path.GetFullPath(".qa/test-results/fixlab04/thesis-files"),
            ["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail",["Account:DevMailDirectory"]=Path.GetFullPath(".qa/test-results/fixlab09/unused-mail")};
        builder.UseEnvironment("Development").UseContentRoot(Directory.GetCurrentDirectory()).ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(config));builder.ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(connection).AddInterceptors(new UiReadOnlySql()));
            services.RemoveAll<Stage3SchemaState>();services.AddSingleton(new Stage3SchemaState(stage3));
            var clock=new Stage1Checks.ChecksClock();clock.Advance(now-clock.GetUtcNow());services.RemoveAll<TimeProvider>();services.AddSingleton<TimeProvider>(clock);
            services.AddDataProtection().SetApplicationName("DoAnTotNghiep.FIXLAB03.Trial").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(workflow,"private-keys"))).DisableAutomaticKeyGeneration();
            services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,o=>o.Cookie.Name="DoAn.FIXLAB09.Trial.ReadOnly");
            services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o=>o.Cookie.Name="DoAn.FIXLAB09.Trial.Antiforgery");
        });
    }
}

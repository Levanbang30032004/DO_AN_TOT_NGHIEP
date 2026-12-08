using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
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

internal sealed class WorkflowFaults:ISupervisionWorkflowFaults
{
    public string? Next;
    public void Hit(string checkpoint){if(Interlocked.CompareExchange(ref Next,null,checkpoint)==checkpoint)throw new IOException("Injected workflow interruption: "+checkpoint);}
}
internal sealed class WorkflowFactory(string connection,string? draftDirectory=null):WebApplicationFactory<global::Program>
{
    public static string Folder=>Path.GetFullPath(".qa/test-results/fixlab03-workflow-20261208");
    public static string Private=>Path.Combine(Folder,"private-supervision");
    public WorkflowFaults Faults{get;}=new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only approved synthetic SQL database is permitted");
        builder.UseEnvironment("Development").UseContentRoot(Directory.GetCurrentDirectory());
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=connection,["Stage3:Enabled"]="true",["Supervision:Workflow:Enabled"]="true",["Supervision:DraftDirectory"]=draftDirectory??Private,
            ["Supervision:Workflow:Mode"]="Trial",["Supervision:Workflow:DeploymentId"]="fixlab03-shared-20261208",
            ["Supervision:Workflow:ExpectedServer"]=new SqlConnectionStringBuilder(connection).DataSource,["Supervision:Workflow:ExpectedDatabase"]="DO_AN_STAGE1_TEST_STAGE3_20261128",
            ["Supervision:Workflow:ExpectedEnvironment"]="Development",["Supervision:Workflow:ProtectionApplication"]="DoAnTotNghiep.FIXLAB03.Trial",
            ["Account:DataProtectionApplicationName"]="DoAnTotNghiep.FIXLAB03.Trial",["Account:DataProtectionKeyDirectory"]=Path.Combine(Folder,"private-keys"),["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail"}));
        builder.ConfigureLogging(l=>{l.ClearProviders();l.AddProvider(new FixlabSqlFailureLogger());});
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(connection));
            services.RemoveAll<Stage3SchemaState>();services.AddSingleton(new Stage3SchemaState(true));
            services.RemoveAll<ISupervisionWorkflowFaults>();services.AddSingleton<ISupervisionWorkflowFaults>(Faults);
            if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Trial keys require the approved Windows DPAPI environment");
            services.AddDataProtection().SetApplicationName("DoAnTotNghiep.FIXLAB03.Trial").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Folder,"private-keys"))).ProtectKeysWithDpapi();
            services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,o=>o.Cookie.Name="DoAn.Fixlab03.Trial");
            services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o=>o.Cookie.Name="DoAn.Fixlab03.Antiforgery");
        });
    }
}

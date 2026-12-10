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

// FIXLAB10 reuses existing approved Trial roots/keys and exact shared SQL.
// Read-only by default; only the explicitly authorized CLI can request writes.
// The original FIXLAB09 reader and its SQL/HTTP guards are not changed.
internal sealed class ReleaseTrialFactory(string connection,DateTimeOffset now,bool writes=false,bool scopedHost=false,bool production=false):WebApplicationFactory<global::Program>
{
    public Stage1Checks.ChecksClock Clock {get;}=CreateClock(now);
    private static Stage1Checks.ChecksClock CreateClock(DateTimeOffset now){var clock=new Stage1Checks.ChecksClock();clock.Advance(now-clock.GetUtcNow());return clock;}
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var sql=new SqlConnectionStringBuilder(connection);if(sql.InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only approved shared SQL allowed");
        var workflow=WorkflowFactory.Folder;var preference=Path.GetFullPath(".qa/test-results/fixlab05");
        var config=new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=connection,["Stage3:Enabled"]="true",["Acceptance:ReadOnly"]=(!writes&&!scopedHost).ToString(),
            ["Acceptance:ScopeDescription"]=scopedHost?"Phiên nghiệm thu trên dữ liệu tổng hợp. Chỉ lưu nhật ký và báo cáo mới của tài khoản StudentWrite trong đợt tích hợp thực tập; các dữ liệu còn lại chỉ đọc.":null,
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
            ["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail",["Account:DevMailDirectory"]=Path.GetFullPath(".qa/test-results/fixlab10/unused-mail")};
        builder.UseEnvironment(production?"Production":"Development").UseContentRoot(production?Path.GetFullPath("artifacts/publish/fixlab10"):Directory.GetCurrentDirectory()).ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(config));builder.ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddDbContext<DoAnDbContext>(o=>{o.UseSqlServer(connection);if(!writes)o.AddInterceptors(new UiReadOnlySql());});
            services.RemoveAll<Stage3SchemaState>();services.AddSingleton(new Stage3SchemaState(true));
            services.RemoveAll<TimeProvider>();services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
#pragma warning disable CS0618 // Existing test clock implements ISystemClock; preserve real preview expiry rules.
            services.AddSingleton<Microsoft.Extensions.Caching.Memory.IMemoryCache>(_=>new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions{Clock=Clock}));
#pragma warning restore CS0618
            services.AddDataProtection().SetApplicationName("DoAnTotNghiep.FIXLAB03.Trial").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(workflow,"private-keys"))).DisableAutomaticKeyGeneration();
            services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,o=>o.Cookie.Name="DoAn.FIXLAB10.Trial.ReadOnly");
            services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o=>o.Cookie.Name="DoAn.FIXLAB10.Trial.Antiforgery");
        });
    }
}

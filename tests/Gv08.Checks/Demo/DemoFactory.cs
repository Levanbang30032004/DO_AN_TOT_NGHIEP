using System.Text.Json;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;

namespace Gv08Checks;

#pragma warning disable CS0618
internal sealed class DemoClock(string file):TimeProvider,Microsoft.Extensions.Internal.ISystemClock
{
    private sealed record State(DateTimeOffset Utc,DateTimeOffset SetAt,string Phase);
    private State Read()=>JsonSerializer.Deserialize<State>(File.ReadAllText(file))!;
    public string Phase=>Read().Phase;
    public DateTimeOffset UtcNow=>GetUtcNow();
    public override DateTimeOffset GetUtcNow(){var state=Read();return state.Utc+(DateTimeOffset.UtcNow-state.SetAt);}
    public void Set(string phase){
        var utc=phase switch{
            "proposal"=>new DateTimeOffset(2026,12,2,10,0,0,TimeSpan.Zero),
            // SQL guards reject operational assignment timestamps in the future.
            // Registration uses current time; only this synthetic round's schedule is adjusted by its service.
            "registration"=>DateTimeOffset.UtcNow.AddSeconds(-2),
            "execution"=>new DateTimeOffset(2026,12,6,3,0,0,TimeSpan.Zero),
            "defense"=>new DateTimeOffset(2026,12,17,3,0,0,TimeSpan.Zero),
            "reporting"=>new DateTimeOffset(2026,12,20,3,0,0,TimeSpan.Zero),
            "completion"=>new DateTimeOffset(2026,12,21,3,0,0,TimeSpan.Zero),
            _=>throw new InvalidOperationException("Unknown demo phase")};
        var temporary=file+".new";File.WriteAllText(temporary,JsonSerializer.Serialize(new State(utc,DateTimeOffset.UtcNow,phase)));File.Move(temporary,file,true);
    }
}

internal sealed class DemoFactory:WebApplicationFactory<global::Program>
{
    public const string Database="DO_AN_STAGE1_TEST_STAGE3_20261128";
    public string Folder{get;}=Path.GetFullPath(".qa/test-results/acceptance-demo-20261202");
    public string Connection{get;}
    public DemoClock Clock{get;}
    public DemoFactory(){
        Connection=Environment.GetEnvironmentVariable("GV08_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Shared demo connection required");
        var b=new SqlConnectionStringBuilder(Connection);
        if(b.InitialCatalog!=Database||!b.IntegratedSecurity)throw new InvalidOperationException("Demo refuses main or a non-integrated connection");
        Directory.CreateDirectory(Folder);Clock=new(Path.Combine(Folder,"clock.json"));if(!File.Exists(Path.Combine(Folder,"clock.json")))Clock.Set("proposal");
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder){
        builder.UseEnvironment("Development").UseContentRoot(Directory.GetCurrentDirectory());
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=Connection,["Stage3:Enabled"]="true",
            ["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail",
            ["Account:DevMailDirectory"]=Path.Combine(Folder,"mail"),
            ["Account:PublicBaseUrl"]="http://localhost:5117",
            ["Account:DataProtectionKeyDirectory"]=Path.Combine(Folder,"keys"),
            ["Account:AvatarDirectory"]=Path.Combine(Folder,"avatars"),
            ["Internship:FileDirectory"]=Path.Combine(Folder,"internship-files"),
            ["Thesis:FileDirectory"]=Path.Combine(Folder,"thesis-files"),
            ["Supervision:DraftDirectory"]=Path.Combine(Folder,"drafts"),
            ["StudentImports:Directory"]=Path.Combine(Folder,"student-imports")
        }));
        builder.ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureServices(services=>{
            services.AddControllers().AddApplicationPart(typeof(DemoAccessController).Assembly);
            services.RemoveAll<TimeProvider>();services.AddSingleton<TimeProvider>(Clock);
            // Keep confirmation-cache expiry on the same business clock as the services.
            services.RemoveAll<IMemoryCache>();services.AddSingleton<IMemoryCache>(_=>new MemoryCache(new MemoryCacheOptions{Clock=Clock}));
            services.Configure<CookieAuthenticationOptions>("Cookies",o=>{o.Cookie.Name="DoAnTotNghiep.Demo.Session";o.TimeProvider=TimeProvider.System;});
            services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o=>o.Cookie.Name="DoAnTotNghiep.Demo.Antiforgery");
        });
    }
    public async Task<T> Use<S,T>(Func<S,Task<T>> work)where S:notnull{using var scope=Services.CreateScope();if(scope.ServiceProvider.GetRequiredService<DoAnDbContext>().Database.GetDbConnection().Database!=Database)throw new InvalidOperationException("Shared demo service guard");return await work(scope.ServiceProvider.GetRequiredService<S>());}
    public Task<T> Read<T>(Func<DoAnDbContext,Task<T>> work)=>Use<DoAnDbContext,T>(async db=>{
        if(db.Database.GetDbConnection().Database!=Database)throw new InvalidOperationException("Demo database guard");return await work(db);
    });
}
#pragma warning restore CS0618

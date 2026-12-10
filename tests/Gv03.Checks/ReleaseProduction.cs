using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReleaseProductionCheck()
    {
        var checks=new List<string>();void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB10 PRODUCTION "+name);}
        var compiled=SHA256.HashData(File.ReadAllBytes(typeof(global::Program).Assembly.Location));
        var published=SHA256.HashData(File.ReadAllBytes("artifacts/publish/fixlab10/DoAnTotNghiep.dll"));
        Check(compiled.AsSpan().SequenceEqual(published),"Release check loads exactly the published application binary");
        var f=ReleaseRead();using var app=new ReleaseTrialFactory(AgreementConnection(),f.BaseUtc.AddHours(3),false,false,true);
        using(var scope=app.Services.CreateScope()){
            var env=scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();var cfg=scope.ServiceProvider.GetRequiredService<IConfiguration>();
            Check(env.EnvironmentName=="Production"&&env.ContentRootPath==Path.GetFullPath("artifacts/publish/fixlab10"),"real Program pipeline runs in Production with publish content root");
            Check(!scope.ServiceProvider.GetRequiredService<SupervisionService>().WorkflowEnabled&&!scope.ServiceProvider.GetRequiredService<InternshipPreferenceService>().Readiness.Enabled&&!scope.ServiceProvider.GetRequiredService<InternshipAllocationService>().PreferenceReadiness.Enabled,"existing Trial configuration cannot activate any new workflow in Production/shared");
            var inspection=await ReleaseReadiness.InspectAsync(app.Services,env,cfg);Check(inspection.SqlConnected&&inspection.SchemaVerified&&!inspection.WorkflowEnabled&&!inspection.PreferencesEnabled&&inspection.KeysDecryptable,"published readiness command logic checks SQL/schema and decrypts existing trial keys while blocking incompatible deployment modes");
        }
        using var logins=JsonDocument.Parse(File.ReadAllText(Path.GetFullPath("../../.qa/fixlab09/logins.json")));
        foreach(var role in new[]{"Admin","Student","Lecturer","Employer"}){
            var account=logins.RootElement.EnumerateArray().First(a=>a.GetProperty("Role").GetString()==role);
            using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=true,BaseAddress=new Uri("https://fixlab.example.invalid")});
            var login=await Stage1Checks.Checks.LoginInto(client,account.GetProperty("Email").GetString()!,account.GetProperty("Password").GetString()!);
            Check(login.StatusCode==HttpStatusCode.Redirect&&login.Headers.TryGetValues("Set-Cookie",out var cookies)&&cookies.Any(c=>c.Contains("secure",StringComparison.OrdinalIgnoreCase)&&c.Contains("httponly",StringComparison.OrdinalIgnoreCase)),role+" uses real Production authentication with Secure/HttpOnly cookie");
            var dashboard=await client.GetAsync('/'+role);Check(dashboard.IsSuccessStatusCode&&(await dashboard.Content.ReadAsStringAsync()).Contains("Tổng quan công việc"),role+" dashboard renders compiled Razor from the publish directory");
            var forbidden=await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>()));Check(forbidden.StatusCode==HttpStatusCode.BadRequest,role+" logout without CSRF is rejected by the real pipeline");
        }
        using(var client=app.CreateClient(new(){AllowAutoRedirect=false,BaseAddress=new Uri("https://fixlab.example.invalid")})){
            foreach(var url in new[]{"/css/admin.css","/js/admin.js","/Home/Guide"})Check((await client.GetAsync(url)).StatusCode==HttpStatusCode.OK,"published public asset/page "+url+" is available");
            var denied=await client.GetAsync("/Admin");Check(denied.StatusCode==HttpStatusCode.Redirect&&denied.Headers.Location!.ToString().Contains("/Account/Login"),"anonymous access still requires login");
        }
        await ReleaseVerify();File.WriteAllText(Path.Combine(ReleaseFolder,"production-checks.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Environment="Production",Database="DO_AN_STAGE1_TEST_STAGE3_20261128",MainActivated=false,ExternalHttpsOrIisTested=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}

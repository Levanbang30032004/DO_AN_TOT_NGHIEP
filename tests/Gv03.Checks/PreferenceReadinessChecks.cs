using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task PreferenceReadinessChecks()
    {
        var f=JsonSerializer.Deserialize<PreferenceFixture>(File.ReadAllText(Path.Combine(PreferenceFolder,"fixture.json")))!;using var app=PreferenceApp(AgreementConnection(),f.BusinessUtc);using var scope=app.Services.CreateScope();var config=scope.ServiceProvider.GetRequiredService<IConfiguration>();var env=scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB05 GUARD "+name);}
        Check(new InternshipPreferenceDeployment(config,env).Check(db.Database.GetDbConnection()).Enabled,"valid explicit Trial binding passes");
        var cases=new[]{("Internship:Preferences:Enabled","false","default disabled"),("Internship:Preferences:Mode","Disabled","unknown deployment mode"),("Internship:Preferences:DeploymentId","bad","missing deployment identity"),("Internship:Preferences:ExpectedServer","wrong-server","wrong SQL server"),("Internship:Preferences:ExpectedDatabase","DO_AN_TOT_NGHIEP","wrong database binding"),("Internship:Preferences:ExpectedEnvironment","Production","wrong web environment"),("Internship:Preferences:Mode","Production","Production cannot run on shared Development"),("Internship:Preferences:KeyDirectory",Path.Combine(PreferenceFolder,"absent-keys"),"missing durable key ring"),("Internship:FileDirectory",Path.Combine(env.ContentRootPath,"wwwroot","unsafe"),"public data storage"),("Internship:FileDirectory",Path.Combine(env.ContentRootPath,"artifacts","unsafe"),"rebuildable data storage"),("Supervision:DraftDirectory",Path.Combine(PreferenceFolder,"private-files","preferences"),"FIXLAB03 storage overlap")};
        foreach(var c in cases){var changed=new ConfigurationBuilder().AddInMemoryCollection(config.AsEnumerable()).AddInMemoryCollection(new Dictionary<string,string?>{[c.Item1]=c.Item2}).Build();Check(!new InternshipPreferenceDeployment(changed,env).Check(db.Database.GetDbConnection()).Enabled,c.Item3+" fails closed");}
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());await Stage3SchemaVerifier.VerifyAsync(main.Connection);var snapshot=await CaptureExistingAsync(main.Connection);var safe=snapshot.Select(t=>new{Name=t.Name,t.Digest,Rows=JsonDocument.Parse(t.KeyJson).RootElement.GetArrayLength()}).ToArray();
        Check(JsonSerializer.Serialize(safe,new JsonSerializerOptions{WriteIndented=true})==File.ReadAllText(".qa/test-results/fixlab03/main-before.json"),"main all 41 table digests match approved pre-FIXLAB05 baseline");
        using var sql=new SqlConnection(main.Connection);await sql.OpenAsync();using var command=sql.CreateCommand();command.CommandText="SELECT (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'sysdiagrams'),(SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.is_ms_shipped=0 AND t.name<>'sysdiagrams'),(SELECT COUNT(*) FROM sys.triggers WHERE is_ms_shipped=0),(SELECT COUNT(*) FROM sys.sequences), (SELECT COUNT(*) FROM dbo.CourseEnrollments WHERE InternshipRoundId=5 AND SupervisorLecturerId IS NOT NULL AND RegistrationStatus='Enrolled'),(SELECT COUNT(*) FROM dbo.CourseEnrollments e JOIN dbo.Students s ON s.StudentId=e.StudentId WHERE e.InternshipRoundId=5 AND e.SupervisorLecturerId IS NULL AND s.GPA IS NULL),(SELECT Status FROM dbo.ThesisRounds WHERE ThesisRoundId=2)";using var reader=await command.ExecuteReaderAsync();await reader.ReadAsync();Check(reader.GetInt32(0)==40&&reader.GetInt32(1)==369&&reader.GetInt32(2)==22&&reader.GetInt32(3)==1,"main schema remains 40 business tables / 369 columns / 22 triggers / 1 sequence");Check(reader.GetInt32(4)==318&&reader.GetInt32(5)==3&&reader.GetString(6)=="Draft","main retains 318 official assignments, three missing GPA and thesis #2 Draft");
        File.WriteAllText(Path.Combine(PreferenceFolder,"readiness-main.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,MainWrites=0,MainPreferenceEnabled=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}

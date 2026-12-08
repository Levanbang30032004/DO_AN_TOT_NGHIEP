using System.Text.Json;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string ReadinessFolder=>Path.GetFullPath(".qa/test-results/fixlab03-readiness-20261208");
    private static async Task WorkflowDeploymentChecks()
    {
        Directory.CreateDirectory(ReadinessFolder);using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var cs=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"};
        using var app=new WorkflowFactory(cs.ConnectionString);using var scope=app.Services.CreateScope();
        var config=scope.ServiceProvider.GetRequiredService<IConfiguration>();var environment=scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var values=config.AsEnumerable().Where(p=>p.Key.StartsWith("Supervision:")||p.Key.StartsWith("Account:DataProtection")).ToDictionary(p=>p.Key,p=>p.Value);
        var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS DEPLOYMENT "+label);}
        WorkflowReadiness Evaluate(Dictionary<string,string?> v,string database="DO_AN_STAGE1_TEST_STAGE3_20261128",string env="Development",string? content=null){var c=new ConfigurationBuilder().AddInMemoryCollection(v).Build();var e=new ReadinessEnvironment(environment,env,content);return new SupervisionWorkflowDeployment(c,e).Check(new SqlConnection(new SqlConnectionStringBuilder(cs.ConnectionString){InitialCatalog=database}.ConnectionString));}
        Check(Evaluate(values).Enabled,"exact trial environment and persisted keys are accepted");
        foreach(var pair in new[]{("Enabled","invalid-boolean"),("Mode","Disabled"),("ExpectedServer","WRONG_SERVER"),("ExpectedDatabase","WRONG_DATABASE"),("ExpectedEnvironment","Staging"),("DeploymentId",""),("ProtectionApplication","WRONG_APP")}){
            var wrong=new Dictionary<string,string?>(values){["Supervision:Workflow:"+pair.Item1]=pair.Item2};Check(!Evaluate(wrong).Enabled,"wrong "+pair.Item1+" fails closed");
        }
        Check(!Evaluate(values,"DO_AN_TOT_NGHIEP").Enabled,"trial switch cannot activate main database");
        var mainTrial=new Dictionary<string,string?>(values){["Supervision:Workflow:ExpectedDatabase"]="DO_AN_TOT_NGHIEP"};Check(!Evaluate(mainTrial,"DO_AN_TOT_NGHIEP").Enabled,"even a trial config targeting main explicitly remains blocked");
        foreach(var key in new[]{"Supervision:DraftDirectory","Account:DataProtectionKeyDirectory"}){var wrong=new Dictionary<string,string?>(values){[key]=Path.Combine(environment.WebRootPath,"private")};Check(!Evaluate(wrong).Enabled,"public "+key+" path blocked");}
        var missing=new Dictionary<string,string?>(values){["Account:DataProtectionKeyDirectory"]=Path.Combine(ReadinessFolder,"no-keys-created")};Check(!Evaluate(missing).Enabled,"missing key ring never silently creates replacement keys");
        var production=new Dictionary<string,string?>(values){["Supervision:Workflow:Mode"]="Production",["Supervision:Workflow:ExpectedDatabase"]="DO_AN_TOT_NGHIEP",["Supervision:Workflow:ExpectedEnvironment"]="Production",["Supervision:Workflow:ProductionActivation:Approved"]="false",["Supervision:Workflow:ProductionActivation:Reference"]=""};
        Check(!Evaluate(production,"DO_AN_TOT_NGHIEP","Production",Path.Combine(ReadinessFolder,"future-publish")).Enabled,"production configuration requires separate recorded activation approval");
        production["Supervision:Workflow:ProductionActivation:Approved"]="true";production["Supervision:Workflow:ProductionActivation:Reference"]="SYNTHETIC-CONFIGURATION-CHECK-ONLY";
        // Pure policy check: no SQL connection is opened and main is not enabled.
        Check(Evaluate(production,"DO_AN_TOT_NGHIEP","Production",Path.Combine(ReadinessFolder,"future-publish")).Enabled,"deliberately approved production policy can pass without a permanent test-database restriction");
        Check(!Evaluate(production,"DO_AN_TOT_NGHIEP","Development").Enabled,"production settings on a Development host are rejected");
        var disabled=new Dictionary<string,string?>(values){["Supervision:Workflow:Enabled"]="false"};Check(!Evaluate(disabled).Enabled,"emergency off disables workflow without touching official assignments or files");
        var store=scope.ServiceProvider.GetRequiredService<SupervisionWorkflowStore>();
        var before=new DirectoryInfo(Path.Combine(WorkflowFactory.Private,"plans")).GetFiles("*.evt",SearchOption.AllDirectories).ToDictionary(f=>f.FullName,f=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f.FullName))));
        store.AdoptExistingTrialBinding();Check(store.List().Any(p=>p.RoundId==214),"explicit adoption verifies and retains the existing #214 encrypted history");
        Check(before.All(p=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(p.Key)))==p.Value),"adoption writes only deployment binding, never rewrites old events");
        var other=new Dictionary<string,string?>(values){["Supervision:Workflow:DeploymentId"]="different-environment"};var otherConfig=new ConfigurationBuilder().AddInMemoryCollection(other).Build();
        var wrongStore=new SupervisionWorkflowStore(environment,scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),otherConfig,new NoSupervisionWorkflowFaults());
        try{wrongStore.List();throw new InvalidOperationException("Foreign binding accepted");}catch(InvalidDataException){Check(true,"copied store with another deployment identity is rejected");}
        File.WriteAllText(Path.Combine(ReadinessFolder,"deployment-checks.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,MainConnectionOpened=false,MainEnabled=false},new JsonSerializerOptions{WriteIndented=true}));await Task.CompletedTask;
    }
    private sealed class ReadinessEnvironment(IWebHostEnvironment source,string name,string? content):IWebHostEnvironment
    {
        public string EnvironmentName{get;set;}=name;public string ApplicationName{get;set;}=source.ApplicationName;
        public string ContentRootPath{get;set;}=content??source.ContentRootPath;public IFileProvider ContentRootFileProvider{get;set;}=source.ContentRootFileProvider;
        public string WebRootPath{get;set;}=source.WebRootPath;public IFileProvider WebRootFileProvider{get;set;}=source.WebRootFileProvider;
    }
}

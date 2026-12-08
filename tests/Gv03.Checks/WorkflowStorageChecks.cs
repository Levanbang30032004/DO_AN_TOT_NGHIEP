using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static int WorkflowLockProbe(int round)
    {
        var path=Path.Combine(WorkflowFactory.Private,"plans","Internship",round.ToString(),"writer.lock");
        try{using var handle=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None);return 1;}
        catch(IOException){Console.WriteLine("LOCK_BLOCKED");return 0;}
    }
    private static async Task WorkflowStorageChecks()
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        using var native=JsonDocument.Parse(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"native.json")));var round=native.RootElement.GetProperty("Round").GetInt32();var id=native.RootElement.GetProperty("Plan").GetGuid();
        using var app=new WorkflowFactory(connection);using var scope=app.Services.CreateScope();var store=scope.ServiceProvider.GetRequiredService<SupervisionWorkflowStore>();var original=store.Read("Internship",round,id)!;var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS STORAGE "+label);}
        await using(var locked=await store.LockAsync("Internship",round)){
            var start=new ProcessStartInfo("dotnet"){WorkingDirectory=Directory.GetCurrentDirectory(),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            start.ArgumentList.Add(typeof(Entry).Assembly.Location);start.ArgumentList.Add("--fixlab03-workflow-lock-probe");start.ArgumentList.Add(round.ToString());
            using var child=Process.Start(start)!;await child.WaitForExitAsync();Check(child.ExitCode==0&&(await child.StandardOutput.ReadToEndAsync()).Contains("LOCK_BLOCKED"),"a separate process cannot take a held round file lock");
        }
        var environment=scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();var config=scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var wrongKeys=new SupervisionWorkflowStore(environment,new EphemeralDataProtectionProvider(),config,new NoSupervisionWorkflowFaults());
        try{wrongKeys.Read("Internship",round,id);throw new InvalidOperationException("Missing keys were accepted");}catch(CryptographicException){Check(true,"missing or wrong DataProtection keys block access without changing files");}
        Check(store.Read("Internship",round,id)!.Current.Preview.Token==original.Current.Preview.Token,"restoring the original persisted keys restores the exact version");
        var middle=Path.Combine(WorkflowFactory.Private,"plans","Internship",round.ToString(),id.ToString("N"),"00000002.evt");var backup=Path.Combine(WorkflowFactory.Folder,"missing-event-backup.evt");File.Move(middle,backup,false);
        try{try{store.Read("Internship",round,id);throw new InvalidOperationException("Missing middle event accepted");}catch(InvalidDataException){Check(true,"missing middle event fails closed instead of using a partial history");}}finally{File.Move(backup,middle,false);}
        var publicConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Supervision:Workflow:Enabled"]="true",["Supervision:DraftDirectory"]=environment.WebRootPath}).Build();
        var unsafeStore=new SupervisionWorkflowStore(environment,scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(),publicConfig,new NoSupervisionWorkflowFaults());
        try{unsafeStore.Read("Internship",round,id);throw new InvalidOperationException("Public path accepted");}catch(InvalidDataException){Check(true,"a wwwroot store path is rejected before reading or writing");}
        // Isolated encrypted restore rehearsal; it cannot appear in the actual
        // trial inbox or write any SQL business row.
        var isolated=Path.Combine(WorkflowFactory.Folder,"restore-rehearsal-private");using var restored=new WorkflowFactory(connection,isolated);using var restoredScope=restored.Services.CreateScope();
        var restoredStore=restoredScope.ServiceProvider.GetRequiredService<SupervisionWorkflowStore>();
        var changedVersion=original.Current with{Preview=original.Current.Preview with{Token=Guid.NewGuid()}};
        var mismatch=new SupervisionPlan(Guid.NewGuid(),"Internship",round,original.Creator,original.Created,"Committed",[changedVersion],CommittedAt:original.CommittedAt);
        await using(var handle=await restoredStore.LockAsync("Internship",round)){mismatch=restoredStore.Append(null,mismatch,"RestoreRehearsal");}
        var service=restoredScope.ServiceProvider.GetRequiredService<SupervisionService>();await service.RecoverPlanAsync(mismatch.Id,original.Creator);
        Check((await service.PlanAsync(mismatch.Id,original.Creator)).Plan.Status=="RecoveryRequired","mismatched SQL/file restore blocks all further commit instead of guessing assignments");
        var before=await CaptureExistingAsync(connection);await service.RecoverPlanAsync(mismatch.Id,original.Creator);await VerifyExistingAsync(connection,before);Check(true,"reconciliation of mismatched backup performs no SQL writes");
        File.WriteAllText(Path.Combine(WorkflowFactory.Folder,"storage-safety.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks},new JsonSerializerOptions{WriteIndented=true}));
    }
}

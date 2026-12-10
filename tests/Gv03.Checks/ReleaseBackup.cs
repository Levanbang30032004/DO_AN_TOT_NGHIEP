using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Thesis.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task ReleaseBackupCheck()
    {
        var copies=new List<object>();
        foreach(var name in new[]{"main","shared"}){
            var manifestPath=Path.GetFullPath("../../.qa/fixlab10-backup-"+name+"/checkpoint.json");
            using var doc=JsonDocument.Parse(File.ReadAllText(manifestPath));var manifest=doc.RootElement;
            if(!manifest.GetProperty("ChecksumVerified").GetBoolean()||Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifest.GetProperty("BackupFile").GetString()!)))!=manifest.GetProperty("BackupHash").GetString())throw new InvalidOperationException("SQL backup/hash mismatch");
            var storage=manifest.GetProperty("Storage").EnumerateArray().Where(s=>s.GetProperty("Exists").GetBoolean()).ToDictionary(s=>Path.GetFileName(s.GetProperty("Target").GetString()!),s=>s.GetProperty("Target").GetString()!);
            var application=name=="main"?"DoAnTotNghiep":"DoAnTotNghiep.FIXLAB03.Trial";
            var app=DataProtectionProvider.Create(new DirectoryInfo(storage["ApplicationKeys"]),b=>b.SetApplicationName(application).DisableAutomaticKeyGeneration());var events=0;var wishes=0;var plan=false;
            var workflow=app.CreateProtector("DoAnTotNghiep.Supervision.Workflow.Event.v1");
            foreach(var file in Directory.EnumerateFiles(storage["Supervision"],"*.evt",SearchOption.AllDirectories)){using var payload=JsonDocument.Parse(workflow.Unprotect(File.ReadAllBytes(file)));events++;}
            var binding=Path.Combine(storage["Supervision"],"plans","deployment.dat");if(File.Exists(binding)){using var payload=JsonDocument.Parse(workflow.Unprotect(File.ReadAllBytes(binding)));}
            var school=Path.Combine(storage["Supervision"],"school-plan.dat");if(File.Exists(school)){using var payload=JsonDocument.Parse(app.CreateProtector("DoAnTotNghiep.Supervision.SchoolPlan.v1").Unprotect(File.ReadAllBytes(school)));plan=true;}
            if(storage.TryGetValue("PreferenceKeys",out var keys)){
                var preferenceApp=name=="shared"?"DoAnTotNghiep.InternshipPreferences.fixlab05-shared-20261208":throw new InvalidOperationException("Main preference identity requires separate verified activation configuration");
                var preferenceProvider=DataProtectionProvider.Create(new DirectoryInfo(keys),b=>b.SetApplicationName(preferenceApp).DisableAutomaticKeyGeneration());
                var protector=preferenceProvider.CreateProtector("Internship.PreferenceJournal.v1");
                var root=Path.Combine(storage["InternshipFiles"],"preferences");foreach(var file in Directory.EnumerateFiles(root,"*.pref",SearchOption.AllDirectories)){using var payload=JsonDocument.Parse(protector.Unprotect(File.ReadAllBytes(file)));wishes++;}
                foreach(var file in Directory.EnumerateFiles(root,"head.dat",SearchOption.AllDirectories)){using var payload=JsonDocument.Parse(protector.Unprotect(File.ReadAllBytes(file)));}
                using var bindingPayload=JsonDocument.Parse(protector.Unprotect(File.ReadAllBytes(Path.Combine(root,"environment.dat"))));
            }
            copies.Add(new{Target=name,ExistingKeysOnly=true,WorkflowEventsDecrypted=events,PreferenceEventsDecrypted=wishes,SchoolPlanDecrypted=plan,SqlRestorePerformed=false});
        }
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        var restoredConnection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129",Pooling=false}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(restoredConnection);
        var expected=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(ReleaseFolder,"main-before.json")))!;
        var actual=await CaptureExistingAsync(restoredConnection);
        if(expected.Length!=actual.Length||expected.Any(a=>!actual.Any(b=>a.Name==b.Name&&a.Digest==b.Digest&&a.KeyJson==b.KeyJson&&a.Columns==b.Columns)))throw new InvalidOperationException("Actual restored main SQL differs from all41 original tables");
        var fixture=ReleaseRead();using(var app=new ReleaseTrialFactory(AgreementConnection(),fixture.BaseUtc.AddDays(4))){
            var count=await ReleaseDb(app,db=>db.InternshipDiaries.CountAsync(d=>d.PlacementId==fixture.OwnerPlacement&&d.TasksPerformed.StartsWith("FIXLAB10 Chrome:")));if(count!=1)throw new InvalidOperationException("The actual Chrome diary must exist exactly once after restart");
            var download=await ReleaseUse<ThesisReportService,(FileStream Stream,string ContentType,string Name)>(app,s=>s.DownloadAsync(fixture.Submission,false,new(fixture.Student,"Student")));
            await using var stream=download.Stream;using var bytes=new MemoryStream();await stream.CopyToAsync(bytes);
            var originalHash=SHA256.HashData(bytes.ToArray());var downloadedHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(ReleaseFolder,"thesis-report.pdf")));
            if(!originalHash.AsSpan().SequenceEqual(downloadedHash))throw new InvalidOperationException("Chrome PDF differs from its actual private SQL-backed report");
        }
        File.WriteAllText(Path.Combine(ReleaseFolder,"restore-full-verification.json"),JsonSerializer.Serialize(new{ActualRestoreDatabase="DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129",FullSchemaVerifier=true,ExactTables=actual.Length,IncludesAllCourseEnrollments=true,MainOriginalTablesUnchanged=true,ChromeDiaryExactlyOnce=true,DownloadedPdfHashMatchesSqlBackedFile=true}));
        await ReleaseVerify();File.WriteAllText(Path.Combine(ReleaseFolder,"backup-decryption.json"),JsonSerializer.Serialize(new{ReadOnly=true,Identity=OperatingSystem.IsWindows()?WindowsIdentity.GetCurrent().Name:Environment.UserName,SameMachine=true,CrossMachineProven=false,Copies=copies,ActualRestoredMainTables=actual.Length},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB10 actual restored41-table SQL/schema, copied keys and all encrypted payloads, Chrome diary and private PDF hashes verified");
    }
}

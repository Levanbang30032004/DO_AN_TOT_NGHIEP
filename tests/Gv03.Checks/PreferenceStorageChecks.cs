using System.Text.Json;
using System.Diagnostics;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static TestApp PreferenceApp(string connection,DateTimeOffset now)
    {
        var app=AgreementApp(connection,now);app.SessionCookieName="DoAnTotNghiep.FIXLAB05.Trial.Session";app.AdditionalConfiguration["Account:DataProtectionApplicationName"]="DoAnTotNghiep.FIXLAB05.Trial.Session";var sql=new SqlConnectionStringBuilder(connection);
        app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(PreferenceFolder,"private-files");
        foreach(var pair in new Dictionary<string,string>{["Enabled"]="true",["Mode"]="Trial",["DeploymentId"]="fixlab05-shared-20261208",["ExpectedServer"]=sql.DataSource,["ExpectedDatabase"]=sql.InitialCatalog,["ExpectedEnvironment"]="Development",["KeyDirectory"]=Path.Combine(PreferenceFolder,"private-keys")})app.AdditionalConfiguration["Internship:Preferences:"+pair.Key]=pair.Value;
        return app;
    }
    private static void PreferenceKeys()
    {
        var keys=Path.Combine(PreferenceFolder,"private-keys");Directory.CreateDirectory(keys);
        // Explicitly authorized first-time trial key provisioning, not an app
        // fallback for a missing key ring in a deployed environment.
        var provider=DataProtectionProvider.Create(new DirectoryInfo(keys),b=>{b.SetApplicationName("DoAnTotNghiep.InternshipPreferences.fixlab05-shared-20261208");if(OperatingSystem.IsWindows())b.ProtectKeysWithDpapi();});provider.CreateProtector("ProvisionTrialKeyRing").Protect("FIXLAB05-approved-trial");
    }
    private static async Task PreferenceStorageChecks()
    {
        var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);var before=await CaptureExistingAsync(connection);var f=JsonSerializer.Deserialize<PreferenceFixture>(File.ReadAllText(Path.Combine(PreferenceFolder,"fixture.json")))!;PreferenceKeys();
        using var app=PreferenceApp(connection,f.BusinessUtc);async Task<T> Use<T>(Func<InternshipPreferenceService,Task<T>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<InternshipPreferenceService>());}
        var checks=new List<string>();void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB05 "+name);}
        async Task Deny(Func<Task> action,int status,string name){try{await action();throw new InvalidOperationException("Expected rejection: "+name);}catch(InternshipRuleException e){Check(e.Status==status,name);}}
        var editor=await Use(s=>s.EditorAsync(f.Round,null,f.Student));Check(editor.Readiness.Enabled&&editor.Student.BlockReason==null,"approved trial binding and valid student permit real preference storage");
        var selected=editor.Positions.Where(p=>p.Remaining>0&&p.Deadline>f.BusinessUtc.UtcDateTime).GroupBy(p=>p.CompanyId).Select(g=>g.First()).Take(3).ToArray();Check(selected.Length==3,"fixture supplies three real distinct approved companies");
        PreferenceSaveForm Form(PreferenceEditor e,int[] ids)=>new(){RoundId=f.Round,ExpectedVersion=e.Form.ExpectedVersion,SourceVersion=e.Form.SourceVersion,RequestId=Guid.NewGuid(),Choices=ids.Select((id,i)=>new PreferenceSaveChoice{Priority=i+1,PositionId=id}).ToList()};
        var form=Form(editor,selected.Select(p=>p.Id).ToArray());var startVersion=editor.Saved?.Version??0;var row=await Use(s=>s.SaveAsync(form,f.Student));Check(row.Version==startVersion+1&&row.Choices.Length==3,"saving three choices writes one complete durable revision");
        var replay=await Use(s=>s.SaveAsync(form,f.Student));Check(replay.Version==row.Version,"repeated request is idempotent and does not append a duplicate");
        var stale=Form(editor,selected.Reverse().Select(p=>p.Id).ToArray());await Deny(()=>Use(s=>s.SaveAsync(stale,f.Student)),409,"stale form cannot overwrite a newer revision");
        var current=await Use(s=>s.EditorAsync(f.Round,null,f.Student));var reordered=await Use(s=>s.SaveAsync(Form(current,selected.Reverse().Select(p=>p.Id).ToArray()),f.Student));Check(reordered.Choices[0].PositionId==selected[2].Id&&reordered.Version==row.Version+1,"reorder persists priority order and retains the previous revision");
        current=await Use(s=>s.EditorAsync(f.Round,null,f.Student));var duplicate=Form(current,[selected[0].Id,selected[0].Id]);await Deny(()=>Use(s=>s.SaveAsync(duplicate,f.Student)),422,"duplicate positions are rejected");
        var sameCompany=current.Positions.Where(p=>p.CompanyId==selected[0].CompanyId).Take(2).ToArray();Check(sameCompany.Length==2,"same-company negative fixture exists");await Deny(()=>Use(s=>s.SaveAsync(Form(current,sameCompany.Select(p=>p.Id).ToArray()),f.Student)),422,"two positions of the same company are rejected");
        var gap=Form(current,[selected[0].Id]);gap.Choices[0].Priority=2;await Deny(()=>Use(s=>s.SaveAsync(gap,f.Student)),422,"non-contiguous priority rejected");
        await Deny(()=>Use(s=>s.SaveAsync(Form(current,selected.Select(p=>p.Id).Append(selected[0].Id).ToArray()),f.Student)),422,"more than three choices rejected");
        var badSource=Form(current,[selected[0].Id]);badSource.SourceVersion="stale-source";await Deny(()=>Use(s=>s.SaveAsync(badSource,f.Student)),409,"changed SQL source token rejected before append");
        if(f.HiddenPosition!=null)await Deny(()=>Use(s=>s.SaveAsync(Form(current,[f.HiddenPosition.Value]),f.Student)),409,"disabled position cannot be saved by tampering with form");
        var expired=current.Positions.FirstOrDefault(p=>p.Deadline<=f.BusinessUtc.UtcDateTime);Check(expired!=null,"fixture contains a real expired position");await Deny(()=>Use(s=>s.SaveAsync(Form(current,[expired!.Id]),f.Student)),409,"expired position rejected inside an otherwise open registration round");
        var wrongRound=Form(current,[selected[0].Id]);wrongRound.RoundId=int.MaxValue;await Deny(()=>Use(s=>s.SaveAsync(wrongRound,f.Student)),404,"wrong round cannot receive student preferences");
        await Deny(()=>Use(s=>s.SaveAsync(Form(current,[selected[0].Id]),f.Employer)),403,"Employer cannot save a preference as Student");
        if(f.MissingStudent>0){var missing=await Use(s=>s.EditorAsync(f.Round,null,f.MissingStudent));await Deny(()=>Use(s=>s.SaveAsync(Form(missing,[selected[0].Id]),f.MissingStudent)),409,"missing GPA and absent official supervisor block registration without academic mutation");}
        var one=Form(current,[selected[0].Id]);var two=Form(current,[selected[1].Id]);var outcomes=await Task.WhenAll(new[]{one,two}.Select(async input=>{try{await Use(s=>s.SaveAsync(input,f.Student));return true;}catch(InternshipRuleException e)when(e.Status==409){return false;}}));Check(outcomes.Count(x=>x)==1,"simultaneous saves accept exactly one expected version");
        current=await Use(s=>s.EditorAsync(f.Round,null,f.Student));var previousCount=current.History.Count;
        using(var restarted=PreferenceApp(connection,f.BusinessUtc)){using var scope=restarted.Services.CreateScope();var persisted=await scope.ServiceProvider.GetRequiredService<InternshipPreferenceService>().EditorAsync(f.Round,null,f.Student);Check(persisted.Saved?.Version==current.Saved?.Version&&persisted.History.Count==previousCount,"new host/provider reads complete persisted history using durable keys");}
        var admin=await Use(s=>s.RegistrationsAsync(f.Round,null,null,null,null,1,f.Admin,true));Check(admin.Enrolled==103&&admin.Registered>=1&&admin.Rows.Single(s=>s.StudentId==f.Student).Saved?.Version==current.Saved?.Version,"Admin reads actual enrolled/registered/unregistered counts and saved choice data");
        foreach(var test in new[]{(Search:(string?)null,State:(string?)null),(Search:current.Student.Code,State:(string?)null),(Search:(string?)null,State:(string?)"Registered"),(Search:"NO_MATCH_FIXLAB05",State:(string?)null)}){
            var page=await Use(s=>s.RegistrationsAsync(f.Round,test.Search,test.State,null,null,1,f.Admin,true));var bytes=await Use(s=>s.ExportPreferencesAsync(f.Round,test.Search,test.State,null,null,f.Admin));using var book=new XLWorkbook(new MemoryStream(bytes));var actual=(book.Worksheet("NguyenVong").LastRowUsed()?.RowNumber()??1)-1;Check(actual==page.Rows.Sum(s=>Math.Max(1,s.Saved?.Choices.Length??0)),"Excel actual preference worksheet rows match filter: "+(test.Search??test.State??"all"));Check(book.Worksheet("NhuCauToanDot").RowsUsed().Count()-1==admin.Demand.Count,"Excel preserves whole-round demand sheet");}
        var export=JsonDocument.Parse(await Use(s=>s.ExportAllocationInputAsync(f.Round,f.Admin)));Check(export.RootElement.GetProperty("Students").GetArrayLength()==103&&!export.RootElement.GetProperty("AllocationPerformed").GetBoolean(),"structured FIXLAB06 input exports explicit versions and performs no allocation");
        var original=app.Clock.GetUtcNow();app.Clock.Advance(TimeSpan.FromDays(1000));await Deny(()=>Use(s=>s.SaveAsync(Form(current,[selected[0].Id]),f.Student)),409,"expired registration rejects changes while history survives");app.Clock.Advance(original-app.Clock.GetUtcNow());
        using(var scope=app.Services.CreateScope()){
            var store=scope.ServiceProvider.GetRequiredService<InternshipPreferenceStore>();await using var roundLock=await store.LockRoundAsync(f.Round);await using var handle=await store.LockAsync(f.Round,f.Student);
            var start=new ProcessStartInfo("dotnet"){WorkingDirectory=Directory.GetCurrentDirectory(),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};start.ArgumentList.Add(typeof(Entry).Assembly.Location);start.ArgumentList.Add("--fixlab05-lock-probe");start.ArgumentList.Add(f.Round.ToString());using(var child=Process.Start(start)!){await child.WaitForExitAsync();Check(child.ExitCode==0&&(await child.StandardOutput.ReadToEndAsync()).Contains("LOCK_BLOCKED",StringComparison.Ordinal),"a separate process cannot take a held round snapshot lock");}
            var folder=Path.Combine(PreferenceFolder,"private-files","preferences",f.Round.ToString(),f.Student.ToString());var last=Path.Combine(folder,$"{current.Saved!.Version:D8}.pref");var bytes=File.ReadAllBytes(last);var backup=Path.Combine(PreferenceFolder,"storage-backup");Directory.CreateDirectory(backup);foreach(var file in Directory.GetFiles(folder).Where(p=>Path.GetExtension(p) is ".pref" or ".dat"))File.Copy(file,Path.Combine(backup,Path.GetFileName(file)),true);
            Check(!System.Text.Encoding.UTF8.GetString(bytes).Contains(selected[0].Company,StringComparison.Ordinal),"stored event content is encrypted, not plaintext business data");
            try{File.Delete(last);await Deny(()=>Task.FromResult(store.Read(f.Round,f.Student)),409,"missing journal tail is blocked by authenticated head");}finally{File.WriteAllBytes(last,bytes);}
            try{var corrupted=(byte[])bytes.Clone();corrupted[^1]^=1;File.WriteAllBytes(last,corrupted);await Deny(()=>Task.FromResult(store.Read(f.Round,f.Student)),409,"tampered encrypted event fails closed");}finally{File.WriteAllBytes(last,bytes);}
            Check(store.Read(f.Round,f.Student).Current?.Version==current.Saved.Version,"restoring exact backed-up event recovers authenticated history");
            using var other=PreferenceApp(connection,f.BusinessUtc);other.AdditionalConfiguration["Internship:Preferences:DeploymentId"]="wrong-binding-trial";using var otherScope=other.Services.CreateScope();var wrongStore=otherScope.ServiceProvider.GetRequiredService<InternshipPreferenceStore>();await Deny(()=>Task.FromResult(wrongStore.Read(f.Round,f.Student)),409,"different protection application cannot read the journal");
        }
        await VerifyExistingAsync(connection,before);File.WriteAllText(Path.Combine(PreferenceFolder,"storage-checks.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,SqlBusinessWrites=0,ExistingRowsPreserved=true,MainEnabled=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}

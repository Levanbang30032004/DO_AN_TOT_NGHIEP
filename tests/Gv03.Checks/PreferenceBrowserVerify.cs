using System.Security.Cryptography;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task PreferenceBrowserVerify()
    {
        var manifest=Path.Combine(PreferenceFolder,"host-manifest.json");if(File.Exists(manifest)){using var m=JsonDocument.Parse(File.ReadAllText(manifest));try{using var process=System.Diagnostics.Process.GetProcessById(m.RootElement.GetProperty("Pid").GetInt32());if(!process.HasExited)throw new InvalidOperationException("Stop the verified trial host before checkpointing");}catch(ArgumentException){}}
        var f=JsonSerializer.Deserialize<PreferenceFixture>(File.ReadAllText(Path.Combine(PreferenceFolder,"fixture.json")))!;var connection=AgreementConnection();var before=await CaptureExistingAsync(connection);using var app=PreferenceApp(connection,f.BusinessUtc);using var scope=app.Services.CreateScope();var service=scope.ServiceProvider.GetRequiredService<InternshipPreferenceService>();var checks=new List<string>();void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB05 UI/STORE "+name);}
        using var ui=JsonDocument.Parse(File.ReadAllText(Path.Combine(PreferenceFolder,"browser-saved.json")));var saved=await service.EditorAsync(f.Round,null,f.Student);var expected=ui.RootElement.GetProperty("Positions").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        Check(saved.Saved?.Version==ui.RootElement.GetProperty("Version").GetInt32()&&saved.Saved.Choices.Select(c=>c.PositionId).SequenceEqual(expected),"Chrome saved version and ordered choices survive host shutdown");
        var registered=await service.RegistrationsAsync(f.Round,null,"Registered",null,null,1,f.Admin,true);using var book=new XLWorkbook(Path.Combine(PreferenceFolder,"chrome-registered.xlsx"));var sheet=book.Worksheet("NguyenVong");var rows=sheet.RowsUsed().Skip(1).ToArray();Check(rows.Length==registered.Rows.Sum(s=>s.Saved?.Choices.Length??0)&&rows.Length==3,"downloaded Chrome Excel actual worksheet contains exactly three saved preference rows");Check(rows.All(r=>r.Cell(1).GetString()==saved.Student.Code)&&rows.Select(r=>r.Cell(6).GetString()).SequenceEqual(new[]{"1","2","3"}),"downloaded worksheet contains the correct student and priority order");Check(book.Worksheets.Contains("NhuCauToanDot")&&book.Worksheet("PhamVi").Cell(2,1).GetString().Contains("toàn đợt",StringComparison.Ordinal),"downloaded workbook retains explicitly scoped whole-round statistics");
        var store=scope.ServiceProvider.GetRequiredService<InternshipPreferenceStore>();var deployment=scope.ServiceProvider.GetRequiredService<InternshipPreferenceDeployment>();await using var roundLock=await store.LockRoundAsync(f.Round);var checkpoint=Path.Combine(PreferenceFolder,"checkpoint");Directory.CreateDirectory(checkpoint);var hashes=new List<object>();
        foreach(var source in new[]{(Name:"preferences",Root:deployment.Root),(Name:"keys",Root:deployment.Keys)})foreach(var file in Directory.EnumerateFiles(source.Root,"*",SearchOption.AllDirectories).Where(p=>Path.GetExtension(p) is ".pref" or ".dat" or ".xml")){
            InternshipPreferenceDeployment.SafePath(file);var relative=Path.GetRelativePath(source.Root,file);var target=Path.Combine(checkpoint,source.Name,relative);Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(file,target,true);var original=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));Check(original==Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(target))),"checkpoint hash verified: "+source.Name+"/"+relative);hashes.Add(new{Area=source.Name,File=relative,SHA256=original});
        }
        var sql=before.Select(t=>new{t.Name,t.Digest,Rows=JsonDocument.Parse(t.KeyJson).RootElement.GetArrayLength()}).ToArray();File.WriteAllText(Path.Combine(checkpoint,"manifest.json"),JsonSerializer.Serialize(new{Format="FIXLAB05.Checkpoint.v1",deployment.Identity,CreatedUtc=DateTimeOffset.UtcNow,SourceSql=sql,Files=hashes,SqlBusinessWrites=0,RestoreToOriginalPathsOnly=true},new JsonSerializerOptions{WriteIndented=true}));
        // Exercise recovery from the actual copied checkpoint at the same bound
        // path. Retain the original bytes even if verification fails.
        await using(var handle=await store.LockAsync(f.Round,f.Student)){
            var history=store.Read(f.Round,f.Student);var head=Path.Combine(deployment.Root,f.Round.ToString(),f.Student.ToString(),"head.dat");
            using(var fault=new FileStream(head,FileMode.Open,FileAccess.Read,FileShare.None)){
                try{store.Append(history,history.Current! with{Version=history.Current!.Version+1,RequestId=Guid.NewGuid(),PreviousHash=history.Hash});throw new InvalidOperationException("Locked checkpoint should reject append");}catch(InternshipRuleException e)when(e.Status==409){Check(e.Message.Contains("tải lại",StringComparison.OrdinalIgnoreCase),"filesystem write fault returns a Vietnamese recovery message without a partial success");}
            }
            Check(store.Read(f.Round,f.Student).Current?.Version==saved.Saved!.Version,"failed append preserves the exact acknowledged revision");
            var file=Path.Combine(deployment.Root,f.Round.ToString(),f.Student.ToString(),$"{saved.Saved!.Version:D8}.pref");var original=File.ReadAllBytes(file);try{var bad=(byte[])original.Clone();bad[^1]^=1;File.WriteAllBytes(file,bad);try{store.Read(f.Round,f.Student);throw new InvalidOperationException("Corrupt event accepted");}catch(InternshipRuleException e)when(e.Status==409){}File.Copy(Path.Combine(checkpoint,"preferences",Path.GetRelativePath(deployment.Root,file)),file,true);Check(store.Read(f.Round,f.Student).Current?.Version==saved.Saved.Version,"restore from copied checkpoint recovers the exact UI-saved revision");}finally{File.WriteAllBytes(file,original);}
        }
        await VerifyExistingAsync(connection,before);Check(true,"UI workflow and checkpoint changed no SQL business row, application or placement");File.WriteAllText(Path.Combine(PreferenceFolder,"ui-storage-verification.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Version=saved.Saved!.Version,ExcelRows=rows.Length,SqlBusinessWrites=0},new JsonSerializerOptions{WriteIndented=true}));
    }
}

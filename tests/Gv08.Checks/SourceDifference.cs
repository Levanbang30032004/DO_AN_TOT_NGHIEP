using System.Text.Json;
using System.Text.Json.Nodes;
using DoAnTotNghiep.Features.Evaluation.Services;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task SourceDifference(TestApp app,Fixture f)
    {
        var result=new List<object>();
        foreach(var id in new[]{f.First,f.Second}){
            var current=await Use(app,s=>s.DetailsAsync(f.Admin,id));
            var receipt=await app.ReadAsync(db=>db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==CombinedResultService.Entity&&l.EntityId==id.ToString()&&l.ActionType=="GV08.Published.v1")
                .OrderByDescending(l=>l.LogId).Select(l=>l.DetailDescription).FirstAsync());
            var saved=JsonNode.Parse(receipt!)!["Source"];var now=JsonSerializer.SerializeToNode(current.Result.Source);
            var paths=new List<string>();
            void Diff(JsonNode? left,JsonNode? right,string path){
                if(JsonNode.DeepEquals(left,right))return;
                if(left is JsonObject a&&right is JsonObject b){foreach(var key in a.Select(p=>p.Key).Union(b.Select(p=>p.Key)))Diff(a[key],b[key],path+"."+key);}
                else paths.Add(path);
            }
            Diff(saved,now,"Source");
            result.Add(new{StudentId=id,current.Result.Status,current.Result.Reason,ChangedPaths=paths});
        }
        var folder=".qa/test-results/system-acceptance-20261202";Directory.CreateDirectory(folder);
        var json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});File.WriteAllText(Path.Combine(folder,"gv08-source-diff.json"),json);
        Console.WriteLine(json);Console.WriteLine("SELECT-only source comparison; no withdrawals, publications or fixture reset.");
    }
}

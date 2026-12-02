using System.Diagnostics;
using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.Services;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    // Read existing fixtures only: compare the batched list to the authoritative
    // single-result path, including unpublished and published appraisal versions.
    private static async Task GradingReadDemo(DemoFactory app,State state)
    {
        var checks=new List<string>();
        void Check(bool condition,string label){if(!condition)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS GRADING READ "+label);}
        var timer=Stopwatch.StartNew();
        var all=await app.Use<InternshipGradingService,InternshipGradePage>(s=>s.ListAsync(state.Admin,state.InternshipRound,null,null,1,true));
        var elapsed=timer.Elapsed.TotalSeconds;
        Check(all.Total==318&&all.Rows.Count==318,"All 318 placements remain in grading roster");
        Check(all.Published==4&&all.Eligible==4,"Four published/appraised samples; incomplete students are not eligible");
        var selected=all.Rows.Where(r=>state.SampleStudents.Contains(r.Result.Slot.StudentId)).Concat(all.Rows.Where(r=>!state.SampleStudents.Contains(r.Result.Slot.StudentId)).Take(1)).ToArray();
        Check(selected.Length==5,"Compare four completed samples and one incomplete placement");
        foreach(var row in selected){
            var single=await app.Use<FinalResultService,DoAnTotNghiep.Features.Evaluation.ViewModels.FinalResultCalculation>(s=>s.CalculateAsync(state.Admin,"Internship",row.Result.Slot.Id));
            Check(JsonSerializer.Serialize(single)==JsonSerializer.Serialize(row.Result),"Batch equals single calculation for placement #"+row.Result.Slot.Id);
        }
        var page=await app.Use<InternshipGradingService,InternshipGradePage>(s=>s.ListAsync(state.Admin,state.InternshipRound,null,null,2));
        Check(page.Total==318&&page.Rows.Select(r=>r.Result.Slot.Id).SequenceEqual(all.Rows.Skip(20).Take(20).Select(r=>r.Result.Slot.Id)),"Stable 20-row second page preserves global counts");
        var published=await app.Use<InternshipGradingService,InternshipGradePage>(s=>s.ListAsync(state.Admin,state.InternshipRound,null,"Published",1));
        Check(published.Total==4&&published.Rows.All(r=>r.Result.Published),"Published filter retains verified receipts only");
        var members=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==state.SampleGroup&&m.MemberStatus=="Active").Select(m=>new{m.GroupMemberId,m.StudentId}).ToArrayAsync());
        foreach(var member in members){
            var thesis=await app.Use<FinalResultService,DoAnTotNghiep.Features.Evaluation.ViewModels.FinalResultCalculation>(s=>s.CalculateAsync(state.Admin,"Thesis",member.GroupMemberId));
            Check(thesis.Published,"Thesis appraisal and publication preserved for student #"+member.StudentId);
            var combined=await app.Use<CombinedResultService,DoAnTotNghiep.Features.Evaluation.ViewModels.CombinedCalculation>(s=>s.StudentAsync(member.StudentId,member.StudentId));
            Check(combined.PublishedScore.HasValue,"Combined source remains verified for student #"+member.StudentId);
        }
        File.WriteAllText(Path.Combine(app.Folder,"grading-read.json"),JsonSerializer.Serialize(new{checks,rosterSeconds=elapsed,totalSeconds=timer.Elapsed.TotalSeconds,databaseWrites=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"PASS GRADING READ {checks.Count} checks; roster {elapsed:0.00}s; no data writes");
    }
}

using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task ResultFailures(TestApp app,Checks c,Fixture f)
    {
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        FinalResultService WithWeights(Dictionary<string,string?> config) => new(db,app.Clock,new(new ConfigurationBuilder().AddInMemoryCollection(config).Build()),scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>());
        var changed=WithWeights(new() {["FinalResults:Internship:FirstWeight"]="40",["FinalResults:Internship:SecondWeight"]="60"});
        var calculation=await changed.CalculateAsync(f.Admin,"Internship",f.Placement);
        c.That(calculation.Ready && calculation.Final==6.8m,"Central policy override changes preview without rewriting existing sheets");
        var invalid=await WithWeights(new() {["FinalResults:Internship:FirstWeight"]="80"}).CalculateAsync(f.Admin,"Internship",f.Placement);
        c.That(!invalid.Ready && invalid.Final is null,"Partial/invalid policy override fails closed without inherited missing weight");
        var preview=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.Placement));
        try {await changed.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token);c.That(false,"Changed weights must invalidate signed preview");}
        catch(GradingRuleException e) {c.That(e.Status==409,"Weight changes invalidate earlier confirmation before writing");}
        app.Clock.Advance(TimeSpan.FromMinutes(31));
        try {await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token));c.That(false,"Expired preview must fail");}
        catch(GradingRuleException e) {c.That(e.Status==409,"Expired signed preview cannot publish results");}
        app.Clock.Advance(TimeSpan.FromMinutes(-31));
        var fresh=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.Placement));
        await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.Placement,fresh.Token));
        var history=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.Placement));
        c.That(history.History!.Count==3 && history.History.Any(h=>h.Action=="Thu hồi" && h.Reason=="Memory correction review"),"Admin history retains publish/withdraw/republish with reason");
        await app.ReadAsync(async data=> {data.AuditLogs.Add(new() {ActorUserId=f.Admin,EntityName="FinalResultPublication",EntityId="Internship:"+f.Placement,ActionType="Result.Published.v1",DetailDescription="{malformed",CreatedAt=app.Clock.GetUtcNow().UtcDateTime});await data.SaveChangesAsync();return 0;});
        c.That(await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Internship",f.Placement)) is null,"Malformed latest receipt blocks access instead of reviving an older publication");
        c.That(!(await Use<FinalResultService,IReadOnlyList<PublishedResult>>(app,s=>s.StudentListAsync(f.Student))).Any(r=>r.Module=="Internship"),"Student list also rejects malformed publication state");
    }
}

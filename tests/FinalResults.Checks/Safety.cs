using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static Task<ResultPreview> Preview(TestApp app, Fixture f, string module = "Internship", int? id = null, int? actor = null) =>
        Use<FinalResultService, ResultPreview>(app, s => s.PreviewAsync(actor ?? f.Admin, module, id ?? f.Placement));
    private static Task<bool> Publish(TestApp app, Fixture f, string token, string module = "Internship", int? id = null, int? actor = null) =>
        Use<FinalResultService, bool>(app, s => s.PublishAsync(actor ?? f.Admin, module, id ?? f.Placement, token));
    private static async Task Withdraw(TestApp app, Fixture f, string reason = "Synthetic correction review")
    {
        var p = await Preview(app, f);
        await Use<FinalResultService, int>(app, async s => { await s.WithdrawAsync(f.Admin, "Internship", f.Placement, new() { Version = p.Result.Version, Reason = reason }); return 0; });
    }
    private static async Task Rule(Checks c, Func<Task> operation, int status, string label)
    {
        try { await operation(); c.That(false, label); }
        catch (GradingRuleException e) { c.That(e.Status == status, label); }
    }
    private static Task<string> PublicationFingerprint(TestApp app) => app.ReadAsync(async db => JsonSerializer.Serialize(new {
        Scores = await db.InternshipPlacements.AsNoTracking().OrderBy(p => p.PlacementId).Select(p => p.FinalScore).ToArrayAsync(),
        Audit = await db.AuditLogs.AsNoTracking().OrderBy(l => l.LogId).ToArrayAsync(),
        Notices = await db.Notifications.AsNoTracking().OrderBy(n => n.NotificationId).ToArrayAsync()
    }));
    private static async Task<bool> Hidden(TestApp app, Fixture f) =>
        await Use<FinalResultService, PublishedResult?>(app, s => s.StudentAsync(f.Student, "Internship", f.Placement)) is null &&
        !(await Use<FinalResultService, IReadOnlyList<PublishedResult>>(app, s => s.StudentListAsync(f.Student))).Any(r => r.Module == "Internship" && r.Id == f.Placement);

    private static async Task PublicationSafety(TestApp app, Checks c, Fixture f)
    {
        using var admin = await c.Login("admin"); using var admin2 = await c.Login("admin2"); using var student = await c.Login("student");
        var first = await Preview(app, f); var second = await Preview(app, f, actor: f.Admin2);
        var p1 = $"/Admin/FinalResults/Publish/Internship/{f.Placement}";
        var csrf1 = Checks.Token(await admin.GetStringAsync("/Account/ChangePassword"));
        var csrf2 = Checks.Token(await admin2.GetStringAsync("/Account/ChangePassword"));
        var before = await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.EntityName == "FinalResultPublication"));
        var race = await Task.WhenAll(
            admin.PostAsync(p1, Checks.Form(("Token", first.Token), ("__RequestVerificationToken", csrf1))),
            admin2.PostAsync(p1, Checks.Form(("Token", second.Token), ("__RequestVerificationToken", csrf2))));
        c.That(race.Count(Checks.Redirect) == 1 && race.Count(r => r.StatusCode == HttpStatusCode.Conflict) == 1,
            "Different concurrent Admin confirmations commit one publication and reject the stale one");
        c.That(await app.ReadAsync(db => db.AuditLogs.CountAsync(l => l.EntityName == "FinalResultPublication")) == before + 1,
            "Concurrent Admins leave exactly one new receipt");
        var active = await Preview(app, f);
        c.That(active.Result.Published && active.Result.RequiresWithdrawal && active.Token == "", "Published result issues no replacement confirmation");
        var html = await admin.GetStringAsync($"/Admin/FinalResults/Preview/Internship/{f.Placement}");
        c.That(!html.Contains("data-publish-result") && html.Contains("Thu hồi công bố"), "Published preview offers withdrawal before any replacement");
        using (var scope = app.Services.CreateScope()) {
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.FinalResults.Confirmation.v1");
            var token = protector.Protect(JsonSerializer.Serialize(new { Format=1,Actor=f.Admin,Module="Internship",Id=f.Placement,Version=active.Result.Version,
                Key=Guid.NewGuid().ToString("N"),ExpiresAt=app.Clock.GetUtcNow().UtcDateTime.AddMinutes(5) }));
            await Rule(c, async () => { await Publish(app,f,token); }, 409, "Server rejects replacement even with a signed current-version token");
        }
        c.That((await admin.PostAsync($"/Admin/FinalResults/Withdraw/Internship/{f.Placement}", Checks.Form(("Version",active.Result.Version),("Reason","No CSRF")))).StatusCode==HttpStatusCode.BadRequest,
            "Withdrawal requires CSRF");
        foreach (var reason in new[] { " ", new string('x',501) })
            c.That((await Checks.Post(admin,"/Account/ChangePassword",$"/Admin/FinalResults/Withdraw/Internship/{f.Placement}",new() { ["Version"]=active.Result.Version,["Reason"]=reason })).StatusCode==HttpStatusCode.UnprocessableEntity,
                "Withdrawal validates required reason and 500-character limit");
        var unchanged = await PublicationFingerprint(app);
        await Rule(c, async () => { await Publish(app,f,first.Token,"Thesis",f.Member); },403,"Preview cannot cross modules or record IDs");
        await Rule(c, async () => { await Publish(app,f,"tampered"); },422,"Tampered confirmation is rejected");
        c.That(await PublicationFingerprint(app)==unchanged,"Rejected confirmations preserve scores, receipts and notifications");
        await Withdraw(app,f);
        c.That(await Hidden(app,f),"Withdrawal removes result from service detail and list");
        c.That(await app.ReadAsync(db=>db.InternshipPlacements.Where(x=>x.PlacementId==f.Placement).Select(x=>x.FinalScore).SingleAsync()) is null,
            "Withdrawal clears only the current final while preserving old publication receipts");
        var withdrawn=await app.ReadAsync(db=>db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="FinalResultPublication" && l.EntityId=="Internship:"+f.Placement).OrderByDescending(l=>l.LogId).FirstAsync());
        c.That(JsonNode.Parse(withdrawn.DetailDescription!)!["PreviousScore"]!.GetValue<decimal>()==7.20m,"Withdrawal history preserves the previous final value");
        await app.ReadAsync(async db=>{db.AuditLogs.Remove((await db.AuditLogs.FindAsync(withdrawn.LogId))!);await db.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Missing latest withdrawal audit cannot revive an older publication");
        await app.ReadAsync(async db=>{db.AuditLogs.Add(withdrawn);await db.SaveChangesAsync();return 0;});
        foreach (var url in new[] {$"/Student/Results/Internship/{f.Placement}",$"/Student/Results/Internship/{f.Placement}/Download"})
            c.That((await student.GetAsync(url)).StatusCode==HttpStatusCode.NotFound,"Withdrawn URL returns no score or export: "+url);
        var afterWithdraw = await PublicationFingerprint(app);
        await Rule(c, async () => { await Use<FinalResultService,int>(app,async s=>{await s.WithdrawAsync(f.Admin,"Internship",f.Placement,new() {Version=active.Result.Version,Reason="Stale repeat"});return 0;}); },409,"Stale withdrawal cannot alter a newer state");
        foreach (var (token, actor) in new[] {(first.Token,f.Admin),(second.Token,f.Admin2)}) {
            try { await Publish(app,f,token,actor:actor); } catch (GradingRuleException e) { c.That(e.Status==409,"Unused pre-withdrawal token stays stale"); }
        }
        c.That(await PublicationFingerprint(app)==afterWithdraw && await Hidden(app,f),"Replayed old forms never revive a withdrawn publication");
        var fresh = await Preview(app,f); c.That(await Publish(app,f,fresh.Token),"Fresh reviewed confirmation republishes after withdrawal");
        c.That(!await Publish(app,f,fresh.Token),"Same successful confirmation is idempotent");
        var notices=await app.ReadAsync(db=>db.Notifications.Where(n=>n.Title=="Kết quả đánh giá đã được công bố" || n.Title=="Công bố kết quả đã được thu hồi").Select(n=>new {n.RecipientUserId,n.Message,n.TargetUrl}).ToArrayAsync());
        c.That(notices.All(n=>n.TargetUrl=="/Student/Results" && !n.Message.Contains("7.20") && !n.Message.Contains("memory comment")) && notices.All(n=>n.RecipientUserId==f.Student || n.RecipientUserId==f.Peer),
            "Publication/withdrawal notices target affected students and contain no scores or comments");
        await Withdraw(app,f);
        var expiring=await Preview(app,f); app.Clock.Advance(TimeSpan.FromMinutes(31));
        await Rule(c,async()=>{await Publish(app,f,expiring.Token);},409,"Expired confirmation cannot publish");
        app.Clock.Advance(TimeSpan.FromMinutes(-31));
        var missing=await Preview(app,f,id:f.MissingPlacement);
        c.That(!missing.Result.Ready && missing.Token=="","Missing-component preview emits no confirmation token");
        using var scope2=app.Services.CreateScope();
        var protectedMissing=scope2.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.FinalResults.Confirmation.v1").Protect(JsonSerializer.Serialize(new {
            Format=1,Actor=f.Admin,Module="Internship",Id=f.MissingPlacement,Version=missing.Result.Version,Key=Guid.NewGuid().ToString("N"),ExpiresAt=app.Clock.GetUtcNow().UtcDateTime.AddMinutes(5)}));
        await Rule(c,async()=>{await Publish(app,f,protectedMissing,id:f.MissingPlacement);},422,"Server refuses missing components even with a signed current token");
    }

    private static async Task ReceiptSafety(TestApp app, Checks c, Fixture f)
    {
        var p=await Preview(app,f);await Publish(app,f,p.Token);
        var log=await app.ReadAsync(db=>db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="FinalResultPublication" && l.EntityId=="Internship:"+f.Placement).OrderByDescending(l=>l.LogId).FirstAsync());
        async Task Set(string? value) => await app.ReadAsync(async db=>{(await db.AuditLogs.FindAsync(log.LogId))!.DetailDescription=value;await db.SaveChangesAsync();return 0;});
        var mutations=new (string,Action<JsonObject>)[] {
            ("legacy format",r=>r["Format"]=1),("wrong round",r=>r["RoundId"]=999999),("wrong student",r=>r["StudentId"]=f.Peer),
            ("missing key",r=>r.Remove("Key")),("missing weights",r=>r.Remove("Weights")),("missing source",r=>r.Remove("SourceVersion")),
            ("wrong final",r=>r["Final"]=0),("missing components",r=>r.Remove("Components")),
            ("null criteria",r=>r["Components"]![0]!["Criteria"]=null),("wrong grader",r=>r["Components"]![0]!["EvaluatorId"]=f.Reviewer),
            ("duplicate sheet",r=>r["Components"]![1]!["EvaluationId"]=r["Components"]![0]!["EvaluationId"]!.DeepClone())
        };
        foreach(var (label,mutate) in mutations) {
            var node=JsonNode.Parse(log.DetailDescription!)!.AsObject();mutate(node);await Set(node.ToJsonString());
            c.That(await Hidden(app,f),"Incomplete/mismatched receipt fails closed in detail and list: "+label);
        }
        foreach(var text in new string?[] {null,"{broken","null","{}"}) {
            await Set(text);c.That(await Hidden(app,f),"Malformed receipt does not fall back to older valid publication");
            var preview=await Preview(app,f);c.That(preview.Result.RequiresWithdrawal && preview.Token=="","Malformed receipt still has a safe withdrawal path");
        }
        await Set(log.DetailDescription);c.That(!await Hidden(app,f),"Restored intact receipt is readable");
        var score=await app.ReadAsync(db=>db.InternshipPlacements.Where(x=>x.PlacementId==f.Placement).Select(x=>x.FinalScore).SingleAsync());
        await app.ReadAsync(async db=>{(await db.InternshipPlacements.FindAsync(f.Placement))!.FinalScore=0;await db.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Stored score changed outside publication hides the result");
        await app.ReadAsync(async db=>{(await db.InternshipPlacements.FindAsync(f.Placement))!.FinalScore=score;await db.SaveChangesAsync();return 0;});
        var round=await app.ReadAsync(db=>db.InternshipPlacements.Where(x=>x.PlacementId==f.MissingPlacement).Select(x=>x.InternshipRound).SingleAsync());
        var alternateRound=await app.ReadAsync(async db=> {var r=new InternshipRound {TermId=round.TermId,DepartmentId=round.DepartmentId,RoundName=round.RoundName,RegistrationStart=round.RegistrationStart,RegistrationEnd=round.RegistrationEnd,InternshipStart=round.InternshipStart,InternshipEnd=round.InternshipEnd,Status=round.Status};db.InternshipRounds.Add(r);await db.SaveChangesAsync();return r.InternshipRoundId;});
        await app.ReadAsync(async db=>{(await db.InternshipPlacements.FindAsync(f.Placement))!.InternshipRoundId=alternateRound;await db.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Changing to a different round with the same display name cannot reuse a receipt");
        await app.ReadAsync(async db=>{(await db.InternshipPlacements.FindAsync(f.Placement))!.InternshipRoundId=round.InternshipRoundId;await db.SaveChangesAsync();return 0;});
        await Set("{broken");await Withdraw(app,f,"Withdraw damaged receipt without deleting history");
        c.That(await Hidden(app,f) && (await Preview(app,f)).Token.Length>0,"Damaged receipt can be withdrawn and freshly reviewed");
        p=await Preview(app,f);await Publish(app,f,p.Token);
        var current=await app.ReadAsync(db=>db.EvaluationScores.Where(x=>x.Evaluation.InternshipPlacementId==f.Placement && x.Evaluation.Template.EvaluatorType=="Enterprise").Select(x=>x.ScoreId).SingleAsync());
        await app.ReadAsync(async db=>{var s=await db.EvaluationScores.Include(x=>x.Evaluation).SingleAsync(x=>x.ScoreId==current);s.Score=7;s.Evaluation.TotalScore=7;await db.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Changed source sheet hides old publication even when stored final was untouched");
        await Withdraw(app,f,"Source changed in isolated corruption fixture");p=await Preview(app,f);await Publish(app,f,p.Token);
        c.That((await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.Student,"Internship",f.Placement)))?.Final==6.60m,"Republication records a new final from current valid evidence");
        await app.ReadAsync(async db=>{db.AuditLogs.Add(new() {ActorUserId=f.Admin,EntityName="FinalResultPublication",EntityId="Internship:"+f.Placement,ActionType="Unknown.Future.Event",CreatedAt=app.Clock.GetUtcNow().UtcDateTime});await db.SaveChangesAsync();return 0;});
        c.That(await Hidden(app,f),"Unknown latest audit event cannot reactivate an older result");
        await Withdraw(app,f);p=await Preview(app,f);await Publish(app,f,p.Token);
        await Withdraw(app,f);
        var values=new[] {"=1+1","+SUM(A1:A2)","-1+2","@SUM(A1:A2)","\t=HYPERLINK(\"https://example.invalid\")"};
        await app.ReadAsync(async db=>{
            (await db.Students.FindAsync(f.Student))!.StudentCode=values[0];(await db.Users.FindAsync(f.Student))!.FullName=values[1];
            (await db.InternshipRounds.FindAsync(round.InternshipRoundId))!.RoundName=values[2];
            var s=await db.EvaluationScores.Include(x=>x.Evaluation).SingleAsync(x=>x.ScoreId==current);s.Note=values[3];s.Evaluation.GeneralComment=values[4];
            await db.SaveChangesAsync();return 0;
        });
        p=await Preview(app,f);await Publish(app,f,p.Token);
        using var student=await c.Login("student");
        var export=await student.GetAsync($"/Student/Results/Internship/{f.Placement}/Download");
        using(var book=new XLWorkbook(new MemoryStream(await export.Content.ReadAsByteArrayAsync()))) {
            var cells=book.Worksheets.SelectMany(s=>s.CellsUsed()).ToArray();
            c.That(cells.All(cell=>!cell.HasFormula) && values.All(v=>cells.Any(cell=>cell.DataType==XLDataType.Text && cell.GetString()==v)),"Excel preserves formula-like inputs as literal text without formulas");
        }
        c.That(export.Headers.CacheControl?.NoStore==true,"Formula-safe download also disables caching");
        await Withdraw(app,f);
        var zeroScores=await app.ReadAsync(db=>db.EvaluationScores.Where(s=>s.Evaluation.InternshipPlacementId==f.Placement).Select(s=>new {s.ScoreId,s.Score}).ToArrayAsync());
        await app.ReadAsync(async db=>{foreach(var s in await db.EvaluationScores.Include(s=>s.Evaluation).Where(s=>s.Evaluation.InternshipPlacementId==f.Placement).ToArrayAsync()){s.Score=0;s.Evaluation.TotalScore=0;}await db.SaveChangesAsync();return 0;});
        p=await Preview(app,f);await Publish(app,f,p.Token);
        c.That(!await Hidden(app,f),"Explicit zero scores remain valid published values");
        var zeroReceipt=await app.ReadAsync(db=>db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="FinalResultPublication" && l.EntityId=="Internship:"+f.Placement).OrderByDescending(l=>l.LogId).FirstAsync());
        foreach(var omit in new Action<JsonObject>[] {r=>r.Remove("Final"),r=>r["Components"]![0]!.AsObject().Remove("Total"),r=>r["Components"]![0]!["Criteria"]![0]!.AsObject().Remove("Score")}) {
            var node=JsonNode.Parse(zeroReceipt.DetailDescription!)!.AsObject();omit(node);
            await app.ReadAsync(async db=>{(await db.AuditLogs.FindAsync(zeroReceipt.LogId))!.DetailDescription=node.ToJsonString();await db.SaveChangesAsync();return 0;});
            c.That(await Hidden(app,f),"Missing numeric audit field is not silently interpreted as a legitimate zero");
        }
        await app.ReadAsync(async db=>{(await db.AuditLogs.FindAsync(zeroReceipt.LogId))!.DetailDescription=zeroReceipt.DetailDescription;await db.SaveChangesAsync();return 0;});
        await Withdraw(app,f);
        await app.ReadAsync(async db=>{foreach(var original in zeroScores){var s=await db.EvaluationScores.Include(s=>s.Evaluation).SingleAsync(s=>s.ScoreId==original.ScoreId);s.Score=original.Score;s.Evaluation.TotalScore=original.Score;}await db.SaveChangesAsync();return 0;});
    }
}

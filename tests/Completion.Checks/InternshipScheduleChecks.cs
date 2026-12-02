using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private static async Task InternshipScheduleChecks(TestApp app,Checks c,Fixture f)
    {
        const string root="/Admin/InternshipRounds";
        var id=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.RoundName=="Completion application round").Select(r=>r.InternshipRoundId).SingleAsync());
        var url=root+"/AdjustSchedule/"+id;
        using var admin=await c.Login("admin");using var guest=app.Client();
        c.That(Checks.Denied(await guest.GetAsync(url)),"Anonymous cannot adjust internship schedules");
        foreach(var role in new[]{"student","lecturer","employer"}){
            using var client=await c.Login(role);
            c.That(Checks.Denied(await client.GetAsync(url)),role+" cannot view internship schedule adjustment");
            c.That(Checks.Denied(await client.PostAsync(url,Checks.Form())),role+" cannot post internship schedule adjustment");
        }
        c.That((await admin.PostAsync(url,Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Internship adjustment requires CSRF");
        var actor=new InternshipActor(f.Admin,AppRoles.Admin);
        Task<InternshipRoundScheduleForm> Current()=>Use<InternshipRoundService,InternshipRoundScheduleForm>(app,s=>s.ScheduleAsync(id,actor));
        Dictionary<string,string> Values(InternshipRoundScheduleForm form)=>new(){
            ["Version"]=form.Version,["RegistrationStart"]=form.RegistrationStart!.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"),
            ["RegistrationEnd"]=form.RegistrationEnd!.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"),
            ["Start"]=form.Start!.Value.ToString("yyyy-MM-dd"),["End"]=form.End!.Value.ToString("yyyy-MM-dd"),
            ["Reason"]="Synthetic internship schedule adjustment; not an official school plan",["Confirm"]="true"};
        async Task<HttpResponseMessage> Submit(Dictionary<string,string> values)=>await Checks.Post(admin,url,url,values);
        async Task<string> State()=>await app.ReadAsync(async db=>JsonSerializer.Serialize(new {
            Round=await db.InternshipRounds.AsNoTracking().Where(r=>r.InternshipRoundId==id).Select(r=>new{r.RoundName,r.DepartmentId,r.TermId,r.Status,r.RegistrationStart,r.RegistrationEnd,r.InternshipStart,r.InternshipEnd}).SingleAsync(),
            Audits=await db.AuditLogs.Where(l=>l.EntityName=="InternshipRound"&&l.EntityId==id.ToString()).Select(l=>l.LogId).ToArrayAsync()
        }));
        var initial=await Current();var original=Values(initial);var html=await admin.GetStringAsync(url);
        c.That(html.Contains("datetime-local")&&html.Contains("name=\"Confirm\"")&&html.Contains("name=\"Reason\""),"Form shows current dates, inputs, reason and confirmation");
        var before=await State();
        foreach(var change in new[]{("Reason"," "),("Confirm","false"),("Version",""),("RegistrationStart",""),("RegistrationEnd",initial.RegistrationStart!.Value.AddMinutes(-1).ToString("s")),("End",initial.Start!.Value.AddDays(-1).ToString("yyyy-MM-dd"))}){
            var bad=Values(initial);bad[change.Item1]=change.Item2;
            c.That((await Submit(bad)).StatusCode==HttpStatusCode.UnprocessableEntity,"Invalid internship schedule rejected: "+change.Item1);
        }
        c.That(await State()==before,"Rejected schedules leave dates/status/audit unchanged");
        c.That((await Submit(original)).StatusCode==HttpStatusCode.UnprocessableEntity,"Unchanged schedule cannot append a misleading audit");
        var oldStatus=await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(actor,null,1));
        var statusVersion=oldStatus.Rows.Single(r=>r.Id==id).Version;
        var protectedBefore=await app.ReadAsync(async db=>JsonSerializer.Serialize(await db.InternshipPositions.Where(p=>p.InternshipRoundId==id).Select(p=>new{p.PositionId,p.Deadline,p.Quota,p.ApprovalStatus}).ToArrayAsync()));
        var valid=Values(initial);valid["RegistrationEnd"]=initial.RegistrationEnd!.Value.AddDays(1).ToString("s");
        c.That(Checks.Redirect(await Submit(valid)),"Admin can extend an Open internship round through the normal form");
        var after=await Current();
        c.That(after.Current!.Status=="Open"&&after.Current.Name==initial.Current!.Name&&after.Start==initial.Start&&after.End==initial.End,"Adjustment preserves round identity/status and unchanged internship dates");
        c.That(after.RegistrationEnd==DateTime.Parse(valid["RegistrationEnd"]),"Local Vietnam registration time round-trips without timezone drift");
        var audit=await app.ReadAsync(db=>db.AuditLogs.Where(l=>l.EntityName=="InternshipRound"&&l.EntityId==id.ToString()&&l.ActionType=="Internship.RoundScheduleAdjusted").Select(l=>l.DetailDescription).SingleAsync());
        using var auditData=JsonDocument.Parse(audit!);var auditRoot=auditData.RootElement;
        c.That(auditRoot.TryGetProperty("Before",out _)&&auditRoot.TryGetProperty("After",out _)&&auditRoot.GetProperty("Reason").GetString()==valid["Reason"]&&auditRoot.GetProperty("TimeZone").GetString()=="UTC+7","Append-only audit contains dates before/after, reason and timezone");
        var protectedAfter=await app.ReadAsync(async db=>JsonSerializer.Serialize(await db.InternshipPositions.Where(p=>p.InternshipRoundId==id).Select(p=>new{p.PositionId,p.Deadline,p.Quota,p.ApprovalStatus}).ToArrayAsync()));
        c.That(protectedBefore==protectedAfter,"Round schedule adjustment never changes position deadlines, quotas or approvals");
        c.That((await Submit(original)).StatusCode==HttpStatusCode.Conflict,"Stale schedule cannot overwrite a newer adjustment");
        var back=Values(initial);back["Version"]=after.Version;
        c.That(Checks.Redirect(await Submit(back)),"Fresh form may deliberately restore previous dates with a new audit");
        c.That((await Submit(original)).StatusCode==HttpStatusCode.Conflict,"Audit revision prevents reusing a schedule token after date restoration");
        c.That((await Checks.Post(admin,root,root+"/SetStatus/"+id,new(){["Version"]=statusVersion,["Decision"]="InProgress"})).StatusCode==HttpStatusCode.Conflict,"Old status token also stays invalid after schedule restoration");
        var current=await Current();var rollbackBefore=await State();
        await app.ReadAsync(db=>db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_internship_schedule_audit BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Internship.RoundScheduleAdjusted' BEGIN SELECT RAISE(ABORT,'isolated schedule audit failure'); END;"));
        var failure=Values(current);failure["RegistrationEnd"]=current.RegistrationEnd!.Value.AddDays(1).ToString("s");
        c.That((await Submit(failure)).StatusCode==HttpStatusCode.Conflict,"Audit failure returns a controlled error");
        c.That(await State()==rollbackBefore,"Audit failure rolls back the entire schedule change");
        await app.ReadAsync(db=>db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_internship_schedule_audit"));
        await app.ReadAsync(async db=>{var round=await db.InternshipRounds.SingleAsync(r=>r.InternshipRoundId==id);round.Status="Closed";await db.SaveChangesAsync();return 0;});
        c.That((await admin.GetAsync(url)).StatusCode==HttpStatusCode.Conflict,"Closed internship schedule is read-protected");
        var closed=await State();
        c.That((await admin.PostAsync(url,Checks.Form(new Dictionary<string,string>(Values(current)){["__RequestVerificationToken"]=Checks.Token(html)}))).StatusCode==HttpStatusCode.Conflict,"Closed internship schedule cannot be updated by a saved form");
        c.That(await State()==closed,"Closed round and audit history are preserved");
    }
}

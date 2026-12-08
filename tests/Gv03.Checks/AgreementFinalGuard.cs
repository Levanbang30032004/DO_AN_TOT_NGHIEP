using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task AgreementFinalGuard()
    {
        var result=Path.Combine(AgreementFolder,"final-write-guard.json");if(File.Exists(result))throw new InvalidOperationException("Focused check already passed; do not repeat");
        var fixture=ReadAgreementFixture();var connection=AgreementConnection();var before=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(AgreementFolder,"existing-before.json")))!;using var app=AgreementApp(connection,fixture.BusinessUtc);var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB04 GUARD "+label);}
        using var scope=app.Services.CreateScope();var sp=scope.ServiceProvider;var agreements=sp.GetRequiredService<ThesisAgreementService>();var topics=sp.GetRequiredService<ThesisTopicService>();var db=sp.GetRequiredService<DoAnDbContext>();
        var existing=await db.ThesisGroups.AsNoTracking().Where(g=>g.ThesisRoundId==fixture.OwnerRound&&g.GroupName=="[FIXLAB04 GUARD] Fresh transaction read").Select(g=>(int?)g.GroupId).SingleOrDefaultAsync();
        var group=existing??await sp.GetRequiredService<ThesisGroupService>().CreateAsync(new(){RoundId=fixture.OwnerRound!.Value,Name="[FIXLAB04 GUARD] Fresh transaction read",GroupType="Individual"},fixture.NativeStudent);
        db.ChangeTracker.Clear(); // Creation redirects to a fresh HTTP request; reload trigger-filled supervisor.
        var page=await agreements.DetailsAsync(group,new(fixture.Lecturer,"Lecturer"));await topics.SaveForGroupAsync(group,new(){Version=page.Version,Title="[FIXLAB04 GUARD] Đối chiếu trước xác nhận",Description="Nội dung tổng hợp kiểm đọc lại nguồn dưới khóa giao dịch."},new(fixture.Lecturer,"Lecturer"));
        page=await agreements.DetailsAsync(group,new(fixture.Admin,"Admin"));var topic=await topics.DetailsAsync(page.TopicId!.Value,new(fixture.Admin,"Admin"));
        await topics.ReviewAsync(topic.Id,new(){Version=topic.Version,Decision="Approved"},new(fixture.Admin,"Admin"));Check((await agreements.DetailsAsync(group,new(fixture.Admin,"Admin"))).TopicStatus=="Approved","review succeeds after a previously loaded group/topic in the same request scope");
        app.Clock.Advance(TimeSpan.FromDays(3));page=await agreements.DetailsAsync(group,new(fixture.Admin,"Admin"));await agreements.FinalizeAsync(group,new(){Version=page.Version},new(fixture.Admin,"Admin"),sp.GetRequiredService<ThesisAssignmentService>());
        Check((await agreements.DetailsAsync(group,new(fixture.Admin,"Admin"))).Official,"finalization rereads under existing assignment locks after cached details");
        Check(await db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==fixture.OwnerRound&&e.SupervisorLecturerId!=null)==24,"official supervisors remain unchanged");
        using var owner=JsonDocument.Parse(File.ReadAllText(Path.Combine(AgreementFolder,"owner-group.json")));var ownerGroup=owner.RootElement.GetProperty("Group").GetInt32();Check(!await db.ThesisRegistrations.AnyAsync(r=>r.GroupId==ownerGroup),"owner Student group remains blank for direct acceptance");
        await VerifyExistingAsync(connection,before);Check(true,"all rows existing before FIXLAB-04 remain preserved");
        File.WriteAllText(result,JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Round=fixture.OwnerRound,GuardGroup=group,OwnerGroupUntouched=true},new JsonSerializerOptions{WriteIndented=true}));
        var ready=JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(File.ReadAllText(Path.Combine(AgreementFolder,"owner-ready.json")))!;ready["OfficialTopics"]=JsonSerializer.SerializeToElement(1);ready["Topics"]=JsonSerializer.SerializeToElement(1);File.WriteAllText(Path.Combine(AgreementFolder,"owner-ready.json"),JsonSerializer.Serialize(ready,new JsonSerializerOptions{WriteIndented=true}));
    }
}

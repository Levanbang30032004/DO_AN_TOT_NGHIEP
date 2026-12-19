using System.Net;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;

internal static partial class Entry
{
    private static async Task StudentTopicChecks()
    {
        var connection=AgreementConnection();
        var before=await CaptureExistingAsync(connection);
        var round=await WorkflowPrepareThesis("[TEST STUDENT TOPIC "+Guid.NewGuid().ToString("N")[..10]+"]");
        using var app=AgreementApp(connection);
        var fixture=JsonSerializer.Deserialize<WorkflowFixture>(
            File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-fixture.json")))!;
        var enrolled=await app.ReadAsync(async db=>await db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId==round)
            .Include(e=>e.Student).ThenInclude(s=>s.StudentNavigation).OrderBy(e=>e.EnrollmentId).ToArrayAsync());
        var student=enrolled.Single(e=>e.SupervisorLecturerId!=null);
        var studentActor=new ThesisActor(student.StudentId,"Student");
        var lecturer=new ThesisActor(student.SupervisorLecturerId!.Value,"Lecturer");
        var admin=new ThesisActor(fixture.Admin,"Admin");
        async Task<T> Use<S,T>(Func<S,Task<T>> action) where S:notnull
        {
            using var scope=app.Services.CreateScope();
            return await action(scope.ServiceProvider.GetRequiredService<S>());
        }
        var group=await Use<ThesisGroupService,int>(s=>s.CreateAsync(new(){RoundId=round,Name="Nhóm cá nhân kiểm thử",GroupType="Individual"},student.StudentId));
        Task<ThesisAgreementDetails> Page(ThesisActor actor)=>Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,actor));
        var checks=0;
        void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
            checks++;
            Console.WriteLine("PASS STUDENT TOPIC "+message);
        }
        async Task Reject(Func<Task> action,int status,string message)
        {
            try{await action();}
            catch(ThesisWorkflowException error) when(error.Status==status){Check(true,message);return;}
            throw new InvalidOperationException("Expected rejection: "+message);
        }
        using var logins=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");
        var email=student.Student.StudentNavigation.Email;
        var password=logins.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).SingleOrDefault(row=>row.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString();
        using var client=app.CreateClient(new(){BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
        using var login=await Checks.LoginInto(client,email,password);
        Check(Checks.Redirect(login),"sign in as the synthetic student");
        using var old=await client.GetAsync($"/Student/Thesis/Preferences/{group}");
        var route=$"/Student/ThesisAgreement/Group/{group}";
        Check(Checks.Redirect(old)&&old.Headers.Location?.ToString()==route,"the old menu opens the direct entry form");
        var html=await client.GetStringAsync(route);
        Check(html.Contains("Gửi đề xuất cho GVHD",StringComparison.Ordinal)&&!html.Contains("FirstTopicId",StringComparison.Ordinal),"the page renders text fields instead of topic selectors");
        var proposed=new ThesisAgreementForm{Version=Checks.Field(html,"Version"),Title="Đề tài nhập từ biểu mẫu",Description="Nội dung tổng hợp để kiểm thử luồng nhập đề tài.",Technologies="ASP.NET Core"};
        using var invalid=await client.PostAsync(route+"/Propose",Checks.Form(("__RequestVerificationToken",Checks.Token(html)),("Version",proposed.Version),("Title"," "),("Description",proposed.Description)));
        Check(invalid.StatusCode==HttpStatusCode.UnprocessableEntity&&!(await Page(admin)).TopicId.HasValue,"invalid content does not create a topic");
        using var saved=await client.PostAsync(route+"/Propose",Checks.Form(("__RequestVerificationToken",Checks.Token(html)),("Version",proposed.Version),("Title",proposed.Title),("Description",proposed.Description),("Technologies",proposed.Technologies)));
        Check(Checks.Redirect(saved),"submit free text through MVC");
        var draft=await Page(lecturer);
        Check(draft.AwaitingSupervisorReview&&draft.CanRecord&&draft.Title==proposed.Title&&!(await Page(admin)).CanReview,
            "only the assigned lecturer can forward the student proposal to Admin");
        await Reject(()=>Page(new(fixture.Outsider,"Lecturer")),404,"another lecturer cannot read the group");
        await Reject(()=>Use<ThesisTopicService,int>(s=>s.ProposeForGroupAsync(group,proposed,studentActor)),409,"repeated stale submission creates no duplicate");
        await Reject(async()=>await Use<ThesisRegistrationService,int>(s=>s.SaveAsync(group,new(){Version=draft.GroupVersion!,FirstTopicId=1},studentActor)),409,
            "legacy preference submission cannot replace the proposal");
        proposed.Version=draft.Version;proposed.Description+=" Bổ sung mục tiêu kiểm thử.";
        await Use<ThesisTopicService,int>(s=>s.ProposeForGroupAsync(group,proposed,studentActor));
        var updated=await Page(lecturer);
        Check(updated.TopicId==draft.TopicId&&updated.RegistrationId==draft.RegistrationId&&updated.Description==proposed.Description,"the student updates the same proposal");
        proposed.Version=updated.Version;
        await Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposed,lecturer));
        var review=await Page(admin);
        Check(review.TopicId==draft.TopicId&&review.RegistrationId==draft.RegistrationId&&!review.AwaitingSupervisorReview&&review.CanReview&&!(await Page(studentActor)).CanPropose,
            "lecturer confirmation reuses the records and locks student edits");
        using(var scope=app.Services.CreateScope())
        {
            var topics=scope.ServiceProvider.GetRequiredService<ThesisTopicService>();
            var actor=new ThesisTopicActor(admin.UserId,admin.Role);
            var topic=await topics.DetailsAsync(review.TopicId!.Value,actor);
            await topics.ReviewAsync(topic.Id,new(){Version=topic.Version,Decision="Approved",Note="Kiểm thử dữ liệu tổng hợp."},actor);
        }
        Check(!(await Page(admin)).CanFinalize,"content approval respects the official finalization date");
        app.Clock.Advance(TimeSpan.FromDays(7));
        using(var scope=app.Services.CreateScope())
        {
            var agreement=scope.ServiceProvider.GetRequiredService<ThesisAgreementService>();
            var current=await agreement.DetailsAsync(group,admin);
            await agreement.FinalizeAsync(group,new(){Version=current.Version},admin,scope.ServiceProvider.GetRequiredService<ThesisAssignmentService>());
        }
        var final=await Page(studentActor);
        Check(final.Official&&final.SupervisorId==lecturer.UserId&&final.Title==proposed.Title,"the same proposal becomes official under the original lecturer");
        await VerifyExistingAsync(connection,before);
        Console.WriteLine($"Passed: {checks}, Failed: 0; isolated Development SQL fixture #{round}");
    }
}

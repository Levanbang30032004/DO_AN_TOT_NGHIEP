using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static IFormFile JourneyFile(bool zip = false)
    {
        var stream = new MemoryStream();
        if (zip)
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            using var writer = new StreamWriter(archive.CreateEntry("README.txt").Open());
            writer.Write("Synthetic source fixture only.");
        }
        else stream.Write(Encoding.ASCII.GetBytes("%PDF-1.7\nSynthetic journey fixture\n%%EOF"));
        stream.Position = 0;
        return new FormFile(stream, 0, stream.Length, zip ? "Source" : "File", zip ? "source.zip" : "report.pdf") {
            Headers = new HeaderDictionary(), ContentType = zip ? "application/zip" : "application/pdf"
        };
    }

    private static async Task CompleteJourneys(TestApp app, Checks c, Fixture f)
    {
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now.AddHours(7));
        var term = await app.ReadAsync(db => db.AcademicTerms.Select(t => t.TermId).FirstAsync());
        var adminActor = new InternshipActor(f.Admin, AppRoles.Admin);
        var studentActor = new InternshipActor(f.Student, AppRoles.Student);
        var employerActor = new InternshipActor(f.Employer, AppRoles.Employer);
        var lecturerActor = new InternshipActor(f.Teacher, AppRoles.Lecturer);
        using var admin = await c.Login("admin"); using var student = await c.Login("student");
        using var employer = await c.Login("employer"); using var teacher = await c.Login("lecturer");
        using var reviewer = await c.Login("reviewer"); using var peer = await c.Login("peer");

        // Each business record below is created through the real service. No completed
        // placement, report, group, evaluation or publication is inserted as a fixture.
        var round = await Use<InternshipRoundService, int>(app, s => s.SaveAsync(0, new() {
            Name="Complete internship journey",TermId=term,DepartmentId=f.Department,
            RegistrationStart=now.AddDays(-1).AddHours(7),RegistrationEnd=now.AddDays(7).AddHours(7),Start=today,End=today.AddDays(30)
        }, adminActor));
        var roundVersion = (await Use<InternshipRoundService, InternshipPage<InternshipRoundRow>>(app, s => s.ListAsync(adminActor,"Complete internship journey",1))).Rows.Single().Version;
        await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(round,new() {Version=roundVersion,Decision="Open"},adminActor));
        var position = await Use<InternshipRecruitmentService,int>(app,s=>s.SaveAsync(0,new() {
            RoundId=round,Title="Complete internship position",Description="Synthetic role",Requirements="Synthetic requirements",Quota=2,Deadline=now.AddDays(6).AddHours(7)
        },employerActor));
        var positionDetails = await Use<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(position,adminActor));
        c.That(positionDetails.Position.Status=="Pending","Journey: Employer position starts Pending");
        await Use<InternshipRecruitmentService,int>(app,s=>s.ReviewAsync(position,new() {Version=positionDetails.Position.Version,Decision="Approved"},adminActor));
        c.That((await student.GetAsync("/Student/Internships/Apply/"+position)).StatusCode==HttpStatusCode.OK,"Journey: Student can open newly approved application form");
        var application = await Use<InternshipRecruitmentService,int>(app,s=>s.ApplyAsync(position,new() {Cv=JourneyFile(),CoverLetter="Synthetic application"},studentActor));
        var applications = await Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(employerActor,null,round,1));
        var accept = await Checks.Post(employer,"/Employer/Internships/Applications","/Employer/Internships/Decide/"+application,new() {
            ["Version"]=applications.Rows.Single().Version,["Decision"]="Confirmed"
        });
        c.That(Checks.Redirect(accept),"Journey: actual Employer acceptance POST creates the placement");
        var placement = (await Use<InternshipPlacementService,InternshipPage<InternshipPlacementRow>>(app,s=>s.ListAsync(adminActor,null,round,1))).Rows.Single();
        await Use<InternshipPlacementService,int>(app,s=>s.AssignAsync(placement.Id,new() {Version=placement.Version,LecturerId=f.Teacher},adminActor));
        await Use<InternshipPlacementService,int>(app,s=>s.AddDiaryAsync(placement.Id,new() {Week=1,Start=today,End=today,Tasks="Synthetic work",Results="Synthetic result"},studentActor));
        var details = await Use<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(placement.Id,employerActor));
        await Use<InternshipPlacementService,int>(app,s=>s.ReviewDiaryAsync(details.Diaries.Single().Id,new() {Version=details.Diaries.Single().Version,Note="Synthetic confirmation",Confirm=true},employerActor));
        var report = await Use<InternshipPlacementService,int>(app,s=>s.SubmitReportAsync(placement.Id,new() {Type="Final",File=JourneyFile(),Note="Synthetic final"},studentActor));
        details = await Use<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(placement.Id,lecturerActor));
        await Use<InternshipPlacementService,int>(app,s=>s.ReviewReportAsync(report,new() {Version=details.Reports.Single().Version,Note="Synthetic approved final"},lecturerActor));
        c.That((await student.GetAsync("/InternshipFiles/report/"+report)).StatusCode==HttpStatusCode.OK,"Journey: newly submitted/reviewed internship report is downloadable by its owner");
        await JourneyGrade(app,c,employer,f.Employer,AppRoles.Employer,"Enterprise","InternshipStudent",placement.Id,8);
        await JourneyGrade(app,c,teacher,f.Teacher,AppRoles.Lecturer,"InternshipLecturer","InternshipStudent",placement.Id,6);
        await JourneyPublish(c,admin,student,"Internship",placement.Id,"7,20");
        c.That(await app.ReadAsync(db=>db.InternshipPlacements.AnyAsync(p=>p.PlacementId==placement.Id && p.ApplicationId==application && p.FinalScore==7.2m)),
            "Journey: posting, application, acceptance, diary, final report, two grades and publication refer to the same internship placement");

        var thesisAdmin = new ThesisActor(f.Admin,AppRoles.Admin);
        var thesisStudent = new ThesisActor(f.Student,AppRoles.Student);
        var thesisTeacher = new ThesisActor(f.Teacher,AppRoles.Lecturer);
        var tr = await Use<ThesisRoundService,int>(app,s=>s.SaveAsync(0,new() {
            Name="Complete thesis journey",TermId=term,DepartmentId=f.Department,MaxGroupSize=3,
            TopicProposalEnd=now.AddMinutes(1).AddHours(7),RegistrationStart=now.AddMinutes(2).AddHours(7),RegistrationEnd=now.AddMinutes(3).AddHours(7),DefenseDate=today.AddDays(40)
        },new(f.Admin,AppRoles.Admin)));
        var topic = await Use<ThesisTopicService,int>(app,s=>s.SaveAsync(0,new() {ThesisRoundId=tr,Title="Complete thesis topic",Description="Synthetic thesis",MaxGroupCount=2,MaxStudentsPerGroup=3},new(f.Teacher,AppRoles.Lecturer)));
        var topicDetails = await Use<ThesisTopicService,ThesisTopicDetails>(app,s=>s.DetailsAsync(topic,new(f.Admin,AppRoles.Admin)));
        await Use<ThesisTopicService,int>(app,async s=>{await s.ReviewAsync(topic,new() {Version=topicDetails.Version,Decision="Approved"},new(f.Admin,AppRoles.Admin));return topic;});
        var advance = TimeSpan.FromMinutes(2)+TimeSpan.FromSeconds(1);
        app.Clock.Advance(advance);
        try
        {
            var edit = await Use<ThesisRoundService,ThesisRoundForm>(app,s=>s.EditAsync(tr,new(f.Admin,AppRoles.Admin)));
            await Use<ThesisRoundService,int>(app,s=>s.SetStatusAsync(tr,new() {Version=edit.Version!,Decision="Open"},new(f.Admin,AppRoles.Admin)));
            var group = await Use<ThesisGroupService,int>(app,s=>s.CreateAsync(new() {RoundId=tr,Name="Complete thesis team",GroupType="Group"},f.Student));
            var groupDetails = await Use<ThesisGroupService,ThesisGroupDetails>(app,s=>s.DetailsAsync(group,f.Student));
            await Use<ThesisGroupService,int>(app,s=>s.InviteAsync(group,new() {Version=groupDetails.Version,StudentCode="PEER"},f.Student));
            var invitation = (await Use<ThesisGroupService,ThesisGroupPage>(app,s=>s.ListAsync(f.Peer,tr,1))).Invitations.Single();
            await Use<ThesisGroupService,int>(app,s=>s.RespondAsync(group,new() {Version=invitation.Version},f.Peer,true));
            app.UseAcceptedThesisEnrollments=true; // Explicit, synthetic accepted course enrollments for this positive journey only.
            var preferences = await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(group,thesisStudent));
            c.That(preferences.CanSave,"Journey: active representative with eligible peer can submit preferences");
            var savePreferences = await Checks.Post(student,"/Student/Thesis/Preferences/"+group,"/Student/Thesis/Preferences/"+group,new() {
                ["Version"]=preferences.Version,["FirstTopicId"]=topic.ToString()
            });
            c.That(Checks.Redirect(savePreferences),"Journey: actual preference POST succeeds for the newly created group");
            app.Clock.Advance(TimeSpan.FromMinutes(1));advance+=TimeSpan.FromMinutes(1);
            preferences = await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(group,thesisAdmin));
            await Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(group,new() {Version=preferences.Version,RegistrationId=preferences.Wishes.Single().Id,SupervisorId=f.Teacher,ReviewerId=f.Reviewer},thesisAdmin));
            var milestones = await Use<ThesisMilestoneService,ThesisMilestonePage>(app,s=>s.ListAsync(tr,thesisAdmin));
            await Use<ThesisMilestoneService,int>(app,s=>s.SaveAsync(tr,0,new() {Version=milestones.Version,Name="Complete final milestone",Order=1,DueDate=now.AddDays(20).AddHours(7)},thesisAdmin));
            var roundRow = (await Use<ThesisRoundService,ThesisRoundPage>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),"Complete thesis journey",null,1))).Rows.Single();
            await Use<ThesisRoundService,int>(app,s=>s.SetStatusAsync(tr,new() {Version=roundRow.Version,Decision="InProgress"},new(f.Admin,AppRoles.Admin)));
            var reports = await Use<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(group,thesisStudent));
            await Use<ThesisReportService,int>(app,s=>s.SubmitAsync(group,new() {Version=reports.Version,MilestoneId=reports.Milestones.Single().Id,Report=JourneyFile(),Source=JourneyFile(true),WorkCompleted="Synthetic work",Difficulties="None",NextPlan="Synthetic handover"},thesisStudent));
            reports = await Use<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(group,thesisTeacher));
            await Use<ThesisReportService,int>(app,s=>s.FeedbackAsync(group,reports.Reports.Single().Id,new() {Version=reports.Reports.Single().VersionToken,Decision="Approved",Content="Synthetic approval"},thesisTeacher));
            c.That((await peer.GetStringAsync("/Student/Thesis/Reports/"+group)).Contains("Synthetic work"),"Journey: one representative submission is readable by the same group's peer");
            await JourneyGrade(app,c,teacher,f.Teacher,AppRoles.Lecturer,"ThesisSupervisor","ThesisGroup",group,8);
            await JourneyGrade(app,c,reviewer,f.Reviewer,AppRoles.Lecturer,"ThesisReviewer","ThesisGroup",group,6);
            var member = await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==group && m.StudentId==f.Student).Select(m=>m.GroupMemberId).SingleAsync());
            await JourneyPublish(c,admin,student,"Thesis",member,"7,00");
            c.That(await app.ReadAsync(db=>db.ThesisSubmissions.CountAsync(s=>s.GroupId==group))==1 && (await peer.GetAsync("/Student/Results/Thesis/"+member)).StatusCode==HttpStatusCode.NotFound,
                "Journey: proposal, approval, group/invite, preferences, matching, shared final report, grading and publication remain connected and preserve individual result access");
        }
        finally { app.Clock.Advance(-advance); }
    }

    private static async Task JourneyGrade(TestApp app,Checks c,HttpClient client,int actor,string role,string type,string target,int id,decimal score)
    {
        var template = await app.ReadAsync(db=>db.RubricTemplates.Where(t=>t.EvaluatorType==type && t.IsActive).Select(t=>t.TemplateId).SingleAsync());
        var form = await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(template,target,id,null,new(actor,role)));
        var fields = new Dictionary<string,string> { ["TemplateId"]=template.ToString(),["Target"]=target,["TargetId"]=id.ToString(),["Version"]=form.Version };
        for(var i=0;i<form.Scores.Count;i++) { fields[$"Scores[{i}].CriteriaId"]=form.Scores[i].CriteriaId.ToString();fields[$"Scores[{i}].Score"]=score.ToString(CultureInfo.InvariantCulture); }
        var root="/"+role+"/Evaluations";
        var response=await Checks.Post(client,root+"/Grade?templateId="+template+"&target="+target+"&targetId="+id,root+"/Grade",fields);
        c.That(Checks.Redirect(response),"Journey: actual rubric Grade POST succeeds for "+type);
    }

    private static async Task JourneyPublish(Checks c,HttpClient admin,HttpClient student,string module,int id,string expected)
    {
        var preview="/Admin/FinalResults/Preview/"+module+"/"+id;
        var html=await admin.GetStringAsync(preview);
        var response=await Checks.Post(admin,preview,"/Admin/FinalResults/Publish/"+module+"/"+id,new() { ["Token"]=Checks.Field(html,"Token") });
        c.That(Checks.Redirect(response),"Journey: actual Admin publication POST succeeds for "+module);
        var result="/Student/Results/"+module+"/"+id;
        html=await student.GetStringAsync(result);
        c.That(html.Contains("data-published-final") && html.Contains(expected),"Journey: Student reads the computed "+module+" final from the same journey");
        var download=await student.GetAsync(result+"/Download");
        c.That(download.StatusCode==HttpStatusCode.OK && download.Content.Headers.ContentType?.MediaType=="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Journey: Student downloads their newly published "+module+" result");
    }
}

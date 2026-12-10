using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string ProgressFolder=>Path.GetFullPath(".qa/test-results/fixlab08");
    private sealed record ProgressFixture(int Admin,int Lecturer,int OtherLecturer,int Employer,int OtherEmployer,int Student,int NativeStudent,int Placement,int NativePlacement,int Pending,int Round,int Group,int Leader,int Individual,int MultiGroup,int MultiLeader,int Member,int NoTopic,DateTimeOffset BusinessUtc);
    private static ProgressFixture ProgressFixtureRead()=>JsonSerializer.Deserialize<ProgressFixture>(File.ReadAllText(Path.Combine(ProgressFolder,"fixture.json")))!;
    private static TestApp ProgressApp(string connection,DateTimeOffset now)
    {
        var app=RecruitmentApp(connection,now);app.SessionCookieName="DoAnTotNghiep.FIXLAB08.Trial.Session";
        app.AdditionalConfiguration["Internship:Preferences:Enabled"]="false";
        // Reuse the approved private report stores, not a new business store.
        app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.Combine(AgreementFolder,"thesis-files");
        return app;
    }
    private static Dictionary<string,string> ProgressFiles()
    {
        var roots=new[]{Path.Combine(PreferenceFolder,"private-files"),Path.Combine(PreferenceFolder,"private-keys"),Path.Combine(AgreementFolder,"thesis-files"),Path.GetFullPath(".qa/test-results/fixlab03-workflow-20261208/private-supervision"),Path.GetFullPath(".qa/test-results/fixlab03-workflow-20261208/private-keys")};
        return roots.Where(Directory.Exists).SelectMany(root=>Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)).Where(p=>!p.EndsWith(".lock",StringComparison.OrdinalIgnoreCase)).ToDictionary(Path.GetFullPath,p=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))));
    }
    private static async Task ProgressPrepare()
    {
        Directory.CreateDirectory(ProgressFolder);var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        foreach(var item in new[]{("existing-before.json",connection),("main-before.json",new MainLoginFactory(Directory.GetCurrentDirectory()).Connection)})if(!File.Exists(Path.Combine(ProgressFolder,item.Item1)))File.WriteAllText(Path.Combine(ProgressFolder,item.Item1),JsonSerializer.Serialize(await CaptureExistingAsync(item.Item2)));
        var oldFiles=Path.Combine(ProgressFolder,"old-files.json");if(!File.Exists(oldFiles))File.WriteAllText(oldFiles,JsonSerializer.Serialize(ProgressFiles()));
        if(File.Exists(Path.Combine(ProgressFolder,"fixture.json"))){Console.WriteLine("FIXLAB08 existing prepared fixture retained");return;}
        var old=RecruitmentFixtureRead();var date=old.BusinessUtc.AddDays(8);using var app=ProgressApp(connection,date);
        var internship=await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.InternshipRoundId==old.Round).Select(p=>new{p.PlacementId,p.StudentId,p.Status}).ToArrayAsync());
        var multi=await RecruitmentUse<ExecutionProgressService,ExecutionRow?>(app,async s=>(await s.ListAsync(new(){Module="Thesis",RoundId=108},old.Admin,"Admin",true)).Rows.FirstOrDefault(r=>r.CanExecute&&r.Students.Length>1&&r.SubmittedUnits==0));
        if(multi==null)throw new InvalidOperationException("Need existing official multi-member group; never change old assignments to force a fixture");
        var members=await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==multi.Id&&m.MemberStatus=="Active").Select(m=>new{m.StudentId,m.MemberRole}).ToArrayAsync());
        var f=new ProgressFixture(old.Admin,old.Teachers[0],old.Teachers[1],old.Employer,old.OtherEmployer,old.Student,old.NativeStudents[0],internship.Single(p=>p.StudentId==old.Student).PlacementId,internship.Single(p=>p.StudentId==old.NativeStudents[0]).PlacementId,internship.Single(p=>p.Status=="PendingApproval").PlacementId,old.Round,89,686,90,multi.Id,members.Single(m=>m.MemberRole=="Leader").StudentId,members.First(m=>m.MemberRole!="Leader").StudentId,91,date);
        File.WriteAllText(Path.Combine(ProgressFolder,"fixture.json"),JsonSerializer.Serialize(f,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine($"FIXLAB08 reuse round{f.Round}, placements{f.Placement}/{f.NativePlacement}, groups{f.Group}/{f.Individual}/{f.MultiGroup}; original SQL and files protected");
    }
    private static IFormFile ProgressZip()
    {
        using var bytes=new MemoryStream();using(var zip=new ZipArchive(bytes,ZipArchiveMode.Create,true)){using var writer=new StreamWriter(zip.CreateEntry("README.txt").Open());writer.Write("FIXLAB08 synthetic source evidence");}
        var data=bytes.ToArray();return new FormFile(new MemoryStream(data),0,data.Length,"Source","ma-nguon.zip"){Headers=new HeaderDictionary(),ContentType="application/zip"};
    }
    private static async Task ProgressNative()
    {
        var receipt=Path.Combine(ProgressFolder,"native.json");if(File.Exists(receipt)){Console.WriteLine("FIXLAB08 native evidence retained; no repeat writes");return;}
        var f=ProgressFixtureRead();var connection=AgreementConnection();using var app=ProgressApp(connection,f.BusinessUtc);var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB08 "+label);}
        Task<T> Use<S,T>(Func<S,Task<T>> work)where S:notnull=>RecruitmentUse(app,work);
        async Task Reject(Func<Task> work,int status,string label){try{await work();throw new InvalidOperationException("Expected rejection: "+label);}catch(InternshipRuleException e){Check(e.Status==status,label);}catch(ThesisWorkflowException e){Check(e.Status==status,label);}}
        Task<ExecutionRow> Row(string module,int id,int user,string role)=>Use<ExecutionProgressService,ExecutionRow>(s=>s.DetailsAsync(module,id,user,role));
        var nativeLecturer=await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.NativePlacement).Select(p=>p.SupervisorLecturerId!.Value).SingleAsync());
        var otherLecturer=nativeLecturer==f.Lecturer?f.OtherLecturer:f.Lecturer;
        var diary=await app.ReadAsync(db=>db.InternshipDiaries.Where(d=>d.PlacementId==f.NativePlacement&&d.TasksPerformed.StartsWith("FIXLAB08 native diary evidence")).Select(d=>(int?)d.DiaryId).SingleOrDefaultAsync())??0;
        ExecutionRow row=null!;
        if(diary==0){
        foreach(var days in new[]{1,7,8,15,31}){var start=new DateOnly(2026,12,9);var weeks=InternshipCalendar.Weeks(start,start.AddDays(days-1));Check(weeks.Count==(days+6)/7&&weeks[^1].End==start.AddDays(days-1)&&weeks.SelectMany(w=>Enumerable.Range(w.Start.DayNumber,w.End.DayNumber-w.Start.DayNumber+1)).Distinct().Count()==days,"inclusive calendar "+days+" days / partial final week");}
        row=await Row("Internship",f.NativePlacement,f.NativeStudent,"Student");Check(row.TotalUnits==5&&row.CurrentWeek==2&&row.Tasks.Count(t=>t.Kind=="Diary")==5&&row.Tasks.Where(t=>t.Kind=="Diary").All(t=>t.Status!="Overdue"&&t.Due==null),"past unsubmitted diary week is not assigned an invented deadline");
        Check(row.Tasks.First(t=>t.Kind=="Diary").Status=="NotSubmitted"&&row.Tasks.Last(t=>t.Kind=="Diary").Status=="Future","timeline distinguishes prior unsubmitted and future periods");
        await Reject(()=>Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(f.Pending,new(f.Employer,"Employer"))),404,"Employer cannot read execution of pending reception");
        var pendingStudent=await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.Pending).Select(p=>p.StudentId).SingleAsync());
        await Reject(()=>Use<InternshipPlacementService,InternshipDiaryForm>(s=>s.NewDiaryFormAsync(f.Pending,1,new(pendingStudent,"Student"))),409,"pending Student cannot open diary submission");
        await Reject(()=>Use<InternshipPlacementService,InternshipDiaryForm>(s=>s.NewDiaryFormAsync(f.NativePlacement,4,new(f.NativeStudent,"Student"))),409,"future week cannot open a diary submission");
        var form=await Use<InternshipPlacementService,InternshipDiaryForm>(s=>s.NewDiaryFormAsync(f.NativePlacement,1,new(f.NativeStudent,"Student")));form.Tasks="FIXLAB08 native diary evidence";form.Results="Đã đối chiếu lịch tuần";form.Evidence=RecruitmentPdf("minh-chung.pdf");
        diary=await Use<InternshipPlacementService,int>(s=>s.AddDiaryAsync(f.NativePlacement,form,new(f.NativeStudent,"Student")));
        await Reject(()=>Use<InternshipPlacementService,int>(s=>s.AddDiaryAsync(f.NativePlacement,form,new(f.NativeStudent,"Student"))),409,"duplicate week cannot overwrite a submitted diary");
        }else Check(true,"resume scoped diary from first attempt; preserve existing content and audit instead of repeating writes");
        async Task<InternshipPlacementDetails> Placement()=>await Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(f.NativePlacement,new(f.NativeStudent,"Student")));
        var detail=await Placement();var d=detail.Diaries.Single(x=>x.Id==diary);
        await Reject(()=>Use<InternshipPlacementService,int>(s=>s.ReviewDiaryAsync(diary,new(){Version=d.Version,Note="Sai phạm vi"},new(otherLecturer,"Lecturer"))),404,"another lecturer cannot review the diary");
        await Use<InternshipPlacementService,int>(s=>s.ReviewDiaryAsync(diary,new(){Version=d.Version,Note="Bổ sung kết quả cụ thể FIXLAB08",RequireRevision=true},new(f.Employer,"Employer")));
        var edit=await Use<InternshipPlacementService,InternshipDiaryForm>(s=>s.EditDiaryFormAsync(diary,new(f.NativeStudent,"Student")));edit.Tasks+=" · Đã bổ sung nội dung";await Use<InternshipPlacementService,int>(s=>s.EditDiaryAsync(diary,edit,new(f.NativeStudent,"Student")));
        detail=await Placement();d=detail.Diaries.Single(x=>x.Id==diary);await Use<InternshipPlacementService,int>(s=>s.ReviewDiaryAsync(diary,new(){Version=d.Version,Note="Xác nhận nội dung FIXLAB08",Confirm=true},new(f.Employer,"Employer")));
        var history=await Use<InternshipPlacementService,IReadOnlyList<DiaryHistoryRow>>(s=>s.DiaryHistoryAsync(diary,new(f.NativeStudent,"Student")));
        Check(history.Any(x=>x.Tasks=="FIXLAB08 native diary evidence")&&history.Any(x=>x.Feedback?.Contains("Bổ sung kết quả")==true),"diary edit preserves previous content, evidence and historical feedback");
        await Reject(()=>Use<InternshipPlacementService,InternshipDiaryForm>(s=>s.EditDiaryFormAsync(diary,new(f.NativeStudent,"Student"))),409,"confirmed diary cannot reopen without a valid revision request");
        row=await Row("Internship",f.NativePlacement,f.NativeStudent,"Student");Check(row.ConfirmedUnits==1&&row.Percent==20&&!row.Ready&&!row.Appraised,"diary percentage counts confirmed weeks and does not imply appraisal or grades");
        var v1=await Use<InternshipPlacementService,int>(s=>s.SubmitReportAsync(f.NativePlacement,new(){Type="Outline",File=RecruitmentPdf("de-cuong.pdf"),Note="FIXLAB08 native v1"},new(f.NativeStudent,"Student")));
        detail=await Placement();var report=detail.Reports.Single(x=>x.Id==v1);
        await Use<InternshipPlacementService,int>(s=>s.ReviewReportAsync(v1,new(){Version=report.Version,Note="Cần bổ sung mục tiêu FIXLAB08",RequireRevision=true},new(f.Employer,"Employer")));
        var v2=await Use<InternshipPlacementService,int>(s=>s.SubmitReportAsync(f.NativePlacement,new(){Type="Outline",File=RecruitmentPdf("de-cuong-v2.pdf"),Note="FIXLAB08 đã bổ sung v2"},new(f.NativeStudent,"Student")));
        detail=await Placement();report=detail.Reports.Single(x=>x.Id==v2);await Use<InternshipPlacementService,int>(s=>s.ReviewReportAsync(v2,new(){Version=report.Version,Note="GVHD duyệt v2 FIXLAB08"},new(nativeLecturer,"Lecturer")));
        await Reject(()=>Use<InternshipPlacementService,int>(s=>s.ReviewReportAsync(v1,new(){Version=detail.Reports.Single(x=>x.Id==v1).Version,Note="Bản cũ"},new(nativeLecturer,"Lecturer"))),409,"historical report versions cannot be reviewed as current");
        row=await Row("Internship",f.NativePlacement,f.NativeStudent,"Student");Check(row.ReportsApproved==1&&row.Tasks.Single(t=>t.Title=="Đề cương").Versions.Count==2,"timeline displays actual report versions, feedback and separate report approval");
        await Reject(()=>Use<InternshipPlacementService,string>(s=>s.DownloadKeyAsync("report",v2,f.OtherEmployer,["Employer"])),404,"another company cannot download private report files");
        app.Clock.Advance(TimeSpan.FromDays(-20));var before=await Row("Internship",f.NativePlacement,f.NativeStudent,"Student");Check(before.CurrentWeek==null&&before.Tasks.Where(t=>t.Kind=="Diary"&&t.Versions.Count==0).All(t=>t.Start>InternshipCalendar.Today(app.Clock)||t.Status=="Confirmed"),"before-start calendar has no current week and future weeks have no submission link");app.Clock.Advance(f.BusinessUtc-app.Clock.GetUtcNow());
        var noTopic=await Row("Thesis",f.NoTopic,684,"Student");Check(!noTopic.CanExecute&&noTopic.WorkUrl==null&&noTopic.Tasks.Count==0,"unchot topic has no execution actions");
        var individual=await Row("Thesis",f.Individual,684,"Student");Check(individual.GroupType=="Cá nhân"&&individual.Students.Length==1,"individual thesis uses the existing one-member group");
        var teamLecturer=await app.ReadAsync(db=>db.ThesisGroups.Where(g=>g.GroupId==f.MultiGroup).Select(g=>g.SupervisorLecturerId!.Value).SingleAsync());
        var team=await Row("Thesis",f.MultiGroup,f.MultiLeader,"Student");Check(team.CanExecute&&team.Students.Length>1&&team.Percent==0,"existing multi-member official team can execute with a real milestone denominator");
        var page=await Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(f.MultiGroup,new(f.MultiLeader,"Student")));
        var first=page.Milestones[0];
        ThesisReportForm Submission(ThesisReportPage p,int milestone,bool final=false)=>new(){Version=p.Version,MilestoneId=milestone,WorkCompleted="FIXLAB08 hoàn thành nội dung theo mốc",Difficulties="Không có khó khăn trong dữ liệu tổng hợp",NextPlan="Tiếp tục hoàn thiện theo phản hồi GVHD",Report=RecruitmentPdf("bao-cao.pdf"),Source=final?ProgressZip():null};
        await Reject(()=>Use<ThesisReportService,int>(s=>s.SubmitAsync(f.MultiGroup,Submission(page,first.Id),new(f.Member,"Student"))),403,"active group member can view but cannot submit for the representative");
        await Use<ThesisReportService,int>(s=>s.SubmitAsync(f.MultiGroup,Submission(page,first.Id),new(f.MultiLeader,"Student")));
        page=await Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(f.MultiGroup,new(teamLecturer,"Lecturer")));var firstReport=page.Reports.Single();
        await Reject(()=>Use<ThesisReportService,int>(s=>s.FeedbackAsync(f.MultiGroup,firstReport.Id,new(){Version=firstReport.VersionToken,Decision="Approved",Content="Sai GVHD"},new(f.Lecturer,"Lecturer"))),404,"another lecturer cannot give thesis feedback");
        await Use<ThesisReportService,int>(s=>s.FeedbackAsync(f.MultiGroup,firstReport.Id,new(){Version=firstReport.VersionToken,Decision="NeedsRevision",Content="FIXLAB08 bổ sung bằng chứng theo mục tiêu"},new(teamLecturer,"Lecturer")));
        page=await Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(f.MultiGroup,new(f.MultiLeader,"Student")));await Use<ThesisReportService,int>(s=>s.SubmitAsync(f.MultiGroup,Submission(page,first.Id),new(f.MultiLeader,"Student")));
        foreach(var milestone in page.Milestones){
            var current=await Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(f.MultiGroup,new(f.MultiLeader,"Student")));
            if(milestone.Id!=first.Id)await Use<ThesisReportService,int>(s=>s.SubmitAsync(f.MultiGroup,Submission(current,milestone.Id,milestone.IsFinal),new(f.MultiLeader,"Student")));
            var feedback=await Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(f.MultiGroup,new(teamLecturer,"Lecturer")));var latest=feedback.Reports.Single(x=>x.MilestoneId==milestone.Id&&x.IsCurrent);
            await Use<ThesisReportService,int>(s=>s.FeedbackAsync(f.MultiGroup,latest.Id,new(){Version=latest.VersionToken,Decision="Approved",Content="FIXLAB08 GVHD xác nhận nội dung mốc"},new(teamLecturer,"Lecturer")));
        }
        team=await Row("Thesis",f.MultiGroup,teamLecturer,"Lecturer");Check(team.Ready&&team.Percent==100&&!team.Appraised&&team.Tasks.First().Versions.Count==2,"all approved milestones mean content-ready, preserve versions and do not auto-appraise");
        await Use<ExecutionProgressService,int>(s=>s.AppraiseAsync("Thesis",f.MultiGroup,new(){Version=team.Version,Reason="FIXLAB08 đối chiếu nội dung và minh chứng từng mốc"},teamLecturer,"Lecturer"));
        Check((await Row("Thesis",f.MultiGroup,f.Member,"Student")).Appraised,"GV05 appraisal is visible to each active team member without group grading");
        var all=await Use<ExecutionProgressService,ExecutionPage>(s=>s.ListAsync(new(){Module="Thesis",RoundId=108},f.Admin,"Admin",true));Check(all.Rows.Count(x=>x.Id==f.MultiGroup)==1&&all.Groups==all.Rows.Count(x=>x.Id>0),"Admin deduplicates shared group reports and distinguishes students/groups");
        var filtered=await Use<ExecutionProgressService,ExecutionPage>(s=>s.ListAsync(new(){Module="Internship",RoundId=f.Round,Search=row.Code},f.Admin,"Admin"));Check(filtered.Total==1&&filtered.FilteredStudents==1,"search counters use the full filtered scope before pagination");
        var bytes=await Use<ExecutionProgressService,byte[]>(s=>s.ExportAsync(new(){Module="Internship",RoundId=f.Round,Page=2},f.Admin,"Admin"));using(var book=new XLWorkbook(new MemoryStream(bytes))){Check(book.Worksheet(1).LastRowUsed()!.RowNumber()==28&&book.Worksheets.Count==2,"Excel worksheet contains all27 round records despite page2 and an explicit scope sheet");}
        var empty=await Use<ExecutionProgressService,byte[]>(s=>s.ExportAsync(new(){Module="Internship",RoundId=f.Round,Search="FIXLAB08-no-match"},f.Admin,"Admin"));using(var book=new XLWorkbook(new MemoryStream(empty)))Check(book.Worksheet(1).LastRowUsed()!.RowNumber()==1,"empty Excel filter exports headers only");
        using(var restart=ProgressApp(connection,f.BusinessUtc)){var persisted=await RecruitmentUse<ExecutionProgressService,ExecutionRow>(restart,s=>s.DetailsAsync("Thesis",f.MultiGroup,f.Member,"Student"));Check(persisted.Appraised&&persisted.Tasks.First().Versions.Count==2,"restart reconstructs timeline, versions and appraisal from existing SQL and private files");}
        await ProgressVerify();File.WriteAllText(receipt,JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Diary=diary,ReportV1=v1,ReportV2=v2,MultiGroup=f.MultiGroup},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static async Task ProgressVerify()
    {
        var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());await Stage3SchemaVerifier.VerifyAsync(main.Connection);
        foreach(var item in new[]{("existing-before.json",connection),("main-before.json",new MainLoginFactory(Directory.GetCurrentDirectory()).Connection)})await VerifyExistingAsync(item.Item2,JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(ProgressFolder,item.Item1)))!);
        var files=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(ProgressFolder,"old-files.json")))!;foreach(var file in files)if(!File.Exists(file.Key)||Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file.Key)))!=file.Value)throw new InvalidOperationException("Historical private file/key/event changed");
        var calendarReceipt=Path.Combine(ProgressFolder,"calendar-read-only.json");
        if(!File.Exists(calendarReceipt)){
            var f=ProgressFixtureRead();using var app=ProgressApp(connection,f.BusinessUtc);var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB08 CALENDAR "+label);}
            var round=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==f.Round).Select(r=>new{r.InternshipStart,r.InternshipEnd}).SingleAsync());
            var last=InternshipCalendar.Weeks(round.InternshipStart,round.InternshipEnd).Last();
            app.Clock.Advance(new DateTimeOffset(round.InternshipEnd.ToDateTime(new TimeOnly(12,0)),TimeSpan.FromHours(7))-app.Clock.GetUtcNow());
            var form=await RecruitmentUse<InternshipPlacementService,InternshipDiaryForm>(app,s=>s.NewDiaryFormAsync(f.NativePlacement,last.Number,new(f.NativeStudent,"Student")));
            Check(form.Start==last.Start&&form.End==round.InternshipEnd&&form.End.DayNumber-form.Start.DayNumber==2,"real31-day fixture opens a three-day final-week form with the correct end date");
            app.Clock.Advance(TimeSpan.FromDays(1));try{await RecruitmentUse<InternshipPlacementService,InternshipDiaryForm>(app,s=>s.NewDiaryFormAsync(f.NativePlacement,last.Number,new(f.NativeStudent,"Student")));throw new InvalidOperationException("After-end form must be blocked");}catch(InternshipRuleException e){Check(e.Status==422,"new diary form is blocked after the real round end without inventing weekly deadlines");}
            var rows=await RecruitmentUse<ExecutionProgressService,ExecutionPage>(app,s=>s.ListAsync(new(){Module="Internship",RoundId=216},f.Admin,"Admin",true));
            Check(rows.Rows.Count>0&&rows.Rows.All(r=>r.TotalUnits==InternshipCalendar.Weeks(r.Start!.Value,r.End!.Value).Count),"existing round216 uses its own real calendar; no fixed week count or fixture write");
            app.Clock.Advance(new DateTimeOffset(2026,12,31,16,59,0,TimeSpan.Zero)-app.Clock.GetUtcNow());var before=InternshipCalendar.Today(app.Clock);app.Clock.Advance(TimeSpan.FromMinutes(2));Check(before==new DateOnly(2026,12,31)&&InternshipCalendar.Today(app.Clock)==new DateOnly(2027,1,1),"UTC+7 date boundary follows TimeProvider across the year transition");
            File.WriteAllText(calendarReceipt,JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,ReadOnly=true,Checks=checks},new JsonSerializerOptions{WriteIndented=true}));
        }
        var exports=new Dictionary<string,int>{{"excel-all.xlsx",28},{"excel-student.xlsx",2},{"excel-none.xlsx",1}};var verifiedExports=new List<object>();
        var obligationReceipt=Path.Combine(ProgressFolder,"obligation-read-only.json");
        if(!File.Exists(obligationReceipt)){
            var f=ProgressFixtureRead();using var app=ProgressApp(connection,f.BusinessUtc);
            var end=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==f.Round).Select(r=>r.InternshipEnd).SingleAsync());
            app.Clock.Advance(new DateTimeOffset(end.AddDays(1).ToDateTime(new TimeOnly(12,0)),TimeSpan.FromHours(7))-app.Clock.GetUtcNow());
            var page=await RecruitmentUse<ExecutionProgressService,ExecutionPage>(app,s=>s.ListAsync(new(){Module="Internship",RoundId=f.Round},f.Admin,"Admin",true));
            var blocked=page.Rows.Where(r=>!r.CanExecute).ToArray();var active=page.Rows.Where(r=>r.CanExecute).ToArray();
            if(blocked.Length==0||blocked.Any(r=>r.Status!="NotStarted"||r.Overdue!=0||r.Waiting!=0||r.MissingDiaries!=0))throw new InvalidOperationException("Unopened obligations must not become overdue at the round end");
            if(active.Length==0||active.Any(r=>r.Overdue!=3-r.ReportsSubmitted))throw new InvalidOperationException("Actual missing reports after the real submission window must remain overdue");
            var details=await RecruitmentUse<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(f.Placement,new(f.Student,"Student")));
            if(details.CanSubmit||details.CanSubmitReports||details.NextDiaryWeek!=null||!details.CanRevise)throw new InvalidOperationException("After-end actions must allow only existing revision workflow, no new submissions");
            File.WriteAllText(obligationReceipt,JsonSerializer.Serialize(new{Passed=2,Failed=0,ReadOnly=true,BlockedRecords=blocked.Length,ActiveRecords=active.Length,Checks=new[]{"waiting supervision/reception/academic eligibility does not manufacture overdue obligations","valid accepted placements retain real missing-report deadlines"}},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("PASS FIXLAB082 read-only obligation/deadline scope checks");
        }
        foreach(var export in exports){var path=Path.Combine(ProgressFolder,export.Key);if(!File.Exists(path))continue;using var book=new XLWorkbook(path);var rows=book.Worksheet(1).LastRowUsed()!.RowNumber();if(rows!=export.Value||book.Worksheets.Count!=2)throw new InvalidOperationException("Browser Excel worksheet mismatch: "+export.Key);verifiedExports.Add(new{File=export.Key,DataRows=rows-1,ScopeSheet=true});}
        if(verifiedExports.Count>0)File.WriteAllText(Path.Combine(ProgressFolder,"browser-excel-verified.json"),JsonSerializer.Serialize(verifiedExports));
        File.WriteAllText(Path.Combine(ProgressFolder,"preservation.json"),JsonSerializer.Serialize(new{OriginalSqlRowsUnchanged=true,MainSqlRowsUnchanged=true,OldFileHashes=files.Count,MainWrites=0,SchemaChanged=false,CheckedUtc=DateTimeOffset.UtcNow}));Console.WriteLine("PASS FIXLAB08 all original shared/main SQL rows and private files unchanged");
    }
}

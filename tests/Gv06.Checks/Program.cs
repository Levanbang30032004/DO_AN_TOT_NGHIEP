using System.Net;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv06Checks;
internal static class Entry
{
 private static int passed;
 private static void Check(bool ok,string label){if(!ok)throw new Exception(label);passed++;Console.WriteLine("PASS GV06: "+label);}
 private static async Task Reject(Func<Task> work,string label){try{await work();}catch(Exception e)when(e is GradingRuleException or InternshipRuleException){Check(true,label);return;}throw new Exception(label);}
 private static async Task<T> Use<S,T>(TestApp app,Func<S,Task<T>> work)where S:notnull{using var scope=app.Services.CreateScope();return await work(scope.ServiceProvider.GetRequiredService<S>());}
 private sealed record Fixture(string Tag,int Admin,int Teacher,int Employer,int OtherStudent,int Round,int First,int Second,int FirstStudent,int SecondStudent,int EnterpriseTemplate,int LecturerTemplate);
 private static readonly string Folder=Path.Combine(Directory.GetCurrentDirectory(),".qa","test-results","gv06-20261130");
 public static async Task<int> Main(string[] args)
 {
  try{
   var cs=Environment.GetEnvironmentVariable("GV06_SQL_TEST_CONNECTION")??throw new Exception("Explicit shared connection required");
   if(new SqlConnectionStringBuilder(cs).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128"||args.Length!=1||args[0] is not ("--native" or "--resume" or "--browser"))throw new Exception("Only shared synthetic fixture allowed");
   Directory.CreateDirectory(Folder);using var app=new TestApp(cs){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
   app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(Folder,"files");app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(Folder,"drafts");
   if(args[0]=="--browser"){
    var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(Path.Combine(Folder,"fixture.json")))!;
    var logins=await app.ReadAsync(async db=>await db.Users.Where(u=>new[]{f.FirstStudent,f.Teacher,f.Employer}.Contains(u.UserId)).ToDictionaryAsync(u=>u.UserId,u=>u.Email));
    var latest=await app.ReadAsync(db=>db.Evaluations.Where(e=>e.InternshipPlacementId==f.First&&e.EvaluatorUserId==f.Employer&&!db.Evaluations.Any(n=>n.SupersedesEvaluationId==e.EvaluationId)).Select(e=>e.EvaluationId).SingleAsync());
    Console.WriteLine("GV06_BROWSER_FIXTURE "+JsonSerializer.Serialize(new{f.Round,f.First,f.Second,f.Tag,LatestCard=latest,StudentLogin=logins[f.FirstStudent],LecturerLogin=logins[f.Teacher],EmployerLogin=logins[f.Employer]}));await GradingChecks.BrowserHost.Run(app);return 0;
   }
   var fixture=args[0]=="--resume"?JsonSerializer.Deserialize<Fixture>(File.ReadAllText(Path.Combine(Folder,"fixture.json")))!:await Prepare(app);
   File.WriteAllText(Path.Combine(Folder,"fixture.json"),JsonSerializer.Serialize(fixture));await Native(app,fixture);
   Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;
  }catch(Exception e){Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0\n{e}");return 1;}
 }
 private static async Task<Fixture> Prepare(TestApp app)
 {
  var ids=await app.ReadAsync(async db=>{
   var dept=await db.Departments.Where(d=>d.DepartmentCode.StartsWith("G4")).OrderByDescending(d=>d.DepartmentId).FirstAsync();var tag=dept.DepartmentCode;
   var admin=await db.Users.Where(u=>u.Email==tag+"admin@example.invalid").Select(u=>u.UserId).SingleAsync();
   var teacher=await db.Lecturers.Where(l=>l.DepartmentId==dept.DepartmentId).Select(l=>l.LecturerId).SingleAsync();
   var company=await db.Companies.Where(c=>c.CompanyName==tag+" Partner B").SingleAsync();
   var students=await db.Students.Where(s=>s.Class.Major.DepartmentId==dept.DepartmentId&&s.Gpa>=2&&s.TrainingProgramVersionId!=null).OrderBy(s=>s.StudentId).Take(3).ToArrayAsync();
   var parent=await db.InternshipRounds.Where(r=>r.DepartmentId==dept.DepartmentId).OrderBy(r=>r.InternshipRoundId).FirstAsync();var now=app.Clock.GetUtcNow().UtcDateTime;var today=DateOnly.FromDateTime(now.AddHours(7));
   var r=new InternshipRound{DepartmentId=dept.DepartmentId,TermId=parent.TermId,RoundName="GV06 synthetic "+Guid.NewGuid().ToString("N")[..8],RegistrationStart=now.AddDays(-12),RegistrationEnd=now.AddDays(-8),InternshipStart=today.AddDays(-6),InternshipEnd=today,Status="Open"};db.Add(r);await db.SaveChangesAsync();
   return new{Tag=tag,Admin=admin,Teacher=teacher,Company=company.CompanyId,Employer=company.EmployerUserId!.Value,Students=students,Round=r.InternshipRoundId,Start=r.InternshipStart};
  });
  var policy=await Use<RoundGradingPolicyService,RoundPolicyPage>(app,s=>s.PageAsync(ids.Round,ids.Admin));
  await Reject(()=>Use<RoundGradingPolicyService,int>(app,async s=>{await s.RequireForGradingAsync(ids.Round);return 0;}),"new round cannot silently fall back to historical 60/40");
  await Use<RoundGradingPolicyService,int>(app,async s=>{await s.ApplyAsync(new(){RoundId=ids.Round,Version=policy.Version,Reference="Synthetic GV06 owner request",Confirm=true},ids.Admin);return 0;});
  Check((await Use<RoundGradingPolicyService,AppliedGradePolicy?>(app,s=>s.ReadAsync(ids.Round)))?.Definition.Parts.All(p=>p.Weight==50)==true,"explicit Admin round policy is 50/50");
  await Reject(()=>Use<RoundGradingPolicyService,int>(app,async s=>{await s.ApplyAsync(new(){RoundId=ids.Round,Version=policy.Version,Reference="stale",Confirm=true},ids.Admin);return 0;}),"stale policy form rejected");
  var scopeId=await Use<TrainingCatalogService,int>(app,s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=ids.Round,ProgramVersionId=ids.Students[0].TrainingProgramVersionId!.Value,SourceReference="Synthetic official scope"},ids.Admin));
  var token=await Use<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(new(){Module="Internship",RoundId=ids.Round,ScopeId=scopeId,InputKind="Manual",ManualCodes=string.Join('\n',ids.Students.Take(2).Select(s=>s.StudentCode)),SourceReference="Synthetic official roster"},ids.Admin));
  await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(app,s=>s.ConfirmAsync(token,ids.Admin));
  await Use<SupervisionService,int>(app,s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=ids.Round,LecturerId=ids.Teacher,StudentLimit=2,Version="new"},ids.Admin));
  var st=await Use<SupervisionService,Guid>(app,s=>s.PreviewAsync(new(){Module="Internship",RoundId=ids.Round,Mode="Manual",StudentIds=ids.Students.Take(2).Select(s=>s.StudentId).ToArray(),LecturerId=ids.Teacher,Reason="Synthetic supervision",Reference="Synthetic authority"},ids.Admin));
  await Use<SupervisionService,int>(app,s=>s.ConfirmAsync(st,ids.Admin,false));
  var placements=await app.ReadAsync(async db=>{var ps=ids.Students.Take(2).Select(student=>new InternshipPlacement{StudentId=student.StudentId,InternshipRoundId=ids.Round,CompanyId=ids.Company,SupervisorLecturerId=ids.Teacher,Status="Active"}).ToArray();db.AddRange(ps);await db.SaveChangesAsync();return ps.Select(p=>p.PlacementId).ToArray();});
  foreach(var p in placements){
   await app.ReadAsync(async db=>{db.InternshipDiaries.Add(new(){PlacementId=p,WeekNumber=1,StartDate=ids.Start,EndDate=ids.Start,TasksPerformed="Synthetic completed work",SubmittedAt=app.Clock.GetUtcNow().UtcDateTime,IsConfirmedByEnterprise=true});
    foreach(var type in new[]{"Outline","Midterm","Final"})db.InternshipReports.Add(new(){PlacementId=p,ReportType=type,VersionNumber=1,FileUrl="internship/reports/"+new string('0',32)+".pdf",Status="Approved",SubmittedAt=app.Clock.GetUtcNow().UtcDateTime});await db.SaveChangesAsync();return 0;});
   var progress=await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",p,ids.Teacher,"Lecturer"));Check(progress.Ready,"official completed fixture is ready for GV05 appraisal");
   await Use<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Internship",p,new(){Version=progress.Version,Reason="Synthetic verified completion"},ids.Teacher,"Lecturer"));
  }
  async Task<int> Template(string type)=>await Use<RubricService,int>(app,s=>s.SaveAsync(0,new(){TemplateName="GV06 "+type+Guid.NewGuid().ToString("N")[..6],ModuleType="Internship",EvaluatorType=type,SourceReference="Synthetic configurable rubric",Guidance="Synthetic test instructions",IsReference=true,IsActive=true,Criteria=[new(){CriteriaName="Synthetic criterion",MaxScore=10,WeightPercent=100,OrderIndex=1}]},new(ids.Admin,"Admin")));
  return new(ids.Tag,ids.Admin,ids.Teacher,ids.Employer,ids.Students[2].StudentId,ids.Round,placements[0],placements[1],ids.Students[0].StudentId,ids.Students[1].StudentId,await Template("Enterprise"),await Template("InternshipLecturer"));
 }
 private static async Task Native(TestApp app,Fixture f)
 {
  await app.ReadAsync(async db=>{
   await using var tx=await db.Database.BeginTransactionAsync();
   var parent=await db.InternshipRounds.AsNoTracking().SingleAsync(r=>r.InternshipRoundId==f.Round);
   var empty=new InternshipRound{DepartmentId=parent.DepartmentId,TermId=parent.TermId,RoundName="GV06 synthetic policy guard",Status="Draft",RegistrationStart=parent.RegistrationStart,RegistrationEnd=parent.RegistrationEnd,InternshipStart=parent.InternshipStart,InternshipEnd=parent.InternshipEnd};
   db.Add(empty);await db.SaveChangesAsync();
   await Reject(()=>new RoundGradingPolicyService(db,app.Clock).RequireForGradingAsync(empty.InternshipRoundId),"unconfirmed new round cannot use historical 60/40");
   await tx.RollbackAsync();return 0;
  });
  var two=new GradePolicy("Internship",1,"Synthetic",false,[new("Enterprise",50),new("InternshipLecturer",50)]);
  Check(two.Total(new Dictionary<string,decimal>{{"Enterprise",0},{"InternshipLecturer",10}})==5,"zero and ten are valid independent scores");
  Check(two.Total(new Dictionary<string,decimal>{{"Enterprise",8.01m},{"InternshipLecturer",8.02m}})==8.02m,"decimal midpoint rounds away from zero to two places");
  Check(!new GradePolicy("Thesis",1,"Synthetic",false,[new("ThesisSupervisor",50),new("ThesisReviewer",50)]).Valid,"new thesis policy rejects reviewer as independent component");
  Check(new GradePolicy("Thesis",1,"Synthetic",false,[new("ThesisSupervisor",30),new("ThesisEnterprise",20),new("DefenseCouncil",50)]).Valid,"policy engine supports three components without activating a thesis policy");
  await Reject(()=>Task.FromResult(two.Total(new Dictionary<string,decimal>{{"Enterprise",8}})),"missing score is never converted to zero");
  async Task<EvaluationForm> Form(int template,int placement,int actor,string role)=>await Use<EvaluationService,EvaluationForm>(app,s=>s.FormAsync(template,"InternshipStudent",placement,null,new(actor,role)));
  async Task<int> Save(EvaluationForm form,int actor,string role,decimal value){form.Scores.ForEach(s=>s.Score=value);return await Use<EvaluationService,int>(app,s=>s.SaveAsync(form,new(actor,role)));}
  await Reject(()=>Form(f.EnterpriseTemplate,f.First,f.Teacher,"Lecturer"),"Lecturer cannot use Enterprise rubric");
  await Reject(()=>Form(f.LecturerTemplate,f.First,f.OtherStudent,"Student"),"Student cannot submit a scorecard");
  var form=await Form(f.EnterpriseTemplate,f.First,f.Employer,"Employer");var pdf=Encoding.ASCII.GetBytes("%PDF-1.4\nGV06 synthetic evaluation evidence\n%%EOF");form.Evidence=new FormFile(new MemoryStream(pdf),0,pdf.Length,"Evidence","synthetic.pdf");
  var card=await Save(form,f.Employer,"Employer",0);Check(card>0,"Employer stores score zero with private PDF");
  var partial=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.First));Check(!partial.Final.HasValue&&partial.Components.Single().Total==0,"one component remains incomplete despite a valid zero");
  await Reject(()=>Save(form,f.Employer,"Employer",5),"duplicate/replayed scorecard rejected");
  var lecturer=await Form(f.LecturerTemplate,f.First,f.Teacher,"Lecturer");await Save(lecturer,f.Teacher,"Lecturer",10);
  var preview=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.First));Check(preview.Result.Final==5&&preview.Token.Length>0,"two cards produce 50/50 preview, not automatic publication");
  Check(await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.FirstStudent,"Internship",f.First))==null,"Student cannot see unpublished component scores");
  await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.First,preview.Token));
  var published=await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.FirstStudent,"Internship",f.First));Check(published?.Final==5,"confirmed publication exposes both independent components");
  Check((await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",f.First,f.Teacher,"Lecturer"))).Appraised,"publishing a score preserves execution appraisal");
  Check(!await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.First,preview.Token)),"publication replay is idempotent");
  await Reject(()=>Use<EvaluationService,EvaluationForm>(app,s=>s.RevisionFormAsync(card,new(f.Employer,"Employer"))),"published card requires Admin withdrawal before revision");
  var detail=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.First));
  await Use<FinalResultService,int>(app,async s=>{await s.WithdrawAsync(f.Admin,"Internship",f.First,new(){Version=detail.Version,Reason="Synthetic correction"});return 0;});
  Check((await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",f.First,f.Teacher,"Lecturer"))).Appraised,"withdrawing a score preserves execution appraisal");
  var revised=await Use<EvaluationService,EvaluationForm>(app,s=>s.RevisionFormAsync(card,new(f.Employer,"Employer")));revised.RevisionReason="Synthetic correction preserves v1";
  var next=await Save(revised,f.Employer,"Employer",8);Check(next!=card&&await app.ReadAsync(db=>db.Evaluations.AnyAsync(e=>e.EvaluationId==card&&e.TotalScore==0)),"revision creates a successor and preserves original zero card and PDF");
  var redo=await Use<FinalResultService,ResultPreview>(app,s=>s.PreviewAsync(f.Admin,"Internship",f.First));Check(redo.Result.Final==9,"aggregate selects latest card only");
  await Use<FinalResultService,bool>(app,s=>s.PublishAsync(f.Admin,"Internship",f.First,redo.Token));
  var policy=await Use<RoundGradingPolicyService,RoundPolicyPage>(app,s=>s.PageAsync(f.Round,f.Admin));Check(policy.Frozen,"round policy freezes after scorecards/publication history");
  await Reject(()=>Use<RoundGradingPolicyService,int>(app,async s=>{await s.ApplyAsync(new(){RoundId=f.Round,Version=policy.Version,Reference="Cannot replace",Confirm=true},f.Admin);return 0;}),"historical policy cannot be overwritten");
  var template=await Use<RubricService,RubricDetails>(app,s=>s.DetailsAsync(f.EnterpriseTemplate,new(f.Admin,"Admin")));Check(template.Used&&template.SourceReference!=null&&template.Guidance!=null,"used rubric retains source, instructions and history");
  await Reject(()=>Use<RubricService,RubricTemplateForm>(app,s=>s.EditAsync(f.EnterpriseTemplate,new(f.Admin,"Admin"))),"used rubric is immutable");
  var copy=await Use<RubricService,RubricTemplateForm>(app,s=>s.CopyAsync(f.EnterpriseTemplate,new(f.Admin,"Admin")));Check(!copy.IsActive&&copy.PreviousTemplateId==f.EnterpriseTemplate,"next rubric version defaults inactive");
  var copied=await Use<RubricService,int>(app,s=>s.SaveAsync(0,copy,new(f.Admin,"Admin")));Check(copied!=f.EnterpriseTemplate,"new rubric version preserves used template identity");
  await Save(await Form(f.EnterpriseTemplate,f.Second,f.Employer,"Employer"),f.Employer,"Employer",8);
  await Save(await Form(f.LecturerTemplate,f.Second,f.Teacher,"Lecturer"),f.Teacher,"Lecturer",6);
  using var scope=app.Services.CreateScope();var batches=scope.ServiceProvider.GetRequiredService<GradeBatchStore>();
  var batch=await Use<FinalResultService,GradeBatch>(app,s=>s.PrepareBatch(f.Admin,[f.First,f.Second],batches));Check(batch.Rows.Count==2&&batch.Rows.Count(r=>r.Token.Length>0)==1,"bulk preview separates published and ready rows");
  Check(await Use<FinalResultService,int>(app,s=>s.ConfirmBatch(f.Admin,batch.Token,batches))==1,"bulk confirmation publishes ready rows transactionally");
  await Reject(()=>Use<FinalResultService,int>(app,s=>s.ConfirmBatch(f.Admin,batch.Token,batches)),"bulk confirmation replay rejected");
  Check((await Use<InternshipGradingService,byte[]>(app,s=>s.ExportAsync(f.Admin,f.Round,null,null))).Length>500,"Admin exports component scores, totals and policy");
  var pg=await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",f.Second,f.Teacher,"Lecturer"));
  await Use<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Internship",f.Second,new(){Version=pg.Version,Reason="Synthetic revalidation"},f.Teacher,"Lecturer",true));
  Check(await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.SecondStudent,"Internship",f.Second))==null,"revoked GV05 appraisal invalidates current new-policy result");
  await Reject(()=>Form(f.LecturerTemplate,f.Second,f.Teacher,"Lecturer"),"unappraised student cannot receive a new scorecard");
  pg=await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Internship",f.Second,f.Teacher,"Lecturer"));await Use<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Internship",f.Second,new(){Version=pg.Version,Reason="Synthetic renewed appraisal"},f.Teacher,"Lecturer"));
  // Legacy receipt uses its historical weights, independent from current settings.
  var legacy=await Use<FinalResultService,FinalResultCalculation>(app,s=>s.CalculateAsync(f.Admin,"Internship",f.Second));
  var source=(string)typeof(FinalResultService).GetMethod("SourceVersion",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[legacy.Slot,legacy.Components])!;
  await app.ReadAsync(async db=>{var p=await db.InternshipPlacements.FindAsync(f.Second);p!.FinalScore=7.2m;db.AuditLogs.Add(new(){ActorUserId=f.Admin,EntityName="FinalResultPublication",EntityId="Internship:"+f.Second,ActionType="Result.Published.v1",CreatedAt=app.Clock.GetUtcNow().UtcDateTime,
   DetailDescription=JsonSerializer.Serialize(new{Format=2,Module="Internship",Id=f.Second,StudentId=f.SecondStudent,Key=Guid.NewGuid().ToString("N"),Weights=new ResultWeights(60,40),Final=7.2m,Components=legacy.Components,RoundId=f.Round,GroupId=(int?)null,SourceVersion=source})});await db.SaveChangesAsync();return 0;});
  Check((await Use<FinalResultService,PublishedResult?>(app,s=>s.StudentAsync(f.SecondStudent,"Internship",f.Second)))?.Final==7.2m,"historical 60/40 receipt stays 7.20 under new 50/50 configuration");
  var checks=new Checks(app);using var admin=await checks.Login(f.Tag+"admin");using var student=await checks.Login(await app.ReadAsync(db=>db.Users.Where(u=>u.UserId==f.FirstStudent).Select(u=>u.Email.Substring(0,u.Email.IndexOf("@"))).SingleAsync()));
  Check((await admin.GetAsync("/Admin/InternshipGrading?roundId="+f.Round)).StatusCode==HttpStatusCode.OK,"Admin grading Razor renders");
  Check((await student.GetAsync("/Student/Progress")).StatusCode==HttpStatusCode.OK,"GV05 Progress renders in grading workflow");
  Check((await student.GetAsync("/EvaluationFiles/"+next)).StatusCode==HttpStatusCode.OK,"Student downloads evidence from currently published component");
  Check((await student.GetAsync("/EvaluationFiles/"+card)).StatusCode==HttpStatusCode.NotFound,"Student cannot download superseded unpublished evidence");
  Check(Checks.Denied(await student.GetAsync("/Admin/InternshipGrading")),"Student cannot access Admin grading");
  Check((await admin.PostAsync("/Admin/InternshipGrading/Policy",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode==HttpStatusCode.BadRequest,"policy confirmation requires CSRF");
 }
}

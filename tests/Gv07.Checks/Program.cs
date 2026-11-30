using System.Net;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;
namespace Gv07Checks;
internal static partial class Entry
{
 private static int passed;
 private static readonly string Folder=Path.Combine(Directory.GetCurrentDirectory(),".qa","test-results","gv07-20261130");
 private static readonly string FixturePath=Path.Combine(Folder,"fixture.json");
 private sealed record Fixture(string Tag,int Admin,int Teacher,int Chair,int Unassigned,int Employer,int Company,int Round,int Group,int OtherGroup,int First,int Second,int Outside,int FirstMember,int SecondMember,int SupTemplate,int EnterpriseTemplate,int CouncilTemplate);
 private static void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;Console.WriteLine("PASS GV07: "+name);}
 private static async Task Reject(Func<Task> action,string name){try{await action();}catch(Exception e)when(e is GradingRuleException or InternshipRuleException or ThesisWorkflowException){Check(true,name);return;}throw new Exception(name);}
 private static async Task<T> Use<S,T>(TestApp app,Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
 private static FormFile Pdf(string name="synthetic.pdf"){var data=Encoding.ASCII.GetBytes("%PDF-1.4\nGV07 synthetic verification only\n%%EOF");return new(new MemoryStream(data),0,data.Length,"file",name);}
 public static async Task<int> Main(string[] args)
 {
  try{
   var connection=Environment.GetEnvironmentVariable("GV07_SQL_TEST_CONNECTION")??throw new Exception("Explicit shared connection required");
   if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128"||args.Length!=1||args[0] is not ("--native" or "--browser" or "--smoke" or "--continue"))throw new Exception("Only approved shared synthetic database and explicit mode allowed");
   Directory.CreateDirectory(Folder);using var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(Folder,"files");app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.Combine(Folder,"thesis");app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(Folder,"drafts");
   if(args[0]=="--browser"){var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(FixturePath))!;var logins=await app.ReadAsync(db=>db.Users.Where(u=>new[]{f.Admin,f.Teacher,f.Chair,f.Employer,f.First}.Contains(u.UserId)).ToDictionaryAsync(u=>u.UserId,u=>u.Email));Console.WriteLine("GV07_BROWSER_FIXTURE "+JsonSerializer.Serialize(new{f.Group,f.OtherGroup,f.Round,f.First,f.FirstMember,f.SecondMember,AdminLogin=logins[f.Admin],TeacherLogin=logins[f.Teacher],ChairLogin=logins[f.Chair],EmployerLogin=logins[f.Employer],StudentLogin=logins[f.First]}));await GradingChecks.BrowserHost.Run(app);return 0;}
   if(args[0]=="--continue"){await ContinueNative(app,JsonSerializer.Deserialize<Fixture>(File.ReadAllText(FixturePath))!);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;}
   if(args[0]=="--smoke"){await Smoke(app,JsonSerializer.Deserialize<Fixture>(File.ReadAllText(FixturePath))!);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;}
   var fixture=File.Exists(FixturePath)?JsonSerializer.Deserialize<Fixture>(File.ReadAllText(FixturePath))!:await Prepare(app);File.WriteAllText(FixturePath,JsonSerializer.Serialize(fixture));await Native(app,fixture);Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");return 0;
  }catch(Exception e){Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0\n{e}");return 1;}
 }
 private static async Task<Fixture> Prepare(TestApp app)
 {
  var f=await app.ReadAsync(async db=>{
   var dept=await db.Departments.Where(d=>d.DepartmentCode.StartsWith("G4")).OrderByDescending(d=>d.DepartmentId).FirstAsync();var tag=dept.DepartmentCode;
   var admin=await db.Users.Where(u=>u.Email==tag+"admin@example.invalid").Select(u=>u.UserId).SingleAsync();var teacher=await db.Lecturers.Where(l=>l.DepartmentId==dept.DepartmentId).Select(l=>l.LecturerId).SingleAsync();
   var other=await db.Lecturers.Where(l=>l.LecturerId!=teacher&&l.LecturerNavigation.IsActive&&l.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Lecturer")).OrderBy(l=>l.LecturerId).Select(l=>l.LecturerId).Take(2).ToArrayAsync();if(other.Length!=2)throw new Exception("Reuse fixture requires existing synthetic lecturers");
   var company=await db.Companies.Where(c=>c.CompanyName==tag+" Partner B").SingleAsync();var students=await db.Students.Where(s=>s.Class.Major.DepartmentId==dept.DepartmentId&&s.Gpa>=2&&s.TrainingProgramVersionId!=null).OrderBy(s=>s.StudentId).Take(3).ToArrayAsync();if(students.Length!=3)throw new Exception("Reuse fixture requires existing synthetic students");
   var term=await db.InternshipRounds.Where(r=>r.DepartmentId==dept.DepartmentId).Select(r=>r.TermId).FirstAsync();var now=app.Clock.GetUtcNow().UtcDateTime;
   var round=new ThesisRound{TermId=term,DepartmentId=dept.DepartmentId,RoundName="GV07 synthetic "+Guid.NewGuid().ToString("N")[..8],MaxGroupSize=3,TopicProposalEnd=now.AddDays(-22),RegistrationStart=now.AddDays(-21),RegistrationEnd=now.AddDays(-14),DefenseDate=DateOnly.FromDateTime(now.AddHours(7)),Status="Open"};db.Add(round);await db.SaveChangesAsync();return new{Tag=tag,Admin=admin,Teacher=teacher,Chair=other[0],Unassigned=other[1],Employer=company.EmployerUserId!.Value,Company=company.CompanyId,Round=round.ThesisRoundId,Students=students};
  });
  var scope=await Use<TrainingCatalogService,int>(app,s=>s.SaveScopeAsync(new(){Module="Thesis",RoundId=f.Round,ProgramVersionId=f.Students[0].TrainingProgramVersionId!.Value,SourceReference="Synthetic official thesis scope"},f.Admin));
  var token=await Use<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(new(){Module="Thesis",RoundId=f.Round,ScopeId=scope,InputKind="Manual",ManualCodes=string.Join('\n',f.Students.Select(s=>s.StudentCode)),SourceReference="Synthetic official thesis roster"},f.Admin));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(app,s=>s.ConfirmAsync(token,f.Admin));
  await Use<SupervisionService,int>(app,s=>s.SaveQuotaAsync(new(){Module="Thesis",RoundId=f.Round,LecturerId=f.Teacher,StudentLimit=3,Version="new"},f.Admin));var plan=await Use<SupervisionService,Guid>(app,s=>s.PreviewAsync(new(){Module="Thesis",RoundId=f.Round,Mode="Manual",StudentIds=f.Students.Select(s=>s.StudentId).ToArray(),LecturerId=f.Teacher,Reference="Synthetic thesis authority",Reason="Synthetic official supervision"},f.Admin));await Use<SupervisionService,int>(app,s=>s.ConfirmAsync(plan,f.Admin,false));
  var groups=await app.ReadAsync(async db=>{
   var now=app.Clock.GetUtcNow().UtcDateTime;var round=await db.ThesisRounds.FindAsync(f.Round);round!.Status="InProgress";
   var topic=new ThesisTopic{ThesisRoundId=f.Round,LecturerId=f.Teacher,Title="GV07 synthetic topic",Description="Synthetic verification only",MaxGroupCount=2,MaxStudentsPerGroup=3,ApprovalStatus="Approved",CreatedAt=now.AddDays(-20)};db.Add(topic);await db.SaveChangesAsync();
   var list=new[]{new ThesisGroup{ThesisRoundId=f.Round,GroupName="GV07 synthetic team",GroupType="Group",SupervisorLecturerId=f.Teacher,Status="InProgress",CreatedAt=now.AddDays(-14)},new ThesisGroup{ThesisRoundId=f.Round,GroupName="GV07 synthetic collision group",GroupType="Individual",SupervisorLecturerId=f.Teacher,Status="InProgress",CreatedAt=now.AddDays(-14)}};db.AddRange(list);await db.SaveChangesAsync();
   foreach(var (student,index) in f.Students.Select((s,i)=>(s,i))){var g=list[index<2?0:1];db.ThesisGroupMembers.Add(new(){GroupId=g.GroupId,ThesisRoundId=f.Round,StudentId=student.StudentId,MemberRole=index==1?"Member":"Leader",MemberStatus="Active",JoinedAt=now.AddDays(-14)});}
   foreach(var g in list)db.ThesisRegistrations.Add(new(){GroupId=g.GroupId,ThesisRoundId=f.Round,TopicId=topic.TopicId,PriorityOrder=1,Status="Approved",RegisteredAt=now.AddDays(-14),ApprovedAt=now.AddDays(-13)});
   db.ThesisMilestones.Add(new(){ThesisRoundId=f.Round,MilestoneName="GV07 synthetic final report",Description="Synthetic completion evidence",OrderIndex=1,DueDate=now.AddDays(-1)});await db.SaveChangesAsync();return list.Select(g=>g.GroupId).ToArray();
  });
  var milestone=await app.ReadAsync(db=>db.ThesisMilestones.Where(m=>m.ThesisRoundId==f.Round).Select(m=>m.MilestoneId).SingleAsync());
  foreach(var group in groups){var leader=await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==group&&m.MemberRole=="Leader").Select(m=>m.StudentId).SingleAsync());using var zip=new MemoryStream();using(var archive=new ZipArchive(zip,ZipArchiveMode.Create,true)){using var writer=new StreamWriter(archive.CreateEntry("synthetic.txt").Open());writer.Write("GV07 synthetic source");}var z=zip.ToArray();var form=new ThesisReportForm{WorkCompleted="Synthetic completed work",Difficulties="None in fixture",NextPlan="Synthetic defense",Report=Pdf(),Source=new FormFile(new MemoryStream(z),0,z.Length,"Source","synthetic.zip")};var at=app.Clock.GetUtcNow().UtcDateTime.AddDays(-2);var bundle=await Use<PrivateThesisFiles,ThesisFileBundle>(app,s=>s.SaveAsync(form,group,milestone,1,leader,at,true));
   await app.ReadAsync(async db=>{db.ThesisSubmissions.Add(new(){ThesisRoundId=f.Round,GroupId=group,MilestoneId=milestone,SubmittedByStudentId=leader,VersionNumber=1,ReportFileUrl=bundle.ReportKey,SourceCodeUrl=bundle.SourceKey,Status="Approved",SubmittedAt=at});await db.SaveChangesAsync();return 0;});
   var p=await Use<ExecutionProgressService,ExecutionRow>(app,s=>s.DetailsAsync("Thesis",group,f.Teacher,"Lecturer"));Check(p.Ready,"official thesis fixture is ready with approved report and source");await Use<ExecutionProgressService,int>(app,s=>s.AppraiseAsync("Thesis",group,new(){Version=p.Version,Reason="Synthetic GV05 completion appraisal"},f.Teacher,"Lecturer"));
  }
  async Task<int> Template(string type)=>await Use<RubricService,int>(app,s=>s.SaveAsync(0,new(){TemplateName="GV07 synthetic "+type+Guid.NewGuid().ToString("N")[..6],ModuleType="Thesis",EvaluatorType=type,SourceReference="Synthetic test rubric authority",Guidance="Synthetic individual card, not an official school rubric",IsActive=true,Criteria=[new(){CriteriaName="Synthetic criterion",MaxScore=10,WeightPercent=100,OrderIndex=1}]},new(f.Admin,"Admin")));
  var memberIds=await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==groups[0]).OrderBy(m=>m.StudentId).Select(m=>m.GroupMemberId).ToArrayAsync());
  return new(f.Tag,f.Admin,f.Teacher,f.Chair,f.Unassigned,f.Employer,f.Company,f.Round,groups[0],groups[1],f.Students[0].StudentId,f.Students[1].StudentId,f.Students[2].StudentId,memberIds[0],memberIds[1],await Template("ThesisSupervisor"),await Template("ThesisEnterprise"),await Template("DefenseCouncil"));
 }
}

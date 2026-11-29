using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

var passed=0;
void Check(bool ok,string label){if(!ok)throw new Exception(label);passed++;Console.WriteLine("PASS "+label);}
async Task Reject(Func<Task> work,string label){try{await work();}catch(InternshipRuleException){Check(true,label);return;}throw new Exception(label);}
try{
 var cs=Environment.GetEnvironmentVariable("GV05_SQL_TEST_CONNECTION")??throw new Exception("Explicit shared connection required");
 if(args.Length!=1||args[0]!="--shared"||new SqlConnectionStringBuilder(cs).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new Exception("Only approved synthetic shared DB");
 await using var db=new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(cs).Options,new(true));
 var source=new SqlCourseEnrollmentSource(db);var clock=new CheckClock();var service=new ExecutionProgressService(db,source,clock);
 var admin=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Admin)).Select(u=>u.UserId).FirstAsync();
 var p=await db.InternshipPlacements.AsNoTracking().Include(p=>p.InternshipRound).Include(p=>p.Company).Where(p=>p.Status=="Active"&&p.SupervisorLecturerId!=null&&p.Company!.EmployerUserId!=null&&db.CourseEnrollments.Any(e=>e.StudentId==p.StudentId&&e.InternshipRoundId==p.InternshipRoundId&&e.SupervisorLecturerId==p.SupervisorLecturerId)).OrderByDescending(p=>p.PlacementId).FirstAsync();
 clock.Now=new DateTimeOffset(p.InternshipRound.InternshipStart.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero).AddDays(7);
 var teacher=p.SupervisorLecturerId!.Value;var employer=p.Company!.EmployerUserId!.Value;
 foreach(var (actor,role) in new[]{(admin,AppRoles.Admin),(p.StudentId,AppRoles.Student),(teacher,AppRoles.Lecturer),(employer,AppRoles.Employer)}){
  var page=await service.ListAsync(new(){Module="Internship",RoundId=p.InternshipRoundId},actor,role);
  Check(page.Rows.Any(r=>r.Id==p.PlacementId),role+" sees official accepted progress");
  if(role==AppRoles.Student)Check(page.Rows.All(r=>r.Students.Contains(actor)),"Student scope");
  if(role==AppRoles.Employer)Check(page.Rows.All(r=>r.Company==p.Company.CompanyName),"Employer scope");
 }
 await Reject(()=>service.ListAsync(new(){Module="Unknown"},admin,AppRoles.Admin),"invalid module rejected");
 await Reject(()=>service.ListAsync(new(){RoundId=1},admin,AppRoles.Admin),"ambiguous round rejected");
 await Reject(()=>service.AppraiseAsync("Internship",p.PlacementId,new(){Reason="Synthetic check",Version=new string('0',64)},admin,AppRoles.Admin),"Admin cannot appraise as Lecturer");
 await Reject(()=>service.AppraiseAsync("Internship",p.PlacementId,new(){Reason="Synthetic check",Version=new string('0',64)},teacher,AppRoles.Lecturer),"stale appraisal rejected");
 Check((await service.ExportAsync(new(){Module="Internship"},teacher,AppRoles.Lecturer)).Length>500,"progress Excel export");
 var env=new CheckEnvironment();var files=new PrivateInternshipFiles(env,new ConfigurationBuilder().Build());
 async Task<T> Use<T>(Func<InternshipPlacementService,Task<T>> run){await using var ctx=new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(cs).Options,new(true));return await run(new(ctx,clock,files,new SqlCourseEnrollmentSource(ctx)));}
 var weeks=(p.InternshipRound.InternshipEnd.DayNumber-p.InternshipRound.InternshipStart.DayNumber)/7+1;
 var used=await db.InternshipDiaries.Where(d=>d.PlacementId==p.PlacementId).Select(d=>d.WeekNumber).ToArrayAsync();var week=Enumerable.Range(1,weeks).First(w=>!used.Contains(w));
 var start=p.InternshipRound.InternshipStart.AddDays(7*(week-1));clock.Now=new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero).AddDays(6);
 var form=new InternshipDiaryForm{Week=week,Start=start,End=start,Tasks="GV05 synthetic weekly work",Results="Synthetic result"};
 var id=await Use(s=>s.AddDiaryAsync(p.PlacementId,form,new(p.StudentId,AppRoles.Student)));Check(id>0,"official Student creates weekly diary");
 await Reject(()=>Use(s=>s.AddDiaryAsync(p.PlacementId,form,new(p.StudentId,AppRoles.Student))),"duplicate week rejected");
 async Task<InternshipDiary> Diary(){db.ChangeTracker.Clear();return await db.InternshipDiaries.AsNoTracking().SingleAsync(d=>d.DiaryId==id);}
 // Obtain the exact public form concurrency stamp, avoiding implementation copies.
 var edit=await Use(s=>s.EditDiaryFormAsync(id,new(p.StudentId,AppRoles.Student)));
 await Use(s=>s.ReviewDiaryAsync(id,new(){Version=edit.Version!,Note="Synthetic confirmation",Confirm=true},new(employer,AppRoles.Employer)));
 Check((await Diary()).IsConfirmedByEnterprise,"Employer confirms diary");
 edit=await Use(s=>s.EditDiaryFormAsync(id,new(p.StudentId,AppRoles.Student)));edit.Tasks="Unauthorized overwrite";
 await Reject(()=>Use(s=>s.EditDiaryAsync(id,edit,new(p.StudentId,AppRoles.Student))),"confirmed diary immutable without revision request");
 await Use(s=>s.ReviewDiaryAsync(id,new(){Version=edit.Version!,Note="Synthetic revision requested",RequireRevision=true},new(teacher,AppRoles.Lecturer)));
 edit=await Use(s=>s.EditDiaryFormAsync(id,new(p.StudentId,AppRoles.Student)));edit.Tasks="GV05 synthetic corrected work";await Use(s=>s.EditDiaryAsync(id,edit,new(p.StudentId,AppRoles.Student)));
 Check(!(await Diary()).IsConfirmedByEnterprise,"correction requires renewed confirmation");
 Check((await Use(s=>s.DiaryHistoryAsync(id,new(teacher,AppRoles.Lecturer)))).Any(h=>h.Tasks=="GV05 synthetic weekly work"),"original diary retained in audit history");
 await Reject(()=>Use(s=>s.EditDiaryAsync(id,edit,new(p.StudentId,AppRoles.Student))),"stale diary edit rejected");
 Check((await service.ListAsync(new(){Module="Internship",RoundId=p.InternshipRoundId},teacher,AppRoles.Lecturer)).Rows.Single(r=>r.Id==p.PlacementId).Waiting>0,"unconfirmed diary counted as waiting");
 // Reversible synthetic readiness projection. Existing fixture records stay intact.
 await using(var tx=await db.Database.BeginTransactionAsync()){
  var present=await db.InternshipDiaries.Where(d=>d.PlacementId==p.PlacementId).Select(d=>d.WeekNumber).ToArrayAsync();
  foreach(var w in Enumerable.Range(1,weeks).Except(present))db.InternshipDiaries.Add(new(){PlacementId=p.PlacementId,WeekNumber=w,StartDate=p.InternshipRound.InternshipStart.AddDays(7*(w-1)),EndDate=p.InternshipRound.InternshipStart.AddDays(7*(w-1)),TasksPerformed="Synthetic readiness",SubmittedAt=clock.Now.UtcDateTime,IsConfirmedByEnterprise=true});
  await db.SaveChangesAsync();
  await db.InternshipDiaries.Where(d=>d.PlacementId==p.PlacementId).ExecuteUpdateAsync(s=>s.SetProperty(d=>d.IsConfirmedByEnterprise,true).SetProperty(d=>d.EnterpriseRevisionRequired,false).SetProperty(d=>d.LecturerRevisionRequired,false));
  foreach(var type in new[]{"Outline","Midterm","Final"})if(!await db.InternshipReports.AnyAsync(r=>r.PlacementId==p.PlacementId&&r.ReportType==type))db.InternshipReports.Add(new(){PlacementId=p.PlacementId,ReportType=type,VersionNumber=1,FileUrl="reports/gv05-synthetic-readiness.pdf",SubmittedAt=clock.Now.UtcDateTime,Status="Approved"});
  await db.SaveChangesAsync();
  var ready=(await service.ListAsync(new(){Module="Internship",RoundId=p.InternshipRoundId},teacher,AppRoles.Lecturer)).Rows.Single(r=>r.Id==p.PlacementId);
  Check(ready.Ready&&ready.Status=="Ready","complete confirmed weekly plan and approved reports become ready");
  await db.Students.Where(s=>s.StudentId==p.StudentId).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Gpa,1.9m));
  Check(!(await service.DetailsAsync("Internship",p.PlacementId,teacher,AppRoles.Lecturer)).Ready,"changed GPA invalidates readiness");
  await tx.RollbackAsync();db.ChangeTracker.Clear();
 }
 Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0. Shared synthetic fixtures only; no main writes.");
}catch(Exception e){Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0\n{e}");Environment.ExitCode=1;}
sealed class CheckClock:TimeProvider{public DateTimeOffset Now=DateTimeOffset.UtcNow;public override DateTimeOffset GetUtcNow()=>Now;}
sealed class CheckEnvironment:IWebHostEnvironment{
 public string ApplicationName{get;set;}="DoAnTotNghiep";public string EnvironmentName{get;set;}="Development";public string ContentRootPath{get;set;}=Directory.GetCurrentDirectory();public string WebRootPath{get;set;}=Path.Combine(Directory.GetCurrentDirectory(),"wwwroot");public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();public IFileProvider WebRootFileProvider{get;set;}=new NullFileProvider();
}

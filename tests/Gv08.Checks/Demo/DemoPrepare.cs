using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    internal sealed record TopicDraft(string DemoCode,string Title,string SpecializationKeywords,string Description,string Requirements,string Technologies,int MaxStudentsPerGroup,int SuggestedMaxGroupCount);
    internal static TopicDraft[] Topics()=>JsonSerializer.Deserialize<JsonElement>(File.ReadAllText("docs/demo-thesis-topics-20261202.json")).GetProperty("Topics").Deserialize<TopicDraft[]>()!;
    private static partial async Task Prepare(DemoFactory app){
        await Preserve(app,false);
        State state;
        if(File.Exists(StateFile(app)))state=Load(app);
        else{
            var choice=await app.Read(async db=>{
                var programs=await db.TrainingProgramVersions.AsNoTracking().Where(p=>p.Status=="Approved"&&p.Cohort.IsActive&&p.InternshipCredits>0&&p.ThesisCredits>0)
                    .Select(p=>new{p.ProgramVersionId,p.MajorId,p.Major.DepartmentId,p.Cohort.CohortCode,p.Cohort.CohortName,Students=db.Students.Count(s=>s.TrainingProgramVersionId==p.ProgramVersionId&&s.Gpa>=2&&s.Gpa<=4&&s.StudentNavigation.IsActive),Teachers=db.Lecturers.Count(l=>l.DepartmentId==p.Major.DepartmentId&&l.LecturerNavigation.IsActive)}).ToArrayAsync();
                return programs.Where(p=>p.Teachers>0).OrderByDescending(p=>p.Students+p.Teachers).ThenBy(p=>p.ProgramVersionId).First();
            });
            state=await app.Read(async db=>new State{
                Admin=await db.Users.Where(u=>u.Email=="G44a613727admin@example.invalid"&&u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).SingleAsync(),
                Department=choice.DepartmentId,Program=choice.ProgramVersionId,
                Class=await db.Students.Where(s=>s.TrainingProgramVersionId==choice.ProgramVersionId).OrderBy(s=>s.StudentId).Select(s=>s.ClassId).FirstAsync(),
                Term=await db.AcademicTerms.OrderByDescending(t=>t.TermId).Select(t=>t.TermId).FirstAsync(),
                Students=await db.Students.Where(s=>s.TrainingProgramVersionId==choice.ProgramVersionId&&s.Gpa>=2&&s.Gpa<=4&&s.StudentNavigation.IsActive&&s.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Student")).OrderBy(s=>s.StudentId).Take(318).Select(s=>s.StudentId).ToArrayAsync(),
                Lecturers=await db.Lecturers.Where(l=>l.DepartmentId==choice.DepartmentId&&l.LecturerNavigation.IsActive&&l.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode=="Lecturer")).OrderBy(l=>l.LecturerId).Take(22).Select(l=>l.LecturerId).ToArrayAsync()
            });
            Save(app,state);
        }
        var topics=Topics();
        var neededLecturers=22-(state.Lecturers.Length-state.AddedLecturers.Length);
        for(var i=1;i<=neededLecturers;i++){
            var email=$"{Prefix.ToLowerInvariant()}.gv{i:00}@example.invalid";
            var existing=await app.Read(db=>db.Users.Where(u=>u.Email==email).Select(u=>(int?)u.UserId).SingleOrDefaultAsync());
            var id=existing??await app.Use<AdminAccountService,int>(async s=>{
                var result=await s.CreateAsync(new(){FullName=$"[DEMO] Giảng viên {i:00}",Email=email,LecturerCode=$"D261202GV{i:00}",DepartmentId=state.Department,
                    AcademicDegree="Minh họa",Specialization=topics[Math.Min(i,21)].SpecializationKeywords,MaxInternshipQuota=20,MaxThesisQuota=5,Password=Password,ConfirmPassword=Password},state.Admin);
                if(!result.Success||result.Id<=0)throw new InvalidOperationException("Cannot provision demo Lecturer: "+result.Error);return result.Id;
            });
            if(!state.AddedLecturers.Contains(id)){state.AddedLecturers=[..state.AddedLecturers,id];state.Lecturers=[..state.Lecturers,id];Save(app,state);}
        }
        Console.WriteLine($"DEMO checkpoint: {state.Lecturers.Length}/22 lecturers, existing profiles retained");
        var originalStudents=state.Students.Except(state.AddedStudents).ToArray();
        var needed=321-originalStudents.Length;
        for(var start=1;start<=needed;start+=20){
            var take=Math.Min(20,needed-start+1);
            var created=await app.Use<DoAnDbContext,int[]>(async db=>{
                if(db.Database.GetDbConnection().Database!=DemoFactory.Database)throw new InvalidOperationException("Shared-only append guard");
                var role=await db.Roles.Where(r=>r.RoleCode=="Student").Select(r=>r.RoleId).SingleAsync();
                using var scope=app.Services.CreateScope();var hasher=scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
                await using var tx=await db.Database.BeginTransactionAsync();var users=new List<User>();var ids=new List<int>();
                for(var i=start;i<start+take;i++){
                    var email=$"{Prefix.ToLowerInvariant()}.sv{i:000}@example.invalid";
                    var id=await db.Users.Where(u=>u.Email==email).Select(u=>(int?)u.UserId).SingleOrDefaultAsync();
                    if(id.HasValue){ids.Add(id.Value);continue;}
                    var user=new User{FullName=$"[DEMO] Sinh viên {i:000}",Email=email,IsActive=true,CreatedAt=DateTime.UtcNow};
                    user.PasswordHash=hasher.HashPassword(user,Password);user.UserRoles.Add(new UserRole{RoleId=role,AssignedAt=DateTime.UtcNow});
                    // These are new synthetic profiles only. Existing GPA/class/mapping never changes.
                    user.Student=new Student{StudentCode=$"D261202SV{i:000}",ClassId=state.Class,TrainingProgramVersionId=state.Program,
                        Gpa=i>needed-3?null:2.50m+(i%140)/100m,Skills=topics[(i-1)%22].SpecializationKeywords};
                    db.Users.Add(user);users.Add(user);
                }
                await db.SaveChangesAsync();ids.AddRange(users.Select(u=>u.UserId));
                db.AuditLogs.Add(new AuditLog{ActorUserId=state.Admin,ActionType="Demo.SyntheticProfilesAppended",EntityName="AcceptanceDemo",EntityId=Prefix,
                    DetailDescription=JsonSerializer.Serialize(new{Purpose=Reference,NewSyntheticStudents=users.Count,NoExistingProfileChanges=true}),CreatedAt=DateTime.UtcNow});
                await db.SaveChangesAsync();await tx.CommitAsync();return ids.ToArray();
            });
            state.AddedStudents=state.AddedStudents.Union(created).ToArray();state.Students=originalStudents.Union(state.AddedStudents).ToArray();Save(app,state);
            Console.WriteLine($"DEMO checkpoint: {state.Students.Length}/321 students; append only");
        }
        if(state.Lecturers.Length!=22||state.Students.Length!=321)throw new InvalidOperationException("Unexpected scenario size");
        var stats=await app.Read(async db=>new{Pass=await db.Students.CountAsync(s=>state.Students.Contains(s.StudentId)&&s.Gpa>=2&&s.Gpa<=4),Missing=await db.Students.CountAsync(s=>state.Students.Contains(s.StudentId)&&s.Gpa==null)});
        if(stats.Pass!=318||stats.Missing!=3)throw new InvalidOperationException("Scenario must retain 318 passing + 3 missing GPA");
        if(state.InternshipRound==0){
            state.InternshipRound=await app.Use<DoAnTotNghiep.Features.Internship.Services.InternshipRoundService,int>(s=>s.SaveAsync(0,new(){Name="[DEMO 22/321] Thực tập — dữ liệu tổng hợp",DepartmentId=state.Department,TermId=state.Term,RegistrationStart=new(2026,12,3,14,0,0),RegistrationEnd=new(2026,12,5,23,59,0),Start=new(2026,12,6),End=new(2026,12,20)},new(state.Admin,"Admin")));Save(app,state);
        }
        if(state.ThesisRound==0){
            state.ThesisRound=await app.Use<DoAnTotNghiep.Features.Thesis.Services.ThesisRoundService,int>(s=>s.SaveAsync(0,new(){Name="[DEMO 22/321] Khóa luận — dữ liệu tổng hợp",DepartmentId=state.Department,TermId=state.Term,MaxGroupSize=4,TopicProposalEnd=new(2026,12,3,12,0,0),RegistrationStart=new(2026,12,3,14,0,0),RegistrationEnd=new(2026,12,5,23,59,0),DefenseDate=new(2026,12,17)},new(state.Admin,"Admin")));Save(app,state);
        }
        foreach(var module in new[]{"Internship","Thesis"}){
            var round=module=="Internship"?state.InternshipRound:state.ThesisRound;
            var scope=await app.Read(db=>db.RoundTrainingScopes.Where(s=>s.ProgramVersionId==state.Program&&(module=="Internship"?s.InternshipRoundId==round:s.ThesisRoundId==round)).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());
            scope??=await app.Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module=module,RoundId=round,ProgramVersionId=state.Program,SourceReference=Reference},state.Admin));
            if(module=="Internship")state.InternshipScope=scope.Value;else state.ThesisScope=scope.Value;Save(app,state);
        }
        state.Completed["prepare"]="22 lecturers / 321 synthetic students (318 GPA pass, 3 missing); no main writes";Save(app,state);
        await Handover(app,state);await Preserve(app,true);Console.WriteLine("PASS DEMO preparation; no reset, no new database, no main access.");
    }
    private static async Task Handover(DemoFactory app,State state){
        var rows=await app.Read(db=>db.Users.AsNoTracking().Where(u=>state.Students.Contains(u.UserId)||state.Lecturers.Contains(u.UserId)||u.UserId==state.Admin||u.UserId==state.Employer)
            .OrderBy(u=>u.UserId).Select(u=>new{u.UserId,u.FullName,u.Email,Role=u.UserRoles.Select(r=>r.Role.RoleCode).First()}).ToArrayAsync());
        using var book=new XLWorkbook();var sheet=book.AddWorksheet("TaiKhoanDemo");
        var headers=new[]{"Vai trò","Tên tổng hợp","Email đăng nhập","Mật khẩu kiểm thử","Nguồn"};for(var i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
        for(var i=0;i<rows.Length;i++){var r=rows[i];sheet.Cell(i+2,1).Value=r.Role;sheet.Cell(i+2,2).Value=r.FullName;sheet.Cell(i+2,3).Value=r.Email;
            sheet.Cell(i+2,4).Value=r.Email.StartsWith(Prefix.ToLowerInvariant()+".",StringComparison.Ordinal)?Password:TestApp.Password;sheet.Cell(i+2,5).Value="Chỉ DB tổng hợp / localhost:5117";}
        sheet.Row(1).Style.Font.Bold=true;sheet.Columns(1,5).Width=32;book.SaveAs(Path.Combine(app.Folder,"TAI_KHOAN_KIEM_THU_RIENG.xlsx"));
        // Local test credentials only; never publish this workbook to Git or external services.
    }
}

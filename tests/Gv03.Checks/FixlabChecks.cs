using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static void FixlabUnit(string checkpoint="fixlab02")
    {
        var passed=0;void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);passed++;Console.WriteLine("PASS FIXLAB02 "+label);}
        SupervisorRow Teacher(int id,int? quota,int load=0,string? skill=null)=>new(id,$"GV{id:00}",$"Giảng viên tổng hợp {id}","Khoa kiểm thử",skill,quota,load,"");
        var teachers=Enumerable.Range(1,12).Select(i=>Teacher(i,10)).ToArray();
        var students=Enumerable.Range(1,100).Select(i=>new SupervisionBalancer.Student(i,$"SV{i:000}",2m+2m*(i-1)/99m,null)).ToArray();
        var allocation=SupervisionBalancer.Allocate(teachers,students);
        Check(allocation.Count==100&&allocation.All(d=>d.LecturerId!=null&&d.Error==null),"100 students / 12 lecturers all assigned once");
        var groups=allocation.GroupBy(d=>d.LecturerId).ToArray();
        Check(groups.Length==12&&groups.All(g=>g.Count() is 8 or 9),"equal quotas produce 8 or 9 students per lecturer");
        var averages=groups.Select(g=>g.Average(d=>students.Single(s=>s.Id==d.StudentId).Gpa!.Value)).ToArray();
        var gap=averages.Max()-averages.Min();Check(gap<=0.15m,"100/12 mean GPA spread <= 0.15 on GPA 2..4 sample");
        var repeat=SupervisionBalancer.Allocate(teachers.Reverse().ToArray(),students.Reverse().ToArray());
        Check(JsonSerializer.Serialize(allocation)==JsonSerializer.Serialize(repeat),"input order does not change assignments or explanations");
        Check(allocation.All(d=>d.Explanation.Contains("GPA-01")&&d.Explanation.Contains("tải thấp nhất")),"every automatic decision explains its capacity and ordering");
        var varied=new[]{Teacher(1,2),Teacher(2,5),Teacher(3,7),Teacher(4,null),Teacher(5,0)};
        var scarce=SupervisionBalancer.Allocate(varied,students.Take(20).ToArray());
        Check(scarce.Count(d=>d.Error==null)==14&&scarce.Count(d=>d.Error!=null)==6,"unequal quotas / insufficient capacity leave explicit unassigned rows");
        Check(scarce.Where(d=>d.Error==null).GroupBy(d=>d.LecturerId).All(g=>g.Count()==varied.Single(t=>t.Id==g.Key).Limit),"every configured seat used without overrun; unset and zero quotas excluded");
        var invalid=SupervisionBalancer.Allocate(teachers,[new(1,"NULL",null,null),new(2,"LOW",1.99m,null),new(3,"HIGH",4.01m,null),new(4,"OK",2m,null),new(5,"BLOCK",3m,null,null,"Không có đăng ký chính thức")]);
        Check(invalid.Count(d=>d.Error==null)==1&&invalid.Where(d=>d.StudentId!=4).All(d=>d.LecturerId==null),"null / out-of-range GPA and ineligible students are excluded without zero fallback");
        var fixedRows=new[]{new SupervisionBalancer.Student(101,"OLD",null,null,1),new(102,"OLD2",4m,null,1)}.Concat(students.Take(8)).ToArray();
        var fixedResult=SupervisionBalancer.Allocate([Teacher(1,5,2),Teacher(2,5)],fixedRows);
        Check(fixedResult.Where(d=>d.StudentId>=101).All(d=>d.LecturerId==1&&d.Explanation.Contains("Giữ nguyên")),"existing assignments including missing historical GPA remain fixed");
        Check(fixedResult.Count(d=>d.LecturerId==1)==5&&fixedResult.Count(d=>d.LecturerId==2)==5,"existing load participates in capacity and count balancing");
        var expertise=SupervisionBalancer.Allocate([Teacher(1,2,0,"Java"),Teacher(2,2,0,"Python")],[new(1,"PY",3.5m,"Python"),new(2,"JAVA",3m,"Java")]);
        Check(expertise.Single(d=>d.StudentId==1).LecturerId==2&&expertise.Single(d=>d.StudentId==2).LecturerId==1,"expertise is respected within the minimum-load tier");
        var old=new[]{new SupervisionStudent(1,1,"OLD","Existing","C",null,1,"T","Official","","",null)};
        var summary=SupervisionBalancer.Summarize([Teacher(1,5,1)],old,[new SupervisionChoice(2,2,1,"NEW","New","T","",null,null){Gpa=3.5m,ClassName="C"}]);
        Check(summary[0].Count==2&&summary[0].Average==3.5m&&summary[0].Missing==1&&summary[0].Proposed==1&&summary[0].Remaining==3,"summary separates official / proposed counts and omits unknown GPA from mean");
        var ties=SupervisionBalancer.Allocate(teachers,students.Select(s=>s with{Gpa=3m}).ToArray());
        Check(ties.GroupBy(d=>d.LecturerId).All(g=>g.Count() is 8 or 9),"equal GPA remains deterministic and balanced");
        var folder=Path.GetFullPath(".qa/test-results/"+checkpoint);Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"algorithm.json"),JsonSerializer.Serialize(new{Passed=passed,Students=100,Lecturers=12,MinimumLoad=groups.Min(g=>g.Count()),MaximumLoad=groups.Max(g=>g.Count()),GpaMeanSpread=gap,Policy=SupervisionBalancer.Policy},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"Passed: {passed}, Failed: 0; 100/12 GPA spread={gap:0.0000}");
    }
    private static async Task FixlabMain(string phase,string checkpoint="fixlab02")
    {
        using var app=new MainLoginFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        var snapshot=await CaptureExistingAsync(app.Connection);
        var safe=snapshot.Select(t=>new{Name=t.Name,t.Digest,Rows=JsonDocument.Parse(t.KeyJson).RootElement.GetArrayLength()}).ToArray();
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var official=db.CourseEnrollments.AsNoTracking().Where(e=>e.InternshipRoundId==5&&e.RegistrationStatus=="Enrolled");
        if(await official.CountAsync(e=>e.SupervisorLecturerId!=null)!=318||await official.CountAsync(e=>e.SupervisorLecturerId==null)!=3||
           await official.CountAsync(e=>e.AssignmentSource=="School")!=158||await official.CountAsync(e=>e.AssignmentSource=="Auto")!=160||
           await db.ThesisRounds.Where(r=>r.ThesisRoundId==2).Select(r=>r.Status).SingleAsync()!="Draft")throw new InvalidOperationException("Main baseline differs from owner handover");
        var admin=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
        var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();
        var page=await service.ListAsync("Internship",5,null,null,null,1,admin);
        if(page.Assigned!=318||page.Balance.Sum(b=>b.Count)!=318||page.Balance.Any(b=>b.Proposed!=0))throw new InvalidOperationException("Official dashboard summary mismatch");
        var token=await service.PreviewAsync(new(){Module="Internship",RoundId=5,Mode="Auto",Reason="Read-only preservation check",Reference="FIXLAB-02 main read-only"},admin);
        var preview=await service.GetPreviewAsync(token,admin);
        if(preview.Preserved!=318||preview.Rows.Any(r=>r.Error==null)||preview.Rows.Count!=3)throw new InvalidOperationException("Auto preview must preserve all 318 and block three missing GPA");
        await VerifyExistingAsync(app.Connection,snapshot);
        var folder=Path.GetFullPath(".qa/test-results/"+checkpoint);Directory.CreateDirectory(folder);var file=Path.Combine(folder,"main-before.json");
        var json=JsonSerializer.Serialize(safe,new JsonSerializerOptions{WriteIndented=true});
        if(phase=="before") {if(File.Exists(file)&&File.ReadAllText(file)!=json)throw new InvalidOperationException("Existing before evidence differs; reconcile first");File.WriteAllText(file,json);}
        else if(!File.Exists(file)||File.ReadAllText(file)!=json)throw new InvalidOperationException("Main data changed since FIXLAB baseline; reconcile");
        File.WriteAllText(Path.Combine(folder,$"main-{phase}-receipt.json"),JsonSerializer.Serialize(new{Phase=phase,Tables=safe.Length,BusinessTables=safe.Count(t=>t.Name!="sysdiagrams"),Official=318,School=158,Auto=160,MissingGpaUnassigned=3,ThesisStatus="Draft",Preserved=true,DatabaseWrites=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"PASS FIXLAB02 main {phase}: {safe.Length} tables unchanged; 318 fixed (158 School + 160 Auto); 3 blocked; thesis Draft; SELECT-only interceptor");
    }
    private static async Task FixlabInventory()
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var builder=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"};
        using var app=new TestApp(builder.ConnectionString){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
        var rows=await app.ReadAsync(async db=>await db.CourseEnrollments.Where(e=>e.InternshipRoundId!=null).GroupBy(e=>new{e.InternshipRoundId,e.Student.Class.Major.DepartmentId}).Select(g=>new{g.Key.InternshipRoundId,g.Key.DepartmentId,Total=g.Count(),Assigned=g.Count(e=>e.SupervisorLecturerId!=null),Missing=g.Count(e=>e.Student.Gpa==null)}).ToArrayAsync());
        Console.WriteLine(JsonSerializer.Serialize(rows));
    }
}

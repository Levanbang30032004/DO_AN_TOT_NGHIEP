using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task FixlabShared(bool browser,bool adjustments=false,bool desktop=false)
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await DoAnTotNghiep.Data.Stage3SchemaVerifier.VerifyAsync(connection);
        using var app=new TestApp(connection){UseStage3Sql=true};
        app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(app.TempRoot,"supervision");
        if(browser)app.Services.GetRequiredService<ILoggerFactory>().AddProvider(new FixlabSqlFailureLogger());
        // Reuse synthetic profiles and a confirmed training program. Add only one
        // scoped test round; never reset or replace existing fixtures or accounts.
        var name=desktop?"[TEST FIXLAB-02 R2 DESKTOP] 100 SV / 12 GV":adjustments?"[TEST FIXLAB-03] Dieu chuyen preview 12 SV / 2 GV":"[TEST FIXLAB-02] Can bang GPA 100 SV / 12 GV";
        var validStudents=adjustments?12:100;var teacherCount=adjustments?2:12;var quotaLimit=adjustments?8:10;var label=adjustments?"FIXLAB-03":"FIXLAB-02";
        var existingBefore=await CaptureExistingAsync(connection);
        // On a repeat run, exclude only the task's mutable allocation/quota rows
        // from preservation, retaining verification of every unrelated row.
        var ownIds=await app.ReadAsync(async db=>new{
            Quotas=await db.RoundLecturerQuotas.Where(q=>q.InternshipRoundId!=null&&db.InternshipRounds.Any(r=>r.InternshipRoundId==q.InternshipRoundId&&r.RoundName==name)).Select(q=>q.QuotaId).ToArrayAsync(),
            Enrollments=await db.CourseEnrollments.Where(e=>e.InternshipRoundId!=null&&db.InternshipRounds.Any(r=>r.InternshipRoundId==e.InternshipRoundId&&r.RoundName==name)).Select(e=>e.EnrollmentId).ToArrayAsync()});
        await using(var preservedConnection=new SqlConnection(connection)){
            await preservedConnection.OpenAsync();
            for(var index=0;index<existingBefore.Length;index++){
                var table=existingBefore[index];var excluded=table.Name=="RoundLecturerQuotas"?ownIds.Quotas:table.Name=="CourseEnrollments"?ownIds.Enrollments:[];
                if(excluded.Length==0)continue;
                using var keys=JsonDocument.Parse(table.KeyJson);
                table=table with{KeyJson=JsonSerializer.Serialize(keys.RootElement.EnumerateArray().Where(k=>!excluded.Contains(k.GetProperty(table.Keys[0]).GetInt32())).ToArray())};
                existingBefore[index]=table with{Digest=await ExistingDigest(preservedConnection,table)};
            }
        }
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        var fixture=await app.ReadAsync(async db=>{
            var sourceRound=await db.CourseEnrollments.Where(e=>e.InternshipRoundId!=null).GroupBy(e=>e.InternshipRoundId).Where(g=>g.Count()==321).Select(g=>g.Key!.Value).SingleAsync();
            var students=await db.Students.AsNoTracking().Where(s=>db.CourseEnrollments.Any(e=>e.StudentId==s.StudentId&&e.InternshipRoundId==sourceRound)).Include(s=>s.Class).ThenInclude(c=>c.Major).OrderBy(s=>s.StudentCode).ToArrayAsync();
            if(students.Length!=321)throw new InvalidOperationException("Expected existing 321 synthetic demo profiles; do not create replacements");
            var selected=students.Where(s=>SupervisionBalancer.ValidGpa(s.Gpa)).Take(validStudents).Concat(students.Where(s=>s.Gpa==null)).ToArray();
            if(selected.Length!=validStudents+3)throw new InvalidOperationException("Expected valid GPA sample + 3 missing profiles");
            var dept=selected[0].Class.Major.DepartmentId;
            var source=await db.CourseEnrollments.AsNoTracking().Where(e=>e.StudentId==selected[0].StudentId&&e.InternshipRoundId==sourceRound).Select(e=>new{e.Scope.ProgramVersionId,e.Scope.InternshipRound!.TermId}).FirstAsync();
            var teachers=await db.Lecturers.AsNoTracking().Where(l=>l.DepartmentId==dept&&l.LecturerNavigation.IsActive).OrderBy(l=>l.LecturerCode).Select(l=>l.LecturerId).Take(teacherCount).ToArrayAsync();
            var admin=await db.Users.Where(u=>u.IsActive&&u.Email.StartsWith("GV3")&&u.Email.EndsWith("admin@example.invalid")&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).OrderBy(u=>u.UserId).Select(u=>new{u.UserId,u.Email}).FirstAsync();
            var other=await db.Users.Where(u=>u.IsActive&&u.UserId!=admin.UserId&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
            return new{Students=selected.Select(s=>s.StudentId).ToArray(),Codes=selected.Select(s=>s.StudentCode).ToArray(),Department=dept,source.ProgramVersionId,source.TermId,Teachers=teachers,Admin=admin.UserId,admin.Email,OtherAdmin=other};
        });
        if(fixture.Teachers.Length!=teacherCount)throw new InvalidOperationException("Expected existing active synthetic lecturers");
        var round=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.RoundName==name).Select(r=>(int?)r.InternshipRoundId).SingleOrDefaultAsync());
        if(round==null){var now=app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
            round=await Use<InternshipRoundService,int>(s=>s.SaveAsync(0,new(){Name=name,TermId=fixture.TermId,DepartmentId=fixture.Department,
                RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(7),Start=DateOnly.FromDateTime(now.AddDays(8)),End=DateOnly.FromDateTime(now.AddDays(60))},new(fixture.Admin,"Admin")));
        }
        var id=round.Value;
        var status=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==id).Select(r=>r.Status).SingleAsync());
        if(status=="Draft"){
            var form=await Use<InternshipRoundService,InternshipRoundForm>(s=>s.EditAsync(id,new(fixture.Admin,"Admin")));
            await Use<InternshipRoundService,int>(s=>s.SetStatusAsync(id,new(){Decision="Open",Version=form.Version!},new(fixture.Admin,"Admin")));
        }else if(status!="Open")throw new InvalidOperationException("Scoped test round changed; do not reopen it");
        var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.InternshipRoundId==id&&s.ProgramVersionId==fixture.ProgramVersionId).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());
        scopeId??=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Internship",RoundId=id,ProgramVersionId=fixture.ProgramVersionId,SourceReference="Synthetic "+label+" verification"},fixture.Admin));
        var existing=await app.ReadAsync(db=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==id).Select(e=>e.StudentId).ToArrayAsync());
        if(existing.Length==0){var token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=id,ScopeId=scopeId.Value,InputKind="Manual",ManualCodes=string.Join('\n',fixture.Codes),SourceReference=$"Synthetic {label}: {validStudents} valid GPA and 3 missing, existing profiles only"},fixture.Admin));
            await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,fixture.Admin));
        }else if(!existing.Order().SequenceEqual(fixture.Students.Order()))throw new InvalidOperationException("Partial fixture requires reconciliation; never reset");
        foreach(var teacher in fixture.Teachers){
            var quota=await app.ReadAsync(db=>db.RoundLecturerQuotas.AsNoTracking().Where(q=>q.InternshipRoundId==id&&q.LecturerId==teacher).SingleOrDefaultAsync());
            if(quota==null)await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=id,LecturerId=teacher,StudentLimit=quotaLimit,Version="new"},fixture.Admin));
            else if(quota.StudentLimit!=quotaLimit)throw new InvalidOperationException("Fixture quota changed; do not overwrite");
        }
        var assigned=await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.SupervisorLecturerId!=null));
        if(assigned==0){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=id,Mode="Manual",StudentIds=[fixture.Students[0]],LecturerId=fixture.Teachers[0],Reason="Synthetic fixed assignment to preserve",Reference=label+" scoped fixture"},fixture.Admin));
            await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,fixture.Admin,false));assigned=1;
        }
        var folder=Path.GetFullPath(".qa/test-results/"+(desktop?"fixlab02-desktop-20261207":adjustments?"fixlab03":"fixlab02"));Directory.CreateDirectory(folder);
        if(browser){
            Console.WriteLine("FIXLAB_BROWSER_FIXTURE "+JsonSerializer.Serialize(new{Round=id,fixture.Email,Student=fixture.Students[0],Lecturer=fixture.Teachers[0],Assigned=assigned,Valid=validStudents,Total=validStudents+3,TeacherCount=teacherCount}));
            await GradingChecks.BrowserHost.Run(app);
            if(desktop){
                var result=await app.ReadAsync(async db=>new{Round=id,Total=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id),
                    Assigned=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.SupervisorLecturerId!=null),
                    MissingGpa=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.SupervisorLecturerId==null&&e.Student.Gpa==null),
                    Manual=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.AssignmentSource=="Manual"),
                    Auto=await db.CourseEnrollments.CountAsync(e=>e.InternshipRoundId==id&&e.AssignmentSource=="Auto")});
                if(result.Total!=103||result.Assigned!=100||result.MissingGpa!=3||result.Manual!=3||result.Auto!=97)throw new InvalidOperationException("Desktop end-to-end database result differs from two swaps plus preserved fixed assignment");
                var moved=JsonSerializer.Deserialize<SupervisionOverride[]>(File.ReadAllText(Path.Combine(folder,"moved-students.json")))!;
                foreach(var row in moved)if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.InternshipRoundId==id&&e.StudentId==row.StudentId&&e.SupervisorLecturerId==row.LecturerId&&e.AssignmentSource=="Manual")))throw new InvalidOperationException("Saved lecturer differs from actual browser selection");
                File.WriteAllText(Path.Combine(folder,"saved-sql-result.json"),JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            }
        }else{
            var passed=0;void Check(bool ok,string assertion){if(!ok)throw new InvalidOperationException(assertion);passed++;Console.WriteLine("PASS "+label+" SQL "+assertion);}
            async Task<SupervisionPreview> Preview(){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Internship",RoundId=id,Mode="Auto",ReplaceExisting=true,Reason="Synthetic GPA-balanced allocation",Reference="FIXLAB-02 scoped native check"},fixture.Admin));return await Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(token,fixture.Admin));}
            var before=await CaptureExistingAsync(connection);var first=await Preview();var second=await Preview();
            Check(first.Rows.Count==validStudents+3-assigned&&first.Rows.Count(r=>r.Error==null)==validStudents-assigned,"service uses official scope and preserves existing supervisors");
            Check(first.Preserved==assigned&&!first.ReplaceExisting&&first.Rows.Count(r=>r.Gpa==null&&r.Error!=null)==3,"Auto ignores replacement flag; three missing GPA remain unassigned");
            Check(JsonSerializer.Serialize(first.Rows)==JsonSerializer.Serialize(second.Rows),"real SQL snapshots give reproducible choices and explanations");
            Check(first.Balance.Where(r=>r.Lecturer.Limit.HasValue).Sum(r=>r.Count)==validStudents&&first.Balance.All(r=>r.Remaining==null||r.Remaining>=0),"projected counts include preserved assignments without quota overrun");
            await VerifyExistingAsync(connection,before);Check(true,"both previews perform no business writes");
            try{await Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(first.Token,fixture.OtherAdmin));throw new InvalidOperationException("Preview leaked");}catch(InternshipRuleException e)when(e.Status==404){Check(true,"another Admin cannot read owner preview");}
            try{await Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(first.Token,fixture.Teachers[0]));throw new InvalidOperationException("Lecturer gained Admin rights");}catch(InternshipRuleException e)when(e.Status==403){Check(true,"Lecturer cannot use Admin allocation service");}
            var page=await Use<SupervisionService,SupervisionPage>(s=>s.ListAsync("Internship",id,null,null,null,1,fixture.Admin));
            var teacher=page.Lecturers.Single(l=>l.Id==fixture.Teachers[0]);
            await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=id,LecturerId=teacher.Id,StudentLimit=quotaLimit+1,Version=teacher.Version},fixture.Admin));
            try{await Use<SupervisionService,int>(s=>s.ConfirmAsync(first.Token,fixture.Admin,false));throw new InvalidOperationException("Stale preview committed");}catch(InternshipRuleException e)when(e.Status==409){Check(true,"changed quota invalidates confirmation within Serializable transaction");}
            page=await Use<SupervisionService,SupervisionPage>(s=>s.ListAsync("Internship",id,null,null,null,1,fixture.Admin));teacher=page.Lecturers.Single(l=>l.Id==teacher.Id);
            await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=id,LecturerId=teacher.Id,StudentLimit=quotaLimit,Version=teacher.Version},fixture.Admin));
            try{await Use<SupervisionService,int>(s=>s.ConfirmAsync(first.Token,fixture.Admin,false));throw new InvalidOperationException("ABA quota preview committed");}catch(InternshipRuleException e)when(e.Status==409){Check(true,"quota changed then restored still invalidates old preview");}
            var expiring=await Preview();app.Clock.Advance(TimeSpan.FromMinutes(16));
            try{await Use<SupervisionService,SupervisionPreview>(s=>s.GetPreviewAsync(expiring.Token,fixture.Admin));throw new InvalidOperationException("Expired preview read");}catch(InternshipRuleException e)when(e.Status==404){Check(true,"preview expires on injected TimeProvider");}finally{app.Clock.Advance(TimeSpan.FromMinutes(-16));}
            if(adjustments)passed+=await FixlabAdjustments(app,id,fixture.Admin,fixture.OtherAdmin,fixture.Teachers,fixture.Students[0]);
            File.WriteAllText(Path.Combine(folder,"native.json"),JsonSerializer.Serialize(new{Passed=passed,Round=id,Students=validStudents+3,ValidGpa=validStudents,Lecturers=teacherCount,Preserved=assigned},new JsonSerializerOptions{WriteIndented=true}));
            Console.WriteLine($"Passed: {passed}, Failed: 0; scoped native SQL");
        }
        // Scoped quota rows may change in the native test. All pre-existing fixture
        // rows outside this task round must retain their original values.
        await VerifyExistingAsync(connection,existingBefore);
        File.WriteAllText(Path.Combine(folder,"fixture.json"),JsonSerializer.Serialize(new{Round=id,Database="DO_AN_STAGE1_TEST_STAGE3_20261128",ReusedStudents=validStudents+3,ReusedLecturers=teacherCount,CreatedAccounts=0,SchemaChanges=0},new JsonSerializerOptions{WriteIndented=true}));
    }
}

// Test-only diagnostics: never emit SQL, parameters, credentials or row values.
internal sealed class FixlabSqlFailureLogger:ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)=>new SafeLogger();
    public void Dispose(){}
    private sealed class SafeLogger:ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)where TState:notnull=>null;
        public bool IsEnabled(LogLevel level)=>level>=LogLevel.Error;
        public void Log<TState>(LogLevel level,EventId id,TState state,Exception? exception,Func<TState,Exception?,string> formatter)
        {
            for(var error=exception;error!=null;error=error.InnerException)
                if(error is SqlException sql){Console.Error.WriteLine($"FIXLAB_SQL_DIAGNOSTIC number={sql.Number}, event={id.Id}");break;}
        }
    }
}

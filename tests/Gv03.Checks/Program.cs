using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;

internal static partial class Entry
{
public static async Task<int> Main(string[] args)
{
    try {await Run(args);return 0;}
    catch(Exception e){Console.Error.WriteLine($"GV03 STOP: {e.GetType().Name}; SQL={(e as SqlException)?.Number??(e.InnerException as SqlException)?.Number}; {e.StackTrace}");if(args.Contains("--native-shared")||(args.Any(a=>a.StartsWith("--fixlab",StringComparison.Ordinal))&&e is not SqlException))Console.Error.WriteLine(e.Message);return 1;}
}

static async Task Run(string[] args)
{
    if(args.SequenceEqual(new[]{"--recruitment-realtime-host","--allow-scoped-test-writes","--keep-running"})){await RecruitmentRealtimeHost();return;}
    if(args.SequenceEqual(new[]{"--recruitment-main-audience-read-only"})){await RecruitmentMainAudience();return;}
    if(args.SequenceEqual(new[]{"--recruitment-availability","--allow-test-database-writes"})){await RecruitmentAvailabilityChecks();return;}
    if(args.SequenceEqual(new[]{"--recruitment-availability-closed","--allow-test-database-writes"})){await RecruitmentAvailabilityClosedChecks();return;}
    if(args.SequenceEqual(new[]{"--report-figures-host","--read-only","--keep-running"})){await ReportFiguresHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-integrated","--allow-test-database-writes"})){await ReleaseIntegrated();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-verify-read-only"})){await ReleaseVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-chain","--allow-test-database-writes"})){await ReleaseChain();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-thesis","--allow-test-database-writes"})){await ReleaseThesis();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-host","--allow-scoped-test-writes","--keep-running"})){await ReleaseHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-backup-read-only"})){await ReleaseBackupCheck();return;}
    if(args.SequenceEqual(new[]{"--fixlab10-production-read-only"})){await ReleaseProductionCheck();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-native-read-only"})){await UiReviewChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-host","--read-only","--keep-running"})){await UiReviewHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-verify-read-only"})){await UiReviewVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-reader-guards"})){UiReaderGuards();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-supplement-read-only"})){await UiReviewSupplement();return;}
    if(args.SequenceEqual(new[]{"--fixlab09-capacity-read-only"})){await UiEmployerCapacityCheck();return;}
    if(args.SequenceEqual(new[]{"--fixlab08-prepare"})){await ProgressPrepare();return;}
    if(args.SequenceEqual(new[]{"--fixlab08-native","--allow-test-database-writes"})){await ProgressNative();return;}
    if(args.SequenceEqual(new[]{"--fixlab08-host","--allow-test-database-writes","--keep-running"})){await ProgressHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab08-verify-read-only"})){await ProgressVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-prepare","--allow-test-database-writes"})){await AllocationPreferencePrepare();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-unit"})){AllocationPreferenceUnit();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-native","--allow-test-database-writes"})){await AllocationPreferenceNative();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-complete-fixture","--allow-test-database-writes"})){await AllocationPreferenceCompleteFixture();return;}
    if(args.SequenceEqual(new[]{"--fixlab07-prepare","--allow-test-database-writes"})){await RecruitmentPrepare();return;}
    if(args.SequenceEqual(new[]{"--fixlab07-native","--allow-test-database-writes"})){await RecruitmentNative();return;}
    if(args.SequenceEqual(new[]{"--fixlab07-host","--allow-test-database-writes","--keep-running"})){await RecruitmentHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab07-review-read-only"})){await RecruitmentReviewChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab07-consistency","--allow-test-database-writes"})){await RecruitmentConsistencyChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-host","--allow-test-database-writes","--keep-running"})){await AllocationPreferenceHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab06-verify-read-only"})){await AllocationPreferenceVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-read-only"})){await PreferenceChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-r2-prepare","--allow-test-database-writes"})){await PreferenceR2Prepare();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-r2-native","--allow-private-storage-writes"})){await PreferenceR2Native();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-r2-verify-read-only"})){await PreferenceR2Verify();return;}
    if(args.Length==2&&args[0]=="--fixlab05-lock-probe"&&int.TryParse(args[1],out var preferenceRound)&&preferenceRound>0){try{using var handle=new FileStream(Path.Combine(PreferenceFolder,"private-files","preferences",preferenceRound.ToString(),"snapshot.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None);throw new InvalidOperationException("Expected a held lock");}catch(IOException){Console.WriteLine("LOCK_BLOCKED");return;}}
    if(args.SequenceEqual(new[]{"--fixlab05-storage","--allow-private-storage-writes"})){await PreferenceStorageChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-readiness-main-read-only"})){await PreferenceReadinessChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-browser-verify","--allow-private-storage-writes"})){await PreferenceBrowserVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-prepare-third-company","--allow-test-database-writes"})){await PreferencePrepareThirdCompany();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-prepare-catalog","--allow-test-database-writes"})){await PreferencePrepareCatalog();return;}
    if(args.SequenceEqual(new[]{"--fixlab05-host","--allow-private-storage-writes","--keep-running"})){await PreferenceHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-native","--allow-test-database-writes"})){await AgreementNative();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-student-topic","--allow-test-database-writes"})){await StudentTopicChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-host","--allow-test-database-writes","--keep-running"})){await AgreementHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-advance","--allow-test-database-writes"})){await AgreementAdvance();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-verify"})){await AgreementVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-main-read-only"})){await AgreementMainReadOnly();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-owner","--allow-test-database-writes"})){await AgreementPrepareOwner();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-owner-advance","--allow-test-database-writes"})){await AgreementOwnerAdvance();return;}
    if(args.SequenceEqual(new[]{"--fixlab04-final-guard","--allow-test-database-writes"})){await AgreementFinalGuard();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-deployment-checks"})){await WorkflowDeploymentChecks();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-thesis-excel","--allow-test-database-writes"})){await WorkflowThesisExcel();return;}
    if(args.Length==2&&args[0]=="--fixlab03-readiness-sql"&&args[1] is "before" or "after"){await WorkflowReadinessSql(args[1]);return;}
    if(args.SequenceEqual(new[]{"--fixlab03-readiness-prepare","--allow-test-database-writes"})){await WorkflowPrepareThesis();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-readiness-owner","--allow-test-database-writes"})){await WorkflowPrepareAcceptance("readiness-owner",false);return;}
    if(args.SequenceEqual(new[]{"--fixlab03-workflow-native","--allow-test-database-writes"})){await WorkflowNative();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-workflow-host","--allow-test-database-writes","--keep-running"})){await WorkflowHost();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-workflow-browser-verify"})){await WorkflowBrowserVerify();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-workflow-prepare-acceptance","--allow-test-database-writes"})){await WorkflowPrepareAcceptance();return;}
    if(args.SequenceEqual(new[]{"--fixlab03-workflow-storage-checks"})){await WorkflowStorageChecks();return;}
    if(args.Length==2&&args[0]=="--fixlab03-workflow-lock-probe"&&int.TryParse(args[1],out var workflowLockRound)&&workflowLockRound>0){if(WorkflowLockProbe(workflowLockRound)!=0)throw new InvalidOperationException("Cross-process lock was not enforced");return;}
    if(args.SequenceEqual(new[]{"--fixlab02-acceptance-host","--keep-running-read-only"})){await Fixlab02Acceptance.Run();return;}
    if(args.SequenceEqual(new[]{"--fixlab02-acceptance-unit"})){FixlabUnit("fixlab02-refinement-20261206");return;}
    if(args.SequenceEqual(new[]{"--fixlab02-refinement-excel"})){await FixlabRefinementExcel();return;}
    if(args.SequenceEqual(new[]{"--fixlab02-refinement-excel-files"})){FixlabRefinementExcelFiles();return;}
    if(args.SequenceEqual(new[]{"--fixlab02-desktop-browser-shared","--allow-test-database-writes"})){await FixlabShared(true,false,true);return;}
    if(args.Length==2&&args[0]=="--fixlab02-acceptance-main-read-only"&&args[1] is "before" or "after"){await FixlabMain(args[1],"fixlab02-refinement-20261206");return;}
    if(args.Length==2&&args[0]=="--fixlab02-acceptance-shared-read-only"&&args[1] is "before" or "after"){await FixlabAcceptanceSharedRead(args[1]);return;}
    if(args.SequenceEqual(new[]{"--fixlab-unit"})){FixlabUnit();return;}
    if(args.Length==2&&args[0]=="--fixlab-main-read-only"&&args[1] is "before" or "after"){await FixlabMain(args[1]);return;}
    if(args.SequenceEqual(new[]{"--fixlab-shared-inventory"})){await FixlabInventory();return;}
    if(args.SequenceEqual(new[]{"--fixlab-shared","--allow-test-database-writes"})){await FixlabShared(false);return;}
    if(args.SequenceEqual(new[]{"--fixlab-browser-shared","--allow-test-database-writes"})){await FixlabShared(true);return;}
    if(args.SequenceEqual(new[]{"--fixlab03-shared","--allow-test-database-writes"})){await FixlabShared(false,true);return;}
    if(args.SequenceEqual(new[]{"--fixlab03-browser-shared","--allow-test-database-writes"})){await FixlabShared(true,true);return;}
    if(args.Length==2&&args[0]=="--fixlab03-main-read-only"&&args[1] is "before" or "after"){await FixlabMain(args[1],"fixlab03");return;}
    if(args.SequenceEqual(new[]{"--auth-resource-ram"})){await AuthResourceChecks();return;}
    if(args.SequenceEqual(new[]{"--login-emergency-read-only"})){await LoginEmergencyReadOnly();return;}
    if(args.SequenceEqual(new[]{"--confirm-main-supervision","--owner-authorized"})){await ConfirmOfficialMain();return;}
    if(args.SequenceEqual(new[]{"--main-supervision-read-only"})){await MainSupervisionReadOnly();return;}
    if(args.Length==0||args[0]=="--unit") {Unit();return;}
    if(args.SequenceEqual(new[]{"--mvc-contract","--verify-existing-add-gv03"})){Contracts();return;}
    if(args.SequenceEqual(new[]{"--browser-shared","--allow-test-database-writes"})){await Browser();return;}
    if(args.SequenceEqual(new[]{"--native-shared","--allow-test-database-writes"})) {await Native();return;}
    if(args.SequenceEqual(new[]{"--preservation-shared","--read-only"})) {
        var testConnection=Environment.GetEnvironmentVariable("GV03_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Shared connection required.");
        if(new SqlConnectionStringBuilder(testConnection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only shared is permitted.");
        var before=await CaptureExistingAsync(testConnection);await VerifyExistingAsync(testConnection,before);Console.WriteLine("PASS existing-row preservation capture and comparison: "+before.Length+" tables.");return;
    }
    if(args.Length==3&&args[0]=="--verify-main-logins"&&args[2]=="--owner-authorized"){await VerifyMainLogins(args[1]);return;}
    if(args.Length!=3||args[0]!="--provision-main"||args[2]!="--owner-authorized")throw new InvalidOperationException("Explicit provisioning arguments required.");
    var root=Directory.GetCurrentDirectory();var privateDir=Path.GetFullPath(args[1]);
    if(!privateDir.StartsWith(@"F:\DO_AN_TOT_NGHIEP\.qa\",StringComparison.OrdinalIgnoreCase)||!Directory.Exists(privateDir)||
       (File.GetAttributes(privateDir)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Expected protected owner handover directory outside Git.");
    var receiptPath=Path.Combine(privateDir,"provision-receipt.json");if(File.Exists(receiptPath))throw new InvalidOperationException("Provisioning already recorded; do not repeat.");
    foreach(var drive in new[]{"C:\\","F:\\"})if(new DriveInfo(drive).AvailableFreeSpace<21L*1024*1024*1024)throw new IOException("Disk reserve.");
    using var source=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(privateDir,"reconciliation-private.json")));
    var sourceHash=source.RootElement.GetProperty("SourceHash").GetString()!;
    using var location=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(privateDir,"source-location.json")));
    var pdf=location.RootElement.GetProperty("Pdf").GetString()!;
    await using(var pdfStream=File.OpenRead(pdf))if(!string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(pdfStream)),sourceHash,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Source PDF hash mismatch.");
    foreach(var file in new[]{"DANH_SACH_TAI_KHOAN_SINH_VIEN_BO_SUNG.xlsx","DANH_SACH_TAI_KHOAN_GIANG_VIEN_BO_SUNG.xlsx"})if(File.Exists(Path.Combine(privateDir,file)))throw new IOException("Handover file already exists; reconcile rather than overwrite.");
    var sourceStudents=source.RootElement.GetProperty("Students").EnumerateArray().ToArray();
    var sourceLecturers=source.RootElement.GetProperty("Lecturers").EnumerateArray().ToArray();
    if(sourceStudents.Length!=177||sourceLecturers.Length!=21)throw new InvalidDataException("Source counts mismatch.");
    using var ddl=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(privateDir,"main-ddl-receipt.json")));
    if(!ddl.RootElement.GetProperty("Preserved").GetBoolean())throw new InvalidOperationException("Main deployment proof missing.");
    var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development"});
    builder.Logging.ClearProviders();
    var connection=builder.Configuration.GetConnectionString("DefaultConnection")!;
    var cs=new SqlConnectionStringBuilder(connection);
    if(cs.InitialCatalog!="DO_AN_TOT_NGHIEP"||!cs.IntegratedSecurity)throw new InvalidOperationException("Main Windows-auth target required.");
    await Stage3SchemaVerifier.VerifyAsync(connection);
    builder.Services.AddSingleton(new Stage3SchemaState(true));
    builder.Services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(connection));
    builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
    builder.Services.AddScoped<IPasswordHasher<User>,PasswordHasher<User>>();
    builder.Services.AddSingleton<StudentHandoverStore>();builder.Services.AddScoped<StudentAccountService>();builder.Services.AddScoped<AdminAccountService>();
    builder.Services.AddScoped<AdminCatalogService>();builder.Services.AddScoped<TrainingCatalogService>();builder.Services.AddScoped<SupervisionDraftStore>();
    var protection=builder.Services.AddDataProtection().SetApplicationName("DoAnTotNghiep");
    if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Provisioning requires the protected Windows owner environment.");
    if(builder.Configuration["Account:DataProtectionKeyDirectory"] is string keys)protection.PersistKeysToFileSystem(new DirectoryInfo(keys)).ProtectKeysWithDpapi();
    await using var app=builder.Build();using var scope=app.Services.CreateScope();var sp=scope.ServiceProvider;var db=sp.GetRequiredService<DoAnDbContext>();
    var actor=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Admin)).OrderBy(u=>u.UserId).Select(u=>u.UserId).FirstAsync();
    var oldUsers=await db.Users.AsNoTracking().OrderBy(u=>u.UserId).Select(u=>new{u.UserId,u.Email,u.PasswordHash,u.FullName,u.PhoneNumber,u.IsActive,u.CreatedAt}).ToArrayAsync();
    var oldStudentCount=await db.Students.CountAsync();if(oldStudentCount!=320)throw new InvalidOperationException("Main changed since reconciliation.");
    var oldUserMax=oldUsers.Max(u=>u.UserId);var oldUsersHash=Digest(oldUsers);
    var oldStudentsHash=Digest(await db.Students.AsNoTracking().OrderBy(s=>s.StudentId).Select(s=>new{s.StudentId,s.StudentCode,s.ClassId,s.Gpa,s.AccumulatedCredits,s.Skills,s.DefaultCvUrl,s.TrainingProgramVersionId}).ToArrayAsync());
    var oldRolesHash=Digest(await db.UserRoles.AsNoTracking().Where(r=>r.UserId<=oldUserMax).OrderBy(r=>r.UserId).ThenBy(r=>r.RoleId).Select(r=>new{r.UserId,r.RoleId,r.AssignedAt}).ToArrayAsync());
    var hasher=sp.GetRequiredService<IPasswordHasher<User>>();var recovery=sp.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.GV03.PrivateCredentials.v1");
    var credentials=new List<Credential>();var studentPasswords=new Dictionary<string,string>();
    var recoveryPath=Path.Combine(privateDir,"credentials.protected");if(File.Exists(recoveryPath))throw new IOException("Existing credential recovery must be reconciled.");
    void SaveRecovery(){var pending=recoveryPath+".pending";File.WriteAllBytes(pending,recovery.Protect(JsonSerializer.SerializeToUtf8Bytes(credentials)));File.Move(pending,recoveryPath,true);}
    var catalog=sp.GetRequiredService<AdminCatalogService>();
    var sourceClasses=source.RootElement.GetProperty("NewClasses").EnumerateArray().ToArray();var newClasses=sourceClasses.Length;
    var classLabels=new Dictionary<string,string>();
    using var backupProof=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(privateDir,"backup-gv03-20261129T083843Z","manifest.json")));
    var backupTime=backupProof.RootElement.GetProperty("CreatedUtc").GetDateTime().ToUniversalTime();
    foreach(var x in sourceClasses) {
        var sourceLabel=x.GetProperty("Name").GetString()!;var majorId=x.GetProperty("MajorId").GetInt32();var cohort=x.GetProperty("CohortYear").GetString()!;
        var classCode=Regex.Match(sourceLabel,@"^[0-9]+K[0-9]+").Value;
        var majorCode=await db.Majors.Where(m=>m.MajorId==majorId).Select(m=>m.MajorCode).SingleAsync();
        if(string.IsNullOrEmpty(classCode)||majorCode.Any(c=>c>127))throw new InvalidDataException("Verified ASCII catalog code required for varchar class label.");
        var name=classCode+" "+majorCode;classLabels.Add(sourceLabel,name);
        var exact=await db.Classes.SingleOrDefaultAsync(c=>c.ClassName==name);
        if(exact!=null){if(exact.MajorId!=majorId||exact.CohortYear!=cohort)throw new InvalidDataException("Existing class code disagrees with source.");continue;}
        // Only repair the unreferenced class rows created by this interrupted task.
        // Original user classes and their labels are never edited.
        var taskClass=await db.Classes.SingleOrDefaultAsync(c=>c.ClassName==sourceLabel);
        if(taskClass!=null){
            var id=taskClass.ClassId.ToString();
            if(taskClass.MajorId!=majorId||taskClass.CohortYear!=cohort||await db.Students.AnyAsync(s=>s.ClassId==taskClass.ClassId)||
               !await db.AuditLogs.AnyAsync(a=>a.ActorUserId==actor&&a.EntityName=="Classes"&&a.EntityId==id&&a.ActionType=="Catalog.Create"&&a.CreatedAt>=backupTime))throw new InvalidOperationException("Class repair refused outside task-created, unreferenced rows.");
            var form=(await catalog.EditAsync("Classes",taskClass.ClassId))!;form.Name=name;
            if(!(await catalog.SaveAsync("Classes",taskClass.ClassId,form,actor)).Success)throw new InvalidOperationException("Source class label correction failed.");
        } else {
            var result=await catalog.SaveAsync("Classes",0,new CatalogForm{Name=name,CohortYear=cohort,ParentId=majorId},actor);
            if(!result.Success)throw new InvalidOperationException("Source class creation failed.");
        }
        db.ChangeTracker.Clear();
        if(!await db.Classes.AnyAsync(c=>c.ClassName==name&&c.MajorId==majorId&&c.CohortYear==cohort))throw new InvalidOperationException("Class label round-trip check failed.");
    }
    var preservation=await CaptureExistingAsync(connection);
    var training=sp.GetRequiredService<TrainingCatalogService>();var newCohorts=0;
    foreach(var code in sourceStudents.Select(s=>s.GetProperty("Cohort").GetString()!).Distinct())if(!await db.TrainingCohorts.AnyAsync(c=>c.CohortCode==code)) {
        await training.SaveCohortAsync(new(){Code=code,Name=code,IsActive=true},actor);newCohorts++;
    }
    var classes=await db.Classes.AsNoTracking().ToArrayAsync();var studentsBefore=await db.Students.AsNoTracking().ToDictionaryAsync(s=>s.StudentCode);
    var inputs=new List<StudentImportInput>();
    foreach(var r in sourceStudents.Where(r=>!studentsBefore.ContainsKey(r.GetProperty("Code").GetString()!))) {
        var code=r.GetProperty("Code").GetString()!;var classId=r.GetProperty("ClassId");
        var className=classId.ValueKind==JsonValueKind.Number?classes.Single(c=>c.ClassId==classId.GetInt32()).ClassName:classLabels.GetValueOrDefault(r.GetProperty("ClassName").GetString()!)??r.GetProperty("ClassName").GetString()!;
        var email=code+"@student.local";if(await db.Users.AnyAsync(u=>u.Email==email))throw new InvalidOperationException("Internal student login collision.");
        inputs.Add(new(inputs.Count+1,code,r.GetProperty("Name").GetString()!,email,className,null));
    }
    if(inputs.Count!=19)throw new InvalidDataException("Missing student count changed.");
    var studentService=sp.GetRequiredService<StudentAccountService>();var validation=await studentService.ValidateAsync(inputs);
    if(validation.Any(r=>!r.Valid)){
        Console.WriteLine(JsonSerializer.Serialize(new{ValidationErrors=validation.SelectMany(r=>r.Errors).GroupBy(e=>e).Select(g=>new{Rule=g.Key,Count=g.Count()})}));
        throw new InvalidDataException("Student provisioning validation failed; only rule counts logged.");
    }
    var resultStudents=await studentService.SaveAsync(inputs,actor);
    var handover=sp.GetRequiredService<StudentHandoverStore>().Take(actor,resultStudents.HandoverId)??throw new InvalidOperationException("Student handover unavailable.");
    using(var memory=new MemoryStream(handover))using(var book=new XLWorkbook(memory)) {
        var sheet=book.Worksheet("TaiKhoan");for(var line=2;line<=sheet.LastRowUsed()!.RowNumber();line++) {
            var code=sheet.Cell(line,1).GetString();var email=sheet.Cell(line,3).GetString();var pwd=sheet.Cell(line,5).GetString();
            var id=await db.Students.Where(s=>s.StudentCode==code).Select(s=>s.StudentId).SingleAsync();studentPasswords.Add(code,pwd);credentials.Add(new(id,AppRoles.Student,email,pwd));
        }
        SaveRecovery();
    }
    CryptographicOperations.ZeroMemory(handover);
    var lecturerService=sp.GetRequiredService<AdminAccountService>();var lecturerMap=new Dictionary<string,int?>();var lecturerPasswords=new Dictionary<int,string>();var newLecturers=0;var pendingLecturers=0;
    foreach(var r in sourceLecturers) {
        var sourceName=r.GetProperty("SourceName").GetString()!;var name=r.GetProperty("Name").GetString()!;
        var users=await db.Users.AsNoTracking().Select(u=>new{u.UserId,u.FullName}).ToArrayAsync();var matches=users.Where(u=>SupervisionService.NormalizeName(u.FullName)==SupervisionService.NormalizeName(name)).ToArray();
        if(matches.Length>0) {
            var ids=matches.Select(x=>x.UserId).ToArray();var ls=await db.Lecturers.AsNoTracking().Where(l=>ids.Contains(l.LecturerId)).ToArrayAsync();
            if(matches.Length==1&&ls.Length==1&&ls[0].DepartmentId==r.GetProperty("DepartmentId").GetInt32())lecturerMap[sourceName]=ls[0].LecturerId;
            else {lecturerMap[sourceName]=null;pendingLecturers++;}continue;
        }
        var index=1;string code,email;do{code="GVNB"+index++.ToString("D4");email=code.ToLowerInvariant()+"@lecturer.local";}while(await db.Lecturers.AnyAsync(l=>l.LecturerCode==code)||await db.Users.AnyAsync(u=>u.Email==email));
        var password=TemporaryStudentPassword.Generate();var form=new CreateLecturerForm{FullName=name,Email=email,LecturerCode=code,DepartmentId=r.GetProperty("DepartmentId").GetInt32(),Password=password,ConfirmPassword=password,MaxInternshipQuota=0,MaxThesisQuota=0};
        // Persist the intended secret encrypted before creating the account; never reset an existing account.
        credentials.Add(new(0,AppRoles.Lecturer,email,password));SaveRecovery();
        var result=await lecturerService.CreateAsync(form,actor);if(!result.Success)throw new InvalidOperationException("Lecturer account validation failed.");
        credentials[^1]=credentials[^1] with{UserId=result.Id};SaveRecovery();lecturerMap[sourceName]=result.Id;lecturerPasswords[result.Id]=password;newLecturers++;
    }
    var students=await db.Students.AsNoTracking().Include(s=>s.StudentNavigation).Include(s=>s.Class).ToDictionaryAsync(s=>s.StudentCode);
    var planRows=sourceStudents.Select(r=>new SchoolSupervisionRow(students[r.GetProperty("Code").GetString()!].StudentId,
        lecturerMap[r.GetProperty("LecturerSourceName").GetString()!],r.GetProperty("LecturerSourceName").GetString()!,r.GetProperty("RegistrationStatus").GetString()!,
        r.GetProperty("Issues").GetArrayLength()>0?"Họ tên khác hồ sơ hiện tại; giữ nguyên và chờ đối chiếu":null)).ToList();
    const string courseReference="Thực tập và Đồ án tốt nghiệp (126.1)_TT_01";
    const int demoLimit=20; // Explicit owner decision on 29/11/2026, not school policy.
    var teachers=await db.Lecturers.AsNoTracking().Include(l=>l.LecturerNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(l=>l.Department).ToDictionaryAsync(l=>l.LecturerId);
    var activeTeachers=teachers.Values.Where(l=>l.LecturerNavigation.IsActive&&l.LecturerNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Lecturer)).ToArray();
    var priorPlacements=await db.InternshipPlacements.AsNoTracking().Where(p=>p.SupervisorLecturerId!=null).Select(p=>new{p.StudentId,p.SupervisorLecturerId}).ToArrayAsync();
    var priorGroups=await db.ThesisGroupMembers.AsNoTracking().Where(m=>m.MemberStatus=="Active"&&m.ThesisGroup.SupervisorLecturerId!=null).Select(m=>new{m.StudentId,m.ThesisGroup.SupervisorLecturerId}).ToArrayAsync();
    var prior=priorPlacements.Concat(priorGroups).GroupBy(p=>p.StudentId).ToDictionary(g=>g.Key,g=>g.Select(p=>p.SupervisorLecturerId!.Value).Distinct().ToArray());
    var studentRoles=await db.UserRoles.Where(r=>r.Role.RoleCode==AppRoles.Student).Select(r=>r.UserId).ToArrayAsync();
    var departments=await db.Classes.AsNoTracking().Select(c=>new{c.ClassId,c.Major.DepartmentId}).ToDictionaryAsync(c=>c.ClassId,c=>c.DepartmentId);
    var loads=activeTeachers.ToDictionary(l=>l.LecturerId,l=>planRows.Count(r=>r.LecturerId==l.LecturerId));
    if(loads.Values.Any(n=>n>demoLimit))throw new InvalidOperationException("PDF load exceeds the explicit demo quota; preserve it for review.");
    var sourceIds=planRows.Select(r=>r.StudentId).ToHashSet();
    foreach(var s in students.Values.Where(s=>!sourceIds.Contains(s.StudentId)).OrderBy(_=>RandomNumberGenerator.GetInt32(int.MaxValue))) {
        if(prior.TryGetValue(s.StudentId,out var ids)) {
            var id=ids.Length==1?(int?)ids[0]:null;
            planRows.Add(new(s.StudentId,id,id.HasValue&&teachers.TryGetValue(id.Value,out var oldTeacher)?oldTeacher.LecturerNavigation.FullName:"Cần đối chiếu phân công cũ","Unverified","Giữ nguyên dữ liệu phân công cũ; phạm vi học phần hiện tại chưa xác nhận","Existing"));
            if(id.HasValue&&loads.ContainsKey(id.Value))loads[id.Value]++;continue;
        }
        var candidates=activeTeachers.Where(l=>l.DepartmentId==departments[s.ClassId]).Select(l=>new SupervisorRow(l.LecturerId,l.LecturerCode,l.LecturerNavigation.FullName,l.Department.DepartmentName,l.Specialization,demoLimit,loads[l.LecturerId],"demo")).ToArray();
        var selected=s.StudentNavigation.IsActive&&studentRoles.Contains(s.StudentId)?SupervisionService.ChooseLecturer(candidates,loads,s.Skills):null;
        planRows.Add(new(s.StudentId,selected,selected.HasValue?teachers[selected.Value].LecturerNavigation.FullName:"","Unverified",selected.HasValue?null:"Không có giảng viên cùng khoa còn định mức hoặc tài khoản Student chưa hoạt động","DemoAuto"));
        if(selected.HasValue)loads[selected.Value]++;
    }
    if(loads.Values.Any(n=>n>demoLimit))throw new InvalidOperationException("Demo allocation exceeds quota; no assignment plan has been saved.");
    await using(var quotaTx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)) {
        await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='GV03.Supervision',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51201,'GV03 lock unavailable.',1;");
        if(await db.RoundLecturerQuotas.AnyAsync(q=>q.DemoCourseReference==courseReference))throw new InvalidOperationException("Demo quotas already exist; do not overwrite.");
        foreach(var l in activeTeachers)db.RoundLecturerQuotas.Add(new(){DemoCourseReference=courseReference,DemoDepartmentId=l.DepartmentId,LecturerId=l.LecturerId,StudentLimit=demoLimit,UpdatedByUserId=actor,UpdatedAt=DateTime.UtcNow});
        db.AuditLogs.Add(new(){ActorUserId=actor,ActionType="GV03.OwnerDemoQuotas",EntityName="RoundLecturerQuotas",CreatedAt=DateTime.UtcNow,DetailDescription=JsonSerializer.Serialize(new{Course=courseReference,Modules=new[]{"Internship","Thesis"},StudentLimit=demoLimit,Source="Owner decision 2026-11-29; not official school policy",Count=activeTeachers.Length})});
        await db.SaveChangesAsync();await quotaTx.CommitAsync();
    }
    sp.GetRequiredService<SupervisionDraftStore>().Save(new(sourceHash,DateTime.UtcNow,planRows.ToArray(),courseReference,demoLimit,["Internship","Thesis"]));
    var autoCount=planRows.Count(r=>r.Source=="DemoAuto"&&r.LecturerId.HasValue);
    var pdfLinked=planRows.Count(r=>r.Source=="School"&&r.LecturerId.HasValue);
    await using(var tx=await db.Database.BeginTransactionAsync()) {
        db.AuditLogs.Add(new(){ActorUserId=actor,ActionType="GV03.SourceAccountsSupplemented",EntityName="Users",CreatedAt=DateTime.UtcNow,
            DetailDescription=JsonSerializer.Serialize(new{SourceHash=sourceHash,NewStudents=inputs.Count,NewLecturers=newLecturers,PendingLecturers=pendingLecturers,NewClasses=newClasses,NewCohorts=newCohorts,PdfRows=177,DemoAuto=autoCount,OfficialAssignments=0})});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    using(var wb=new XLWorkbook()) {
        var fresh=wb.AddWorksheet("TaiKhoanMoi");var old=wb.AddWorksheet("TaiKhoanDaCo");var assignments=wb.AddWorksheet("PhanCongGiangVien");var stats=wb.AddWorksheet("ThongKe");
        var headers=new[]{"STT","Mã sinh viên","Họ tên","Lớp","Khóa","Tên đăng nhập nội bộ (chưa xác minh email cá nhân)","Mật khẩu ban đầu","GVHD theo nguồn PDF","Trạng thái tài khoản","Đối chiếu"};Row(fresh,1,headers);Row(old,1,headers);
        Row(assignments,1,new[]{"Mã sinh viên","Họ tên","Giảng viên theo PDF","Nguồn","Trạng thái phân công","Trạng thái đăng ký nguồn","Ghi chú"});
        var ni=2;var oi=2;foreach(var r in sourceStudents) {
            var code=r.GetProperty("Code").GetString()!;var s=students[code];var isNew=studentPasswords.TryGetValue(code,out var pwd);var issue=r.GetProperty("Issues").GetArrayLength()>0?"Họ tên PDF khác hồ sơ hiện có; không ghi đè":"";
            Row(isNew?fresh:old,isNew?ni++:oi++,new[]{r.GetProperty("Sequence").GetInt32().ToString(),code,s.StudentNavigation.FullName,s.Class.ClassName,r.GetProperty("Cohort").GetString()!,s.StudentNavigation.Email,pwd??"Giữ nguyên mật khẩu hiện tại",r.GetProperty("LecturerSourceName").GetString()!,s.StudentNavigation.IsActive?"Hoạt động":"Không hoạt động",issue});
        }
        var byId=students.Values.ToDictionary(s=>s.StudentId);var line=2;
        foreach(var p in planRows){var s=byId[p.StudentId];Row(assignments,line++,new[]{s.StudentCode,s.StudentNavigation.FullName,p.LecturerSourceName,p.Source=="School"?"PDF nhà trường · "+sourceHash:p.Source=="Existing"?"Giữ phân công cũ":"Phân công bổ sung trình diễn","Dự kiến · cả Thực tập và Đồ án · "+courseReference,p.RegistrationStatus,p.Issue??""});}
        foreach(var s in students.Values.Where(s=>!sourceIds.Contains(s.StudentId)).OrderBy(s=>s.StudentCode)) {
            var p=planRows.Single(p=>p.StudentId==s.StudentId);Row(old,oi++,new[]{(oi-2).ToString(),s.StudentCode,s.StudentNavigation.FullName,s.Class.ClassName,s.Class.CohortYear??"Chưa đối chiếu",s.StudentNavigation.Email,"Giữ nguyên mật khẩu hiện tại",p.LecturerSourceName,s.StudentNavigation.IsActive?"Hoạt động":"Không hoạt động",p.Issue??""});
        }
        var evidence=wb.AddWorksheet("DoiChieuNguon");Row(evidence,1,new[]{"STT PDF","Mã sinh viên","Họ tên PDF","Họ tên đang có","Ngày sinh PDF (không ghi đè hồ sơ)","Lớp PDF","Khóa PDF","Ngành PDF","Đăng ký PDF","GVHD PDF","Cần đối chiếu"});
        line=2;foreach(var r in sourceStudents){var s=students[r.GetProperty("Code").GetString()!];Row(evidence,line++,new[]{r.GetProperty("Sequence").GetInt32().ToString(),s.StudentCode,r.GetProperty("Name").GetString()!,s.StudentNavigation.FullName,r.GetProperty("DateOfBirth").GetString()!,r.GetProperty("ClassName").GetString()!,r.GetProperty("Cohort").GetString()!,r.GetProperty("Major").GetString()!,r.GetProperty("RegistrationStatus").GetString()!,r.GetProperty("LecturerSourceName").GetString()!,r.GetProperty("Issues").GetArrayLength()>0?"Giữ hồ sơ cũ; đối chiếu khác biệt":""});}
        var summary=new[]{("Tổng sinh viên trước",oldStudentCount),("Tổng sinh viên sau",students.Count),("Sinh viên mới",inputs.Count),("Tài khoản Student cũ giữ nguyên",oldStudentCount),("Tài khoản PDF giữ nguyên",177-inputs.Count),("GVHD mới",newLecturers),("GVHD cần xác minh User trùng tên",pendingLecturers),("Phân công chính thức",0),("Phân công PDF dự kiến",177),("Phân công PDF đã liên kết Lecturer",pdfLinked),("Tự động trình diễn",autoCount),("Chưa liên kết Lecturer",planRows.Count(r=>!r.LecturerId.HasValue)),("Sai khác họ tên giữ nguyên",sourceStudents.Count(r=>r.GetProperty("Issues").GetArrayLength()>0)),("Đăng ký giữ chỗ",2),("Định mức trình diễn chủ dự án",demoLimit)};
        for(var i=0;i<summary.Length;i++)Row(stats,i+1,new[]{summary[i].Item1,summary[i].Item2.ToString()});
        Row(stats,summary.Length+2,new[]{"Phạm vi trình diễn do chủ dự án xác nhận: "+courseReference+"; cùng GVHD cho cả Thực tập và Đồ án. Định mức trình diễn 20, không phải quy định nhà trường. Còn chờ GPA, chương trình/tín chỉ và tiếp nhận danh sách học phần chính thức."});
        Row(stats,summary.Length+3,new[]{"Sinh viên mới có GPA chưa biết (NULL). AccumulatedCredits=0 là giá trị kỹ thuật bắt buộc của schema hiện tại, không phải số tín chỉ đã xác minh."});
        Format(wb);wb.SaveAs(Path.Combine(privateDir,"DANH_SACH_TAI_KHOAN_SINH_VIEN_BO_SUNG.xlsx"));
    }
    using(var wb=new XLWorkbook()) {
        var ws=wb.AddWorksheet("TaiKhoanGiangVien");Row(ws,1,new[]{"Mã nội bộ (không phải mã trường)","Họ tên theo PDF","Khoa","Tên đăng nhập nội bộ chưa xác minh email cá nhân","Mật khẩu ban đầu","Số sinh viên dự kiến theo PDF","Trạng thái","Nguồn"});
        var line=2;foreach(var r in sourceLecturers) {
            var name=r.GetProperty("SourceName").GetString()!;var id=lecturerMap[name];var t=id.HasValue?teachers[id.Value]:null;
            Row(ws,line++,new[]{t?.LecturerCode??"Chờ đối chiếu",r.GetProperty("Name").GetString()!,t?.Department.DepartmentName??"Chờ xác nhận đối tượng",t?.LecturerNavigation.Email??"Không tạo trùng",id.HasValue?lecturerPasswords.GetValueOrDefault(id.Value)??"Giữ nguyên mật khẩu hiện tại":"Giữ nguyên tài khoản User trùng tên; chờ xác minh",r.GetProperty("Count").GetInt32().ToString(),id.HasValue?"Hoạt động · mapping nguồn dự kiến":"Cần xác minh User chưa có hồ sơ Lecturer","PDF · SHA256 "+sourceHash});
        }
        var loadSheet=wb.AddWorksheet("DinhMucVaTaiDuKien");Row(loadSheet,1,new[]{"Mã giảng viên","Họ tên","Khoa","Theo PDF","Bổ sung trình diễn","Giữ phân công cũ","Tổng tải dự kiến","Định mức trình diễn chủ dự án","Còn lại","Đợt / phạm vi"});
        line=2;foreach(var t in activeTeachers.OrderBy(l=>l.LecturerCode)){Row(loadSheet,line++,new[]{t.LecturerCode,t.LecturerNavigation.FullName,t.Department.DepartmentName,planRows.Count(p=>p.LecturerId==t.LecturerId&&p.Source=="School").ToString(),planRows.Count(p=>p.LecturerId==t.LecturerId&&p.Source=="DemoAuto").ToString(),planRows.Count(p=>p.LecturerId==t.LecturerId&&p.Source=="Existing").ToString(),loads[t.LecturerId].ToString(),demoLimit.ToString(),(demoLimit-loads[t.LecturerId]).ToString(),courseReference+" · cùng GV cho Thực tập và Đồ án"});}
        var included=lecturerMap.Values.Where(id=>id.HasValue).Select(id=>id!.Value).ToHashSet();
        var accountLine=ws.LastRowUsed()!.RowNumber()+1;
        foreach(var t in teachers.Values.Where(t=>!included.Contains(t.LecturerId)))Row(ws,accountLine++,new[]{t.LecturerCode,t.LecturerNavigation.FullName,t.Department.DepartmentName,t.LecturerNavigation.Email,"Giữ nguyên mật khẩu hiện tại",planRows.Count(p=>p.LecturerId==t.LecturerId&&p.Source=="School").ToString(),t.LecturerNavigation.IsActive?"Hoạt động · tài khoản đã có":"Không hoạt động","Giữ tài khoản cũ"});
        var note=wb.AddWorksheet("LuuY");Row(note,1,new[]{"Định mức trình diễn 20 sinh viên/GV/đợt do chủ dự án thiết lập ngày 29/11/2026, không phải định mức chính thức của nhà trường. Admin có thể chỉnh tại Quản lý phân công, đợt PDF trình diễn."});Row(note,2,new[]{"Tài khoản mới dùng mã nội bộ và email đăng nhập nội bộ, không giả mạo mã trường hoặc email cá nhân đã xác minh. Hạn mức nhóm khóa luận cũ giữ nguyên ý nghĩa."});Format(wb);wb.SaveAs(Path.Combine(privateDir,"DANH_SACH_TAI_KHOAN_GIANG_VIEN_BO_SUNG.xlsx"));
    }
    db.ChangeTracker.Clear();
    var afterUsers=await db.Users.AsNoTracking().Where(u=>u.UserId<=oldUserMax).OrderBy(u=>u.UserId).Select(u=>new{u.UserId,u.Email,u.PasswordHash,u.FullName,u.PhoneNumber,u.IsActive,u.CreatedAt}).ToArrayAsync();
    var afterStudents=await db.Students.AsNoTracking().Where(s=>s.StudentId<=oldUserMax).OrderBy(s=>s.StudentId).Select(s=>new{s.StudentId,s.StudentCode,s.ClassId,s.Gpa,s.AccumulatedCredits,s.Skills,s.DefaultCvUrl,s.TrainingProgramVersionId}).ToArrayAsync();
    var afterRoles=await db.UserRoles.AsNoTracking().Where(r=>r.UserId<=oldUserMax).OrderBy(r=>r.UserId).ThenBy(r=>r.RoleId).Select(r=>new{r.UserId,r.RoleId,r.AssignedAt}).ToArrayAsync();
    if(Digest(afterUsers)!=oldUsersHash||Digest(afterStudents)!=oldStudentsHash||Digest(afterRoles)!=oldRolesHash)throw new InvalidOperationException("Existing account/student/role preservation check failed.");
    await VerifyExistingAsync(connection,preservation);
    foreach(var credential in credentials) {
        var user=await db.Users.AsNoTracking().SingleAsync(u=>u.UserId==credential.UserId);
        if(hasher.VerifyHashedPassword(user,user.PasswordHash,credential.Password)!=PasswordVerificationResult.Success)throw new InvalidOperationException("New handover password verification failed.");
    }
    var originalCohorts=backupProof.RootElement.GetProperty("Snapshot").EnumerateArray().Single(t=>t.GetProperty("Table").GetString()=="TrainingCohorts").GetProperty("Rows").GetInt32();
    var receipt=new{SourceHash=sourceHash,StudentsBefore=oldStudentCount,StudentsAfter=students.Count,NewStudents=inputs.Count,NewLecturers=newLecturers,PendingLecturers=pendingLecturers,NewClasses=newClasses,NewCohorts=await db.TrainingCohorts.CountAsync()-originalCohorts,
        ExistingAccountsPreserved=true,ExistingBusinessTablesPreserved=preservation.Length,VerifiedNewPasswords=credentials.Count,PdfDraftRows=177,PdfLinkedLecturer=pdfLinked,OfficialAssignments=0,AutoDemoAssignments=autoCount,PreservedPriorAssignments=planRows.Count(r=>r.Source=="Existing"),UnlinkedDrafts=planRows.Count(r=>!r.LecturerId.HasValue),DemoQuota=demoLimit,DemoQuotas=activeTeachers.Length,TotalDrafts=planRows.Count,LoadHistogram=loads.Values.GroupBy(n=>n).OrderBy(g=>g.Key).Select(g=>new{Students=g.Key,Lecturers=g.Count()}),CreatedUtc=DateTime.UtcNow};
    await File.WriteAllTextAsync(receiptPath,JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(receipt));
}
static string Digest<T>(T value)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
static void Row(IXLWorksheet ws,int line,IReadOnlyList<string> values){for(var i=0;i<values.Count;i++){ws.Cell(line,i+1).Value=values[i];ws.Cell(line,i+1).Style.IncludeQuotePrefix=true;}}
static void Format(XLWorkbook wb){foreach(var ws in wb.Worksheets){ws.Row(1).Style.Font.Bold=true;ws.SheetView.FreezeRows(1);ws.Columns().Width=28;ws.Columns().Style.NumberFormat.Format="@";ws.RangeUsed()?.SetAutoFilter();}}
static void Unit()
{
    var ls=new[]{new SupervisorRow(1,"A","A","D",null,null,0,""),new SupervisorRow(2,"B","B","D",null,2,0,""),new SupervisorRow(3,"C","C","D",null,2,0,"")};
    var loads=ls.ToDictionary(l=>l.Id,l=>l.Load);var selected=new List<int>();for(var i=0;i<4;i++){var id=SupervisionService.ChooseLecturer(ls,loads,null)??throw new Exception("Unexpected capacity");selected.Add(id);loads[id]++;}
    if(loads[1]!=0||loads[2]!=2||loads[3]!=2||SupervisionService.ChooseLecturer(ls,loads,null)!=null)throw new Exception("Quota/balance assertion failed");
    if(SupervisionService.NormalizeName(" Cô  Tên   Minh Họa ")!=SupervisionService.NormalizeName("TÊN MINH HỌA"))throw new Exception("Name normalization assertion failed");
    if(CourseEnrollmentEligibility.PassesGpa(null)||CourseEnrollmentEligibility.PassesGpa(1.99m)||CourseEnrollmentEligibility.PassesGpa(4.01m)||!CourseEnrollmentEligibility.PassesGpa(2m))throw new Exception("GPA boundaries failed");
    Console.WriteLine("PASS GV03 unit: configured quotas, balance, exhausted capacity, normalized names and GPA boundaries.");
}
}
sealed record Credential(int UserId,string Role,string Email,string Password)
{ public override string ToString()=>"[Private handover credential]"; }

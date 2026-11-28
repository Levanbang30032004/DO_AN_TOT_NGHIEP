using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Stage3Checks;

internal static partial class Entry
{
public static async Task Main(string[] args)
{
var passed=0;
try {
    var browser=args.SequenceEqual(new[]{"--allow-test-database-writes","--browser-host"});
    if (!browser&&!args.SequenceEqual(new[]{"--allow-test-database-writes"})) throw new InvalidOperationException("Explicit native test opt-in required.");
    var connection=Environment.GetEnvironmentVariable("STAGE3_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Missing test connection.");
    var target=new SqlConnectionStringBuilder(connection);
    if (!target.InitialCatalog.StartsWith("DO_AN_STAGE1_TEST_",StringComparison.Ordinal)||target.InitialCatalog=="DO_AN_TOT_NGHIEP") throw new InvalidOperationException("Main database refused.");
    await Stage3SchemaVerifier.VerifyAsync(connection);
    void Check(bool ok,string label) { if(!ok)throw new InvalidOperationException(label); passed++;Console.WriteLine("PASS native EF: "+label); }
    if(browser){await Workflow(connection,Check,true);return;}
    DoAnDbContext Context() => new(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(connection).Options,new(true));
    using var db=Context();
    var disabled=new DoAnDbContext(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(connection).Options);
    Check(db.Model.GetEntityTypes().Count()==35&&disabled.Model.GetEntityTypes().Count()==30,"Separate verified 35-table and disabled 30-table models");
    await using var transaction=await db.Database.BeginTransactionAsync();
    var admin=await db.Users.Where(u=>u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
    var major=await db.Majors.Select(m=>m.MajorId).FirstAsync();
    var cohort=new TrainingCohort {CohortCode="EF"+Guid.NewGuid().ToString("N")[..12],CohortName="Synthetic EF fixture",CreatedByUserId=admin};
    db.Add(cohort);await db.SaveChangesAsync();
    Check(cohort.CohortId>0&&cohort.RowVersion.Length==8,"Identity and rowversion refresh with trigger OUTPUT disabled");
    var program=new TrainingProgramVersion {CohortId=cohort.CohortId,MajorId=major,ProgramCode="EF_FIXTURE",ProgramName="Synthetic program",VersionNumber=1,InternshipCredits=3.25m,ThesisCredits=6.75m,CreatedByUserId=admin};
    db.Add(program);await db.SaveChangesAsync();Check(program.TotalCredits==10m&&program.RowVersion.Length==8,"Computed decimal and rowversion refresh");
    var before=program.RowVersion.ToArray(); program.ProgramName="Updated draft";await db.SaveChangesAsync();Check(!before.SequenceEqual(program.RowVersion),"Rowversion changes on real SQL update");
    program.Status="Approved";program.SourceReference="Synthetic authority";program.ApprovedByUserId=admin;program.ApprovedAt=DateTime.UtcNow;await db.SaveChangesAsync();
    Check(program.Status=="Approved","Database-first approval SaveChanges");
    await transaction.RollbackAsync();
    Check(!await db.TrainingCohorts.AsNoTracking().AnyAsync(c=>c.CohortId==cohort.CohortId),"Native transaction rollback removes fixture writes");
    await Workflow(connection,Check);
    await Concurrency(connection,Check);
    Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0");
}catch(Exception e){Console.Error.WriteLine($"Passed: {passed}, Failed: 1, Skipped: 0\n{e.GetType().Name}: {e.Message}");Environment.ExitCode=1;}

}
}

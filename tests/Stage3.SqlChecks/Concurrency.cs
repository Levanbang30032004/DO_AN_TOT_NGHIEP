using DoAnTotNghiep.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Stage3Checks;

internal static partial class Entry
{
    private static async Task Concurrency(string connection,Action<bool,string> check)
    {
        DoAnDbContext Context(bool enabled=true)=>new(new DbContextOptionsBuilder<DoAnDbContext>().UseSqlServer(connection).Options,new(enabled));
        using(var legacy=Context(false)) {
            await using var tx=await legacy.Database.BeginTransactionAsync();
            var s=await legacy.Students.FirstAsync();s.Skills="Synthetic compatibility check";await legacy.SaveChangesAsync();
            check(true,"Disabled 30-table model still saves legacy student fields on the trigger-enabled schema");await tx.RollbackAsync();
        }
        using(var left=Context())using(var right=Context()) {
            var a=await left.TrainingCohorts.OrderBy(c=>c.CohortId).FirstAsync();var b=await right.TrainingCohorts.SingleAsync(c=>c.CohortId==a.CohortId);
            a.CohortName="Synthetic concurrency winner";await left.SaveChangesAsync();b.CohortName="Synthetic stale update";
            try{await right.SaveChangesAsync();check(false,"Native rowversion conflict");}catch(DbUpdateConcurrencyException){check(true,"Actual SQL rowversion rejects a stale second context");}
        }
        int[] ids;using(var db=Context())ids=await db.TrainingCohorts.OrderBy(c=>c.CohortId).Select(c=>c.CohortId).Take(2).ToArrayAsync();
        if(ids.Length!=2)throw new InvalidOperationException("Two synthetic cohorts required.");
        await using var first=new SqlConnection(connection);await using var second=new SqlConnection(connection);await first.OpenAsync();await second.OpenAsync();
        await using var tx1=(SqlTransaction)await first.BeginTransactionAsync();await using var tx2=(SqlTransaction)await second.BeginTransactionAsync();
        async Task Update(SqlConnection c,SqlTransaction tx,int id) {await using var cmd=c.CreateCommand();cmd.Transaction=tx;cmd.CommandTimeout=20;cmd.CommandText="UPDATE dbo.TrainingCohorts SET CohortName=N'Synthetic deadlock check' WHERE CohortId=@id";cmd.Parameters.AddWithValue("@id",id);await cmd.ExecuteNonQueryAsync();}
        await Update(first,tx1,ids[0]);await Update(second,tx2,ids[1]);
        async Task<int> Finish(SqlConnection c,SqlTransaction tx,int id){try{await Update(c,tx,id);await tx.CommitAsync();return 0;}catch(SqlException e)when(e.Number==1205){return e.Number;}}
        var results=await Task.WhenAll(Finish(first,tx1,ids[1]),Finish(second,tx2,ids[0]));
        check(results.Order().SequenceEqual(new[]{0,1205}),"Controlled SQL deadlock produces one rolled-back victim and one complete survivor");
        await Stage3SchemaVerifier.VerifyAsync(connection);check(true,"Metadata remains the verified 35-table schema after concurrency tests");
    }
}

using Microsoft.Data.SqlClient;

namespace Gv03Checks;

internal static partial class Entry
{
    private sealed record PreservedTable(string Name,string Columns,string[] Keys,string KeyJson,string Digest);
    private static string Q(string name)=>"["+name.Replace("]","]]")+"]";
    private static async Task<PreservedTable[]> CaptureExistingAsync(string connection)
    {
        await using var c=new SqlConnection(connection);await c.OpenAsync();
        var tables=new List<(string Name,string Columns,string[] Keys)>();
        await using(var cmd=c.CreateCommand()){
            cmd.CommandText="""
                SELECT t.name,
                 (SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(x.name)),',') WITHIN GROUP(ORDER BY x.column_id) FROM sys.columns x WHERE x.object_id=t.object_id),
                 (SELECT STRING_AGG(CONVERT(nvarchar(max),x.name),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns x ON x.object_id=ic.object_id AND x.column_id=ic.column_id WHERE i.object_id=t.object_id AND i.is_primary_key=1)
                FROM sys.tables t WHERE t.is_ms_shipped=0 ORDER BY t.name
                """;
            await using var reader=await cmd.ExecuteReaderAsync();
            while(await reader.ReadAsync())tables.Add((reader.GetString(0),reader.GetString(1),reader.GetString(2).Split(',')));
        }
        var result=new List<PreservedTable>();
        foreach(var t in tables){
            await using var cmd=c.CreateCommand();var keys=string.Join(',',t.Keys.Select(Q));
            cmd.CommandText=$"SELECT (SELECT {keys} FROM dbo.{Q(t.Name)} ORDER BY {keys} FOR JSON PATH)";
            var keyResult=await cmd.ExecuteScalarAsync();var json=keyResult is string keyJson?keyJson:"[]";
            var row=new PreservedTable(t.Name,t.Columns,t.Keys,json,"");
            result.Add(row with{Digest=await ExistingDigest(c,row)});
        }
        return result.ToArray();
    }
    private static async Task<string> ExistingDigest(SqlConnection c,PreservedTable table)
    {
        await using var cmd=c.CreateCommand();cmd.CommandTimeout=120;
        var with=string.Join(',',table.Keys.Select(k=>$"{Q(k)} bigint '$.{k}'"));
        var match=string.Join(" AND ",table.Keys.Select(k=>$"k.{Q(k)}=d.{Q(k)}"));
        var columns=string.Join(',',table.Columns.Split(',').Select(x=>"d."+x));
        var order=string.Join(',',table.Keys.Select(k=>"d."+Q(k)));
        cmd.CommandText=$"SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',COALESCE(CONVERT(nvarchar(max),(SELECT {columns} FROM dbo.{Q(table.Name)} d WHERE EXISTS(SELECT 1 FROM OPENJSON(@keys) WITH ({with}) k WHERE {match}) ORDER BY {order} FOR JSON PATH,INCLUDE_NULL_VALUES)),N'[]')),2)";
        cmd.Parameters.AddWithValue("@keys",table.KeyJson);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }
    private static async Task VerifyExistingAsync(string connection,IEnumerable<PreservedTable> snapshot)
    {
        await using var c=new SqlConnection(connection);await c.OpenAsync();
        foreach(var table in snapshot)if(await ExistingDigest(c,table)!=table.Digest)throw new InvalidOperationException("An existing business row changed; stop writes and reconcile with the protected backup.");
    }
}

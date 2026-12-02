using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Data;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private sealed record OldTable(string Table,string Key,long HighWatermark,string Hash);
    private static async Task Preserve(DemoFactory app,bool verify)=>await app.Use<DoAnDbContext,int>(async db=>{
        var file=Path.Combine(app.Folder,"original-data-hashes.json");
        if(!verify&&File.Exists(file))return 0;
        var connection=db.Database.GetDbConnection();await connection.OpenAsync();
        async Task<object?> Scalar(string sql){using var cmd=connection.CreateCommand();cmd.CommandText=sql;cmd.CommandTimeout=20;return await cmd.ExecuteScalarAsync();}
        string Q(string value)=>"["+value.Replace("]","]]")+"]";
        async Task<string> Hash(string table,string key,long maximum)=>Convert.ToHexString((byte[])(await Scalar($"SELECT HASHBYTES('SHA2_256',COALESCE(CONVERT(nvarchar(max),(SELECT * FROM dbo.{Q(table)} WHERE {Q(key)}<={maximum} ORDER BY {Q(key)} FOR JSON PATH,INCLUDE_NULL_VALUES)),N'[]'))"))!);
        if(verify){
            var before=JsonSerializer.Deserialize<OldTable[]>(File.ReadAllText(file))!;
            foreach(var row in before)if(await Hash(row.Table,row.Key,row.HighWatermark)!=row.Hash)throw new InvalidOperationException("Original shared data changed in "+row.Table+"; stop before further writes");
            Console.WriteLine("PASS DEMO preservation: all original mapped business records unchanged");
        }else{
            var rows=new List<OldTable>();
            foreach(var entity in db.Model.GetEntityTypes().Where(t=>t.GetTableName()!=null).DistinctBy(t=>t.GetTableName()).OrderBy(t=>t.GetTableName())){
                var table=entity.GetTableName()!;var primary=entity.FindPrimaryKey()??throw new InvalidOperationException("Missing primary key");
                var key=primary.Properties[0].GetColumnName(Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table(table,entity.GetSchema()))!;
                var value=await Scalar($"SELECT MAX(CONVERT(bigint,{Q(key)})) FROM dbo.{Q(table)}");var maximum=value is null or DBNull?0:Convert.ToInt64(value);
                rows.Add(new(table,key,maximum,await Hash(table,key,maximum)));
            }
            File.WriteAllText(file,JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("DEMO original-data baseline saved: "+rows.Count+" mapped tables");
        }
        return 0;
    });
}

using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Gv03Checks;

internal sealed class UiReadOnlySql:DbCommandInterceptor
{
    // Exact transaction-local application lock used by the existing capacity
    // reader. It changes no SQL rows, objects or permissions. No generic EXEC.
    internal const string CapacityLock="DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='GV04.Capacity',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51301,'Capacity lock unavailable.',1;";
    internal static bool Allowed(string sql)
    {
        if(sql==CapacityLock)return true;
        // EF may use a keyword as a bracketed identifier or string value. Strip
        // those tokens before inspecting statements; never strip SQL operators.
        var statements=Regex.Replace(sql,@"N?'(?:''|[^'])*'|\[(?:\]\]|[^\]])*\]|/\*[\s\S]*?\*/|--[^\r\n]*"," ",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return statements.TrimStart().StartsWith("SELECT",StringComparison.OrdinalIgnoreCase)&&!Regex.IsMatch(statements,@"\b(INSERT|UPDATE|DELETE|MERGE|DROP|ALTER|CREATE|TRUNCATE|EXEC|EXECUTE|INTO|GRANT|REVOKE|DBCC)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    private static void RequireRead(DbCommand command){if(!Allowed(command.CommandText)){File.WriteAllText(Path.GetFullPath(".qa/test-results/fixlab09/blocked-command.sql"),command.CommandText);throw new InvalidOperationException("FIXLAB09 SQL is read-only; DML/DDL or unapproved SQL blocked.");}}
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,CommandEventData data,InterceptionResult<DbDataReader> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<DbDataReader> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
    public override InterceptionResult<int> NonQueryExecuting(DbCommand command,CommandEventData data,InterceptionResult<int> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<int> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
    public override InterceptionResult<object> ScalarExecuting(DbCommand command,CommandEventData data,InterceptionResult<object> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<object> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
}

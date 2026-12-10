# Read-only release snapshot. Historical deployment snapshots deliberately omit
# then-new tables/columns; a final backup must include every existing table.
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
function Get-ReleaseDataSnapshot($Connection) {
    $tables=Invoke-DeploymentTable $Connection "SELECT t.name AS TableName,STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) AS Columns FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 GROUP BY t.name ORDER BY t.name"
    $snapshot=@()
    foreach($table in $tables.Rows){
        $pk=Invoke-DeploymentScalar $Connection "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@name) AND i.is_primary_key=1" @{name=('dbo.'+$table.TableName)}
        if(!$pk -or $pk -is [DBNull]){throw ('Primary key required for full release snapshot: '+$table.TableName)}
        $name='dbo.'+(Quote-SqlIdentifier $table.TableName)
        $statement='SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$table.Columns+' FROM '+$name+' ORDER BY '+$pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name
        $aggregate=Invoke-DeploymentTable $Connection $statement
        $snapshot+=@{Table=[string]$table.TableName;Rows=[long]$aggregate.Rows[0].Rows;Digest=[string]$aggregate.Rows[0].Digest}
    }
    return ,$snapshot
}

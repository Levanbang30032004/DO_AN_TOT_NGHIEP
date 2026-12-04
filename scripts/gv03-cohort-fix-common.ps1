# Protected helpers for the separately approved, one-predicate GV03 correction.
# Dot-sourcing performs no SQL or filesystem writes.
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
function Get-CohortFixSnapshot($Connection,$Manifest=$null,$Transaction=$null) {
 function Read-CohortTable([string]$Sql) {
  $command=$Connection.CreateCommand();$command.Transaction=$Transaction;$command.CommandText=$Sql;$command.CommandTimeout=120
  try{$reader=$command.ExecuteReader();try{$data=[Data.DataTable]::new();$data.Load($reader);return ,$data}finally{$reader.Dispose()}}finally{$command.Dispose()}
 }
 if(!$Manifest){
  $tables=Read-CohortTable @'
SELECT t.name AS TableName,
 (SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) FROM sys.columns c WHERE c.object_id=t.object_id) AS Columns,
 (SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=t.object_id AND i.is_primary_key=1) AS Pk
FROM sys.tables t WHERE t.is_ms_shipped=0 ORDER BY t.name
'@
  $Manifest=@($tables.Rows|ForEach-Object {if(!$_.Pk -or $_.Pk -is [DBNull]){throw 'Primary key required.'};@{Table=[string]$_.TableName;Columns=[string]$_.Columns;Pk=[string]$_.Pk}})
 }
 $result=@()
 foreach($table in $Manifest){
  $name='dbo.'+(Quote-SqlIdentifier $table.Table)
  $data=Read-CohortTable ('SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$table.Columns+' FROM '+$name+' ORDER BY '+$table.Pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name)
  $result+=@{Table=[string]$table.Table;Columns=[string]$table.Columns;Pk=[string]$table.Pk;Rows=[long]$data.Rows[0].Rows;Digest=[string]$data.Rows[0].Digest}
 }
 return ,$result
}
function Assert-CohortFixSql($Connection,[string]$Sql) {
 $original=[string](Invoke-DeploymentScalar $Connection "SELECT OBJECT_DEFINITION(OBJECT_ID('dbo.TR_GV03_Assignments'))")
 $old='c.CohortYear<>co.CohortCode'
 $replacement='NOT EXISTS(SELECT 1 FROM dbo.TrainingProgramVersions studentProgram WHERE studentProgram.ProgramVersionId=s.TrainingProgramVersionId AND studentProgram.CohortId=pv.CohortId)'
 $proposed=[regex]::Split($Sql,'(?m)^GO\s*$')[-1].Trim()
 $normalized=[regex]::Replace($original.Trim(),'^CREATE\s+TRIGGER','ALTER TRIGGER',[Text.RegularExpressions.RegexOptions]::IgnoreCase).Replace($old,$replacement)
 if(([regex]::Matches($original,[regex]::Escape($old))).Count -ne 1 -or $normalized -cne $proposed){throw 'Only the approved single predicate may change.'}
}
function Invoke-CohortFixSql($Connection,$Transaction,[string]$Sql) {
 $command=$Connection.CreateCommand();$command.Transaction=$Transaction;$command.CommandTimeout=120
 try{
  $command.CommandText="EXEC sys.sp_set_session_context @key=N'GV03_CohortFixApproved',@value=1;";[void]$command.ExecuteNonQuery()
  foreach($batch in [regex]::Split($Sql,'(?m)^GO\s*$')){if($batch.Trim()){$command.CommandText=$batch;[void]$command.ExecuteNonQuery()}}
 }finally{$command.Dispose()}
}
function Get-CohortFixFingerprint($Connection,$Transaction=$null) {
 $command=$Connection.CreateCommand();$command.Transaction=$Transaction;$command.CommandTimeout=30
 $command.CommandText=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))
 try{return [string]$command.ExecuteScalar()}finally{$command.Dispose()}
}

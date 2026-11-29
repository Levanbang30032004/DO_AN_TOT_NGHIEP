[CmdletBinding()]
param([ValidateSet('Backup','Rehearse','SharedApply','SharedRefresh','MainApply')][string]$Mode,
 [string]$PrivateDirectory,[string]$BackupManifest,[string]$RehearsalReceipt,[switch]$Authorized)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
if(!$Authorized){throw 'Explicit owner authorization is required.'}
$root=Split-Path $PSScriptRoot -Parent
$target=if($Mode -in 'SharedApply','SharedRefresh'){'DO_AN_STAGE1_TEST_STAGE3_20261128'}else{'DO_AN_TOT_NGHIEP'}
$ctx=New-DeploymentContext $root $target
$c=Open-DeploymentConnection $ctx $target
$master=Open-DeploymentConnection $ctx 'master'
$sqlPath=Join-Path $root 'database/deployment/20261129_GV03.sql'
$sqlHash=(Get-FileHash -LiteralPath $sqlPath -Algorithm SHA256).Hash
function Assert-GvQuiescent($conn){
 $sessions=Invoke-DeploymentTable $conn "SELECT s.program_name,s.status,s.open_transaction_count,r.session_id AS request_id FROM sys.dm_exec_sessions s LEFT JOIN sys.dm_exec_requests r ON r.session_id=s.session_id WHERE s.is_user_process=1 AND s.session_id<>@@SPID AND (s.database_id=DB_ID() OR r.database_id=DB_ID())"
 foreach($s in $sessions.Rows){if($s.program_name -cne 'Microsoft SQL Server Management Studio' -or $s.status -cne 'sleeping' -or $s.open_transaction_count -ne 0 -or $s.request_id -isnot [DBNull]){throw 'An active or unidentified SQL writer/session exists.'}}
 $hosts=@(Get-CimInstance Win32_Process|Where-Object{$_.Name -in @('w3wp.exe','iisexpress.exe','DoAnTotNghiep.exe') -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'DoAnTotNghiep')})
 if($hosts.Count -ne 0){throw 'Application writer is still running.'}
 # Identified idle SSMS connections are not killed. Full data snapshots and the
 # serializable deployment transaction detect/block concurrent changes.
}
function Get-FullSnapshot($conn,$manifest=$null,$tx=$null){
 if(!$manifest){
  $dt=Invoke-DeploymentTable $conn "SELECT t.name AS TableName,STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) AS Columns FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 GROUP BY t.name ORDER BY t.name"
  $manifest=@($dt.Rows|ForEach-Object{
   $pk=Invoke-DeploymentScalar $conn "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@name) AND i.is_primary_key=1" @{name=('dbo.'+$_.TableName)}
   if(!$pk -or $pk -is [DBNull]){throw 'Snapshot requires a primary key.'}
   @{Table=[string]$_.TableName;Columns=[string]$_.Columns;Pk=[string]$pk}
  })
 }
 $result=@();foreach($t in $manifest){
  $name='dbo.'+(Quote-SqlIdentifier $t.Table)
  $command=$conn.CreateCommand();$command.Transaction=$tx;$command.CommandTimeout=120
  $command.CommandText='SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$t.Columns+' FROM '+$name+' ORDER BY '+$t.Pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name
  try{$reader=$command.ExecuteReader();$dt=[Data.DataTable]::new();$dt.Load($reader);$reader.Dispose();$result+=@{Table=$t.Table;Columns=$t.Columns;Pk=$t.Pk;Rows=[long]$dt.Rows[0].Rows;Digest=[string]$dt.Rows[0].Digest}}finally{$command.Dispose()}
 };return ,$result
}
function Invoke-GvScalar($conn,[string]$sql,$tx=$null){$cmd=$conn.CreateCommand();$cmd.Transaction=$tx;$cmd.CommandTimeout=180;$cmd.CommandText=$sql;try{return $cmd.ExecuteScalar()}finally{$cmd.Dispose()}}
function Apply-GvSql($conn,$before,[string]$expectedAfter=''){
 $original=Invoke-DeploymentScalar $conn "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV03[_]%' ORDER BY name FOR JSON PATH))),2)"
 $tx=$conn.BeginTransaction([Data.IsolationLevel]::Serializable)
 try{
  $batches=[regex]::Split([IO.File]::ReadAllText($sqlPath),'(?m)^GO\s*$')
  if($Mode -eq 'SharedRefresh') {
   if((Invoke-GvScalar $conn 'SELECT COUNT(*) FROM dbo.RoundLecturerQuotas' $tx) -ne 0 -or (Invoke-GvScalar $conn 'SELECT COUNT(*) FROM dbo.CourseEnrollments WHERE SupervisorLecturerId IS NOT NULL' $tx) -ne 0){throw 'Refresh only supports the reviewed empty GV03 test additions.'}
   foreach($trigger in 'Quotas','Assignments','PlacementSource','GroupSource','GroupMembers'){Invoke-GvScalar $conn ('DROP TRIGGER dbo.TR_GV03_'+$trigger) $tx|Out-Null}
   Invoke-GvScalar $conn 'DROP TABLE dbo.RoundLecturerQuotas' $tx|Out-Null
   $batches=$batches | Select-Object -Skip 2
   $before=@($before | Where-Object Table -ne 'RoundLecturerQuotas')
  }
  foreach($batch in $batches){if($batch.Trim()){Invoke-GvScalar $conn $batch $tx|Out-Null}}
  Assert-DataSnapshot $before (Get-FullSnapshot $conn $before $tx) 'GV03 changed existing data'
  $after=Invoke-GvScalar $conn ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))) $tx
  if($expectedAfter -and $after -cne $expectedAfter){throw 'Schema differs from rehearsal; rollback before commit.'}
  $old=Invoke-GvScalar $conn "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV03[_]%' ORDER BY name FOR JSON PATH))),2)" $tx
  if($old -cne $original){throw 'Original trigger definitions changed.'}
  if((Invoke-GvScalar $conn 'SELECT COUNT_BIG(*) FROM dbo.RoundLecturerQuotas' $tx) -ne 0 -or (Invoke-GvScalar $conn 'SELECT COUNT_BIG(*) FROM dbo.CourseEnrollments WHERE SupervisorLecturerId IS NOT NULL' $tx) -ne 0){throw 'DDL must not synthesize assignments or quotas.'}
  $tx.Commit();return $after
 }catch{$tx.Rollback();throw}finally{$tx.Dispose()}
}
try{
 Assert-LocalDeploymentServer $master
 Assert-FreeSpace $root 2GB;Assert-FreeSpace $env:SystemDrive 1GB
 $identity=Get-DeploymentIdentity $c
 if($Mode -eq 'Backup'){
  Assert-GvQuiescent $c
  if((Get-SchemaFingerprint $c) -cne $script:MainDeployedFingerprint){throw 'Unexpected main schema.'}
  $before=Get-FullSnapshot $c
  $service=Get-DeploymentServiceAccount $master
  $run=New-ProtectedDirectory $PrivateDirectory ('backup-gv03-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')) $service
  $backup=Join-Path $run 'database.bak'
  Invoke-DeploymentScalar $master 'BACKUP DATABASE [DO_AN_TOT_NGHIEP] TO DISK=@file WITH COPY_ONLY,CHECKSUM,NOINIT,NOFORMAT,STOP_ON_ERROR' @{file=$backup} 600|Out-Null
  Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$backup} 600|Out-Null
  $files=Copy-DeploymentStorage (Get-DeploymentStorage $root) (Join-Path $run 'storage')
  Assert-DataSnapshot $before (Get-FullSnapshot $c $before) 'Main changed during backup';Assert-StorageSnapshot $files;Assert-GvQuiescent $c
  $receipt=@{Kind='GV03Backup';Database=$target;Server=$identity.Server;Schema=$script:MainDeployedFingerprint;SqlHash=$sqlHash;BackupFile=$backup;BackupHash=(Get-FileHash -LiteralPath $backup).Hash;Snapshot=$before;Storage=$files;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-NewJson (Join-Path $run 'manifest.json') $receipt
  Write-Output ('PASS backup/checksum/private storage. Manifest: '+(Join-Path $run 'manifest.json'));return
 }
 if($Mode -in 'SharedApply','SharedRefresh'){
  $baseline=if($Mode -eq 'SharedRefresh'){'52C5EA1D8B6F1DA86E732076D307E59FAF596728C27351A098744617515C76C9'}else{$script:DeployedFingerprint}
  if((Get-SchemaFingerprint $c) -cne $baseline){throw 'Unexpected shared schema.'}
  $after=Apply-GvSql $c (Get-FullSnapshot $c)
  Write-NewJson (Join-Path $PrivateDirectory ('shared-ddl-'+$sqlHash+'.json')) @{Kind='GV03Shared';Before=$baseline;Schema=$after;SqlHash=$sqlHash;Preserved=$true}
  Write-Output ('PASS shared DDL/preservation: '+$after);return
 }
 $b=Get-Content -LiteralPath $BackupManifest -Raw -Encoding UTF8|ConvertFrom-Json
 if($b.Kind -cne 'GV03Backup' -or $b.Database -cne $target -or $b.Server -cne $identity.Server -or (Get-FileHash -LiteralPath $b.BackupFile).Hash -cne $b.BackupHash){throw 'Backup receipt does not match current source.'}
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$b.BackupFile} 600|Out-Null
 if($Mode -eq 'Rehearse'){
  $restore='DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129';$rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Invoke-DeploymentScalar $master 'SELECT user_access_desc FROM sys.databases WHERE name=@name' @{name=$restore}) -cne 'RESTRICTED_USER'){throw 'Existing recovery database must remain restricted.'}
   if((Get-OtherSessionCount $rc) -ne 0){throw 'Recovery database is in use.'}
   Assert-DataSnapshot $b.Snapshot (Get-FullSnapshot $rc $b.Snapshot) 'Existing recovery copy differs; do not overwrite'
  }finally{$rc.Dispose()}
  # Reuse only the already verified restricted recovery copy; preserve every existing backup.
  $files=Invoke-DeploymentTable $master 'RESTORE FILELISTONLY FROM DISK=@file' @{file=$b.BackupFile}
  $current=Invoke-DeploymentTable $master 'SELECT type,physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$restore}
  if($files.Rows.Count -ne 2 -or $current.Rows.Count -ne 2){throw 'Expected existing two-file recovery copy.'}
  $data=[string]($current.Rows|Where-Object type -eq 0).physical_name;$log=[string]($current.Rows|Where-Object type -eq 1).physical_name
  $mainFiles=Invoke-DeploymentTable $master 'SELECT physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$target}
  if($data -in @($mainFiles.Rows.physical_name) -or $log -in @($mainFiles.Rows.physical_name)){throw 'Recovery paths overlap main.'}
  $dataName=[string]($files.Rows|Where-Object Type -eq 'D').LogicalName;$logName=[string]($files.Rows|Where-Object Type -eq 'L').LogicalName
  $restoreSql='RESTORE DATABASE '+(Quote-SqlIdentifier $restore)+' FROM DISK=@file WITH REPLACE,CHECKSUM,STOP_ON_ERROR,MOVE @dataName TO @dataPath,MOVE @logName TO @logPath'
  Invoke-DeploymentScalar $master $restoreSql @{file=$b.BackupFile;dataName=$dataName;dataPath=$data;logName=$logName;logPath=$log} 600|Out-Null
  Invoke-DeploymentScalar $master ('ALTER DATABASE '+(Quote-SqlIdentifier $restore)+' SET RESTRICTED_USER')|Out-Null
  $rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Get-SchemaFingerprint $rc) -cne $b.Schema){throw 'Restored schema mismatch.'}
   Assert-DataSnapshot $b.Snapshot (Get-FullSnapshot $rc $b.Snapshot) 'Restore data mismatch'
   $after=Apply-GvSql $rc $b.Snapshot
   Write-NewJson (Join-Path $PrivateDirectory 'rehearsal-receipt.json') @{Kind='GV03Rehearsal';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Before=$b.Schema;After=$after;Preserved=$true;Recovery=$restore;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
   Write-Output ('PASS actual recovery and GV03 rehearsal: '+$after)
  }finally{$rc.Dispose()};return
 }
 if($Mode -eq 'MainApply'){
  Assert-GvQuiescent $c
  $proof=Get-Content -LiteralPath $RehearsalReceipt -Raw -Encoding UTF8|ConvertFrom-Json
  if($proof.Kind -cne 'GV03Rehearsal' -or $proof.SqlHash -cne $sqlHash -or $proof.BackupHash -cne $b.BackupHash -or !$proof.Preserved){throw 'Recovery proof mismatch.'}
  if((Get-SchemaFingerprint $c) -cne $b.Schema){throw 'Main schema changed.'}
  Assert-DataSnapshot $b.Snapshot (Get-FullSnapshot $c $b.Snapshot) 'Main backup is stale';Assert-StorageSnapshot $b.Storage
  $after=Apply-GvSql $c $b.Snapshot $proof.After
  if($after -cne $proof.After){throw 'Main differs from rehearsed schema.'}
  Write-NewJson (Join-Path $PrivateDirectory 'main-ddl-receipt.json') @{Kind='GV03Main';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Schema=$after;Preserved=$true;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-Output ('PASS main GV03 DDL/data preservation: '+$after)
 }
}finally{$c.Dispose();$master.Dispose()}

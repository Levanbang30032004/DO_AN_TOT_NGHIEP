[CmdletBinding()]
param([ValidateSet('Backup','Rehearse','SharedApply','SharedRefresh','MainApply')][string]$Mode,
 [string]$PrivateDirectory,[string]$BackupManifest,[string]$RehearsalReceipt,[string]$RecoveryBaselineManifest,[switch]$Authorized)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
if(!$Authorized){throw 'Explicit owner authorization is required.'}
$root=Split-Path $PSScriptRoot -Parent
$target=if($Mode -in @('SharedApply','SharedRefresh')){'DO_AN_STAGE1_TEST_STAGE3_20261128'}else{'DO_AN_TOT_NGHIEP'}
$ctx=New-DeploymentContext $root $target
$c=Open-DeploymentConnection $ctx $target
$master=Open-DeploymentConnection $ctx 'master'
$sqlPath=Join-Path $root 'database/deployment/20261129_GV04.sql'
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
 $original=Invoke-DeploymentScalar $conn "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV04[_]%' ORDER BY name FOR JSON PATH))),2)"
 $tx=$conn.BeginTransaction([Data.IsolationLevel]::Serializable)
 try{
  $batches=[regex]::Split([IO.File]::ReadAllText($sqlPath),'(?m)^GO\s*$')
  foreach($batch in $batches){if($batch.Trim()){Invoke-GvScalar $conn $batch $tx|Out-Null}}
  Assert-DataSnapshot $before (Get-FullSnapshot $conn $before $tx) 'GV04 changed existing data'
  $after=Invoke-GvScalar $conn ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))) $tx
  if($expectedAfter -and $after -cne $expectedAfter){throw 'Schema differs from rehearsal; rollback before commit.'}
  $old=Invoke-GvScalar $conn "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV04[_]%' ORDER BY name FOR JSON PATH))),2)" $tx
  if($old -cne $original){throw 'Original trigger definitions changed.'}
  if((Invoke-GvScalar $conn 'SELECT COUNT_BIG(*) FROM dbo.Companies WHERE EmployerUserId<>CompanyId OR EmployerUserId IS NULL' $tx) -ne 0){throw 'Existing company/account links were not preserved.'}
  $tx.Commit();return $after
 }catch{$tx.Rollback();throw}finally{$tx.Dispose()}
}
try{
 Assert-LocalDeploymentServer $master
 Assert-FreeSpace $root 2GB;Assert-FreeSpace $env:SystemDrive 1GB
 $identity=Get-DeploymentIdentity $c
 if($Mode -eq 'Backup'){
  Assert-GvQuiescent $c
  if((Get-SchemaFingerprint $c) -cne '86E638E1398FEA23361639EA6D1744D8C40E37EB8BFF8DE3E54DDA63634F9AE4'){throw 'Unexpected main schema.'}
  $before=Get-FullSnapshot $c
  $service=Get-DeploymentServiceAccount $master
  $run=New-ProtectedDirectory $PrivateDirectory ('backup-gv04-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')) $service
  $backup=Join-Path $run 'database.bak'
  Invoke-DeploymentScalar $master 'BACKUP DATABASE [DO_AN_TOT_NGHIEP] TO DISK=@file WITH COPY_ONLY,CHECKSUM,NOINIT,NOFORMAT,STOP_ON_ERROR' @{file=$backup} 600|Out-Null
  Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$backup} 600|Out-Null
  $files=Copy-DeploymentStorage (Get-DeploymentStorage $root) (Join-Path $run 'storage')
  Assert-DataSnapshot $before (Get-FullSnapshot $c $before) 'Main changed during backup';Assert-StorageSnapshot $files;Assert-GvQuiescent $c
  $receipt=@{Kind='GV04Backup';Database=$target;Server=$identity.Server;Schema='86E638E1398FEA23361639EA6D1744D8C40E37EB8BFF8DE3E54DDA63634F9AE4';SqlHash=$sqlHash;BackupFile=$backup;BackupHash=(Get-FileHash -LiteralPath $backup).Hash;Snapshot=$before;Storage=$files;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-NewJson (Join-Path $run 'manifest.json') $receipt
  Write-Output ('PASS backup/checksum/private storage. Manifest: '+(Join-Path $run 'manifest.json'));return
 }
 if($Mode -eq 'SharedRefresh'){
  $proof=Get-Content -LiteralPath $RehearsalReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
  if($proof.Kind -cne 'GV04Shared' -or !$proof.Preserved -or (Get-SchemaFingerprint $c) -cne $proof.Schema){throw 'Shared trigger refresh requires an exact previous reviewed schema receipt.'}
  Assert-GvQuiescent $c
  $before=Get-FullSnapshot $c
  $original=Invoke-DeploymentScalar $c "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV04[_]%' ORDER BY name FOR JSON PATH))),2)"
  $tx=$c.BeginTransaction([Data.IsolationLevel]::Serializable)
  try{
   $batches=@([regex]::Split([IO.File]::ReadAllText($sqlPath),'(?m)^GO\s*$') | Where-Object {$_.TrimStart().StartsWith('CREATE TRIGGER dbo.TR_GV04_')})
   if($batches.Count -ne 2){throw 'Only the two GV04 triggers may be refreshed.'}
   foreach($batch in $batches){
    $name=[regex]::Match($batch,'CREATE TRIGGER dbo\.(TR_GV04_\w+)').Groups[1].Value
    if($name -notin @('TR_GV04_PositionCapacity','TR_GV04_PlacementIntegrity')){throw 'Unapproved trigger refresh.'}
    Invoke-GvScalar $c ('DROP TRIGGER dbo.'+(Quote-SqlIdentifier $name)) $tx | Out-Null
    Invoke-GvScalar $c $batch $tx | Out-Null
   }
   Assert-DataSnapshot $before (Get-FullSnapshot $c $before $tx) 'Trigger refresh changed data'
   $after=Invoke-GvScalar $c ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))) $tx
   $old=Invoke-GvScalar $c "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 AND name NOT LIKE 'TR[_]GV04[_]%' ORDER BY name FOR JSON PATH))),2)" $tx
   if($old -cne $original){throw 'Earlier trigger definitions changed.'}
   $tx.Commit()
  }catch{$tx.Rollback();throw}finally{$tx.Dispose()}
  Write-NewJson (Join-Path $PrivateDirectory ('shared-ddl-'+$sqlHash+'.json')) @{Kind='GV04Shared';Before=$proof.Schema;Schema=$after;SqlHash=$sqlHash;Preserved=$true}
  Write-Output ('PASS shared trigger refresh/data preservation: '+$after);return
 }
 if($Mode -eq 'SharedApply'){
  $baseline='6E69595DDD308690976E22CD889AF52755E765C2E64C255D0830FFBC5E6C28B2'
  if((Get-SchemaFingerprint $c) -cne $baseline){throw 'Unexpected shared schema.'}
  $after=Apply-GvSql $c (Get-FullSnapshot $c)
  Write-NewJson (Join-Path $PrivateDirectory ('shared-ddl-'+$sqlHash+'.json')) @{Kind='GV04Shared';Before=$baseline;Schema=$after;SqlHash=$sqlHash;Preserved=$true}
  Write-Output ('PASS shared DDL/preservation: '+$after);return
 }
 $b=Get-Content -LiteralPath $BackupManifest -Raw -Encoding UTF8|ConvertFrom-Json
 if($b.Kind -cne 'GV04Backup' -or $b.Database -cne $target -or $b.Server -cne $identity.Server -or (Get-FileHash -LiteralPath $b.BackupFile).Hash -cne $b.BackupHash){throw 'Backup receipt does not match current source.'}
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$b.BackupFile} 600|Out-Null
 if($Mode -eq 'Rehearse'){
  $restore='DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129';$rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Invoke-DeploymentScalar $master 'SELECT user_access_desc FROM sys.databases WHERE name=@name' @{name=$restore}) -cne 'RESTRICTED_USER'){throw 'Existing recovery database must remain restricted.'}
   if((Get-OtherSessionCount $rc) -ne 0){throw 'Recovery database is in use.'}
   if((Get-SchemaFingerprint $rc) -cne $b.Schema){
    $prior=Get-Content -LiteralPath $RehearsalReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
    if($prior.Kind -cne 'GV04Rehearsal' -or !$prior.Preserved -or $prior.BackupHash -cne $b.BackupHash -or $prior.Recovery -cne $restore -or (Get-SchemaFingerprint $rc) -cne $prior.After){throw 'Unrecognized recovery schema.'}
    Assert-DataSnapshot $b.Snapshot (Get-FullSnapshot $rc $b.Snapshot) 'Previous rehearsal copy has changed business data'
    if((Invoke-DeploymentScalar $rc "SELECT (SELECT COUNT(*) FROM dbo.Companies WHERE EmployerUserId<>CompanyId OR EmployerUserId IS NULL OR PartnershipStatus<>'None')+(SELECT COUNT(*) FROM dbo.InternshipPositions WHERE AllocationEnabled<>0 OR TargetMajorId IS NOT NULL)+(SELECT COUNT(*) FROM dbo.InternshipPlacements WHERE PlacementSource IS NOT NULL OR PositionId IS NOT NULL OR EmployerDecision IS NOT NULL)") -ne 0){throw 'Recovery copy contains new business metadata; refuse replacement.'}
   }
   $actual=Get-FullSnapshot $rc $b.Snapshot
   $same=@($b.Snapshot | Where-Object {$expected=$_;$hit=@($actual | Where-Object Table -ceq $expected.Table);$hit.Count -ne 1 -or $hit[0].Rows -ne $expected.Rows -or $hit[0].Digest -cne $expected.Digest}).Count -eq 0
   if(!$same){
    $old=Get-Content -LiteralPath $RecoveryBaselineManifest -Raw -Encoding UTF8 | ConvertFrom-Json
    if($old.Kind -cne 'GV03Backup' -or $old.Database -cne $target -or $old.Server -cne $identity.Server -or (Get-FileHash -LiteralPath $old.BackupFile).Hash -cne $old.BackupHash){throw 'Prior recovery baseline proof invalid.'}
    Assert-DataSnapshot $old.Snapshot (Get-FullSnapshot $rc $old.Snapshot) 'Recovery copy contains unrecognized data; refuse replacement'
    if((Invoke-DeploymentScalar $rc 'SELECT COUNT(*) FROM dbo.RoundLecturerQuotas') -ne 0){throw 'Prior recovery copy has unexpected added quota data.'}
   }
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
   Write-NewJson (Join-Path $PrivateDirectory ('rehearsal-'+$sqlHash+'.json')) @{Kind='GV04Rehearsal';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Before=$b.Schema;After=$after;Preserved=$true;Recovery=$restore;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
   Write-Output ('PASS actual recovery and GV04 rehearsal: '+$after)
  }finally{$rc.Dispose()};return
 }
 if($Mode -eq 'MainApply'){
  Assert-GvQuiescent $c
  $proof=Get-Content -LiteralPath $RehearsalReceipt -Raw -Encoding UTF8|ConvertFrom-Json
  if($proof.Kind -cne 'GV04Rehearsal' -or $proof.SqlHash -cne $sqlHash -or $proof.BackupHash -cne $b.BackupHash -or !$proof.Preserved){throw 'Recovery proof mismatch.'}
  if((Get-SchemaFingerprint $c) -cne $b.Schema){throw 'Main schema changed.'}
  Assert-DataSnapshot $b.Snapshot (Get-FullSnapshot $c $b.Snapshot) 'Main backup is stale';Assert-StorageSnapshot $b.Storage
  $after=Apply-GvSql $c $b.Snapshot $proof.After
  if($after -cne $proof.After){throw 'Main differs from rehearsed schema.'}
  Write-NewJson (Join-Path $PrivateDirectory 'main-ddl-receipt.json') @{Kind='GV04Main';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Schema=$after;Preserved=$true;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-Output ('PASS main GV04 DDL/data preservation: '+$after)
 }
}finally{$c.Dispose();$master.Dispose()}

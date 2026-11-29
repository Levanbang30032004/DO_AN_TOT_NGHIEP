[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('SharedApply','Backup','Rehearse','MainApply','Verify')][string]$Mode,[switch]$Authorized)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
if(!$Authorized){throw 'Explicit owner authorization is required.'}
$root=Split-Path $PSScriptRoot -Parent
$private=Join-Path (Split-Path (Split-Path $root -Parent) -Parent) '.qa/gv06-private-20261130'
$target=if($Mode -eq 'SharedApply'){'DO_AN_STAGE1_TEST_STAGE3_20261128'}else{'DO_AN_TOT_NGHIEP'}
$ctx=New-DeploymentContext $root $target
$c=Open-DeploymentConnection $ctx $target;$master=Open-DeploymentConnection $ctx 'master'
$sqlPath=Join-Path $root 'database/deployment/20261130_GV06.sql';$sqlHash=(Get-FileHash -LiteralPath $sqlPath).Hash
$beforeMain='BC9C3911C1E14DA93F1DA766EEA3D28EBA46354BBA20107CD5712FEC3BFB1D64'
$beforeShared='AA9B4761AD775FA08AF2C22742030889D5086F995B1B61937871981D963A1FBF'
function Get-GvSnapshot($conn,$manifest=$null,$tx=$null){
 if(!$manifest){
  $dt=Invoke-DeploymentTable $conn "SELECT t.name AS TableName,STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) AS Columns FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 GROUP BY t.name ORDER BY t.name"
  $manifest=@($dt.Rows|ForEach-Object{
   $pk=Invoke-DeploymentScalar $conn "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@name) AND i.is_primary_key=1" @{name=('dbo.'+$_.TableName)}
   if(!$pk -or $pk -is [DBNull]){throw 'Snapshot requires a primary key.'};@{Table=[string]$_.TableName;Columns=[string]$_.Columns;Pk=[string]$pk}
  })
 }
 $result=@();foreach($t in $manifest){
  $name='dbo.'+(Quote-SqlIdentifier $t.Table);$command=$conn.CreateCommand();$command.Transaction=$tx;$command.CommandTimeout=120
  $command.CommandText='SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$t.Columns+' FROM '+$name+' ORDER BY '+$t.Pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name
  try{$reader=$command.ExecuteReader();$dt=[Data.DataTable]::new();$dt.Load($reader);$reader.Dispose();$result+=@{Table=$t.Table;Columns=$t.Columns;Pk=$t.Pk;Rows=[long]$dt.Rows[0].Rows;Digest=[string]$dt.Rows[0].Digest}}finally{$command.Dispose()}
 };return ,$result
}
function Assert-GvIdle($conn){
 $sessions=Invoke-DeploymentTable $conn 'SELECT s.program_name,s.status,s.open_transaction_count,r.session_id AS request_id FROM sys.dm_exec_sessions s LEFT JOIN sys.dm_exec_requests r ON r.session_id=s.session_id WHERE s.is_user_process=1 AND s.session_id<>@@SPID AND (s.database_id=DB_ID() OR r.database_id=DB_ID())'
 foreach($s in $sessions.Rows){if($s.program_name -cne 'Microsoft SQL Server Management Studio' -or $s.status -cne 'sleeping' -or $s.open_transaction_count -ne 0 -or $s.request_id -isnot [DBNull]){throw 'Active or unidentified SQL session; stop before DDL.'}}
 if(@(Get-CimInstance Win32_Process|Where-Object{$_.Name -in @('w3wp.exe','iisexpress.exe','DoAnTotNghiep.exe') -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'DoAnTotNghiep')}).Count){throw 'Application writer is running.'}
}
function Assert-GvDb($conn,[string]$name){$check=Invoke-DeploymentTable $conn ('DBCC CHECKDB ('+(Quote-SqlIdentifier $name)+') WITH NO_INFOMSGS, ALL_ERRORMSGS, MAXDOP=1');if($check.Rows.Count){throw 'CHECKDB reported errors; no further writes.'}}
function Apply-Gv($conn,$snapshot,[string]$expected=''){
 $old=Invoke-DeploymentScalar $conn "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 ORDER BY name FOR JSON PATH))),2)"
 $tx=$conn.BeginTransaction([Data.IsolationLevel]::Serializable)
 try{
  $command=$conn.CreateCommand();$command.Transaction=$tx;$command.CommandTimeout=120;$command.CommandText=[IO.File]::ReadAllText($sqlPath)
  try{foreach($batch in [regex]::Split([IO.File]::ReadAllText($sqlPath),'(?m)^GO\s*$')){if($batch.Trim()){$command.CommandText=$batch;$command.ExecuteNonQuery()|Out-Null}}}finally{$command.Dispose()}
  Assert-DataSnapshot $snapshot (Get-GvSnapshot $conn $snapshot $tx) 'GV06 modified old data'
  $command=$conn.CreateCommand();$command.Transaction=$tx;$command.CommandText=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))
  try{$after=[string]$command.ExecuteScalar()}finally{$command.Dispose()}
  if($expected -and $after -cne $expected){throw 'GV06 differs from the rehearsed schema; rollback.'}
  $command=$conn.CreateCommand();$command.Transaction=$tx;$command.CommandText="SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT name,OBJECT_DEFINITION(object_id) AS definition FROM sys.triggers WHERE parent_class=1 ORDER BY name FOR JSON PATH))),2)"
  try{if($command.ExecuteScalar() -cne $old){throw 'Existing trigger definitions changed.'}}finally{$command.Dispose()}
  $tx.Commit();return $after
 }catch{$tx.Rollback();throw}finally{$tx.Dispose()}
}
try{
 Assert-LocalDeploymentServer $master;Assert-FreeSpace $root 2GB;Assert-FreeSpace $env:SystemDrive 1GB
 $service=Get-DeploymentServiceAccount $master
 if(!(Test-Path -LiteralPath $private)){$private=New-ProtectedDirectory (Split-Path $private -Parent) (Split-Path $private -Leaf) $service}
 if(!(Get-Acl -LiteralPath $private).AreAccessRulesProtected -or (Get-Item -LiteralPath $private).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Expected protected private artifact root.'}
 $identity=Get-DeploymentIdentity $c;$backupManifest=Join-Path $private 'backup-manifest.json';$rehearsal=Join-Path $private ('rehearsal-'+$sqlHash+'.json')
 if($Mode -eq 'SharedApply'){
  if((Get-SchemaFingerprint $c) -cne $beforeShared){throw 'Unexpected shared baseline; never reset it.'};Assert-GvIdle $c
  $after=Apply-Gv $c (Get-GvSnapshot $c)
  Write-NewJson (Join-Path $private ('shared-'+$sqlHash+'.json')) @{Kind='GV06Shared';SqlHash=$sqlHash;Before=$beforeShared;After=$after;Preserved=$true}
  Write-Output ('PASS shared GV06 DDL/preservation: '+$after);return
 }
 if($Mode -eq 'Backup'){
  Assert-GvIdle $c;if((Get-SchemaFingerprint $c) -cne $beforeMain){throw 'Unexpected main baseline.'}
  if(Test-Path -LiteralPath $backupManifest){throw 'A GV06 backup already exists; reuse and verify it.'}
  Assert-GvDb $c $target;$snapshot=Get-GvSnapshot $c;$dir=New-ProtectedDirectory $private 'backup' $service;$file=Join-Path $dir 'database.bak'
  Invoke-DeploymentScalar $master 'BACKUP DATABASE [DO_AN_TOT_NGHIEP] TO DISK=@file WITH COPY_ONLY,CHECKSUM,NOINIT,NOFORMAT,STOP_ON_ERROR' @{file=$file} 600|Out-Null
  Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$file} 600|Out-Null
  $storage=Copy-DeploymentStorage (Get-DeploymentStorage $root) (Join-Path $dir 'storage')
  Assert-DataSnapshot $snapshot (Get-GvSnapshot $c $snapshot) 'Main changed during backup';Assert-StorageSnapshot $storage;Assert-GvIdle $c
  Write-NewJson $backupManifest @{Kind='GV06Backup';Database=$target;Server=$identity.Server;Schema=$beforeMain;SqlHash=$sqlHash;BackupFile=$file;BackupHash=(Get-FileHash -LiteralPath $file).Hash;Snapshot=$snapshot;Storage=$storage;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-Output 'PASS GV06 COPY_ONLY/CHECKSUM/VERIFYONLY and private storage backup.';return
 }
 $b=Get-Content -LiteralPath $backupManifest -Raw -Encoding UTF8|ConvertFrom-Json
 if($b.Kind -cne 'GV06Backup' -or $b.Server -cne $identity.Server -or $b.Database -cne $target -or (Get-FileHash -LiteralPath $b.BackupFile).Hash -cne $b.BackupHash){throw 'Backup proof mismatch.'}
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$b.BackupFile} 600|Out-Null
 if($Mode -eq 'Rehearse'){
  $restore='DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129';$rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Invoke-DeploymentScalar $master 'SELECT user_access_desc FROM sys.databases WHERE name=@name' @{name=$restore}) -cne 'RESTRICTED_USER' -or (Get-OtherSessionCount $rc) -ne 0){throw 'Existing recovery copy is not restricted/idle.'}
   if((Get-SchemaFingerprint $rc) -cne $beforeMain){throw 'Unrecognized recovery baseline; do not replace it.'}
   # The prior GV04 rehearsal and main added rowversion independently. Its
   # counter bytes can differ although every business value is identical.
   # Validate every other column and keep both counter digests as provenance;
   # the NEW restore below must match the full snapshot, including rowversion.
   $existing=Get-GvSnapshot $rc $b.Snapshot
   $recognized=@($b.Snapshot|ForEach-Object{
    @{Table=$_.Table;Pk=$_.Pk;Columns=if($_.Table -cin @('InternshipPlacements','InternshipPositions','InternshipDiaries')){($_.Columns -split ','|Where-Object{$_ -cne '[RowVersion]'}) -join ','}else{$_.Columns}}
   })
   Assert-DataSnapshot (Get-GvSnapshot $c $recognized) (Get-GvSnapshot $rc $recognized) 'Existing recovery business data differs'
   $versionType=Invoke-DeploymentScalar $rc "SELECT TYPE_NAME(system_type_id) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.InternshipPlacements') AND name='RowVersion'"
   if($versionType -cne 'timestamp'){throw 'Only the verified SQL rowversion difference is allowed.'}
   if((Invoke-DeploymentScalar $rc "SELECT TYPE_NAME(system_type_id) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.InternshipPositions') AND name='RowVersion'") -cne 'timestamp'){throw 'Position rowversion type mismatch.'}
   if((Invoke-DeploymentScalar $rc "SELECT TYPE_NAME(system_type_id) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.InternshipDiaries') AND name='RowVersion'") -cne 'timestamp'){throw 'Diary rowversion type mismatch.'}
   Write-NewJson (Join-Path $private ('recovery-before-'+[guid]::NewGuid().ToString('N')+'.json')) @{Kind='GV06RecoveryPrecheck';Snapshot=$existing;BusinessColumnsMatch=$true;OnlyIndependentGv04RowVersionMayDiffer=$true}
  }finally{$rc.Dispose()}
  $files=Invoke-DeploymentTable $master 'RESTORE FILELISTONLY FROM DISK=@file' @{file=$b.BackupFile};$current=Invoke-DeploymentTable $master 'SELECT type,physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$restore}
  $mainFiles=Invoke-DeploymentTable $master 'SELECT physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$target}
  if($files.Rows.Count -ne 2 -or $current.Rows.Count -ne 2){throw 'Expected existing two-file recovery copy.'}
  $data=[string]($current.Rows|Where-Object type -eq 0).physical_name;$log=[string]($current.Rows|Where-Object type -eq 1).physical_name
  if($data -in @($mainFiles.Rows.physical_name) -or $log -in @($mainFiles.Rows.physical_name)){throw 'Recovery paths overlap main.'}
  Invoke-DeploymentScalar $master ('RESTORE DATABASE '+(Quote-SqlIdentifier $restore)+' FROM DISK=@file WITH REPLACE,CHECKSUM,STOP_ON_ERROR,MOVE @dn TO @dp,MOVE @ln TO @lp') @{file=$b.BackupFile;dn=[string]($files.Rows|Where-Object Type -eq 'D').LogicalName;dp=$data;ln=[string]($files.Rows|Where-Object Type -eq 'L').LogicalName;lp=$log} 600|Out-Null
  Invoke-DeploymentScalar $master ('ALTER DATABASE '+(Quote-SqlIdentifier $restore)+' SET RESTRICTED_USER')|Out-Null
  $rc=Open-DeploymentConnection $ctx $restore
  try{if((Get-SchemaFingerprint $rc) -cne $beforeMain){throw 'Restored schema mismatch.'};Assert-DataSnapshot $b.Snapshot (Get-GvSnapshot $rc $b.Snapshot) 'Restored data mismatch';Assert-GvDb $rc $restore
   $after=Apply-Gv $rc $b.Snapshot;Assert-GvDb $rc $restore
   Write-NewJson $rehearsal @{Kind='GV06Rehearsal';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Before=$beforeMain;After=$after;Preserved=$true;Recovery=$restore;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
   Write-Output ('PASS actual recovery and GV06 rehearsal: '+$after)
  }finally{$rc.Dispose()};return
 }
 $proof=Get-Content -LiteralPath $rehearsal -Raw -Encoding UTF8|ConvertFrom-Json
 if($proof.Kind -cne 'GV06Rehearsal' -or $proof.SqlHash -cne $sqlHash -or $proof.BackupHash -cne $b.BackupHash -or !$proof.Preserved){throw 'Rehearsal proof mismatch.'}
 Assert-DataSnapshot $b.Snapshot (Get-GvSnapshot $c $b.Snapshot) 'Main business data differs from protected backup';Assert-StorageSnapshot $b.Storage
 if($Mode -eq 'MainApply'){
  Assert-GvIdle $c;if((Get-SchemaFingerprint $c) -cne $beforeMain){throw 'Unexpected main schema; stop before DDL.'}
  $after=Apply-Gv $c $b.Snapshot $proof.After
  Write-NewJson (Join-Path $private 'main-ddl-receipt.json') @{Kind='GV06Main';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Schema=$after;Preserved=$true;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
  Write-Output ('PASS main GV06 DDL/preservation: '+$after);return
 }
 if((Get-SchemaFingerprint $c) -cne $proof.After){throw 'Final main schema mismatch.'}
 if((Invoke-DeploymentScalar $c 'SELECT COUNT(*) FROM dbo.Evaluations WHERE EvidenceFileUrl IS NOT NULL OR SupersedesEvaluationId IS NOT NULL') -ne 0){throw 'Unapproved GV06 business data appeared on main.'}
 Assert-GvDb $c $target
 Write-Output ('PASS final main preservation: '+$b.Snapshot.Count+' original tables, private files/keys, full metadata and CHECKDB.')
}finally{$c.Dispose();$master.Dispose()}

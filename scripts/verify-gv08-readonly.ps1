[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
$os=Get-CimInstance Win32_OperatingSystem
Write-Output ('Available RAM before SQL: {0:N2} GiB' -f ($os.FreePhysicalMemory/1MB))
if($os.FreePhysicalMemory/1MB -lt 1.2){throw 'Insufficient available RAM; stop before opening main SQL. Preserve the existing snapshots and checkpoint.'}
$ctx=New-DeploymentContext $root 'DO_AN_TOT_NGHIEP'
Assert-FreeSpace $root 2GB
Assert-FreeSpace $env:SystemDrive 2GB
$c=Open-DeploymentConnection $ctx 'DO_AN_TOT_NGHIEP'
function Get-Gv08Snapshot {
 $tables=Invoke-DeploymentTable $c "SELECT t.name AS TableName,STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) AS Columns FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 GROUP BY t.name ORDER BY t.name"
 $snapshot=@()
 foreach($t in $tables.Rows){
  $pk=Invoke-DeploymentScalar $c "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@name) AND i.is_primary_key=1" @{name=('dbo.'+$t.TableName)}
  if(!$pk -or $pk -is [DBNull]){throw 'Every preserved table must have a primary key.'}
  $name='dbo.'+(Quote-SqlIdentifier $t.TableName)
  $sql='SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$t.Columns+' FROM '+$name+' ORDER BY '+$pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name
  $data=Invoke-DeploymentTable $c $sql
  $snapshot+=@{Table=[string]$t.TableName;Rows=[long]$data.Rows[0].Rows;Digest=[string]$data.Rows[0].Digest}
 }
 return ,$snapshot
}
try{
 Assert-LocalDeploymentServer $c
 $expected='C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6'
 if((Get-SchemaFingerprint $c) -cne $expected){throw 'Unexpected main schema; no writes or adjustments allowed.'}
 $metadata=Invoke-DeploymentTable $c "SELECT (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0) AS Tables,(SELECT COUNT(*) FROM sys.columns WHERE object_id IN(SELECT object_id FROM sys.tables WHERE is_ms_shipped=0 AND name<>'sysdiagrams')) AS BusinessColumns,(SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1 AND is_ms_shipped=0) AS Triggers,(SELECT COUNT(*) FROM sys.sequences) AS Sequences"
 $m=$metadata.Rows[0]
 if($m.Tables -ne 41 -or $m.Triggers -ne 22 -or $m.Sequences -ne 1){throw 'Unexpected main object counts.'}
 Write-Output ('Main schema: 40 business tables + sysdiagrams; {0} business columns; 22 triggers; 1 sequence.' -f $m.BusinessColumns)
 $before=Get-Gv08Snapshot
 $folder=Join-Path $root '.qa/test-results/gv08-20261130'
 if(!(Test-Path -LiteralPath $folder)){[void][IO.Directory]::CreateDirectory($folder)}
 $before|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $folder 'main-before.json') -Encoding UTF8
 & (Join-Path $PSScriptRoot 'check-gv08.ps1') -Mode MainReadOnly
 if($LASTEXITCODE -ne 0){throw 'MainReadOnly failed; no database deployment performed.'}
 $after=Get-Gv08Snapshot
 $after|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $folder 'main-after.json') -Encoding UTF8
 Assert-DataSnapshot $before $after 'GV08 main read-only changed data'
 if((Get-SchemaFingerprint $c) -cne $expected){throw 'Main metadata changed during read-only verification.'}
 Write-Output 'PASS GV08 main preservation: all 41 tables and full metadata unchanged before/after TestServer.'
}finally{$c.Dispose()}

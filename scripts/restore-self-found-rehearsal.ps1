param(
    [Parameter(Mandatory)][string]$Checkpoint,
    [Parameter(Mandatory)][ValidateSet('Main','Dev')][string]$Source,
    [Parameter(Mandatory)][switch]$CreateIsolatedRestore,
    [switch]$FinalMainCheckpoint
)
$ErrorActionPreference = 'Stop'
if (-not $CreateIsolatedRestore) { throw 'A separate isolated restore must be explicitly requested.' }
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
$name = if ($Source -eq 'Main') { 'DO_AN_TOT_NGHIEP' } else { 'DO_AN_STAGE1_TEST_STAGE3_20261128' }
$target = 'DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_' + $Source.ToUpperInvariant()
if ($FinalMainCheckpoint) {
    if ($Source -ne 'Main') { throw 'The final copy switch is reserved for the fresh Production backup.' }
    $target += '_FINAL'
}
$context = New-DeploymentContext $repository $name
$receipt = Get-Content -LiteralPath $Checkpoint -Raw -Encoding UTF8 | ConvertFrom-Json
if ($receipt.Database -cne $name -or $receipt.Server -cne $context.DataSource -or -not $receipt.ChecksumVerified -or
    (Get-FileHash -LiteralPath $receipt.BackupFile).Hash -cne $receipt.BackupHash) { throw 'Backup identity or hash mismatch.' }
$master = Open-DeploymentConnection $context master
try {
    Assert-LocalDeploymentServer $master
    if ((Invoke-DeploymentScalar $master 'SELECT COUNT(*) FROM sys.databases WHERE name=@target' @{ target=$target }) -ne 0) {
        throw 'The isolated restore already exists. No database is overwritten.'
    }
    $header = (Invoke-DeploymentTable $master 'RESTORE HEADERONLY FROM DISK=@file' @{ file=$receipt.BackupFile }).Rows
    if ($header.Count -ne 1 -or $header[0].DatabaseName -cne $name -or -not $header[0].IsCopyOnly -or -not $header[0].HasBackupChecksums) {
        throw 'Expected one full COPY_ONLY backup with checksums and exact source identity.'
    }
    Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{ file=$receipt.BackupFile } 180 | Out-Null
    $files = (Invoke-DeploymentTable $master 'RESTORE FILELISTONLY FROM DISK=@file' @{ file=$receipt.BackupFile }).Rows
    Assert-FreeSpace (Join-Path $workspace '.qa') ((($files | Measure-Object Size -Sum).Sum) + 512MB)
    $shellPath = New-ProtectedDirectory (Join-Path $workspace '.qa') ('self-found-restore-' + $Source.ToLowerInvariant() + '-' + [guid]::NewGuid().ToString('N').Substring(0,10)) (Get-DeploymentServiceAccount $master)
    $parameters = @{ file=$receipt.BackupFile }
    $moves = @()
    for ($i=0; $i -lt $files.Count; $i++) {
        if ($files[$i].Type -notin @('D','L')) { throw 'Unexpected SQL file type.' }
        $extension = if ($files[$i].Type -eq 'L') { 'ldf' } else { 'mdf' }
        $parameters["logical$i"] = [string]$files[$i].LogicalName
        $parameters["physical$i"] = Join-Path $shellPath "file$i.$extension"
        $moves += "MOVE @logical$i TO @physical$i"
    }
    Invoke-DeploymentScalar $master ('RESTORE DATABASE '+(Quote-SqlIdentifier $target)+' FROM DISK=@file WITH RESTRICTED_USER,CHECKSUM,STOP_ON_ERROR,RECOVERY,'+($moves -join ',')) $parameters 600 | Out-Null
    $sql = Open-DeploymentConnection $context $target
    try {
        if ((Invoke-DeploymentScalar $sql 'SELECT DB_NAME()') -cne $target) { throw 'Unexpected restored database.' }
        if ((Invoke-DeploymentScalar $sql "SELECT CONVERT(nvarchar(20),DATABASEPROPERTYEX(DB_NAME(),'UserAccess'))") -cne 'RESTRICTED_USER') {
            throw 'Restored database must remain restricted.'
        }
        Assert-DataSnapshot $receipt.Tables (Get-ReleaseDataSnapshot $sql) 'Restored business data differs from checkpoint'
        Invoke-DeploymentScalar $sql 'DBCC CHECKDB WITH NO_INFOMSGS,ALL_ERRORMSGS' @{} 600 | Out-Null
        $result = @{ Source=$name; Target=$target; BackupHash=$receipt.BackupHash; Schema=Get-SchemaFingerprint $sql;
            PreviousTables=@($receipt.Tables).Count; Preserved=$true; CheckDbPassed=$true; NoHost=$true }
        Write-NewJson (Join-Path $shellPath 'restore-receipt.json') $result
        $result | ConvertTo-Json -Compress
    } finally { $sql.Dispose() }
} finally { $master.Dispose() }

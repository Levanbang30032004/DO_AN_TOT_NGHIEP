param(
    [Parameter(Mandatory)][ValidateSet('Dev','Main')][string]$Environment,
    [Parameter(Mandatory)][ValidateSet('Rehearse','Apply')][string]$Mode,
    [Parameter(Mandatory)][string]$Checkpoint,
    [Parameter(Mandatory)][string]$RestoreReceipt,
    [string]$RehearsalReceipt,
    [Parameter(Mandatory)][string]$Report
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2) { throw 'Requires 1.2 GiB free RAM for SQL verification.' }
$main = $Environment -eq 'Main'
$database = if ($main) { 'DO_AN_TOT_NGHIEP' } else { 'DO_AN_STAGE1_TEST_STAGE3_20261128' }
$restored = 'DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_' + $Environment.ToUpperInvariant()
$schemaSource = Get-Content -LiteralPath (Join-Path $repository 'Data/Stage3SchemaVerifier.cs') -Raw -Encoding UTF8
$baselineField = if ($main) { 'ExpectedMainFingerprint' } else { 'ExpectedFingerprint' }
$baseline = [regex]::Match($schemaSource, ('\b' + $baselineField + '\s*=\s*"([A-F0-9]{64})"'))
$schemaField = if ($main) { 'SelfFoundMainFingerprint' } else { 'SelfFoundDevelopmentFingerprint' }
$matched = [regex]::Match($schemaSource, ($schemaField + '\s*=\s*"([A-F0-9]{64})"'))
if (-not $baseline.Success -or -not $matched.Success) { throw 'Missing reviewed baseline or post-deployment metadata hash.' }
$expectedBefore = $baseline.Groups[1].Value
$expectedAfter = $matched.Groups[1].Value
$restore = Get-Content -LiteralPath $RestoreReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
if ($main -and $restore.Target -ceq 'DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_MAIN_FINAL') { $restored = $restore.Target }
$target = if ($Mode -eq 'Apply') { $database } else { $restored }
$context = New-DeploymentContext $repository $target
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$backup = Get-Content -LiteralPath $Checkpoint -Raw -Encoding UTF8 | ConvertFrom-Json
$ddl = Join-Path $repository 'database/deployment/self-found-internship.sql'
$ddlHash = (Get-FileHash -LiteralPath $ddl).Hash
if (Test-Path -LiteralPath $Report) { throw 'Report already exists. Preserve previous receipts.' }
if ($backup.Database -cne $database -or $backup.Server -cne $context.DataSource -or $backup.Identity -cne $identity -or
    -not $backup.ChecksumVerified -or (Get-FileHash -LiteralPath $backup.BackupFile).Hash -cne $backup.BackupHash) {
    throw 'Backup source, operator or SHA-256 differs from checkpoint.'
}
if ($restore.Source -cne $database -or $restore.Target -cne $restored -or $restore.BackupHash -cne $backup.BackupHash -or
    $restore.Schema -cne $expectedBefore -or -not $restore.CheckDbPassed -or -not $restore.Preserved -or -not $restore.NoHost) {
    throw 'A matching isolated restore receipt is required.'
}
if ($Mode -eq 'Apply') {
    $tested = Get-Content -LiteralPath $RehearsalReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($tested.Target -cne $restored -or $tested.DdlHash -cne $ddlHash -or $tested.BackupHash -cne $backup.BackupHash -or
        $tested.After -cne $expectedAfter -or -not $tested.Preserved -or -not $tested.Idempotent -or -not $tested.RolledBack) {
        throw 'Exact script and checkpoint were not rehearsed.'
    }
    if ($backup.Storage) { Assert-StorageSnapshot $backup.Storage }
}
function Confirm-TargetQuiescent($Sql, [int]$Port) {
    if ($Port -gt 0 -and (Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue)) {
        throw "Stop the exact target website at port $Port before applying schema."
    }
    if ((Get-OtherSessionCount $Sql) -ne 0) { throw 'Target SQL database still has another user session.' }
}
$port = if ($Mode -eq 'Rehearse') { 0 } elseif ($main) { 5107 } else { 7176 }
$sql = Open-DeploymentConnection $context $target
try {
    Assert-LocalDeploymentServer $sql
    if ((Invoke-DeploymentScalar $sql 'SELECT DB_NAME()') -cne $target) { throw 'SQL target differs.' }
    Confirm-TargetQuiescent $sql $port
    Invoke-DeploymentScalar $sql 'SET TRANSACTION ISOLATION LEVEL SERIALIZABLE; SET LOCK_TIMEOUT 10000; BEGIN TRANSACTION; DECLARE @lock int; EXEC @lock=sys.sp_getapplock @Resource=N''SelfFound.SchemaInstallation'',@LockMode=''Exclusive'',@LockOwner=''Transaction'',@LockTimeout=10000; IF @lock<0 THROW 51735,''Could not lock the schema deployment.'',1;' | Out-Null
    try {
        $fingerprint = Get-SchemaFingerprint $sql
        if ($fingerprint -cnotin @($expectedBefore,$expectedAfter)) { throw 'Unexpected full metadata. No repair is performed.' }
        $before = Get-ReleaseDataSnapshot $sql
        $newTables = @('SelfFoundInternshipRequests','SelfFoundInternshipEvents')
        $legacy = @($before | Where-Object { $_.Table -notin $newTables })
        Assert-DataSnapshot $backup.Tables $legacy 'Existing rows differ from checkpoint'
        $scriptText = [IO.File]::ReadAllText($ddl)
        Invoke-DeploymentScalar $sql $scriptText @{ target=$target } | Out-Null
        if ((Get-SchemaFingerprint $sql) -cne $expectedAfter) { throw 'Expanded metadata differs from the reviewed structure.' }
        $after = Get-ReleaseDataSnapshot $sql
        Assert-DataSnapshot $legacy @($after | Where-Object { $_.Table -notin $newTables }) 'Existing rows changed'
        if ($fingerprint -ceq $expectedBefore) {
            if (@($after | Where-Object { $_.Table -in $newTables -and $_.Rows -eq 0 }).Count -ne 2) { throw 'New tables must be empty.' }
        } else {
            Assert-DataSnapshot $before $after 'Reapplying altered expanded data'
        }
        Invoke-DeploymentScalar $sql $scriptText @{ target=$target } | Out-Null
        if ((Get-SchemaFingerprint $sql) -cne $expectedAfter) { throw 'Reapplying altered the schema.' }
        Assert-DataSnapshot $after (Get-ReleaseDataSnapshot $sql) 'Reapplying altered data'
        Confirm-TargetQuiescent $sql $port
        if ($Mode -eq 'Apply') { Invoke-DeploymentScalar $sql 'COMMIT TRANSACTION' | Out-Null }
        else { Invoke-DeploymentScalar $sql 'ROLLBACK TRANSACTION' | Out-Null }
        $result = @{ Target=$target; Database=$database; Mode=$Mode; BackupHash=$backup.BackupHash; DdlHash=$ddlHash;
            Before=$fingerprint; After=$expectedAfter; Preserved=$true; Idempotent=$true; RolledBack=($Mode -eq 'Rehearse');
            OldTables=$legacy.Count; NewTables=$after.Count; AppliedAt=[DateTime]::UtcNow; Operator=$identity }
        Write-NewJson $Report $result
        $result | ConvertTo-Json -Compress
    } finally {
        Invoke-DeploymentScalar $sql 'IF XACT_STATE()<>0 ROLLBACK TRANSACTION' | Out-Null
    }
} finally { $sql.Dispose() }

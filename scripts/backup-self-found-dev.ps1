param([Parameter(Mandatory)][switch]$MaintenanceConfirmed)
$ErrorActionPreference = 'Stop'
if (-not $MaintenanceConfirmed) { throw 'Stop the exact Development writer and confirm its maintenance window.' }
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2) { throw 'Requires 1.2 GiB free RAM for backup.' }
foreach ($drive in 'C','F') { Assert-FreeSpace "${drive}:\" 1GB }
$database = 'DO_AN_STAGE1_TEST_STAGE3_20261128'
$runtime = Join-Path $workspace 'RuntimeDev'
$context = New-DeploymentContext $repository $database
$sql = Open-DeploymentConnection $context $database
$master = Open-DeploymentConnection $context master
function Confirm-DevStopped {
    if ((Get-OtherSessionCount $sql) -ne 0 -or (Get-NetTCPConnection -State Listen -LocalPort 7176 -ErrorAction SilentlyContinue)) {
        throw 'Development still has an application listener or database session.'
    }
    if (Get-CimInstance Win32_Process | Where-Object {
        $_.ExecutablePath -like "$runtime\build\*DoAnTotNghiep.exe" -or
        ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -like "*$runtime\build*" -and $_.CommandLine -like '*DoAnTotNghiep*')
    }) { throw 'A Development watcher or application still owns RuntimeDev.' }
}
try {
    Assert-LocalDeploymentServer $master
    Confirm-DevStopped
    $schema = Get-SchemaFingerprint $sql
    $schemaSource = Get-Content -LiteralPath (Join-Path $repository 'Data/Stage3SchemaVerifier.cs') -Raw -Encoding UTF8
    $baseline = [regex]::Match($schemaSource, '\bExpectedFingerprint\s*=\s*"([A-F0-9]{64})"')
    if (-not $baseline.Success -or $schema -cne $baseline.Groups[1].Value) { throw 'Unexpected pre-upgrade Development schema.' }
    $storage = @('application-keys','preference-keys','Supervision','InternshipFiles','ThesisFiles','Avatars','DevMail','StudentAccountEmail','build') |
        ForEach-Object { $path=Join-Path $runtime $_; @{ Label=$_; Path=$path; Exists=(Test-Path -LiteralPath $path -PathType Container) } }
    $estimate = Get-StorageBytes $storage
    Assert-FreeSpace (Join-Path $workspace '.qa') ($estimate + 512MB)
    $private = New-ProtectedDirectory (Join-Path $workspace '.qa') ('self-found-dev-backup-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')) (Get-DeploymentServiceAccount $master)
    $rows = Get-ReleaseDataSnapshot $sql
    $bak = Join-Path $private 'database.bak'
    Invoke-DeploymentScalar $sql 'BACKUP DATABASE [DO_AN_STAGE1_TEST_STAGE3_20261128] TO DISK=@file WITH COPY_ONLY,CHECKSUM,STOP_ON_ERROR' @{ file=$bak } 300 | Out-Null
    Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{ file=$bak } 180 | Out-Null
    $copy = Copy-DeploymentStorage $storage (Join-Path $private 'private-storage')
    Assert-StorageSnapshot $copy
    $config = Join-Path $private 'private-configuration'
    [void][IO.Directory]::CreateDirectory($config)
    foreach ($file in @((Join-Path $repository 'appsettings.json'),(Join-Path $repository 'appsettings.Development.json'),(Join-Path $workspace 'KHOI_DONG_DEV.ps1'))) {
        $target = Join-Path $config ([IO.Path]::GetFileName($file))
        [IO.File]::Copy($file,$target,$false)
        if ((Get-FileHash -LiteralPath $file).Hash -cne (Get-FileHash -LiteralPath $target).Hash) { throw 'Configuration copy differs.' }
    }
    Confirm-DevStopped
    Assert-DataSnapshot $rows (Get-ReleaseDataSnapshot $sql) 'Development data changed during backup'
    $receipt = Join-Path $private 'checkpoint.json'
    Write-NewJson $receipt @{ Version=1; Database=$database; Server=$context.DataSource; Identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name;
        Schema=$schema; Tables=$rows; Storage=$copy; BackupFile=$bak; BackupHash=(Get-FileHash -LiteralPath $bak).Hash;
        ChecksumVerified=$true; FinishedUtc=[DateTime]::UtcNow }
    Write-Output $receipt
} finally { $sql.Dispose(); $master.Dispose() }

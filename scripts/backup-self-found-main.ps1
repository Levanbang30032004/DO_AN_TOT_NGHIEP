param([Parameter(Mandatory)][switch]$MaintenanceConfirmed)
$ErrorActionPreference = 'Stop'
if (-not $MaintenanceConfirmed) { throw 'The exact Production writer must be stopped in the maintenance window.' }
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
$runtime = Join-Path $workspace 'RuntimeMain'
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if (Test-Path -LiteralPath (Join-Path $runtime 'self-found-release.json')) { throw 'Protect the current release using its own registered checkpoint.' }
$active = Join-Path $runtime 'production.active.json'
$configHash = (Get-FileHash -LiteralPath $active).Hash
$baseApproval = Join-Path $runtime 'owner-activation-approval.json'
$approval = Get-Content -LiteralPath $baseApproval -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $approval.Approved -or $configHash -cne $approval.ConfigurationSha256 -or
    $approval.WindowsIdentity -cne [Security.Principal.WindowsIdentity]::GetCurrent().Name) {
    throw 'The current approved Production configuration must be preserved.'
}
$legacy = Join-Path $repository 'artifacts/publish/fixlab10'
$manifest = Join-Path $repository '.qa/test-results/fixlab10/publish-receipt.json'
$expected = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json
$inventory = @(Get-SafeStorageFiles $legacy)
Assert-FreeSpace (Join-Path $workspace '.qa') ((($inventory | Measure-Object Length -Sum).Sum) + 512MB)
if ($inventory.Count -ne @($expected.Files).Count) { throw 'Old Release file inventory differs.' }
foreach ($file in $expected.Files) {
    $path = [IO.Path]::GetFullPath((Join-Path $legacy $file.File))
    if (-not $path.StartsWith($legacy+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or
        (Get-FileHash -LiteralPath $path).Hash -cne $file.SHA256) { throw 'Old Release manifest differs.' }
}
& (Join-Path $PSScriptRoot 'backup-main-activation.ps1') -MaintenanceConfirmed -NewCheckpoint
$pointer = Get-Content -LiteralPath (Join-Path $runtime 'latest-backup.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$root = Split-Path -Parent $pointer.Checkpoint
$oldRelease = Copy-DeploymentStorage @(@{ Label='fixlab10'; Path=$legacy; Exists=$true }) (Join-Path $root 'rollback-release')
Assert-StorageSnapshot $oldRelease
$scripts = Join-Path $root 'rollback-configuration'
[void][IO.Directory]::CreateDirectory($scripts)
foreach ($file in @($baseApproval,$manifest,(Join-Path $runtime 'activation-completed.json'),
    (Join-Path $workspace 'KHOI_DONG_WEBSITE.ps1'),(Join-Path $PSScriptRoot 'start-main-production.ps1'))) {
    $copy = Join-Path $scripts ([IO.Path]::GetFileName($file))
    [IO.File]::Copy($file,$copy,$false)
    if ((Get-FileHash -LiteralPath $file).Hash -cne (Get-FileHash -LiteralPath $copy).Hash) { throw 'Rollback configuration copy mismatch.' }
}
Write-NewJson (Join-Path $root 'rollback-release.json') @{ Checkpoint=$pointer.Checkpoint; ConfigurationHash=$configHash; Package=$oldRelease }
Write-Output $pointer.Checkpoint

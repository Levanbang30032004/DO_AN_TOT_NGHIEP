param(
    [Parameter(Mandatory)][string]$PublishReceipt,
    [Parameter(Mandatory)][string]$DeploymentReceipt,
    [Parameter(Mandatory)][string]$Checkpoint,
    [Parameter(Mandatory)][string]$DevelopmentReceipt,
    [Parameter(Mandatory)][string]$RegressionReceipt,
    [Parameter(Mandatory)][string]$OwnerApproval
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.8) { throw 'Requires 1.8 GiB free RAM before registering and starting Production.' }
if ($OwnerApproval.Trim().Length -lt 10 -or (Get-NetTCPConnection -State Listen -LocalPort 5107 -ErrorAction SilentlyContinue)) {
    throw 'An explicit owner approval and a quiescent 5107 are required.'
}
$runtime = Join-Path $workspace 'RuntimeMain'
$pointer = Join-Path $runtime 'self-found-release.json'
if (Test-Path -LiteralPath $pointer) { throw 'An existing registered release must be reviewed before replacing it.' }
$approval = Get-Content -LiteralPath (Join-Path $runtime 'owner-activation-approval.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$configHash = (Get-FileHash -LiteralPath (Join-Path $runtime 'production.active.json')).Hash
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name
if (-not $approval.Approved -or $approval.ConfigurationSha256 -cne $configHash -or $approval.WindowsIdentity -cne $identity) {
    throw 'The original Production approval and configuration must remain valid.'
}
$published = Get-Content -LiteralPath $PublishReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
$deployed = Get-Content -LiteralPath $DeploymentReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
$saved = Get-Content -LiteralPath $Checkpoint -Raw -Encoding UTF8 | ConvertFrom-Json
$development = Get-Content -LiteralPath $DevelopmentReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
$regression = Get-Content -LiteralPath $RegressionReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
if ($published.Database -cne 'DO_AN_TOT_NGHIEP' -or $published.Configuration -cne 'Release' -or
    $published.Commit -cnotmatch '^[a-f0-9]{40}$' -or -not $published.PrivateInventoryPassed -or
    $deployed.Database -cne 'DO_AN_TOT_NGHIEP' -or $deployed.Mode -cne 'Apply' -or -not $deployed.Preserved -or
    $deployed.BackupHash -cne $saved.BackupHash -or -not $saved.ChecksumVerified -or
    $development.Database -cne 'DO_AN_STAGE1_TEST_STAGE3_20261128' -or $development.Mode -cne 'Apply' -or -not $development.Preserved -or
    $regression.Database -cne 'DO_AN_STAGE1_TEST_SELF_FOUND_20261219' -or
    @(16,32,33,34 | Where-Object { $_ -notin $regression.PassedCases }).Count) {
    throw 'Applicable release, Development, regression, SQL or backup evidence is incomplete.'
}
$context = New-DeploymentContext $repository 'DO_AN_TOT_NGHIEP'
$sql = Open-DeploymentConnection $context $context.Database
try {
    Assert-LocalDeploymentServer $sql
    Assert-Quiescent $sql
    if ((Get-SchemaFingerprint $sql) -cne $deployed.After) { throw 'Main metadata differs from deployment receipt.' }
    Assert-DataSnapshot $saved.Tables @((Get-ReleaseDataSnapshot $sql) |
        Where-Object { $_.Table -notin @('SelfFoundInternshipRequests','SelfFoundInternshipEvents') }) 'Previous data changed during registration'
    Write-NewJson $pointer @{
        Version=1; Database=$context.Database; Commit=$published.Commit; WindowsIdentity=$identity;
        ConfigurationSha256=$configHash; ApprovalReference=$approval.Reference; OwnerApproval=$OwnerApproval.Trim();
        PublishReceipt=(Resolve-Path -LiteralPath $PublishReceipt).Path; PublishReceiptHash=(Get-FileHash -LiteralPath $PublishReceipt).Hash;
        DeploymentReceipt=(Resolve-Path -LiteralPath $DeploymentReceipt).Path; DeploymentReceiptHash=(Get-FileHash -LiteralPath $DeploymentReceipt).Hash;
        Checkpoint=(Resolve-Path -LiteralPath $Checkpoint).Path; RegisteredUtc=[DateTime]::UtcNow
    }
    Write-Host 'Registered the reviewed self-found Production release. Start through KHOI_DONG_WEBSITE.ps1.'
} finally { $sql.Dispose() }

param([switch]$WithPreferenceRegression)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
$trial = Join-Path $workspace '.qa/self-found-internship'
$database = 'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
$url = 'http://localhost:7187'
$binary = Join-Path $trial 'build/bin/DoAnTotNghiep/debug/DoAnTotNghiep.dll'

if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB -lt 1.8) {
    throw 'Requires 1.8 GiB of available RAM before starting the trial.'
}
foreach ($drive in 'C', 'F') {
    if ((Get-PSDrive $drive).Free -lt 21GB) { throw "Requires at least 21 GiB free on drive $drive." }
}
if (Get-NetTCPConnection -State Listen -LocalPort 7187 -ErrorAction SilentlyContinue) {
    throw 'Port 7187 is already in use.'
}
if (-not (Test-Path -LiteralPath $binary -PathType Leaf)) { throw 'Build the isolated Debug artifacts before starting the trial.' }

. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
$context = New-DeploymentContext $repository $database
$connection = Open-DeploymentConnection $context $database
try {
    Assert-LocalDeploymentServer $connection
    if ((Get-SchemaFingerprint $connection) -cne '8272AB23F4198DE3E3AF453C7BB53B35AD3DD9CE78DE357252F1605CABAB2835') {
        throw 'The dedicated trial schema fingerprint does not match.'
    }
} finally { $connection.Dispose() }

$storage = Join-Path $trial 'runtime'
$privateFolders = @('application-keys','preference-keys','InternshipFiles','ThesisFiles','Avatars','Supervision','DevMail','StudentAccountEmail')
foreach ($folder in $privateFolders) {
    [void][IO.Directory]::CreateDirectory((Join-Path $storage $folder))
}
$sql = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
$sql['Data Source'] = $context.DataSource
$sql['Initial Catalog'] = $database
$sql['Integrated Security'] = $true
$sql['TrustServerCertificate'] = $true
$settings = @{
    ASPNETCORE_ENVIRONMENT = 'Development'
    DOTNET_ENVIRONMENT = 'Development'
    ASPNETCORE_URLS = $url
    ASPNETCORE_CONTENTROOT = $repository
    ASPNETCORE_PREVENTHOSTINGSTARTUP = 'true'
    DOTNET_gcServer = '0'
    'Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command' = 'Warning'
    AllowedHosts = 'localhost'
    ConnectionStrings__DefaultConnection = $sql.ConnectionString
    Stage3__Enabled = 'true'
    Internship__SelfFound__Enabled = 'true'
    Internship__FileDirectory = (Join-Path $storage 'InternshipFiles')
    Thesis__FileDirectory = (Join-Path $storage 'ThesisFiles')
    Account__AvatarDirectory = (Join-Path $storage 'Avatars')
    Account__PublicBaseUrl = $url
    Account__DataProtectionApplicationName = 'DoAnTotNghiep.SelfFoundTrial.v1'
    Account__DataProtectionKeyDirectory = (Join-Path $storage 'application-keys')
    Supervision__DraftDirectory = (Join-Path $storage 'Supervision')
    Supervision__Workflow__Enabled = 'false'
    Internship__Preferences__Enabled = 'false'
    Internship__PreferenceAllocation__Enabled = 'false'
    Notifications__Reminders__Enabled = 'false'
    Email__Provider = 'Disabled'
    StudentAccountEmail__Enabled = 'false'
    StudentAccountEmail__Directory = (Join-Path $storage 'StudentAccountEmail')
}
if ($WithPreferenceRegression) {
    $keys = Join-Path $storage 'preference-keys'
    if (-not @(Get-ChildItem -LiteralPath $keys -Filter 'key-*.xml' -File).Count) {
        throw 'Prepare the dedicated trial preference key ring before starting FIXLAB-06 regression.'
    }
    $settings['Internship__Preferences__Enabled'] = 'true'
    $settings['Internship__Preferences__Mode'] = 'Trial'
    $settings['Internship__Preferences__DeploymentId'] = 'self-found-regression-v1'
    $settings['Internship__Preferences__ExpectedServer'] = $context.DataSource
    $settings['Internship__Preferences__ExpectedDatabase'] = $database
    $settings['Internship__Preferences__ExpectedEnvironment'] = 'Development'
    $settings['Internship__Preferences__KeyDirectory'] = $keys
    $settings['Internship__PreferenceAllocation__Enabled'] = 'true'
}
$prior = @{}
try {
    foreach ($entry in Get-ChildItem Env:) {
        if ($entry.Name -match '^(ASPNETCORE_|DOTNET_(ENVIRONMENT|URLS|CONTENTROOT|HTTP_PORTS|HTTPS_PORTS|STARTUP_HOOKS|ADDITIONAL_DEPS|HOSTINGSTARTUPASSEMBLIES|PREVENTHOSTINGSTARTUP)|SQL(AZURE)?CONNSTR_|CUSTOMCONNSTR_|MYSQLCONNSTR_|(Kestrel|ConnectionStrings|Account|Stage3|Supervision|Internship|Thesis|Notifications|Email|StudentAccountEmail)(__|:))') {
            $prior[$entry.Name] = $entry.Value
            [Environment]::SetEnvironmentVariable($entry.Name, $null, 'Process')
        }
    }
    foreach ($setting in $settings.GetEnumerator()) {
        if (-not $prior.ContainsKey($setting.Key)) { $prior[$setting.Key] = [Environment]::GetEnvironmentVariable($setting.Key, 'Process') }
        [Environment]::SetEnvironmentVariable($setting.Key, $setting.Value, 'Process')
    }
    Write-Host "$url/Account/Login | Development | $database"
    & dotnet $binary
    if ($LASTEXITCODE -ne 0) { throw "Trial exited with code $LASTEXITCODE." }
} finally {
    foreach ($entry in $prior.GetEnumerator()) { [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process') }
}

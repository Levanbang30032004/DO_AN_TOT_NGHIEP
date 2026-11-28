param([Parameter(Mandatory=$true)][ValidatePattern('^DO_AN_STAGE1_TEST_[A-Z0-9_]{1,90}$')][string]$Database,
    [Parameter(Mandatory=$true)][string]$Assembly,[switch]$AllowTestDatabaseWrites,[switch]$Browser)
$ErrorActionPreference='Stop'
if (!$AllowTestDatabaseWrites) { throw 'Explicit native writes opt-in required.' }
$stage3Root=Split-Path $PSScriptRoot -Parent
$stage3Settings=Get-Content (Join-Path $stage3Root 'appsettings.Development.json') -Raw | ConvertFrom-Json
$stage3Source=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($stage3Settings.ConnectionStrings.DefaultConnection)
$stage3Builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new()
$stage3Builder['Data Source']=$stage3Source.DataSource; $stage3Builder['Initial Catalog']=$Database
$stage3Builder['Integrated Security']=$true; $stage3Builder['TrustServerCertificate']=$true
$stage3Builder['Encrypt']=$false
$stage3Prior=$env:STAGE3_SQL_TEST_CONNECTION
$stage3PriorRoot=$env:ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP
try { $env:STAGE3_SQL_TEST_CONNECTION=$stage3Builder.ConnectionString; $env:ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP=$stage3Root;
    if($Browser){& node (Join-Path $stage3Root 'tests/Stage3.SqlChecks/browser-checks.cjs') $Assembly}else{& dotnet $Assembly --allow-test-database-writes}
    if($LASTEXITCODE -ne 0){throw 'Native checks failed.'} }
finally { $env:STAGE3_SQL_TEST_CONNECTION=$stage3Prior; $env:ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP=$stage3PriorRoot }

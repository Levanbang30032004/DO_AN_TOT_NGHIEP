[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Native','Continue','Browser','MainReadOnly')][string]$Mode,[switch]$Build)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
function Assert-Resources {
 $os=Get-CimInstance Win32_OperatingSystem
 $ram=$os.FreePhysicalMemory/1MB
 Write-Output ('Available RAM: {0:N2} GiB' -f $ram)
 foreach($drive in @('C:','F:')){
  $disk=Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='$drive'"
  Write-Output ('{0} free: {1:N2} GiB' -f $drive,($disk.FreeSpace/1GB))
  if($disk.FreeSpace -lt 22GB){throw 'Requires 20 GiB reserve plus 2 GiB task estimate on C/F.'}
 }
 if($ram -lt 1.2){throw 'Insufficient available RAM for the scoped SQL/Chrome check. Keep .qa/test-results/gv08-20261130/checkpoint.txt and continue after freeing memory.'}
}
Assert-Resources
$project='tests/Gv08.Checks/Gv08.Checks.csproj'
if($Build){
 dotnet restore $project --artifacts-path artifacts --ignore-failed-sources -p:NuGetAudit=false
 if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
 Assert-Resources
 dotnet build $project --no-restore --artifacts-path artifacts -c Debug -m:1 -p:UseSharedCompilation=false -nodeReuse:false
 if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
 Assert-Resources
}
$binary='artifacts/bin/Gv08.Checks/debug/Gv08.Checks.dll'
if(!(Test-Path -LiteralPath $binary)){throw 'Build the scoped runner first with -Build.'}
$oldGc=$env:DOTNET_gcServer
$oldConnection=$env:GV08_SQL_TEST_CONNECTION
try{
 $env:DOTNET_gcServer='0' # Applies only to this test process and its bridge.
 if($Mode -eq 'MainReadOnly'){dotnet $binary --main-read-only}
 else{
  $config=Get-Content -LiteralPath appsettings.Development.json -Raw -Encoding UTF8|ConvertFrom-Json
  $target=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($config.ConnectionStrings.DefaultConnection)
  if($target.InitialCatalog -ne 'DO_AN_TOT_NGHIEP' -or !$target.IntegratedSecurity){throw 'Expected local authorized source configuration.'}
  $target['Initial Catalog']='DO_AN_STAGE1_TEST_STAGE3_20261128'
  $env:GV08_SQL_TEST_CONNECTION=$target.ConnectionString
  if($Mode -eq 'Browser'){node tests/Gv08.Checks/browser-checks.cjs $binary}
  else{dotnet $binary $(if($Mode -eq 'Continue'){'--continue'}else{'--native'})}
 }
 $code=$LASTEXITCODE
}finally{$env:DOTNET_gcServer=$oldGc;$env:GV08_SQL_TEST_CONNECTION=$oldConnection}
exit $code

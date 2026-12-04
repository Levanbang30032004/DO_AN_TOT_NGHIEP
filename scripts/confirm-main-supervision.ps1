[CmdletBinding()]
param([switch]$OwnerAuthorized)
$ErrorActionPreference='Stop'
if(!$OwnerAuthorized){throw 'Owner authorization is required for real supervision assignments.'}
$root=Split-Path $PSScriptRoot -Parent
$ram=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
if($ram -lt 1.2){throw ('RAM guard: '+[math]::Round($ram,2)+' GiB')}
foreach($drive in 'C','F'){if((Get-Volume -DriveLetter $drive).SizeRemaining/1GB -lt 21){throw ('Disk guard: '+$drive)}}
$dll=Join-Path $root 'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll'
if(!(Test-Path -LiteralPath $dll)){throw 'Build Gv03.Checks in the existing artifacts directory first.'}
$log=Join-Path $root '.qa/test-results/cohort-fix-20261203/official-confirm.log'
$oldGc=$env:DOTNET_gcServer
Push-Location $root
try{
 $env:DOTNET_gcServer='0'
 & dotnet $dll --confirm-main-supervision --owner-authorized *> $log
 $code=$LASTEXITCODE
 Get-Content -LiteralPath $log -Tail 15 -Encoding UTF8
 if($code -ne 0){throw ('Official confirmation stopped with code '+$code+'; inspect checkpoint before retrying.')}
}finally{Pop-Location;$env:DOTNET_gcServer=$oldGc}

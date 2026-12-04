param([ValidateSet('Native','MainReadOnly','Browser')][string]$Mode='MainReadOnly')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$ram=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
Write-Output ('RAM_GiB='+[math]::Round($ram,2))
if($ram -lt 1.2){throw 'RAM guard: need at least 1.2 GiB before checks'}
foreach($drive in 'C','F'){if((Get-Volume -DriveLetter $drive).SizeRemaining -lt 21GB){throw '20 GiB reserve plus task allowance required'}}
$runner=Join-Path $root 'artifacts/bin/Gv08.Checks/debug/Gv08.Checks.dll'
if(!(Test-Path -LiteralPath $runner)){throw 'Build the scoped Gv08.Checks project to artifacts first'}
Add-Type -AssemblyName System.Data
$saved=$env:GV08_SQL_TEST_CONNECTION
Push-Location $root
try{
    if($Mode -ne 'MainReadOnly'){
        $config=Get-Content -LiteralPath (Join-Path $root 'appsettings.Development.json') -Raw -Encoding UTF8|ConvertFrom-Json
        $target=[Data.SqlClient.SqlConnectionStringBuilder]::new($config.ConnectionStrings.DefaultConnection)
        $target['Initial Catalog']='DO_AN_STAGE1_TEST_STAGE3_20261128'
        $env:GV08_SQL_TEST_CONNECTION=$target.ConnectionString
    }
    $argument=switch($Mode){'Native'{'--recruitment-native'}'Browser'{'--recruitment-browser'}default{'--recruitment-main-read-only'}}
    & dotnet $runner $argument
    if($LASTEXITCODE -ne 0){throw 'Scoped recruitment checks failed; preserve the checkpoint and inspect the log'}
}finally{$env:GV08_SQL_TEST_CONNECTION=$saved;Pop-Location}

$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB RAM before preflight.'}
foreach($name in @('C','F')){if((New-Object IO.DriveInfo("${name}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires20 GiB reserve plus1 GiB estimate.'}}
$output=Join-Path $repoRoot 'artifacts/publish/fixlab10'
if(-not(Test-Path -LiteralPath (Join-Path $output 'DoAnTotNghiep.dll'))){throw 'Reviewed publish is required.'}
$settings=Get-Content -LiteralPath (Join-Path $repoRoot 'appsettings.Development.json') -Encoding UTF8 -Raw|ConvertFrom-Json
$sql=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.DefaultConnection)
if($sql.InitialCatalog -cne 'DO_AN_TOT_NGHIEP' -or -not $sql.IntegratedSecurity){throw 'Expected reviewed local main Windows connection; no target substituted.'}
$sql.set_ApplicationName('FIXLAB10.ReadOnly.Preflight');$sql.set_Pooling($false)
$settingsBase=Get-Content -LiteralPath (Join-Path $repoRoot 'appsettings.json') -Encoding UTF8 -Raw|ConvertFrom-Json
function ExistingValue([string]$Section,[string]$Name,[string]$Fallback){
 $value=$Fallback
 foreach($cfg in @($settingsBase,$settings)){$s=$cfg.PSObject.Properties[$Section];if($s -and $s.Value.PSObject.Properties[$Name]){$value=[string]$s.Value.PSObject.Properties[$Name].Value}}
 $override=[Environment]::GetEnvironmentVariable($Section+'__'+$Name);if($override){$value=$override}
 return $value
}
function CurrentSetting([string]$Section,[string]$Name,[string]$Fallback){
 $value=ExistingValue $Section $Name $Fallback
 if(-not[IO.Path]::IsPathFullyQualified($value)){throw 'Existing private storage must resolve to an absolute reviewed path.'}
 return $value
}
$start=[Diagnostics.ProcessStartInfo]::new();$start.FileName=(Get-Command dotnet).Source
$start.Arguments='"'+(Join-Path $output 'DoAnTotNghiep.dll')+'" --check-readiness'
$start.WorkingDirectory=$output;$start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
$values=@{
 'ASPNETCORE_ENVIRONMENT'='Production';'DOTNET_ENVIRONMENT'='Production';'DOTNET_gcServer'='0';'DOTNET_GCHeapHardLimit'='0x30000000'
 'ConnectionStrings__DefaultConnection'=$sql.ConnectionString;'Stage3__Enabled'='true';'Logging__LogLevel__Default'='None'
 'Supervision__Workflow__Enabled'='false';'Internship__Preferences__Enabled'='false';'Internship__PreferenceAllocation__Enabled'='false'
 'Notifications__Reminders__Enabled'='false';'Email__Provider'='Disabled'
 'Account__DataProtectionApplicationName'=(ExistingValue 'Account' 'DataProtectionApplicationName' 'DoAnTotNghiep')
 'Account__DataProtectionKeyDirectory'=(CurrentSetting 'Account' 'DataProtectionKeyDirectory' (Join-Path $env:LOCALAPPDATA 'ASP.NET/DataProtection-Keys'))
 'Supervision__DraftDirectory'=(CurrentSetting 'Supervision' 'DraftDirectory' (Join-Path $repoRoot 'App_Data/Supervision'))
 'Internship__FileDirectory'=(CurrentSetting 'Internship' 'FileDirectory' (Join-Path $repoRoot 'App_Data/InternshipFiles'))
 'Thesis__FileDirectory'=(CurrentSetting 'Thesis' 'FileDirectory' (Join-Path $repoRoot 'App_Data/ThesisFiles'))
 'Account__AvatarDirectory'=(CurrentSetting 'Account' 'AvatarDirectory' (Join-Path $repoRoot 'App_Data/Avatars'))
}
foreach($key in $values.Keys){$start.EnvironmentVariables[$key]=$values[$key]}
$process=[Diagnostics.Process]::new();$process.StartInfo=$start
[void]$process.Start();$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
if(-not $process.WaitForExit(55000)){throw 'Read-only preflight exceeded55 seconds; inspect this task PID before rerunning.'}
$json=$stdout.GetAwaiter().GetResult()
if($process.ExitCode -ne 0){throw 'Read-only preflight failed; inspect local configuration without exposing its connection string.'}
$report=$json|ConvertFrom-Json
if(-not $report.ReadOnly -or -not $report.SqlConnected -or -not $report.SchemaVerified -or $report.WorkflowEnabled -or $report.PreferencesEnabled -or $report.PreferenceAllocationEnabled){throw 'Preflight did not confirm expected read-only main state.'}
$evidence=Join-Path $repoRoot '.qa/test-results/fixlab10'
[IO.Directory]::CreateDirectory($evidence)|Out-Null
[IO.File]::WriteAllText((Join-Path $evidence 'main-readiness.json'),$json,[Text.UTF8Encoding]::new($false))
"FIXLAB10 main read-only preflight: SQL/schema passed; key decrypt=$($report.KeysDecryptable); school-plan decrypt=$($report.SchoolPlanDecryptable); workflows remain disabled."

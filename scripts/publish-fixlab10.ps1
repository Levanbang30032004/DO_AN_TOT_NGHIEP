param([switch]$Reuse)
$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
foreach($name in @('C','F')){if((New-Object IO.DriveInfo("${name}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires20 GiB disk reserve plus1 GiB estimate.'}}
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM before publish.'}
$output=Join-Path $repoRoot 'artifacts/publish/fixlab10'
for($ancestor=$output;$ancestor;$ancestor=Split-Path -Parent $ancestor){if((Test-Path -LiteralPath $ancestor) -and ((Get-Item -LiteralPath $ancestor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Publish output contains a reparse point; no files replaced.'}}
$evidence=Join-Path $repoRoot '.qa/test-results/fixlab10'
[IO.Directory]::CreateDirectory($evidence)|Out-Null
$paths=@(& rg --files -g '*.cs' -g '*.cshtml' -g '*.csproj' -g '*.css' -g '*.js' -g 'appsettings.json' -g '!tests/**' -g '!artifacts/**' -g '!bin/**' -g '!obj/**')
$paths+=@('scripts/verify-publish.cjs','scripts/publish-fixlab10.ps1','docs/fixlab10.production.example.json','docs/fixlab10-operations.md')
$source=@($paths|Sort-Object -Unique|ForEach-Object{[pscustomobject]@{File=$_;SHA256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash}})
$receiptPath=Join-Path $evidence 'publish-receipt.json'
if($Reuse){
 if(-not(Test-Path -LiteralPath $receiptPath)){throw 'No reviewed publish receipt to reuse.'}
 $old=Get-Content -LiteralPath $receiptPath -Raw -Encoding UTF8|ConvertFrom-Json
 if($old.Source.Count -ne $source.Count -or @($source|Where-Object{$f=$_; -not @($old.Source|Where-Object{$_.File -eq $f.File -and $_.SHA256 -eq $f.SHA256}).Count}).Count){throw 'Source changed; publish the final version before reusing.'}
 foreach($item in $old.Files){if((Get-FileHash -LiteralPath (Join-Path $output $item.File) -Algorithm SHA256).Hash -ne $item.SHA256){throw 'Publish file differs from receipt.'}}
}else{
 # No recursive delete, no copy of local settings, data or QA credentials.
 if(Test-Path -LiteralPath $output){
  if(-not(Test-Path -LiteralPath $receiptPath)){throw 'Unowned existing publish directory; inspect it before publishing.'}
  $old=Get-Content -LiteralPath $receiptPath -Raw -Encoding UTF8|ConvertFrom-Json
  $owned=@($old.Files.File)
  if(@(Get-ChildItem -LiteralPath $output -File -Recurse|Where-Object{$owned -notcontains [IO.Path]::GetRelativePath($output,$_.FullName)}).Count){throw 'Unrecognized files in existing publish; no files replaced.'}
 }
 $env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
 & dotnet publish DoAnTotNghiep.csproj -c Release --no-restore --artifacts-path artifacts -o $output --self-contained false -m:1 -p:UseSharedCompilation=false -v:minimal
 if($LASTEXITCODE -ne 0){throw 'Publish failed.'}
 Copy-Item -LiteralPath (Join-Path $repoRoot 'docs/fixlab10.production.example.json') -Destination (Join-Path $output 'production.example.json')
 Copy-Item -LiteralPath (Join-Path $repoRoot 'docs/fixlab10-operations.md') -Destination (Join-Path $output 'OPERATIONS.txt')
}
& node scripts/verify-publish.cjs $output
if($LASTEXITCODE -ne 0){throw 'Publish privacy inventory failed.'}
$files=@(Get-ChildItem -LiteralPath $output -File -Recurse|Sort-Object FullName|ForEach-Object{[pscustomobject]@{File=[IO.Path]::GetRelativePath($output,$_.FullName);Bytes=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
$deps=Get-Content -LiteralPath (Join-Path $output 'DoAnTotNghiep.deps.json') -Raw -Encoding UTF8|ConvertFrom-Json
$packages=@($deps.libraries.PSObject.Properties|Where-Object{$_.Value.type -eq 'package'}|ForEach-Object{$_.Name}|Sort-Object)
[pscustomobject]@{Version=1;Stage='FIXLAB-10';Configuration='Release';FrameworkDependent=$true;Target='net10.0';PublishedUtc=[DateTime]::UtcNow.ToString('o');Source=$source;Files=$files;Packages=$packages;MainActivated=$false;Reused=[bool]$Reuse}|ConvertTo-Json -Depth 7|Set-Content -LiteralPath $receiptPath -Encoding UTF8
"FIXLAB10 verified publish: $($files.Count) files; $([math]::Round(($files|Measure-Object Bytes -Sum).Sum/1MB,2)) MiB. No host started; main remains unchanged."

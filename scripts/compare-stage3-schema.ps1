# Read-only comparison using the same complete canonical metadata as the SQL guard.
param([Parameter(Mandatory=$true)][string]$BaselineDatabase,[string]$Database='DO_AN_TOT_NGHIEP')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
$root=Split-Path $PSScriptRoot -Parent
if ($BaselineDatabase -cnotmatch '^DO_AN_STAGE1_TEST_[A-Z0-9_]{1,90}$') { throw 'A separately prepared synthetic baseline is required.' }
$expectedContext=New-DeploymentContext $root $BaselineDatabase
$actualContext=New-DeploymentContext $root $Database
$expected=$null; $actual=$null
try {
    $expected=Open-DeploymentConnection $expectedContext $BaselineDatabase
    $actual=Open-DeploymentConnection $actualContext $Database
    if ((Get-SchemaFingerprint $expected) -cne $script:BaselineFingerprint) { throw 'Reference database is not the approved 30-table baseline.' }
    $sql=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))
    $sql=$sql.Replace("SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',@schema),2);",'SELECT @schema;')
    [xml]$left='<metadata>'+(Invoke-DeploymentScalar $expected $sql)+'</metadata>'
    [xml]$right='<metadata>'+(Invoke-DeploymentScalar $actual $sql)+'</metadata>'
    $leftNodes=@($left.metadata.ChildNodes | ForEach-Object { $_.OuterXml })
    $rightNodes=@($right.metadata.ChildNodes | ForEach-Object { $_.OuterXml })
    $differences=@(Compare-Object $leftNodes $rightNodes -CaseSensitive | ForEach-Object { [ordered]@{Side=$(if($_.SideIndicator -eq '<='){'ExpectedOnly'}else{'ActualOnly'});Metadata=$_.InputObject} })
    [ordered]@{Baseline=(Get-SchemaFingerprint $expected);Actual=(Get-SchemaFingerprint $actual);DifferenceCount=$differences.Count;Differences=$differences} | ConvertTo-Json -Depth 8
} finally { if ($expected) { $expected.Dispose() }; if ($actual) { $actual.Dispose() } }

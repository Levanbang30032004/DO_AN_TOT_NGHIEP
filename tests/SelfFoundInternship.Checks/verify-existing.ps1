param([switch]$WithRolloutRegression)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
$evidence = Join-Path $workspace '.qa/self-found-internship/evidence'
. (Join-Path $repository 'scripts/stage3-deployment-common.ps1')
$db = 'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
$context = New-DeploymentContext $repository $db
$connection = Open-DeploymentConnection $context $db
try {
    $before = Get-Content -LiteralPath (Join-Path $evidence 'before-sql.json') -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    if ((Get-SchemaFingerprint $connection) -cne $before.Schema) { throw 'Trial schema changed after setup.' }
    $diff = @()
    foreach ($row in $before.Tables) {
        $name = 'dbo.' + (Quote-SqlIdentifier $row.Table)
        $params = @{ table = $name }
        $key = $before.Watermarks[$row.Table]
        $columns = Invoke-DeploymentScalar $connection "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(name)),',') WITHIN GROUP(ORDER BY column_id) FROM sys.columns WHERE object_id=OBJECT_ID(@table)" $params
        $order = Invoke-DeploymentScalar $connection "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(COL_NAME(k.object_id,k.column_id))),',') WITHIN GROUP(ORDER BY k.key_ordinal) FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id WHERE i.object_id=OBJECT_ID(@table) AND i.is_primary_key=1 AND k.key_ordinal>0" $params
        if ($key.Max -eq $null) { $predicate = '1=0' }
        else {
            $predicate = (Quote-SqlIdentifier $key.Key) + '<=@bound'
            $params['bound'] = $key.Max
        }
        # Company keys for new organizations use a descending negative sequence.
        # Exclude exactly the one synthetic row inserted by rollout-regression-fixture.sql.
        if ($WithRolloutRegression -and $row.Table -ceq 'Companies') {
            $fixtureCompany = Invoke-DeploymentScalar $connection "SELECT c.CompanyId FROM dbo.Companies c JOIN dbo.Users u ON u.UserId=c.EmployerUserId WHERE u.Email='self-found-employer@example.invalid' AND c.CompanyName=N'[TEST] Đơn vị tuyển dụng có tài khoản'"
            if ($fixtureCompany -isnot [int] -or $fixtureCompany -ge 0) { throw 'Expected the isolated regression company.' }
            $predicate += ' AND CompanyId<>@fixtureCompany'
            $params['fixtureCompany'] = $fixtureCompany
        }
        $query = "SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),(SELECT $columns FROM $name WHERE $predicate ORDER BY $order FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM $name WHERE $predicate"
        $actual = (Invoke-DeploymentTable $connection $query $params).Rows[0]
        if ([long]$actual.Rows -ne [long]$row.Rows -or [string]$actual.Digest -cne [string]$row.Digest) { $diff += $row.Table }
    }
    $result = @{ Database = $db; ExistingTables = @($before.Tables).Count; Differences = $diff; Passed = $diff.Count -eq 0 }
    $result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'preservation.json') -Encoding utf8
    $result | ConvertTo-Json -Compress
    if ($diff.Count -gt 0) { throw 'Previous records differ on the trial copy.' }
} finally { $connection.Dispose() }

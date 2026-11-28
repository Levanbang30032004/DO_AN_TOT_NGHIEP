param(
    [ValidateSet('Initialize','Inspect','InspectBaseline','Inventory','Apply','Check')][string]$Mode='Inspect',
    [Parameter(Mandatory=$true)][ValidatePattern('^DO_AN_STAGE1_TEST_[A-Z0-9_]{1,90}$')][string]$Database,
    [switch]$AllowTestDatabaseWrites
)
$ErrorActionPreference='Stop'
$stage3Root=Split-Path $PSScriptRoot -Parent
$stage3Settings=Get-Content (Join-Path $stage3Root 'appsettings.Development.json') -Raw | ConvertFrom-Json
$stage3Original=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($stage3Settings.ConnectionStrings.DefaultConnection)
function Open-Stage3Connection([string]$Target) {
    if ($Target -ne 'master' -and $Target -ne $Database) { throw 'SQL target refused.' }
    $builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source']=$stage3Original.DataSource
    $builder['Integrated Security']=$true
    $builder['Initial Catalog']=$Target
    $builder['TrustServerCertificate']=$true
    $builder['Connect Timeout']=10
    $connection=[System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    $connection.Open(); return $connection
}
function Invoke-Stage3Sql($Connection,[string]$Sql) {
    $command=$Connection.CreateCommand(); $command.CommandTimeout=90; $command.CommandText=$Sql
    try { return $command.ExecuteScalar() } finally { $command.Dispose() }
}
if ($Mode -in @('Initialize','Apply','Check') -and !$AllowTestDatabaseWrites) { throw 'Explicit test writes opt-in required.' }
if ($Mode -eq 'Initialize') {
    $master=Open-Stage3Connection 'master'
    try {
        $command=$master.CreateCommand(); $command.CommandText='SELECT COUNT(*) FROM sys.databases WHERE name=@name'
        [void]$command.Parameters.AddWithValue('@name',$Database)
        if ([int]$command.ExecuteScalar() -ne 0) { throw 'Database already exists; never replace or reset it.' }
        $command.Dispose()
        [void](Invoke-Stage3Sql $master ('CREATE DATABASE ['+$Database+']'))
    } finally { $master.Dispose() }
}
$stage3Connection=Open-Stage3Connection $Database
try {
    if ((Invoke-Stage3Sql $stage3Connection 'SELECT DB_NAME()') -cne $Database) { throw 'Connected database mismatch.' }
    if ($Mode -eq 'Initialize') {
        $baseline=[IO.File]::ReadAllText((Join-Path $stage3Root 'database/baseline/30-tables-clean-DRAFT.sql'))
        [void](Invoke-Stage3Sql $stage3Connection $baseline.Replace('DECLARE @ApplyReviewedDraft bit = 0;','DECLARE @ApplyReviewedDraft bit = 1;'))
        Write-Output ('Initialized approved empty synthetic test database: '+$Database)
    }
    if ($Mode -eq 'Apply') {
        $draft=[IO.File]::ReadAllText((Join-Path $stage3Root 'database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql'))
        [void](Invoke-Stage3Sql $stage3Connection $draft.Replace('DECLARE @ApplyReviewedDraft bit = 0;','DECLARE @ApplyReviewedDraft bit = 1;'))
        Write-Output ('Applied Stage 3 to test database only: '+$Database)
    }
    if ($Mode -eq 'Check') { & (Join-Path $stage3Root 'tests/Stage3.SqlChecks/native-schema.ps1') -Connection $stage3Connection }
    $metadata=[IO.File]::ReadAllText((Join-Path $stage3Root 'scripts/stage3-schema-fingerprint.sql'))
    if($Mode -eq 'InspectBaseline'){$metadata=$metadata.Replace('DECLARE @Stage3BaselineOnly bit=0;','DECLARE @Stage3BaselineOnly bit=1;')}
    Write-Output ('Schema fingerprint: '+(Invoke-Stage3Sql $stage3Connection $metadata))
    Write-Output ('Tables: '+(Invoke-Stage3Sql $stage3Connection 'SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0'))
    Write-Output ('Triggers: '+(Invoke-Stage3Sql $stage3Connection 'SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1'))
    if($Mode -eq 'Inventory') {
        Write-Output ('State: '+(Invoke-Stage3Sql $stage3Connection "SELECT CONVERT(varchar(20),DATABASEPROPERTYEX(DB_NAME(),'Status'))"))
        Write-Output ('SQL Server version: '+$stage3Connection.ServerVersion)
        foreach($table in @('Users','Students','TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments','AuditLogs')) {
            Write-Output ($table+': '+(Invoke-Stage3Sql $stage3Connection ('SELECT COUNT(*) FROM dbo.['+$table+']')))
        }
    }
} catch [System.Data.SqlClient.SqlException] {
    Write-Output ('Native SQL failure '+$_.Exception.Number+': '+$_.Exception.Message); exit 1
} finally { $stage3Connection.Dispose() }

param([ValidateSet('Preflight','Backup','Rehearse','Apply','Verify')][string]$Mode='Preflight',
    [switch]$AllowMainDeployment,[string]$BackupDirectory,[string]$RehearsalDatabase)
$ErrorActionPreference='Stop'
$deployRoot=Split-Path $PSScriptRoot -Parent
$localSettings=Get-Content (Join-Path $deployRoot 'appsettings.Development.json') -Raw | ConvertFrom-Json
$sourceBuilder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($localSettings.ConnectionStrings.DefaultConnection)
if($sourceBuilder.InitialCatalog -cne 'DO_AN_TOT_NGHIEP' -or !$sourceBuilder.IntegratedSecurity){throw 'Expected local main target and Windows authentication.'}
function Open-DeploymentConnection([string]$Database) {
    if($Database -notin @('master','DO_AN_TOT_NGHIEP') -and $Database -notmatch '^DO_AN_STAGE1_TEST_RESTORE_[A-Z0-9_]+$'){throw 'Unexpected SQL target.'}
    $builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source']=$sourceBuilder.DataSource;$builder['Initial Catalog']=$Database
    $builder['Integrated Security']=$true;$builder['TrustServerCertificate']=$true;$builder['Connect Timeout']=10
    $connection=[System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$connection.Open();return $connection
}
function Scalar($Connection,[string]$Sql,[hashtable]$Parameters=@{},[int]$Timeout=120) {
    $cmd=$Connection.CreateCommand();$cmd.CommandText=$Sql;$cmd.CommandTimeout=$Timeout
    foreach($key in $Parameters.Keys){[void]$cmd.Parameters.AddWithValue('@'+$key,$Parameters[$key])}
    try{return $cmd.ExecuteScalar()}finally{$cmd.Dispose()}
}
function Table($Connection,[string]$Sql) {
    $cmd=$Connection.CreateCommand();$cmd.CommandText=$Sql;$cmd.CommandTimeout=30
    $data=[System.Data.DataTable]::new();$reader=$cmd.ExecuteReader()
    try{$data.Load($reader);return ,$data}finally{$reader.Dispose();$cmd.Dispose()}
}
function Fingerprint($Connection) {return Scalar $Connection ([IO.File]::ReadAllText((Join-Path $deployRoot 'scripts/stage3-schema-fingerprint.sql')))}
if($Mode -ne 'Preflight' -and !$AllowMainDeployment){throw 'Main deployment opt-in required.'}
$main=Open-DeploymentConnection 'DO_AN_TOT_NGHIEP'
$master=Open-DeploymentConnection 'master'
try {
    if((Scalar $main 'SELECT DB_NAME()') -cne 'DO_AN_TOT_NGHIEP'){throw 'Connected database mismatch.'}
    if($Mode -eq 'Preflight') {
        Write-Output ('Main fingerprint: '+(Fingerprint $main))
        Write-Output ('Main tables: '+(Scalar $main 'SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0'))
        Write-Output ('Main triggers: '+(Scalar $main 'SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1'))
        Write-Output ('Main students: '+(Scalar $main 'SELECT COUNT(*) FROM dbo.Students'))
        Write-Output ('Other sessions: '+(Scalar $main 'SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id=DB_ID() AND session_id<>@@SPID'))
        Write-Output ('Default backup directory: '+(Scalar $master "SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))"))
        Write-Output ('Database bytes: '+(Scalar $main 'SELECT SUM(CONVERT(bigint,size))*8192 FROM sys.database_files'))
    }
    elseif($Mode -eq 'Verify') {
        if((Fingerprint $main) -ne '084A525DFB4526183E3801AAA50E1F912E3F3CC14DF391C3267A9E3D91756B7B'){throw 'Deployed metadata mismatch.'}
        Write-Output 'PASS: main metadata exactly matches verified 35-table/10-trigger schema.'
        foreach($name in @('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments')) {
            if((Scalar $main ('SELECT COUNT(*) FROM dbo.['+$name+']')) -ne 0){throw 'New tables must remain empty during initial deployment.'}
        }
        if((Scalar $main 'SELECT COUNT(*) FROM dbo.Students WHERE TrainingProgramVersionId IS NOT NULL') -ne 0){throw 'Unexpected automatic student mapping.'}
        Write-Output 'PASS: no cohort/program/enrollment seed or automatic student mapping.'
    }
    else {throw 'Write phases have not yet been prepared.'}
}finally{$main.Dispose();$master.Dispose()}

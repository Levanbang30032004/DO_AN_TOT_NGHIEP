$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM'}
foreach($name in @('C','F')){if((New-Object IO.DriveInfo("${name}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires20 GiB reserve plus1 GiB estimate'}}
$folder=Join-Path $repoRoot '.qa/test-results/fixlab08'
$fixture=Get-Content -LiteralPath (Join-Path $folder 'fixture.json') -Raw -Encoding UTF8|ConvertFrom-Json
$state=Get-Content -LiteralPath (Join-Path $folder 'chrome-state.json') -Raw -Encoding UTF8|ConvertFrom-Json
if(-not $state.WritesComplete){throw 'Chrome workflow checkpoint is incomplete'}
$config=Get-Content -LiteralPath appsettings.Development.json -Raw -Encoding UTF8|ConvertFrom-Json
$connection=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($config.ConnectionStrings.DefaultConnection)
if($connection.InitialCatalog -ne 'DO_AN_TOT_NGHIEP' -or -not $connection.IntegratedSecurity){throw 'Expected integrated main connection; never print or substitute secrets'}
function Open-ProgressSql([string]$database){$target=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($connection.get_ConnectionString());$target.set_InitialCatalog($database);$sql=[System.Data.SqlClient.SqlConnection]::new($target.get_ConnectionString());$sql.Open();return $sql}
function Read-ProgressScalar($sql,[string]$text){if(-not $text.TrimStart().StartsWith('SELECT',[StringComparison]::OrdinalIgnoreCase)){throw 'Only SELECT is allowed'};$command=$sql.CreateCommand();try{$command.CommandText=$text;$command.CommandTimeout=120;return $command.ExecuteScalar()}finally{$command.Dispose()}}
function Quote-ProgressName([string]$name){return '['+$name.Replace(']',']]')+']'}
function Check-ProgressBaseline($sql,[string]$file){
 $baseline=Get-Content -LiteralPath $file -Raw -Encoding UTF8|ConvertFrom-Json
 foreach($table in $baseline){
  $with=($table.Keys|ForEach-Object {(Quote-ProgressName $_)+" bigint '$."+$_+"'"}) -join ','
  $match=($table.Keys|ForEach-Object {'k.'+(Quote-ProgressName $_)+'=d.'+(Quote-ProgressName $_)}) -join ' AND '
  $columns=($table.Columns.Split(',')|ForEach-Object {'d.'+$_}) -join ','
  $order=($table.Keys|ForEach-Object {'d.'+(Quote-ProgressName $_)}) -join ','
  $command=$sql.CreateCommand();try{$command.CommandText="SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',COALESCE(CONVERT(nvarchar(max),(SELECT $columns FROM dbo.$(Quote-ProgressName $table.Name) d WHERE EXISTS(SELECT 1 FROM OPENJSON(@keys) WITH ($with) k WHERE $match) ORDER BY $order FOR JSON PATH,INCLUDE_NULL_VALUES)),N'[]')),2)";$command.CommandTimeout=120;$null=$command.Parameters.AddWithValue('@keys',$table.KeyJson);if([string]$command.ExecuteScalar() -ne $table.Digest){throw ('Original rows changed: '+$table.Name)}}finally{$command.Dispose()}
 }
 return @($baseline).Count
}
$schemaSql=@'
SELECT (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'sysdiagrams') BusinessTables,
(SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.is_ms_shipped=0 AND t.name<>'sysdiagrams') BusinessColumns,
(SELECT COUNT(*) FROM sys.triggers WHERE is_ms_shipped=0) Triggers,
(SELECT COUNT(*) FROM sys.sequences) Sequences FOR JSON PATH,WITHOUT_ARRAY_WRAPPER
'@
$shared=Open-ProgressSql 'DO_AN_STAGE1_TEST_STAGE3_20261128'
try{
 $sharedOriginal=Check-ProgressBaseline $shared (Join-Path $folder 'existing-before.json')
 $sharedSchema=Read-ProgressScalar $shared $schemaSql|ConvertFrom-Json
 $diary=Read-ProgressScalar $shared "SELECT PlacementId,WeekNumber,IsConfirmedByEnterprise,EnterpriseRevisionRequired,LecturerRevisionRequired,EvidenceFileUrl,(SELECT COUNT(*) FROM AuditLogs WHERE EntityName='InternshipDiary' AND EntityId='$([int]$state.Diary)' AND ActionType='GV05.DiaryBeforeEdit') PreviousVersions FROM InternshipDiaries WHERE DiaryId=$([int]$state.Diary) FOR JSON PATH,WITHOUT_ARRAY_WRAPPER"|ConvertFrom-Json
 if($diary.PlacementId -ne $fixture.Placement -or $diary.WeekNumber -ne 1 -or -not $diary.IsConfirmedByEnterprise -or $diary.EnterpriseRevisionRequired -or $diary.LecturerRevisionRequired -or $diary.PreviousVersions -lt 1 -or -not $diary.EvidenceFileUrl){throw 'Saved diary differs from Chrome result'}
 $reports=Read-ProgressScalar $shared "SELECT (SELECT ReportId,PlacementId,VersionNumber,Status,(SELECT COUNT(*) FROM SubmissionFeedbacks f WHERE f.InternshipReportId=r.ReportId) FeedbackCount FROM InternshipReports r WHERE ReportId IN ($([int]$state.Report1),$([int]$state.Report2)) ORDER BY VersionNumber FOR JSON PATH)"|ConvertFrom-Json
 if(@($reports).Count -ne 2 -or $reports[0].Status -ne 'RevisionRequired' -or $reports[1].Status -ne 'Approved' -or @($reports|Where-Object {$_.PlacementId -ne $fixture.Placement -or $_.FeedbackCount -lt 1}).Count){throw 'Saved report versions differ from Chrome result'}
 $thesis=Read-ProgressScalar $shared "SELECT (SELECT SubmissionId,GroupId,VersionNumber,Status,CASE WHEN SourceCodeUrl IS NULL THEN 0 ELSE 1 END HasSource,(SELECT COUNT(*) FROM SubmissionFeedbacks f WHERE f.ThesisSubmissionId=s.SubmissionId) FeedbackCount FROM ThesisSubmissions s WHERE SubmissionId IN ($([int]$state.Thesis1),$([int]$state.Thesis2),$([int]$state.ThesisFinal)) ORDER BY SubmissionId FOR JSON PATH)"|ConvertFrom-Json
 if(@($thesis).Count -ne 3 -or $thesis[0].Status -ne 'NeedsRevision' -or $thesis[1].Status -ne 'Approved' -or $thesis[2].Status -ne 'Approved' -or $thesis[2].HasSource -ne 1 -or @($thesis|Where-Object {$_.GroupId -ne $fixture.Group -or $_.FeedbackCount -lt 1}).Count){throw 'Saved thesis versions differ from Chrome result'}
 $oldRounds=Read-ProgressScalar $shared "SELECT (SELECT COUNT(*) FROM InternshipPlacements WHERE InternshipRoundId=216) Round216Placements,(SELECT COUNT(*) FROM InternshipPlacements WHERE InternshipRoundId=217) Round217Placements,(SELECT COUNT(*) FROM InternshipApplications a JOIN InternshipPositions p ON p.PositionId=a.PositionId WHERE p.InternshipRoundId=217) Round217Applications,(SELECT COUNT(*) FROM InternshipPositions WHERE InternshipRoundId=217) Round217Positions FOR JSON PATH,WITHOUT_ARRAY_WRAPPER"|ConvertFrom-Json
 if($oldRounds.Round216Placements -ne 8 -or $oldRounds.Round217Placements -ne 6 -or $oldRounds.Round217Applications -ne 28 -or $oldRounds.Round217Positions -ne 26){throw 'Existing06/07 fixture changed'}
}finally{$shared.Dispose()}
$main=Open-ProgressSql 'DO_AN_TOT_NGHIEP'
try{
 $mainOriginal=Check-ProgressBaseline $main (Join-Path $folder 'main-before.json')
 $mainSchema=Read-ProgressScalar $main $schemaSql|ConvertFrom-Json
 $official=Read-ProgressScalar $main "SELECT (SELECT COUNT(*) FROM CourseEnrollments WHERE InternshipRoundId=5 AND RegistrationStatus='Enrolled' AND SupervisorLecturerId IS NOT NULL) Assigned,(SELECT COUNT(*) FROM CourseEnrollments e JOIN Students s ON s.StudentId=e.StudentId WHERE InternshipRoundId=5 AND SupervisorLecturerId IS NULL AND GPA IS NULL) MissingGpaUnassigned,(SELECT Status FROM ThesisRounds WHERE ThesisRoundId=2) Thesis2Status FOR JSON PATH,WITHOUT_ARRAY_WRAPPER"|ConvertFrom-Json
 if($official.Assigned -ne 318 -or $official.MissingGpaUnassigned -ne 3 -or $official.Thesis2Status -ne 'Draft'){throw 'Main official assignment changed'}
}finally{$main.Dispose()}
foreach($schema in @($sharedSchema,$mainSchema)){if($schema.BusinessTables -ne 40 -or $schema.BusinessColumns -ne 369 -or $schema.Triggers -ne 22 -or $schema.Sequences -ne 1){throw 'Schema count mismatch'}}
$files=Get-Content -LiteralPath (Join-Path $folder 'old-files.json') -Raw -Encoding UTF8|ConvertFrom-Json
foreach($file in $files.PSObject.Properties){if((Get-FileHash -LiteralPath $file.Name -Algorithm SHA256).Hash -ne $file.Value){throw 'Existing private report/event/key/binding changed'}}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$exports=@();foreach($pair in @(@('excel-all.xlsx',27),@('excel-student.xlsx',1),@('excel-combined.xlsx',1),@('excel-none.xlsx',0))){
 $archive=[IO.Compression.ZipFile]::OpenRead((Join-Path $folder $pair[0]));try{
  $reader=[IO.StreamReader]::new($archive.GetEntry('xl/worksheets/sheet1.xml').Open());try{$worksheet=[xml]$reader.ReadToEnd()}finally{$reader.Dispose()}
  $rows=@($worksheet.worksheet.sheetData.row).Count-1
  if($rows -ne $pair[1]){throw ('Actual worksheet row mismatch: '+$pair[0])}
  $reader=[IO.StreamReader]::new($archive.GetEntry('xl/workbook.xml').Open());try{$workbook=[xml]$reader.ReadToEnd()}finally{$reader.Dispose()}
  if(@($workbook.workbook.sheets.sheet|Where-Object name -eq 'PhamVi').Count -ne 1){throw 'Excel scope sheet missing'}
  $exports+=[pscustomobject]@{File=$pair[0];ActualDataRows=$rows;ScopeSheet=$true}
 }finally{$archive.Dispose()}
}
if((Get-FileHash (Join-Path $folder 'diary-evidence.pdf')).Hash -ne (Get-FileHash '.qa/test-results/fixlab07/cv-sample.pdf').Hash){throw 'Downloaded evidence differs from uploaded PDF'}
if((Get-FileHash (Join-Path $folder 'thesis-source.zip')).Hash -ne (Get-FileHash (Join-Path $folder 'source.zip')).Hash){throw 'Downloaded source differs from uploaded ZIP'}
[pscustomobject]@{CheckedUtc=[DateTime]::UtcNow.ToString('o');ReadOnly=$true;MainWrites=0;Main=$mainSchema;OfficialMain=$official;Shared=$sharedSchema;MainOriginalTableHashes=$mainOriginal;SharedOriginalTableHashes=$sharedOriginal;OldFileHashes=@($files.PSObject.Properties).Count;OldFilesPreserved=$true;OldRounds=$oldRounds;Diary=$diary;Reports=$reports;Thesis=$thesis;Excel=$exports;ActualDownloadedFilesMatch=$true}|ConvertTo-Json -Depth 8|Set-Content (Join-Path $folder 'sql-browser-verified.json') -Encoding UTF8
Get-Content (Join-Path $folder 'sql-browser-verified.json') -Encoding UTF8

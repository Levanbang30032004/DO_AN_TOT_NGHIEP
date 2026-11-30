const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '..');
let checks = 0;
function check(ok, description) { checks++; if (!ok) throw new Error(description); }
function walk(directory) {
    return fs.readdirSync(directory, { withFileTypes: true }).flatMap(e => {
        if (['bin','obj','node_modules','artifacts','.git','.qa','App_Data'].includes(e.name)) return [];
        const p = path.join(directory,e.name); return e.isDirectory() ? walk(p) : [p];
    });
}
const config = JSON.parse(fs.readFileSync(path.join(root,'appsettings.json'),'utf8').replace(/^\uFEFF/,''));
check(config.ConnectionStrings.DefaultConnection === '', 'Shared configuration must not contain a local connection');
const sql = fs.readFileSync(path.join(root,'database/baseline/30-tables-clean-DRAFT.sql'),'utf8');
check((sql.match(/^CREATE TABLE /gm)||[]).length === 30, 'Baseline must contain exactly 30 current tables');
const approvedDeployments = new Set(['20261128_Stage3_APPROVED.sql','20261129_GV03.sql','20261129_GV04.sql','20261129_GV05.sql','20261130_GV06.sql','20261130_GV07.sql']);
for (const file of walk(path.join(root,'database')).filter(p=>p.endsWith('.sql'))) {
    if(path.dirname(file)===path.join(root,'database','deployment')) {
        check(approvedDeployments.has(path.basename(file)), 'Unexpected executable deployment SQL');
        continue;
    }
    const text = fs.readFileSync(file,'utf8');
    check(/DECLARE @ApplyReviewedDraft bit = 0;/.test(text), 'SQL draft must default to no execution');
    check(text.indexOf('RETURN;') < text.indexOf('CREATE TABLE'), 'SQL no-execution guard must precede DDL');
    check(text.includes("DB_NAME() = N'DO_AN_TOT_NGHIEP'") && text.includes('STAGE1[_]TEST'), 'SQL draft must refuse the main database');
    check(!/^\s*(GO\b|USE\b|INSERT\b|UPDATE\b|DELETE\b|DROP\b|CREATE DATABASE\b)/im.test(text), 'No database selection, data writes or batch bypass in SQL drafts');
}
// Structural cross-check only: this does not parse/execute T-SQL or prove native locking.
const stage3 = fs.readFileSync(path.join(root,'database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql'),'utf8');
const definitions = new Map([...sql.matchAll(/^CREATE TABLE (?:dbo\.)?(\w+) \(([\s\S]*?)^\);/gm),
    ...stage3.matchAll(/^CREATE TABLE (?:dbo\.)?(\w+) \(([\s\S]*?)^\);/gm)].map(m=>[m[1],m[2]]));
check(definitions.size===35, 'Stage 3 must extend the 30-table baseline by exactly five distinct entities');
const newTables=[...stage3.matchAll(/^CREATE TABLE dbo\.(\w+)/gm)].map(m=>m[1]);
check(JSON.stringify(newTables)===JSON.stringify(['TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments']), 'Unexpected Stage 3 table');
const addedColumns=[...stage3.matchAll(/^(?:EXEC\(N')?ALTER TABLE dbo\.(\w+) ADD (?!CONSTRAINT\b)(\w+) ([^;]+);/gm)];
check(addedColumns.length===1&&addedColumns[0][1]==='Students'&&addedColumns[0][2]==='TrainingProgramVersionId'&&addedColumns[0][3]==='int NULL', 'Only the reviewed nullable Student mapping may extend an existing entity');
for(const match of stage3.matchAll(/REFERENCES dbo\.(\w+)\(([^)]+)\)/g)){
    const body=definitions.get(match[1]);check(!!body, 'Stage 3 FK target table is absent from baseline/proposal');
    const columns=match[2].split(',').map(c=>c.trim());
    for(const column of columns)check(new RegExp('^\\s*'+column+'\\s+','m').test(body), 'Stage 3 FK target column is absent');
    const keys=[...body.matchAll(/(?:UNIQUE|PRIMARY KEY)\s*\(([^)]+)\)/g)].map(m=>m[1].replace(/\s/g,''));
    const inline=columns.length===1&&new RegExp('^\\s*'+columns[0]+'\\s+[^\\r\\n]*PRIMARY KEY','m').test(body);
    check(inline||keys.includes(columns.join(',')), 'Stage 3 FK target columns lack a declared matching candidate key');
}
check(!/\b(?:Gpa|AccumulatedCredits|PasswordHash)\b/i.test(stage3.replace(/--[^\r\n]*/g,'')), 'Stage 3 DDL must not change or filter academic/account values');
check(stage3.includes('BEGIN TRANSACTION;')&&stage3.includes('ROLLBACK TRANSACTION;')&&stage3.includes('XACT_ABORT ON'), 'Stage 3 DDL requires atomic error handling');
const metadataSql=fs.readFileSync(path.join(root,'scripts/stage3-schema-fingerprint.sql'),'utf8').trim();
check(fs.readFileSync(path.join(root,'Data/Stage3SchemaVerifier.cs'),'utf8').includes(metadataSql),'Runtime and standalone metadata verification must use the same canonical query');
const deployment=fs.readFileSync(path.join(root,'database/deployment/20261128_Stage3_APPROVED.sql'),'utf8');
check(deployment.includes('DECLARE @AllowMainDeployment bit = 0;'),'Main deployment requires its separate disabled opt-in');
check(deployment.slice(deployment.indexOf('BEGIN TRY'),deployment.indexOf('    COMMIT TRANSACTION;'))===stage3.slice(stage3.indexOf('BEGIN TRY'),stage3.indexOf('    COMMIT TRANSACTION;')),'Deployment DDL must exactly match the native-tested proposal body');
const gv03=fs.readFileSync(path.join(root,'database/deployment/20261129_GV03.sql'),'utf8');
check(gv03.includes('SET XACT_ABORT ON;')&&gv03.includes('IF @@TRANCOUNT=0 THROW')&&gv03.includes("IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')"),'GV03 SQL requires the guarded transaction and exact authorized databases');
check((gv03.match(/^CREATE TABLE /gm)||[]).length===1&&gv03.includes('CREATE TABLE dbo.RoundLecturerQuotas'),'GV03 adds exactly one reviewed table');
check((gv03.match(/^CREATE TRIGGER dbo.TR_GV03_/gm)||[]).length===5&&!/ALTER TRIGGER|DISABLE TRIGGER|CREATE DATABASE|DROP DATABASE/i.test(gv03),'GV03 preserves original triggers and database resources');
const gv04=fs.readFileSync(path.join(root,'database/deployment/20261129_GV04.sql'),'utf8');
check(gv04.includes('SET XACT_ABORT ON;')&&gv04.includes('IF @@TRANCOUNT=0 THROW')&&gv04.includes("IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')"),'GV04 SQL requires an external transaction and exact authorized databases');
check(!/^CREATE TABLE /m.test(gv04)&&(gv04.match(/^CREATE TRIGGER dbo.TR_GV04_/gm)||[]).length===2&&!/ALTER TRIGGER|DISABLE TRIGGER|CREATE DATABASE|DROP DATABASE/i.test(gv04),'GV04 adds no table and preserves all earlier triggers');
const projects = [path.join(root,'DoAnTotNghiep.csproj'), ...walk(path.join(root,'tests')).filter(p=>p.endsWith('.csproj'))];
check(projects.length === 26, 'Expected web, 17 isolated console suites and eight opt-in SQL runners including GV08');
for (const file of projects) {
    const text = fs.readFileSync(file,'utf8');
    for (const m of text.matchAll(/<(ProjectReference|Compile) Include="([^"]+)"/g)) {
        if (m[2].includes('*')) {
            check(fs.existsSync(path.resolve(path.dirname(file),path.dirname(m[2]))), 'Linked source directory is missing');
        } else check(fs.existsSync(path.resolve(path.dirname(file),m[2])), 'Project/source reference is missing');
    }
}
for (const file of [...walk(path.join(root,'docs')).filter(p=>p.endsWith('.md')),path.join(root,'PROJECT_MAP.md'),path.join(root,'README.md'),path.join(root,'AGENTS.md'),path.join(root,'database/README.md')]) {
    for (const m of fs.readFileSync(file,'utf8').matchAll(/\[[^\]]+\]\(([^)]+)\)/g)) {
        if (/^(https?:|#)/.test(m[1])) continue;
        const target = path.resolve(path.dirname(file),m[1].split('#')[0]);
        check(target.startsWith(root+path.sep) && fs.existsSync(target), 'Current handoff documentation must have an existing target inside the repository: '+path.relative(root,file)+' -> '+m[1]);
    }
}
const moves = fs.readFileSync(path.join(root,'docs/source-moves.csv'),'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/).slice(1).map(line=>line.split(','));
check(new Set(moves.map(row=>row[1])).size === moves.length, 'Every source move must have a unique destination');
for (const [before, after] of moves) {
    check(!fs.existsSync(path.join(root,before)), 'Moved source must not remain as a duplicate: '+before);
    check(fs.existsSync(path.join(root,after)), 'Moved source destination is missing: '+after);
}
const source = ['Features','Views','Areas'].flatMap(name=>walk(path.join(root,name)));
for (const file of source.filter(p=>p.endsWith('.cshtml') || p.endsWith('.cs'))) {
    const text = fs.readFileSync(file,'utf8');
    for (const match of text.matchAll(/["']~?\/(Features|Views|Areas)\/([^"'<>\r\n]+\.cshtml)["']/g)) {
        if(match[2].includes('@')) continue;
        check(fs.existsSync(path.join(root,match[1],match[2])), 'Absolute Razor view/partial/layout path is missing: '+path.relative(root,file));
    }
    for (const match of text.matchAll(/(?:src|href)="~?\/(css|js|lib|template|admin-template)\/([^"?@]+)(?:\?[^"]*)?"/g))
        check(fs.existsSync(path.join(root,'wwwroot',match[1],match[2])), 'Static asset reference is missing: '+path.relative(root,file));
}
for (const file of walk(path.join(root,'scripts')).filter(p=>p.endsWith('.cjs'))) {
    // Parsing the script must not launch hosts or tests.
    new (require('node:vm').Script)(fs.readFileSync(file,'utf8'),{filename:file}); checks++;
}
process.stdout.write('Handoff static checks: '+checks+' passed. SQL drafts were inspected as text and never executed.\n');

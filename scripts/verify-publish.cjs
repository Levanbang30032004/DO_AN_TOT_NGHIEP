const fs=require('node:fs');
const path=require('node:path');
const root=path.resolve(process.argv[2]||'');
if(!process.argv[2] || !fs.existsSync(path.join(root,'DoAnTotNghiep.dll')))throw new Error('Supply the reviewed web publish directory. No application is started.');
function walk(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>{const p=path.join(dir,e.name);if(e.isSymbolicLink())throw new Error('Reparse/symbolic links are not allowed in a publish package.');return e.isDirectory()?walk(p):[p];});}
let checked=0;
const forbiddenFolders=new Set(['tests','docs','database','scripts','node_modules','app_data','.qa','.git','.agents','artifacts']);
const forbiddenExtensions=new Set(['.bak','.mdf','.ldf','.pfx','.xlsx','.csv','.evt','.pdf','.zip','.sqlite','.db']);
const files=walk(root);
for(const file of files){
    const relative=path.relative(root,file);const name=path.basename(file).toLowerCase();
    if(relative.split(path.sep).some(p=>forbiddenFolders.has(p.toLowerCase())) || forbiddenExtensions.has(path.extname(file).toLowerCase()) ||
        ['appsettings.development.json','appsettings.production.json','package.json','package-lock.json','secrets.json','mvctestingappmanifest.json','logins.json','fixture.json','credentials.protected','school-plan.dat','deployment.dat','environment.dat'].includes(name) ||
        /^key-[0-9a-f-]+\.xml$/i.test(name) ||
        name.startsWith('.env') || /(?:checks|microsoft\.aspnetcore\.(?:mvc\.testing|testhost))\.dll$/i.test(name))
        throw new Error('Forbidden private/test/source artifact in publish: '+relative);
    if(/^(?:appsettings.*|production\.example)\.json$/i.test(name)){
        const config=JSON.parse(fs.readFileSync(file,'utf8').replace(/^\uFEFF/,''));
        function inspect(value,key=''){
            if(value && typeof value==='object')for(const [k,v] of Object.entries(value))inspect(v,key+':'+k);
            else if(value && /(?:connectionstrings:|password|secret|token|username)/i.test(key))throw new Error('Nonempty sensitive setting in publish configuration; value withheld.');
        }inspect(config);checked++;
    }
}
if(!files.some(f=>path.relative(root,f)==='web.config'))throw new Error('Expected web.config is missing');
process.stdout.write(`Publish inventory: ${files.length} files, ${checked} shared configuration file(s); no forbidden test/private folders, local config, data exports or nonempty sensitive configuration. Application not started.\n`);

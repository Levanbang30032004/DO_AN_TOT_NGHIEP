const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const root = path.resolve(__dirname, '..');
const output = path.resolve(process.env.CHECK_ARTIFACTS || path.join(root, 'artifacts'));
const config = (process.env.CHECK_CONFIGURATION || 'Debug').toLowerCase();
const suites = ['Completion.Checks','Usability.Checks','FinalResults.Checks','Stage1.Checks','Stage2.Checks','ThesisRounds.Checks','ThesisTopics.Checks','ThesisGroups.Checks','ThesisWorkflow.Checks','Grading.Checks','Reporting.Checks','Notifications.Checks','Stage4.Checks','HomePortal.Checks','Profile.Checks','EmployerAccess.Checks','StudentProvisioning.UnitChecks'];
const selected = process.argv.slice(2);
if (selected.some(n => !suites.includes(n))) throw new Error('Only approved isolated console checks can be run; SQL runners are excluded.');
const queue = selected.length ? [...selected] : [...suites];
fs.mkdirSync(path.join(output,'results'),{recursive:true});
let passed=0, failed=0, skipped=0;
async function worker() {
    while(queue.length) {
        const name=queue.shift();
        const dll=path.join(output,'bin',name,config,name+'.dll');
        if(!fs.existsSync(dll)){failed++;process.stderr.write('MISSING BUILD: '+name+'\n');continue;}
        const result=await new Promise(resolve=>{
            // WebApplicationFactory resolves its root before ConfigureWebHost.
            // Explicitly supply it when artifacts live outside the source tree.
            let text='';const child=spawn('dotnet',[dll],{cwd:root,env:{...process.env,ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP:root},windowsHide:true,stdio:['ignore','pipe','pipe']});
            child.stdout.on('data',d=>text+=d);child.stderr.on('data',d=>text+=d);
            child.once('error',e=>resolve({code:1,text:e.message}));child.once('exit',code=>resolve({code,text}));
        });
        fs.writeFileSync(path.join(output,'results',name+'.'+config+'.console.log'),result.text);
        const summaries=[...result.text.matchAll(/Passed: (\d+), Failed: (\d+), Skipped: (\d+)/g)];
        const summary=summaries.at(-1);
        if(result.code!==0 || (summary && Number(summary[2])>0)) {
            failed++;process.stderr.write(name+' FAILED (exit '+result.code+')\n'+result.text.slice(-5000)+'\n');
        } else if(summary) {
            passed+=Number(summary[1]);failed+=Number(summary[2]);skipped+=Number(summary[3]);
            process.stdout.write(name+': '+summary[0]+'; exit 0\n');
        } else if(name==='StudentProvisioning.UnitChecks') {
            const count=(result.text.match(/^PASS:/gm)||[]).length;
            if(!count){failed++;continue;}passed+=count;process.stdout.write(name+': '+count+' observed PASS lines; exit 0\n');
        } else {failed++;process.stderr.write(name+': no completed test summary\n');}
    }
}
Promise.all(Array.from({length:3},worker)).then(()=>{process.stdout.write(`TOTAL assertions: Passed: ${passed}, Failed: ${failed}, Skipped: ${skipped}\n`);if(failed)process.exitCode=1;});

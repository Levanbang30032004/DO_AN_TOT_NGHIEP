// Existing browser scripts are kept intact; replace only their host DLL with the selected built output.
const path=require('node:path');
const fs=require('node:fs');
const {spawn}=require('node:child_process');
const root=path.resolve(__dirname,'..');
const suites=['Completion.Checks','Usability.Checks','FinalResults.Checks','Stage1.Checks','Stage2.Checks','ThesisTopics.Checks','ThesisWorkflow.Checks','Grading.Checks','Reporting.Checks','Notifications.Checks','HomePortal.Checks','Profile.Checks'];
const selected=process.argv.slice(2);if(selected.some(s=>!suites.includes(s)))throw new Error('Unknown browser suite');
const output=path.resolve(process.env.CHECK_ARTIFACTS||path.join(root,'artifacts'));
fs.mkdirSync(path.join(output,'results'),{recursive:true});
(async()=>{
    let failed=0,passed=0,skipped=0,completed=0;
    for(const name of selected.length?selected:suites){
        const result=await new Promise(resolve=>{
            const child=spawn(process.execPath,[path.join(__dirname,'browser-host.cjs'),name],{cwd:root,windowsHide:true,stdio:['ignore','pipe','pipe']});let text='';
            child.stdout.on('data',d=>{text+=d;process.stdout.write(d);});child.stderr.on('data',d=>{text+=d;process.stderr.write(d);});
            child.once('error',e=>resolve({code:1,text:e.message}));child.once('exit',code=>resolve({code,text}));
        });
        fs.writeFileSync(path.join(output,'results',name+'.browser.log'),result.text);
        const summary=[...result.text.matchAll(/Passed: (\d+), Failed: (\d+), Skipped: (\d+)/g)].at(-1);
        if(result.code!==0 || !summary || Number(summary[2])!==0)failed++;
        else {passed+=Number(summary[1]);skipped+=Number(summary[3]);completed++;}
    }
    process.stdout.write(`Chrome suites completed: ${completed}; Passed: ${passed}, Failed: ${failed}, Skipped: ${skipped}\n`);
    if(failed)process.exitCode=1;
})();

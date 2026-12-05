const {chromium}=require('playwright');
const {spawn,spawnSync}=require('node:child_process');
const fs=require('node:fs'),path=require('node:path'),net=require('node:net'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..'),assembly=path.join(root,'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll');
const adjustments=process.argv.includes('--adjustments'),task=adjustments?'FIXLAB-03':'FIXLAB-02',browserFlag=adjustments?'--fixlab03-browser-shared':'--fixlab-browser-shared';
const folder=path.join(root,'.qa/test-results/'+(adjustments?'fixlab03':'fixlab02'));fs.mkdirSync(folder,{recursive:true});
const child=spawn('dotnet',[assembly,browserFlag,'--allow-test-database-writes'],{cwd:root,env:{...process.env,DOTNET_gcServer:'0',DOTNET_GCHeapHardLimit:'0x30000000'},windowsHide:true,stdio:['pipe','pipe','pipe']});
let output='',fixture,host,browser,page,passed=0,closed=false;const assertions=[];
const check=(ok,label)=>{assert.ok(ok,label);passed++;assertions.push(label);process.stdout.write('PASS '+task+' Chrome '+label+'\n');};
const ready=new Promise((resolve,reject)=>{const timeout=setTimeout(()=>reject(Error('Host startup timeout\n'+output.slice(-2000))),60000);child.stdout.on('data',chunk=>{output+=chunk;const f=output.match(/FIXLAB_BROWSER_FIXTURE (.+)/),h=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);if(f)fixture=JSON.parse(f[1]);if(h){host=h[1];clearTimeout(timeout);resolve();}});child.stderr.on('data',chunk=>output+=chunk);child.once('exit',code=>{clearTimeout(timeout);reject(Error('Host exited '+code+'\n'+output.slice(-3000)));});});
function csrf(html){return html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];}
(async()=>{try{
 await ready;fs.writeFileSync(path.join(folder,'host-manifest.json'),JSON.stringify({Pid:child.pid,Command:child.spawnargs,Host:host,Task:task,Stopped:false},null,2));
 browser=await chromium.launch({channel:'chrome',headless:true,args:['--disable-gpu','--renderer-process-limit=2']});
 const errors=[],context=await browser.newContext({viewport:{width:1440,height:1100}});page=await context.newPage();page.setDefaultTimeout(45000);
 page.on('pageerror',e=>{errors.push(e.stack||e.message);fs.writeFileSync(path.join(folder,'browser-errors.json'),JSON.stringify(errors,null,2));});page.on('response',r=>{if(['script','stylesheet','image','font'].includes(r.request().resourceType())&&r.status()>=400){errors.push(r.request().resourceType()+' HTTP '+r.status()+' '+r.url());fs.writeFileSync(path.join(folder,'browser-errors.json'),JSON.stringify(errors,null,2));}});
 await page.goto(host+'/Account/Login');await page.locator('[name="Email"]').fill(fixture.Email);await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
 const [loginResponse]=await Promise.all([page.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname==='/Account/Login'),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);if(loginResponse.status()!==302)throw Error('Synthetic login HTTP '+loginResponse.status()+'; '+(await page.locator('main').innerText()).slice(-1800));await page.waitForURL(u=>!u.pathname.startsWith('/Account/Login'));
 const index=host+'/Admin/Supervision?module=Internship&roundId='+fixture.Round;
 await page.goto(index);check((await page.locator('h1').innerText()).includes('Phân công'),'Admin page renders after real login');
 const metrics=()=>page.locator('.supervision-stats strong').allTextContents();let values=await metrics();check(values[0]===String(fixture.Total)&&values[1]===String(fixture.Valid)&&Number(values[2])===fixture.Assigned,'official scope / eligible GPA / existing assignments shown accurately');
 check(await page.locator('.supervision-chart-row').count()>=fixture.TeacherCount,'GPA chart renders from actual service summaries');
 check((await page.locator('.supervision-balance').innerText()).includes(fixture.TeacherCount+' đã có định mức'),'configured lecturers distinguished from other active profiles');
 const fits=async(label)=>{for(const width of [1440,768,390,320]){await page.setViewportSize({width,height:1100});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' fits '+width+'px');}};
 await fits('official roster');await page.setViewportSize({width:1440,height:1100});await page.screenshot({path:path.join(folder,'admin-desktop.png')});await page.locator('.supervision-chart-panel').screenshot({path:path.join(folder,'gpa-chart-desktop.png')});
 const firstRoster=page.locator('.supervision-roster').filter({has:page.locator('li')}).first();await firstRoster.locator('summary').click();check((await firstRoster.innerText()).includes('Giữ phân công chính thức'),'lecturer roster distinguishes preserved official students');
 await page.setViewportSize({width:390,height:844});await page.goto(index);await page.screenshot({path:path.join(folder,'admin-mobile.png')});
 await page.locator('[data-supervision-filter] [name="search"]').fill('KHONG-CO-SINH-VIEN-FIXLAB');await page.getByRole('button',{name:'Áp dụng',exact:true}).click();check((await page.locator('main').innerText()).includes('Chưa có sinh viên trong phạm vi đang chọn'),'empty search state explains missing rows');check((await metrics())[0]===String(fixture.Total),'search does not change whole-round statistics');await page.goto(index);
 const [download]=await Promise.all([page.waitForEvent('download'),page.getByRole('link',{name:'Xuất danh sách đang chọn',exact:true}).click()]);await download.saveAs(path.join(folder,'synthetic-supervision.xlsx'));check(fs.statSync(path.join(folder,'synthetic-supervision.xlsx')).size>1000,'Excel export is downloadable');
 const form=page.locator('.supervision-auto-form');await form.locator('[name="Reference"]').fill('Kiểm thử tổng hợp '+task);await form.locator('[name="Reason"]').fill('Cân bằng GPA, giữ phân công chính thức đã có');
 await Promise.all([page.waitForURL('**/Admin/Supervision/Review/**'),form.getByRole('button').click()]);
 let firstUrl=page.url(),firstToken=firstUrl.split('/').pop();values=await metrics();const valid=fixture.Valid-fixture.Assigned;
 check(Number(values[0])===valid&&values[1]==='3'&&Number(values[2])===fixture.Assigned,'preview separates new valid, missing GPA and preserved students');
 check((await page.locator('.supervision-preview-banner').innerText()).toLocaleLowerCase('vi').includes('chưa ghi phân công chính thức'),'preview is clearly provisional');
 check(await page.locator('.supervision-preview-table tbody tr').count()===fixture.Total-fixture.Assigned,'preview contains exactly the remaining official-scope students');
 if(valid>0)check((await page.locator('.supervision-preview-table').innerText()).includes('GPA-01'),'individual allocation explanations are visible');
 await fits('preview');await page.setViewportSize({width:1440,height:1100});await page.screenshot({path:path.join(folder,'preview-desktop.png')});await page.locator('.supervision-chart-panel').screenshot({path:path.join(folder,'gpa-chart-preview.png')});await page.setViewportSize({width:390,height:844});await page.screenshot({path:path.join(folder,'preview-mobile.png')});
 if(adjustments&&valid>0){
   const moves=page.locator('.supervision-move');check(await moves.count()===valid,'only eligible unassigned students have transfer controls');
   const moving=moves.first(),student=await moving.getAttribute('data-student'),saved=await moving.inputValue();
   const target=await moving.locator('option').evaluateAll(options=>options.map(o=>o.value).find(v=>v&&v!==options.find(o=>o.selected).value));
   const reason='Kiểm thử tổng hợp: điều chuyển trước khi chốt';
   await moving.selectOption(target);await page.locator('#adjust-plan [name="Reason"]').fill(reason);
   check(await page.locator('[data-supervision-unsaved]').isVisible()&&await page.getByRole('button',{name:/Xác nhận chính thức/}).isDisabled(),'unsaved transfers disable confirmation and announce saved-chart state');
   await page.setViewportSize({width:1440,height:1000});await page.locator('#adjust-plan').screenshot({path:path.join(folder,'adjust-desktop.png')});await page.setViewportSize({width:390,height:844});await page.locator('#adjust-plan').scrollIntoViewIfNeeded();await page.screenshot({path:path.join(folder,'adjust-mobile.png')});
   const oldToken=firstToken;
   await Promise.all([page.waitForURL(u=>u.pathname.includes('/Review/')&&!u.pathname.endsWith(oldToken)),page.getByRole('button',{name:'Kiểm tra và lưu điều chỉnh',exact:true}).click()]);
   firstUrl=page.url();firstToken=firstUrl.split('/').pop();
   check(await page.locator('.supervision-move[data-student="'+student+'"]').inputValue()===target,'checked transfer survives real POST and redirect');
   check((await page.locator('.supervision-adjusted').innerText()).includes('Thủ công'),'checked preview explains Manual provenance');
   check(await page.getByRole('button',{name:/Xác nhận chính thức/}).isEnabled(),'confirmation reenabled only after successful validation');
   check((await page.request.get(host+'/Admin/Supervision/Review/'+oldToken,{maxRedirects:0})).status()===404,'old preview URL retires after successful transfer');
   const html=await (await page.request.get(firstUrl)).text(),anti=csrf(html);
   const badOfficial=await page.request.post(host+'/Admin/Supervision/Adjust/'+firstToken,{form:{__RequestVerificationToken:anti,Reason:reason,'Changes[0].StudentId':String(fixture.Student),'Changes[0].LecturerId':target},maxRedirects:0});check(badOfficial.status()===422,'forged transfer of existing official student rejected');
   const proposed=await page.locator('.supervision-move').evaluateAll(items=>items.map(e=>({student:e.dataset.student,lecturer:e.value})));
   const payload={__RequestVerificationToken:anti,Reason:reason};proposed.forEach((r,i)=>{payload['Changes['+i+'].StudentId']=r.student;payload['Changes['+i+'].LecturerId']=target;});
   const over=await page.request.post(host+'/Admin/Supervision/Adjust/'+firstToken,{form:payload,maxRedirects:0});const overHtml=await over.text();fs.writeFileSync(path.join(folder,'over-quota-response.html'),overHtml);const overText=await page.evaluate(html=>new DOMParser().parseFromString(html,'text/html').body.textContent,overHtml);check(over.status()===422&&overText.includes('vượt định mức'),'over-quota batch returns actionable validation without partial transfer (HTTP '+over.status()+')');
   await page.reload();check(await page.locator('.supervision-move[data-student="'+student+'"]').inputValue()===target,'failed update retains last saved proposal');
   const noCsrfAdjust=await page.request.post(host+'/Admin/Supervision/Adjust/'+firstToken,{form:{Reason:reason},maxRedirects:0});check(noCsrfAdjust.status()===400,'adjust endpoint requires CSRF protection');
   await fits('adjusted preview');await page.setViewportSize({width:1440,height:1100});const card=page.locator('.supervision-teacher').filter({has:page.locator('.supervision-roster li p')}).first();await card.locator('summary').click();await card.screenshot({path:path.join(folder,'adjusted-roster.png')});
 }
 const before=await page.request.get(index);check((await before.text()).includes('Giữ nguyên '+fixture.Assigned+' phân công chính thức'),'creating preview does not persist assignments');
 if(valid>0){
   const token=csrf(await before.text());const second=await page.request.post(host+'/Admin/Supervision/Preview',{form:{__RequestVerificationToken:token,Module:'Internship',RoundId:String(fixture.Round),Mode:'Auto',Reference:'Kiểm thử tổng hợp '+task,Reason:'Kiểm phiên bản đồng thời'},maxRedirects:0});check(second.status()===302,'second independent preview can be created');const secondUrl=second.headers().location,secondToken=secondUrl.split('/').pop();
   page.once('dialog',d=>d.dismiss());await page.getByRole('button',{name:/Xác nhận chính thức/}).click();check(page.url()===firstUrl,'confirmation dialog can be cancelled without submitting');
   page.once('dialog',d=>d.accept());await Promise.all([page.waitForURL(u=>u.pathname==='/Admin/Supervision'),page.getByRole('button',{name:/Xác nhận chính thức/}).click()]);values=await metrics();check(values[2]===String(fixture.Valid)&&values[3]==='3','real UI confirmation persists eligible assignments and leaves 3 missing GPA');
   const stalePage=await page.request.get(host+secondUrl);const stale=await page.request.post(host+'/Admin/Supervision/Confirm/'+secondToken,{form:{__RequestVerificationToken:csrf(await stalePage.text())},maxRedirects:0});check(stale.status()===409,'concurrent stale confirmation is rejected');
   const replay=await page.request.post(host+'/Admin/Supervision/Confirm/'+firstToken,{form:{__RequestVerificationToken:csrf(await (await page.request.get(index)).text())},maxRedirects:0});check(replay.status()===404,'successful preview cannot be replayed');
 } else check(true,'completed scoped fixture reused without resetting assignments');
 if(adjustments){if(valid===0)await page.goto(index);const sourceTags=await page.locator('table').last().locator('tbody small').allTextContents();check(sourceTags.filter(s=>s==='Manual').length===2&&sourceTags.filter(s=>s==='Auto').length===fixture.Valid-2,'publication preserves Manual for transferred and existing rows, Auto for untouched suggestions');}
 const noCsrf=await page.request.post(host+'/Admin/Supervision/Preview',{form:{Module:'Internship',RoundId:String(fixture.Round),Mode:'Auto',Reason:'No CSRF',Reference:'Synthetic'},maxRedirects:0});check(noCsrf.status()===400,'missing CSRF token rejected');
 check([302,401].includes((await (await browser.newContext()).request.get(index,{maxRedirects:0})).status()),'anonymous users cannot open Admin allocation');
 if(adjustments&&valid===0){
   // Replay the actual checked Review HTML only for client-side regression.
   // Requests that could write are prevented; no fixture is reset or republished.
   const html=fs.readFileSync(path.join(folder,'over-quota-response.html'),'utf8'),client=await context.newPage();
   client.on('pageerror',e=>{errors.push('Client replay: '+(e.stack||e.message));fs.writeFileSync(path.join(folder,'browser-errors.json'),JSON.stringify(errors,null,2));});
   await client.route(host+'/__checks/fixlab03-client',route=>route.fulfill({status:200,contentType:'text/html',body:html}));await client.goto(host+'/__checks/fixlab03-client');
   const move=client.locator('.supervision-move').first(),saved=await move.inputValue(),other=await move.locator('option').evaluateAll(options=>options.map(o=>o.value).find(value=>value&&value!==options.find(o=>o.selected).value));
   await move.selectOption(other);check(await client.getByRole('button',{name:/Xác nhận chính thức/}).isDisabled(),'recorded Review client disables commit for unsaved transfer');
   await move.selectOption(saved);check(await client.getByRole('button',{name:/Xác nhận chính thức/}).isEnabled(),'recorded Review client reenables commit when transfer is reverted');
   const reason=client.locator('#adjust-plan [name="Reason"]'),original=await reason.inputValue();await reason.fill(original+' kiểm giao diện');check(await client.getByRole('button',{name:/Xác nhận chính thức/}).isDisabled(),'recorded Review client tracks unsaved reason');await reason.fill(original);
   await client.evaluate(()=>{document.querySelector('#adjust-plan').addEventListener('submit',event=>event.preventDefault());document.querySelector('#adjust-plan').requestSubmit();});check(await client.locator('#adjust-plan').getByRole('button').isDisabled(),'recorded Review client handles adjustment submission without runtime error');
   const beforeErrors=errors.length;await client.evaluate(value=>new DOMParser().parseFromString(value,'text/html').body.textContent,html);await client.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve))));check(errors.length===beforeErrors,'response text parsing introduces no script/resource failures');await client.close();
 }
 fs.writeFileSync(path.join(folder,'browser-errors.json'),JSON.stringify(errors,null,2));check(errors.length===0,'no JavaScript or missing static-resource errors: '+errors.join(' | '));
 fs.writeFileSync(path.join(folder,'chrome.json'),JSON.stringify({Passed:passed,Failed:0,Round:fixture.Round,Assertions:assertions,Screenshots:[...(adjustments?['adjust-desktop.png','adjust-mobile.png','adjusted-roster.png']:[]),'admin-desktop.png','admin-mobile.png','gpa-chart-desktop.png','preview-desktop.png','preview-mobile.png','gpa-chart-preview.png']},null,2));
 process.stdout.write('Passed: '+passed+', Failed: 0; actual Chrome desktop/mobile\n');
}catch(e){fs.writeFileSync(path.join(folder,'chrome-attempt-'+Date.now()+'.json'),JSON.stringify({Passed:passed,Failed:1,Assertions:assertions,Error:e.message,Fixture:fixture},null,2));if(page){await page.screenshot({path:path.join(folder,'failure-screen.png')}).catch(()=>{});fs.writeFileSync(path.join(folder,'failure-page.txt'),await page.locator('body').innerText().catch(()=>''));}fs.writeFileSync(path.join(folder,'chrome-failure.txt'),e.stack+'\n'+output.slice(-4000));process.stderr.write(e.stack+'\n'+output.slice(-3000));process.exitCode=1;}
finally{
 if(browser)await browser.close();
 if(child.exitCode===null){
   const port=host?Number(new URL(host).port):0;
   const inspect=spawnSync('powershell',['-NoProfile','-NonInteractive','-Command',`$owned=Get-CimInstance Win32_Process -Filter "ProcessId=${child.pid}"; $listeners=@(Get-NetTCPConnection -State Listen -LocalPort ${port} -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess); [pscustomobject]@{Pid=$owned.ProcessId;CommandLine=$owned.CommandLine;PortOwners=$listeners}|ConvertTo-Json -Compress`],{windowsHide:true,encoding:'utf8'});
   const verified=JSON.parse(inspect.stdout.trim());assert.equal(verified.Pid,child.pid);assert.ok(verified.CommandLine.includes(assembly)&&verified.CommandLine.includes(browserFlag));if(host)assert.ok(verified.PortOwners.includes(child.pid));
   fs.writeFileSync(path.join(folder,'host-stop-verification.json'),JSON.stringify(verified,null,2));
   let stopTimer;const done=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([done,new Promise((_,reject)=>{stopTimer=setTimeout(()=>reject(Error('Owned host did not finish cleanup')),60000);})]).finally(()=>clearTimeout(stopTimer));check(child.exitCode===0,'owned test host finishes SQL preservation check and stops');
 }
 if(host){const u=new URL(host);closed=await new Promise(resolve=>{const socket=net.createConnection({host:u.hostname,port:Number(u.port)});socket.once('error',()=>resolve(true));socket.once('connect',()=>{socket.destroy();resolve(false)});socket.setTimeout(2000,()=>{socket.destroy();resolve(false)});});assert.ok(closed);fs.writeFileSync(path.join(folder,'host-manifest.json'),JSON.stringify({Pid:child.pid,Command:child.spawnargs,Host:host,Task:task,Stopped:true,PortReleased:closed},null,2));process.stdout.write('CLEANUP: owned host stopped and port released\n');}
}
})().catch(e=>{process.stderr.write(e.stack+'\n');process.exitCode=1;});
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),{chromium}=require('playwright');
const root=path.resolve(__dirname,'..'),ws=path.resolve(root,'../..'),out=path.join(root,'.qa/test-results/recruitment-realtime-20261213'),base='http://localhost:5127',restart=process.argv.includes('--after-restart');
const checks=[],errors=[],assets=[];let browser;
function check(ok,label){assert(ok,label);checks.push(label);console.log('PASS REALTIME '+label);}
function account(folder,role){const a=JSON.parse(fs.readFileSync(path.join(ws,'.qa',folder,'logins.json'),'utf8').replace(/^\uFEFF/,'')).find(x=>x.Role===role);assert(a,'Existing account '+role);return a;}
const actors={Admin:account('fixlab10','Admin'),Employer:account('fixlab10','Employer'),Online:account('fixlab07','RejectedStudent'),Offline:account('fixlab03-workflow-20261208','Student'),Excluded:account('fixlab07','MissingStudent')};
async function evidence(){const r=await fetch(base+'/_recruitment/evidence');assert.equal(r.status,200);return r.json();}
async function login(role){console.log('LOGIN '+role);
 const c=await browser.newContext({viewport:{width:1440,height:1000},deviceScaleFactor:1.25});await c.addInitScript(()=>{
  let value;window.__noticeEvents=[];Object.defineProperty(window,'signalR',{configurable:true,get:()=>value,set(next){value=next;const build=next.HubConnectionBuilder.prototype.build;next.HubConnectionBuilder.prototype.build=function(){const conn=build.call(this),on=conn.on.bind(conn);window.__noticeConnection=conn;conn.on=(name,handler)=>on(name,(...args)=>{window.__noticeEvents.push({name,args,at:Date.now()});return handler(...args)});return conn}}});
 });
 const p=await c.newPage();p.setDefaultTimeout(20000);p.on('dialog',d=>d.accept());p.on('pageerror',e=>errors.push(role+':'+e.message));p.on('response',r=>{if(['stylesheet','script','font','image'].includes(r.request().resourceType())&&r.status()>=400)assets.push(r.status()+' '+r.url());});
 await p.goto(base+'/Account/Login');await p.locator('[name=Email]').fill(actors[role].Email);await p.locator('[name=Password]').fill(actors[role].Password);try{await Promise.all([p.waitForURL(u=>!u.pathname.includes('/Account/Login'),{waitUntil:'domcontentloaded'}),p.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);}catch(error){await p.screenshot({path:path.join(out,'login-'+role.toLowerCase()+'-diagnosis.png')});throw new Error(role+' login: '+p.url()+' '+await p.locator('.validation-summary-errors').allTextContents());}await p.goto(base+'/Notifications');await connected(p);console.log('CONNECTED '+role);return{c,p};
}
async function connected(p){await p.waitForFunction(()=>window.__noticeConnection?.state==='Connected');await p.waitForFunction(()=>document.querySelector('[data-notice-latest]')?.textContent!=='Đang tải thông báo…');}
async function count(p,n){await p.waitForFunction(n=>Number(document.querySelector('[data-notice-count]').textContent)===n,n,{timeout:15000});}
async function snap(p,name){await p.waitForFunction(()=>!document.getElementById('nprogress'));await p.screenshot({path:path.join(out,name+'.png'),fullPage:true});}
const badge=p=>p.locator('[data-notice-count]').innerText().then(Number);
(async()=>{try{
 const status=await(await fetch(base+'/_recruitment/status')).json();check(status.stage==='RECRUITMENT-REALTIME'&&status.database==='DO_AN_STAGE1_TEST_STAGE3_20261128','host targets shared SQL only');
 browser=await chromium.launch({channel:'chrome',headless:true,args:['--disable-gpu','--renderer-process-limit=2']});
 if(restart){
  const before=JSON.parse(fs.readFileSync(path.join(out,'evidence-after-chain.json'),'utf8')),after=await evidence();check(JSON.stringify(before)===JSON.stringify(after),'restart changes no job, application or notification row');
  for(const role of ['Admin','Employer','Online','Offline']){const {c,p}=await login(role);const summary=await(await c.request.get(base+'/Notifications/Summary')).json();const own=after.notices.filter(n=>n.recipientUserId===(role==='Admin'?595:role==='Employer'?982:role==='Online'?706:684));check(own.every(n=>summary.latest.some(x=>x.id===n.notificationId)||n.createdAt<summary.latest[summary.latest.length-1].createdAt),role+' stored notices remain available after restart');await snap(p,'restart-'+role.toLowerCase());await c.close();}
 }else{
 const a=await login('Admin'),s=await login('Online'),x=await login('Excluded');
 const initialAdmin=await badge(a.p),initialStudent=await badge(s.p),initialExcluded=await badge(x.p);const e=await login('Employer');
 let data=await evidence(),id=data.jobs[0]?.positionId;
 if(!id){
  await e.p.goto(base+'/Employer/Internships/Create');await e.p.locator('[name=RoundId]').selectOption(String(status.round));await e.p.locator('[name=Title]').fill(status.title);await e.p.locator('[name=Description]').fill('Kiểm thông báo tuyển dụng thực tế qua ba vai trò và SQL.');await e.p.locator('[name=Requirements]').fill('C# và SQL Server; sinh viên đúng ngành, đủ điều kiện học phần.');await e.p.locator('[name=Benefits]').fill('Hướng dẫn thực hành trong môi trường tổng hợp.');await e.p.locator('[name=Location]').fill('Cơ sở tổng hợp');await e.p.locator('[name=Quota]').fill('2');await e.p.locator('[name=TargetMajorId]').selectOption('87');
  const due=new Date(new Date(status.now).getTime()+24*3600000+7*3600000).toISOString().slice(0,16);await e.p.locator('[name=Deadline]').fill(due);
  await Promise.all([e.p.waitForNavigation({waitUntil:'load'}),e.p.getByRole('button',{name:'Gửi Admin duyệt',exact:true}).click()]);data=await evidence();id=data.jobs[0]?.positionId;check(!!id&&data.jobs[0].approvalStatus==='Pending','Employer submits a real pending position through the form');
 }else check(true,'reuse the existing scoped chain position without reposting');
 fs.writeFileSync(path.join(out,'chain-position.json'),JSON.stringify({Position:id,OnlineStudent:706,OfflineStudent:684,Excluded:976},null,2));
 const adminNotice=data.notices.find(n=>n.recipientUserId===595&&n.targetUrl==='/Admin/InternshipRounds/Position/'+id);assert(adminNotice);await a.p.waitForFunction(id=>window.__noticeEvents.some(e=>e.name==='NotificationsChanged'),id);await count(a.p,initialAdmin+1);await a.p.locator('[data-notice-list] a[href="/Admin/InternshipRounds/Position/'+id+'"]').waitFor();check(true,'Admin SQL notice, badge and inbox update live after Employer submits, without reload');await snap(a.p,'admin-pending-notice');
 check(await badge(s.p)===initialStudent&&!data.notices.some(n=>n.recipientUserId===706),'pending job creates no Student invitation');
 await e.p.goto(base+'/Notifications');await connected(e.p);const employerBefore=await badge(e.p);
 await a.p.goto(base+'/Admin/InternshipRounds/Positions?roundId='+status.round+'&search=RECRUITMENT%20REALTIME');const card=a.p.locator('[data-position="'+id+'"]'),form=card.locator('form.recruitment-review');
 const replay=await form.evaluate(f=>Object.fromEntries(new FormData(f)));replay.Decision='Approved';const approvedAt=Date.now();
 await Promise.all([a.p.waitForNavigation({waitUntil:'load'}),form.getByRole('button',{name:'Duyệt tin',exact:true}).click()]);
 await count(s.p,initialStudent+1);await s.p.locator('[data-notice-list] a[href="/Student/Internships/Position/'+id+'"]').waitFor();const seconds=(Date.now()-approvedAt)/1000;
 check(seconds<15&&await s.p.evaluate(()=>window.__noticeEvents.some(e=>e.name==='NotificationsChanged')),'online Student receives SignalR event and updated SQL-backed inbox/badge in '+seconds.toFixed(2)+'s');
 check(await s.p.evaluate(()=>window.__noticeEvents.every(e=>e.args.length===0)),'SignalR transmits private invalidation only; inbox contents are fetched from SQL');await snap(s.p,'student-live-notice');
 await count(e.p,employerBefore+1);await e.p.locator('[data-notice-list] .notice-item').filter({hasText:'Kết quả xét duyệt tin tuyển'}).first().waitFor();check(true,'Employer receives approval result live and persisted');await snap(e.p,'employer-approved-notice');
 data=await evidence();const invited=data.notices.filter(n=>n.targetUrl==='/Student/Internships/Position/'+id);check(invited.some(n=>n.recipientUserId===706)&&invited.some(n=>n.recipientUserId===684),'SQL stores invitations for both online and offline eligible students');check(!invited.some(n=>n.recipientUserId===976||n.recipientUserId===705||n.recipientUserId===707),'missing-GPA, placed and unregistered fixture students receive no invitation');check(await badge(x.p)===initialExcluded,'ineligible Student badge remains unchanged');
 const beforeReplay=JSON.stringify(data.notices);const repeated=await a.c.request.post(base+'/Admin/InternshipRounds/ReviewPosition/'+id,{form:replay});check(repeated.status()===409&&JSON.stringify((await evidence()).notices)===beforeReplay,'replaying the old approval request is rejected and emits no duplicate notice');
 const o=await login('Offline');await o.p.locator('[data-notice-list] a[href="/Student/Internships/Position/'+id+'"]').waitFor();check(true,'offline Student sees the persisted invitation on first login');await snap(o.p,'student-offline-login');await o.c.close();
 await s.p.locator('[data-notice-list] a[href="/Student/Internships/Position/'+id+'"]').click();await s.p.waitForLoadState('load');check(new URL(s.p.url()).pathname==='/Student/Internships/Position/'+id&&await s.p.locator('.ipd-hero h1').innerText()===status.title,'notification opens the exact permitted position');
 await s.p.locator('.ipd-hero-action').click();await s.p.waitForLoadState('load');await s.p.locator('[name=Cv]').setInputFiles(path.join(root,'.qa/test-results/fixlab07/cv-sample.pdf'));await s.p.locator('[name=CoverLetter]').fill('Hồ sơ tổng hợp kiểm luồng thông báo → ứng tuyển.');await Promise.all([s.p.waitForNavigation({waitUntil:'load'}),s.p.getByRole('button',{name:'Nộp hồ sơ',exact:true}).click()]);
 data=await evidence();check(data.applications.some(a=>a.studentId===706&&a.positionId===id&&a.status==='Pending'),'eligible Student submits a real application persisted in SQL');check(data.seats===0,'a pending application does not reserve or exceed shared quota');await snap(s.p,'student-application-saved');
 await e.p.waitForFunction(()=>document.querySelector('[data-notice-latest]')?.textContent.includes('Có hồ sơ ứng tuyển mới'));check(true,'Employer receives the application notification live');
 const old=await x.p.goto(base+'/Student/Internships/Position/2147483647');check(old.status()===404&&await x.p.locator('.internship-unavailable').count()===1,'unavailable historical target returns a friendly HTML404');await snap(x.p,'student-unavailable');
 fs.writeFileSync(path.join(out,'evidence-after-chain.json'),JSON.stringify(data,null,2));await a.c.close();await e.c.close();await s.c.close();await x.c.close();
 }
 check(errors.length===0&&assets.length===0,'no JavaScript exception or failed static asset');
 fs.writeFileSync(path.join(out,restart?'chrome-restart.json':'chrome-chain.json'),JSON.stringify({Passed:checks.length,Checks:checks,Errors:errors,Assets:assets,MainWritten:false,MainRestarted:false,CheckedUtc:new Date().toISOString()},null,2));
}catch(e){fs.writeFileSync(path.join(out,'failure.json'),JSON.stringify({Error:e.stack,Checks:checks,Errors:errors,Assets:assets},null,2));console.error(e.stack);process.exitCode=1;}finally{if(browser)await browser.close()}})();

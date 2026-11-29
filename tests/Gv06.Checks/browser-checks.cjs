const {chromium}=require('playwright');
const {spawn}=require('node:child_process');
const assert=require('node:assert/strict'),path=require('node:path'),net=require('node:net');
const root=path.resolve(__dirname,'../..'),assembly=process.argv[2];
if(!assembly||!process.env.GV06_SQL_TEST_CONNECTION)throw new Error('Guarded shared launcher required');
const child=spawn('dotnet',[assembly,'--browser'],{cwd:root,env:process.env,windowsHide:true,stdio:['pipe','pipe','pipe']});
let output='',fixture,host,browser,passed=0;
const check=(ok,label)=>{assert.ok(ok,label);passed++;process.stdout.write('PASS GV06 Chrome: '+label+'\n');};
const ready=new Promise((resolve,reject)=>{
 const timer=setTimeout(()=>reject(new Error('GV06 browser startup timeout')),60000);
 child.stdout.on('data',d=>{output+=d;const f=output.match(/GV06_BROWSER_FIXTURE (.+)/),h=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);if(f)fixture=JSON.parse(f[1]);if(h){host=h[1];clearTimeout(timer);resolve();}});
 child.stderr.on('data',d=>output+=d);child.once('exit',code=>{clearTimeout(timer);reject(new Error('Synthetic host exited '+code+'\n'+output.slice(-1800)));});
});
(async()=>{try{
 await ready;browser=await chromium.launch({channel:'chrome',headless:true});const errors=[];
 async function login(email){
  const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();
  page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(['script','stylesheet','image','font'].includes(r.request().resourceType())&&r.status()>=400)errors.push(r.url());});
  await page.goto(host+'/Account/Login');await page.locator('[name="Email"]').fill(email);await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
  await Promise.all([page.waitForURL(u=>!u.pathname.startsWith('/Account/Login')),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);return page;
 }
 async function fits(page,label){for(const width of [320,390,768,1440]){await page.setViewportSize({width,height:1000});await page.waitForFunction(()=>document.documentElement.scrollWidth<=innerWidth+1,{},{timeout:1500}).catch(()=>{});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' fits '+width+'px');}}
 async function post(page,button){await Promise.all([page.waitForResponse(r=>r.request().method()==='POST'),button.click()]);await page.waitForLoadState('networkidle');}
 const admin=await login(fixture.Tag+'admin@example.invalid');await admin.goto(host+'/Admin/InternshipGrading?roundId='+fixture.Round);
 check((await admin.locator('main').innerText()).includes('50/50'),'Admin sees round policy and independent score columns');await fits(admin,'Internship grading');
 await admin.goto(host+'/Admin/InternshipGrading/Policy/'+fixture.Round);check((await admin.locator('main').innerText()).includes('50% + GVHD 50%'),'frozen round shows confirmed 50/50');
 check(await admin.locator('form[action$="/Policy"]').count()===0,'used policy cannot be overwritten');await fits(admin,'Round policy');
 await admin.goto(host+'/Admin/InternshipGrading?roundId='+fixture.Round);
 const [download]=await Promise.all([admin.waitForEvent('download'),admin.getByRole('link',{name:'Xuất Excel',exact:true}).click()]);check(download.suggestedFilename().endsWith('.xlsx'),'component score Excel downloads');
 const preview=host+'/Admin/FinalResults/Preview/Internship/'+fixture.First;await admin.goto(preview);
 // Continue a prior interrupted browser run through the actual confirmation
 // form, preserving every card and receipt already created on the shared DB.
 const pendingPublication=admin.getByRole('button',{name:'Xác nhận công bố cho sinh viên này',exact:true});
 if(await pendingPublication.count()){await post(admin,pendingPublication);await admin.goto(preview);}
 await fits(admin,'Publication preview');
 await admin.locator('[name="Reason"]').fill('Synthetic browser correction');await post(admin,admin.getByRole('button',{name:'Thu hồi công bố kết quả này',exact:true}));
 const student=await login(fixture.StudentLogin);await student.goto(host+'/Student/Results');check(await student.locator('a[href="/Student/Results/Internship/'+fixture.First+'"]').count()===0&&(await student.request.get(host+'/Student/Results/Internship/'+fixture.First+'/Download')).status()===404,'withdrawal hides current result and blocks its download');
 const employer=await login(fixture.EmployerLogin);await employer.goto(host+'/Employer/Evaluations/Revise/'+fixture.LatestCard);
 check(await employer.locator('[name="SupersedesEvaluationId"]').inputValue()===String(fixture.LatestCard),'revision form binds original independent Employer card');await fits(employer,'Score revision');
 await employer.locator('[name="Scores[0].Score"]').fill('8.02');await employer.locator('[name="RevisionReason"]').fill('Synthetic browser revised score');
 await post(employer,employer.getByRole('button',{name:'Lưu phiếu đánh giá',exact:true}));check(new URL(employer.url()).pathname.includes('/Details/'),'Employer saves a new card version');
 await admin.goto(preview);const total=await admin.locator('[data-final-preview]').innerText();check(total.replace(',','.').includes('9.01'),'updated Employer card and existing GVHD card average to 9.01: '+total);
 await post(admin,admin.getByRole('button',{name:'Xác nhận công bố cho sinh viên này',exact:true}));
 await student.goto(host+'/Student/Results');check((await student.locator('main').innerText()).replace(/,/g,'.').includes('9.01'),'Student sees newly confirmed 50/50 result');await fits(student,'Student result');
 const lecturer=await login(fixture.LecturerLogin);await lecturer.goto(host+'/Lecturer/Progress');check((await lecturer.locator('main').innerText()).includes('Đã thẩm định'),'publication keeps execution appraisal valid');
 check([302,401,403].includes((await student.request.get(host+'/Admin/InternshipGrading',{maxRedirects:0})).status()),'Student cannot enter Admin grading');
 check(!errors.length,'no JavaScript or static-resource errors');process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
}catch(e){process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`);process.exitCode=1;}
finally{
 if(browser)await browser.close();if(child.exitCode===null){const done=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([done,new Promise(resolve=>setTimeout(resolve,10000))]);if(child.exitCode===null){child.kill();await done;}}
 if(host){const u=new URL(host);const closed=await new Promise(resolve=>{const s=net.createConnection({host:u.hostname,port:Number(u.port)});s.once('error',()=>resolve(true));s.once('connect',()=>{s.destroy();resolve(false);});s.setTimeout(1500,()=>{s.destroy();resolve(false);});});assert.ok(closed,'Browser host port must close');process.stdout.write('CLEANUP: GV06 browser host stopped; port '+u.port+' released\n');}
}})();

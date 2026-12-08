const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'.qa/test-results/fixlab03-readiness-20261208'),base='http://localhost:5127';
const checks=[],errors=[];let browser;const check=(ok,label)=>{assert.ok(ok,label);checks.push(label);console.log('PASS RESTART '+label);};
(async()=>{try{
 const completed=JSON.parse(fs.readFileSync(path.join(folder,'browser-completed.json'),'utf8')),creds=JSON.parse(fs.readFileSync(path.resolve(root,'../../.qa/fixlab03-workflow-20261208/logins.json'),'utf8'));
 browser=await chromium.launch({channel:'chrome',headless:true,args:['--disable-gpu','--renderer-process-limit=2']});
 async function login(role,target){const account=creds.find(c=>c.Role===role),context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();page.setDefaultTimeout(45000);page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(['script','stylesheet','font'].includes(r.request().resourceType())&&r.status()>=400)errors.push(r.status()+' '+r.url());});await page.goto(base+target);await page.locator('[name="Email"]').fill(account.Email);await page.locator('[name="Password"]').fill(account.Password);await Promise.all([page.waitForURL(u=>!u.pathname.startsWith('/Account/Login')),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);return{page,context};}
 for(const role of ['Admin','Lecturer1']){
  const prefix=role==='Admin'?'/Admin':'/Lecturer',session=await login(role,prefix+'/Supervision/Plans'),page=session.page;
  for(const item of completed){
   await page.goto(base+prefix+'/Supervision/Plans');await page.locator('[data-catalog-search]').fill(item.RoundName);check(await page.locator('[data-plan-card]:visible').count()===1,role+' searches actual '+item.Module+' round name after process restart');
   await page.locator('[data-catalog-round]').selectOption(item.Module+':'+item.Round);check(await page.locator('[data-plan-card]:visible').count()===1,role+' round filter agrees with real module and round');
   await page.locator('[data-plan-card]:visible').getByRole('link').click();check((await page.locator('header').allTextContents()).join(' ').includes('Đã chốt chính thức'),role+' sees persisted '+item.Module+' commit after restart');
   if(role==='Admin')check(await page.locator('[data-response-agreed]').innerText()==='2'&&await page.locator('.workflow-history').count()===2,'Admin retains '+item.Module+' two versions and current consent');
   else check(await page.locator('[name="Decision"]').count()===0&&await page.locator('[data-workflow-pending]').innerText()==='0','Lecturer '+item.Module+' has no stale reply form or false pending indicator');
   for(const width of [1440,1366,1024]){await page.setViewportSize({width,height:1000});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),role+' '+item.Module+' layout fits '+width);if(item.Module==='Thesis')await page.screenshot({path:path.join(folder,role.toLowerCase()+'-thesis-'+width+'.png')});}
  }
  if(role==='Admin'){await page.goto(base+'/Admin/Supervision/Plans/Readiness');check((await page.locator('.workflow-card [role="status"]').innerText()).includes('thử nghiệm'),'Admin readiness reports Trial without offering activation');await page.screenshot({path:path.join(folder,'trial-readiness.png')});}
  else{const denied=await page.request.get(base+'/Admin/Supervision/Plans',{maxRedirects:0});check([302,403].includes(denied.status()),'Lecturer cannot open Admin plan catalog');}
  await session.context.close();
 }
 const student=await login('Student','/Student/Supervision');for(const item of completed){const row=student.page.locator('tbody tr').filter({hasText:item.RoundName});check(await row.count()===1&&!(await row.innerText()).includes('Chưa phân công'),'Student '+item.Module+' official result persists after process restart');}await student.page.goto(base+'/Notifications');check(await student.page.getByRole('link',{name:'Xem nội dung liên quan',exact:true}).count()>=2,'Student safe notification links survive restart');await student.page.screenshot({path:path.join(folder,'student-notifications-after-restart.png')});await student.context.close();
 check(errors.length===0,'no JavaScript or stylesheet errors after restart');fs.writeFileSync(path.join(folder,'restart-chrome.json'),JSON.stringify({Passed:checks.length,Failed:0,Checks:checks},null,2));console.log('Passed: '+checks.length+', Failed: 0');
}catch(e){console.error(e.name+': '+e.message);process.exitCode=1;}finally{if(browser)await browser.close();}})();

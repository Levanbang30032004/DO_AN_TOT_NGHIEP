const {chromium}=require('playwright');
const {spawn}=require('node:child_process');
const assert=require('node:assert/strict'),path=require('node:path'),net=require('node:net');
const root=path.resolve(__dirname,'../..'),assembly=process.argv[2];
if(!assembly||!process.env.GV03_SQL_TEST_CONNECTION)throw new Error('Guarded shared launcher required');
const child=spawn('dotnet',[assembly,'--browser-shared','--allow-test-database-writes'],{cwd:root,env:process.env,windowsHide:true,stdio:['pipe','pipe','pipe']});
let output='',fixture,host,browser,passed=0;
const check=(ok,label)=>{assert.ok(ok,label);passed++;process.stdout.write('PASS GV03 Chrome: '+label+'\n');};
const ready=new Promise((resolve,reject)=>{
 const timer=setTimeout(()=>reject(new Error('GV03 browser startup timeout')),60000);
 child.stdout.on('data',d=>{output+=d;const f=output.match(/GV03_BROWSER_FIXTURE (.+)/),h=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);if(f)fixture=JSON.parse(f[1]);if(h){host=h[1];clearTimeout(timer);resolve();}});
 child.stderr.on('data',d=>output+=d);child.once('exit',code=>{clearTimeout(timer);reject(new Error('Synthetic host exited '+code+'\n'+output.slice(-1800)));});
});
(async()=>{try{
 await ready;browser=await chromium.launch({channel:'chrome',headless:true});const errors=[];
 async function login(name){
  const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();
  page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(['script','stylesheet','image','font'].includes(r.request().resourceType())&&r.status()>=400)errors.push(r.url());});
  await page.goto(host+'/Account/Login');await page.locator('[name="Email"]').fill(fixture.Tag+name+'@example.invalid');await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
  await Promise.all([page.waitForURL(u=>!u.pathname.startsWith('/Account/Login')),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);return page;
 }
 async function fits(page,label){for(const width of [320,390,768,1440]){await page.setViewportSize({width,height:1000});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' fits '+width+'px');}}
 const admin=await login('admin');await admin.goto(host+'/Admin/Supervision');
 check((await admin.locator('main').innerText()).includes(fixture.Course),'correct demo course reference is visible');
 check(await admin.locator('tbody').last().locator('tr').count()===fixture.Rows,'demo student roster is paged and visible');
 check((await admin.locator('main').innerText()).includes('Theo PDF nhà trường')&&(await admin.locator('main').innerText()).includes('Bổ sung trình diễn'),'PDF and extra demo assignment sources are distinct');
 await fits(admin,'Admin supervision');
 await admin.locator('details').first().evaluate(e=>e.open=true);
 const quota=admin.locator('form.supervision-quota').filter({has:admin.locator('[name="LecturerId"][value="'+fixture.LecturerId+'"]')});
 check(await quota.locator('[name="StudentLimit"]').inputValue()==='20','demo quota starts at explicit owner value 20');
 await quota.locator('[name="StudentLimit"]').fill('21');
 await Promise.all([admin.waitForResponse(r=>r.url().endsWith('/Quota')&&r.request().method()==='POST'),quota.getByRole('button',{name:'Lưu',exact:true}).click()]);await admin.waitForLoadState('networkidle');
 await admin.locator('details').first().evaluate(e=>e.open=true);
 check(await quota.locator('[name="StudentLimit"]').inputValue()==='21','Admin edits the separate demo quota through actual CSRF-protected POST');
 await quota.locator('[name="StudentLimit"]').fill('20');await Promise.all([admin.waitForResponse(r=>r.url().endsWith('/Quota')&&r.request().method()==='POST'),quota.getByRole('button',{name:'Lưu',exact:true}).click()]);await admin.waitForLoadState('networkidle');
 await admin.locator('[name="module"]').selectOption('Thesis');await Promise.all([admin.waitForURL('**/Admin/Supervision?**'),admin.getByRole('button',{name:'Áp dụng',exact:true}).click()]);
 check((await admin.locator('main').innerText()).includes(fixture.Course),'both modules share the confirmed demo course scope');
 const [download]=await Promise.all([admin.waitForEvent('download'),admin.getByRole('link',{name:'Xuất danh sách đang chọn',exact:true}).click()]);check(download.suggestedFilename()==='phan-cong-giang-vien.xlsx','Admin export downloads');
 const student=await login('s0');await student.goto(host+'/Student/Supervision?studentId=999999');let text=await student.locator('main').innerText();
 check(text.includes(fixture.Tag+'s0')&&!text.includes(fixture.Tag+'s1'),'Student sees only their own supervision');
 check(text.includes('Đăng ký giữ chỗ')&&text.includes('Dự kiến'),'reserved evidence remains provisional');await fits(student,'Student supervision');
 const lecturer=await login('a');await lecturer.goto(host+'/Lecturer/Supervision');
 check((await lecturer.locator('main').innerText()).includes('Sinh viên được phân công hướng dẫn'),'Lecturer supervision list renders');await fits(lecturer,'Lecturer supervision');
 check([302,401,403].includes((await lecturer.request.get(host+'/Admin/Supervision',{maxRedirects:0})).status()),'Lecturer cannot manage Admin assignments');
 check(!errors.length,'no JavaScript or static-resource errors');process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
}catch(e){process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`);process.exitCode=1;}
finally{
 if(browser)await browser.close();if(child.exitCode===null){const done=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([done,new Promise(resolve=>setTimeout(resolve,10000))]);if(child.exitCode===null){child.kill();await done;}}
 if(host){const u=new URL(host);const closed=await new Promise(resolve=>{const s=net.createConnection({host:u.hostname,port:Number(u.port)});s.once('error',()=>resolve(true));s.once('connect',()=>{s.destroy();resolve(false);});s.setTimeout(1500,()=>{s.destroy();resolve(false);});});assert.ok(closed,'Browser host port must close');process.stdout.write('CLEANUP: GV03 browser host stopped; port '+u.port+' released\n');}
}})();

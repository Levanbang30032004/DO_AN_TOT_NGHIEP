const {chromium}=require('playwright');
const {spawn}=require('node:child_process');
const assert=require('node:assert/strict'),path=require('node:path'),net=require('node:net');
const root=path.resolve(__dirname,'../..'),assembly=process.argv[2];
if(!assembly||!process.env.GV04_SQL_TEST_CONNECTION)throw new Error('Guarded shared launcher required');
const child=spawn('dotnet',[assembly,'--browser-shared','--allow-test-database-writes'],{cwd:root,env:process.env,windowsHide:true,stdio:['pipe','pipe','pipe']});
let output='',fixture,host,browser,passed=0;
const check=(ok,label)=>{assert.ok(ok,label);passed++;process.stdout.write('PASS GV04 Chrome: '+label+'\n');};
const ready=new Promise((resolve,reject)=>{
 const timer=setTimeout(()=>reject(new Error('GV04 browser startup timeout')),60000);
 child.stdout.on('data',d=>{output+=d;const f=output.match(/GV04_BROWSER_FIXTURE (.+)/),h=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);if(f)fixture=JSON.parse(f[1]);if(h){host=h[1];clearTimeout(timer);resolve();}});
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
 async function fits(page,label){for(const width of [320,390,768,1440]){await page.setViewportSize({width,height:1000});await page.waitForFunction(()=>document.documentElement.scrollWidth<=innerWidth+1,{},{timeout:1500}).catch(()=>{});const size=await page.evaluate(()=>({fits:document.documentElement.scrollWidth<=innerWidth+1,scroll:document.documentElement.scrollWidth,scrollX,inner:innerWidth,overflow:[...document.querySelectorAll('body *')].filter(e=>e.getBoundingClientRect().right+scrollX>innerWidth+1).slice(0,15).map(e=>({tag:e.tagName,cls:e.className,width:e.getBoundingClientRect().width,right:e.getBoundingClientRect().right+scrollX,overflow:getComputedStyle(e).overflowX}))}));check(size.fits,label+' fits '+width+'px'+(size.fits?'':' '+JSON.stringify(size)));}}
 async function post(page,button){await Promise.all([page.waitForResponse(r=>r.request().method()==='POST'),button.click()]);await page.waitForLoadState('networkidle');}
 const admin=await login('admin');await admin.goto(host+'/Admin/Partners?search='+fixture.Tag);
 check(await admin.locator('main').getByText(fixture.Tag+' Partner B',{exact:true}).count()>0,'Admin partner roster renders');await fits(admin,'Partner roster');
 await admin.goto(host+'/Admin/Partners/'+fixture.Company+'/Position/'+fixture.Position);
 const quota=Number(await admin.locator('[name="Quota"]').inputValue());await admin.locator('[name="Quota"]').fill(String(quota+1));await post(admin,admin.getByRole('button',{name:'Lưu chỉ tiêu',exact:true}));
 check(new URL(admin.url()).pathname==='/Admin/Partners/'+fixture.Company,'Admin saves shared quota through actual protected form');
 await fits(admin,'Partner details');
 await admin.goto(host+'/Admin/InternshipAllocation?roundId='+fixture.Round+'&search='+fixture.Tag+'s4');
 const cancellation=admin.locator('details').filter({has:admin.getByRole('button',{name:'Hủy phân bổ có lý do',exact:true,includeHidden:true})});
 if(await cancellation.count()){
  await cancellation.first().evaluate(e=>e.open=true);await cancellation.first().locator('[name="Reason"]').fill('Synthetic browser cancellation before reallocation');
  await post(admin,cancellation.first().getByRole('button',{name:'Hủy phân bổ có lý do',exact:true}));
  check((await admin.locator('main').innerText()).includes('Đã lưu thay đổi'),'Admin cancels an earlier synthetic allocation with reason while preserving history');
  await admin.goto(host+'/Admin/InternshipAllocation?roundId='+fixture.Round+'&search='+fixture.Tag+'s4');
 }
 await fits(admin,'Allocation list');await admin.locator('[name="StudentIds"][value="'+fixture.Student+'"]').check();
 await admin.locator('[name="PositionId"]').selectOption(String(fixture.Position));await admin.locator('[name="Reference"]').fill('Synthetic browser authority');await admin.locator('form[action$="/Preview"] [name="Reason"]').fill('Synthetic browser allocation');
 await post(admin,admin.getByRole('button',{name:'Xem trước phân bổ',exact:true}));
 check((await admin.locator('main').innerText()).includes('1 / 1 dòng đạt kiểm tra'),'manual preview checks academic and position eligibility');await fits(admin,'Allocation review');
 await post(admin,admin.getByRole('button',{name:'Kiểm tra lại phương án điều chỉnh',exact:true}));
 check((await admin.locator('main').innerText()).includes('1 / 1 dòng đạt kiểm tra'),'adjusted preview is revalidated');
 const [download]=await Promise.all([admin.waitForEvent('download'),admin.getByRole('link',{name:'Xuất phương án Excel',exact:true}).click()]);check(download.suggestedFilename().endsWith('.xlsx'),'allocation preview Excel downloads');
 await post(admin,admin.getByRole('button',{name:'Xác nhận 1 dòng đủ điều kiện',exact:true}));
 check((await admin.locator('main').innerText()).includes('Chờ tiếp nhận'),'school confirmation keeps the placement pending');
 const employer=await login('owner2');await employer.goto(host+'/Employer/Allocations?search='+fixture.Tag+'s4');
 check((await employer.locator('main').innerText()).includes(fixture.Tag+'s4'),'linked Employer receives only their scoped placement');await fits(employer,'Employer reception');
 await employer.locator('section details').first().evaluate(e=>e.open=true);await employer.locator('[name="SupervisorName"]').fill('Synthetic Chrome mentor');
 await post(employer,employer.getByRole('button',{name:'Xác nhận tiếp nhận',exact:true}));
 check((await employer.locator('main').innerText()).includes('Đã tiếp nhận'),'Employer accepts through actual CSRF-protected form');
 const acceptedCard=employer.locator('section').filter({hasText:fixture.Tag+'s4'}).filter({has:employer.getByRole('button',{name:'Lưu người hướng dẫn',exact:true,includeHidden:true})});
 await acceptedCard.locator('details').evaluate(e=>e.open=true);await acceptedCard.locator('[name="SupervisorName"]').fill('Synthetic Chrome updated mentor');await post(employer,acceptedCard.getByRole('button',{name:'Lưu người hướng dẫn',exact:true}));
 check((await employer.locator('main').innerText()).includes('Synthetic Chrome updated mentor'),'workplace mentor is editable after reception');
 const student=await login('s4');await student.goto(host+'/Student/Allocations?studentId=1');
 const studentText=await student.locator('main').innerText();check(studentText.includes(fixture.Tag+'s4')&&!studentText.includes(fixture.Tag+'s0'),'Student identity cannot be overridden by query string');
 check(await student.getByRole('link',{name:'Nhật ký, báo cáo và thực hiện tiếp theo'}).count()===1,'accepted placement offers downstream work link');await fits(student,'Student placement');
 const lecturer=await login('lecturer');await lecturer.goto(host+'/Lecturer/Allocations');check((await lecturer.locator('main').innerText()).includes(fixture.Tag+'s4'),'Lecturer tracks assigned student workplace');await fits(lecturer,'Lecturer tracking');
 check([302,401,403].includes((await lecturer.request.get(host+'/Admin/InternshipAllocation',{maxRedirects:0})).status()),'Lecturer cannot use Admin allocation');
 check(!errors.length,'no JavaScript or static-resource errors');process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
}catch(e){process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`);process.exitCode=1;}
finally{
 if(browser)await browser.close();if(child.exitCode===null){const done=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([done,new Promise(resolve=>setTimeout(resolve,10000))]);if(child.exitCode===null){child.kill();await done;}}
 if(host){const u=new URL(host);const closed=await new Promise(resolve=>{const s=net.createConnection({host:u.hostname,port:Number(u.port)});s.once('error',()=>resolve(true));s.once('connect',()=>{s.destroy();resolve(false);});s.setTimeout(1500,()=>{s.destroy();resolve(false);});});assert.ok(closed,'Browser host port must close');process.stdout.write('CLEANUP: GV04 browser host stopped; port '+u.port+' released\n');}
}})();

const {chromium}=require('playwright');
const {spawn}=require('node:child_process');
const path=require('node:path');
const net=require('node:net');
const assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..');
const child=spawn('dotnet',[path.join(__dirname,'bin/Debug/net10.0/Completion.Checks.dll'),'--browser-host'],{cwd:root,windowsHide:true,stdio:['pipe','pipe','pipe']});
let output='',browser,host,passed=0;
const check=(value,label)=>{assert.ok(value,label);passed++;process.stdout.write('PASS: '+label+'\n');};
const ready=new Promise((resolve,reject)=>{const timer=setTimeout(()=>reject(new Error('Completion RAM host timeout')),60000);
    child.stdout.on('data',d=>{output+=d;const found=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);if(found){clearTimeout(timer);resolve(found[1]);}});
    child.stderr.on('data',d=>output+=d);child.once('error',reject);child.once('exit',code=>{clearTimeout(timer);reject(new Error('Host exit '+code+'\n'+output));});
});
(async()=>{try{
    host=await ready;browser=await chromium.launch({channel:'chrome',headless:true});
    const errors=[],assets=[];let ip=1;
    async function login(name){const context=await browser.newContext({viewport:{width:1440,height:1000},extraHTTPHeaders:{'X-Stage1-Client':'10.48.0.'+ip++}});const page=await context.newPage();
        page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(['script','stylesheet','font','image'].includes(r.request().resourceType())&&r.status()>=400)assets.push(r.url());});
        await page.goto(host+'/Account/Login');await page.locator('[name="Email"]').fill(name+'@example.invalid');await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
        await Promise.all([page.waitForURL(u=>!u.pathname.startsWith('/Account/Login')),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);return page;}
    async function fits(page,label){for(const width of [320,390,768,1440]){await page.setViewportSize({width,height:1000});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' fits '+width+'px');}}
    async function upload(page,marker){await page.locator('[name="Cv"]').setInputFiles({name:'fixture.pdf',mimeType:'application/pdf',buffer:Buffer.from('%PDF-1.7\nSynthetic '+marker+'\n%%EOF')});
        await Promise.all([page.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname==='/Student/Cv'),page.getByRole('button',{name:'Lưu CV mặc định',exact:true}).click()]);await page.getByRole('status').filter({hasText:'Đã lưu'}).waitFor();}
    const student=await login('student'),peer=await login('peer'),admin=await login('admin'),employer=await login('employer');
    await student.goto(host+'/Account/Profile');await student.getByRole('link',{name:/CV cá nhân/}).click();
    check(new URL(student.url()).pathname==='/Student/Cv' && (await student.locator('main').innerText()).includes('Chưa có CV'),'Student reaches the empty CV feature from profile');
    await fits(student,'CV empty form');await upload(student,'BROWSER_A');
    check(await student.getByRole('link',{name:'Tải CV hiện tại',exact:true}).count()===1,'Saved CV has a working download action');
    const [download]=await Promise.all([student.waitForEvent('download'),student.getByRole('link',{name:'Tải CV hiện tại',exact:true}).click()]);
    check(download.suggestedFilename()==='CV.pdf','Browser downloads private CV with a safe filename');
    await fits(student,'Saved CV form');
    await student.goto(host+'/Student/Internships?search=Completion%20position%201');
    await student.getByRole('link',{name:'Completion position 1',exact:true}).click();
    const applyLink=student.getByRole('link',{name:'Nộp hồ sơ ứng tuyển',exact:true});await applyLink.click();
    check(await student.locator('[name="UseDefaultCv"][type="checkbox"]').count()===1,'Application offers existing default CV');
    await student.locator('[name="UseDefaultCv"][type="checkbox"]').check();await fits(student,'Application with default CV');
    await Promise.all([student.waitForURL('**/Student/Internships/Applications'),student.getByRole('button',{name:'Nộp hồ sơ',exact:true}).click()]);
    check((await student.locator('main').innerText()).includes('Completion position 1'),'Default CV application succeeds without another file upload');
    await employer.goto(host+'/Employer/Internships/Applications');
    const applicationCv=await employer.locator('a[href^="/InternshipFiles/cv/"]').first().getAttribute('href');
    check((await (await employer.request.get(host+applicationCv)).body()).toString().includes('BROWSER_A'),'Employer receives the CV selected in the submitted application');
    await student.goto(host+'/Student/Cv');await upload(student,'BROWSER_B');
    check((await (await student.request.get(host+'/Student/Cv/Download')).body()).toString().includes('BROWSER_B'),'Replacement is the current CV');
    check((await (await employer.request.get(host+applicationCv)).body()).toString().includes('BROWSER_A'),'Application keeps earlier CV after replacement');
    check((await peer.request.get(host+applicationCv)).status()===404 && (await peer.request.get(host+'/Student/Cv/Download?studentId=1')).status()===404,'Peer cannot read another Student CV');
    await admin.goto(host+'/Admin/InternshipRounds');const readiness=await admin.locator('a[href*="RoundReadiness"]').first().getAttribute('href');await admin.goto(host+readiness);
    check((await admin.locator('main').innerText()).includes('Xem trước chất lượng dữ liệu học vụ'),'Admin readiness page explains academic data and blockers');
    const internshipText=await admin.locator('main').innerText();
    check(internshipText.includes('GPA từ 2.0/4')&&internshipText.includes('Danh sách học phần chính thức')&&!internshipText.includes('nợ môn')&&internshipText.includes('Không yêu cầu tín chỉ tối thiểu'),'Internship roster explains GPA, official course-list membership and opening separately');
    await fits(admin,'Round readiness');
    await admin.locator('[name="search"]').fill('BROWSERACADEMIC');await admin.locator('[name="academic"]').selectOption('NotEnrolled');
    await Promise.all([admin.waitForURL(u=>u.searchParams.get('search')==='BROWSERACADEMIC'),admin.getByRole('button',{name:'Tìm và lọc',exact:true}).click()]);
    check(await admin.locator('tbody tr').count()===20,'Internship missing-enrollment search has twenty rows on page one');
    await fits(admin,'Filtered internship roster');await admin.getByRole('link',{name:'Trang sau',exact:true}).click();
    check(await admin.locator('tbody tr').count()===1&&new URL(admin.url()).searchParams.get('academic')==='NotEnrolled'&&new URL(admin.url()).searchParams.get('search')==='BROWSERACADEMIC','Internship pagination preserves search and academic filter');
    for(const [filter,code,reason] of [['Withdrawn','BROWSERWITHDRAWN','đã rút'],['Below','BROWSERBELOW','GPA dưới 2.0'],['Invalid','BROWSERINVALID','Chưa có GPA hợp lệ']]){
        await admin.goto(host+readiness);await admin.locator('[name="search"]').fill(code);await admin.locator('[name="academic"]').selectOption(filter);
        await Promise.all([admin.waitForURL(u=>u.searchParams.get('academic')===filter),admin.getByRole('button',{name:'Tìm và lọc',exact:true}).click()]);
        check(await admin.locator('tbody tr').count()===1&&(await admin.locator('tbody').innerText()).includes(reason),'Internship roster shows the blocking reason for '+filter);
    }
    await peer.goto(host+'/Student/Internships?search=Completion%20position%202');await peer.getByRole('link',{name:'Completion position 2',exact:true}).click();
    check((await peer.locator('main').innerText()).includes('danh sách học phần')&&await peer.getByRole('link',{name:'Nộp hồ sơ ứng tuyển',exact:true}).count()===0,'Passing GPA without official internship enrollment does not show an application action');
    const pendingPosition=new URL(peer.url()).pathname.split('/').at(-1);await peer.goto(host+'/Student/Internships/Apply/'+pendingPosition);
    check(await peer.getByRole('button',{name:'Nộp hồ sơ',exact:true}).count()===0&&(await peer.locator('main').innerText()).includes('danh sách đăng ký học phần chính thức'),'Direct application form explains missing course enrollment and has no submit action');
    await fits(peer,'Pending internship academic form');
    await admin.goto(host+'/Admin/ThesisRounds');await admin.locator('a[href*="RoundReadiness"]').first().click();await fits(admin,'Thesis readiness');
    const academicText=await admin.locator('main').innerText();
    check(academicText.includes('GPA dưới 2.0')&&academicText.includes('danh sách học phần')&&academicText.includes('Đủ điều kiện học vụ')&&!academicText.includes('nợ môn'),'Admin separates GPA categories from official course enrollment');
    await admin.locator('[name="academic"]').selectOption('Eligible');
    await Promise.all([admin.waitForURL(u=>u.searchParams.get('academic')==='Eligible'),admin.getByRole('button',{name:'Tìm và lọc',exact:true}).click()]);
    check((await admin.locator('main').innerText()).includes('Chưa có sinh viên phù hợp'),'Missing course enrollments never appear as eligible in Admin filter');
    await student.goto(host+'/Student/Thesis');
    check((await student.locator('main').innerText()).includes('Đạt điều kiện GPA')&&(await student.locator('main').innerText()).toLowerCase().includes('danh sách học phần'),'Student sees passing GPA and course-list status separately');
    await fits(student,'Student academic status');
    check([302,401,403].includes((await student.request.get(host+readiness,{maxRedirects:0})).status()),'Student cannot enter Admin readiness preview');
    await student.goto(host+'/Student/AcademicEligibility?module=Internship&roundId='+new URL(host+readiness).searchParams.get('id')+'&studentId=999');
    const own=await student.locator('main').innerText();
    check(own.includes('Điều kiện đăng ký học phần của bạn')&&!own.includes('BROWSERACADEMIC00')&&!own.includes('nợ môn'),'Student self-service exposes only the signed-in account course status');
    await fits(student,'Personal course eligibility');
    await student.keyboard.press('Tab');
    check(await student.evaluate(()=>document.activeElement!==document.body),'Self-service supports keyboard focus');
    check([302,401,403].includes((await admin.request.get(host+'/Student/AcademicEligibility',{maxRedirects:0})).status()),'Admin cannot impersonate Student self-service');

    check(own.includes('Chương trình')&&own.includes('Tổng tín chỉ hai học phần')&&own.includes('FIXTURE_PROGRAM'),'Personal eligibility displays the accepted program and course credits');
    await admin.goto(host+'/Admin/CourseEnrollments');
    check(await admin.locator('a[href="/Admin/CourseEnrollments"]').count()>0,'Admin sidebar links to the connected course preparation screen');
    await fits(admin,'Course preparation');
    const roundOption=await admin.locator('#RoundId option').filter({hasText:'Completion application round'}).getAttribute('value');
    await admin.locator('#RoundId').selectOption(roundOption);await admin.locator('#SourceReference').fill('BROWSER_TECHNICAL_SOURCE');
    await admin.locator('#InputKind').selectOption('Manual');
    check(await admin.locator('#ManualCodes').isVisible()&&!await admin.locator('#File').isEnabled(),'Manual mode enables codes and disables the unused upload field');
    const sourceCodes=Array.from({length:21},(_,i)=>'BROWSERACADEMIC'+String(i).padStart(2,'0')).concat(['BROWSERBELOW','NOT_FOUND_TECHNICAL']);
    await admin.locator('#ManualCodes').fill(sourceCodes.join('\n'));
    await Promise.all([admin.waitForURL('**/Admin/CourseEnrollments/Preview/*'),admin.getByRole('button',{name:'Xem trước đối chiếu',exact:true}).click()]);
    const previewUrl=admin.url();
    check(await admin.locator('tbody tr').count()===20&&(await admin.locator('main').innerText()).includes('Chỉ xem trước'),'Manual browser submission renders a real private preview with twenty rows');
    check(await admin.getByRole('button',{name:'Xác nhận tiếp nhận',exact:true}).count()===0,'Preparation exposes no unimplemented confirmation button');
    await fits(admin,'Course preview');await admin.getByRole('link',{name:'Trang sau',exact:true}).click();
    check(await admin.locator('tbody tr').count()===3&&(await admin.locator('tbody').innerText()).includes('BROWSERBELOW'),'Preview pagination retains low-GPA and unknown source rows');
    await admin.locator('#filter').selectOption('GpaFailed');
    await Promise.all([admin.waitForURL(u=>u.searchParams.get('filter')==='GpaFailed'),admin.getByRole('button',{name:'Tìm và lọc',exact:true}).click()]);
    check(await admin.locator('tbody tr').count()===2&&(await admin.locator('tbody').innerText()).includes('BROWSERBELOW'),'Browser GPA filter includes below-threshold and unknown accounts');
    const [previewDownload]=await Promise.all([admin.waitForEvent('download'),admin.getByRole('link',{name:'Xuất toàn bộ kết quả xem trước',exact:true}).click()]);
    check(previewDownload.suggestedFilename()==='danh-sach-xem-truoc.xlsx','Private preview export downloads through its working endpoint');
    check([302,401,403].includes((await student.request.get(previewUrl,{maxRedirects:0})).status()),'Student cannot access a private Admin preview URL');
    await admin.getByRole('link',{name:'Chuẩn bị danh sách khác',exact:true}).click();
    await admin.locator('#templateRound').selectOption(roundOption);
    const [technicalDownload]=await Promise.all([admin.waitForEvent('download'),admin.getByRole('button',{name:'Tải mẫu Excel kỹ thuật',exact:true}).click()]);
    check(technicalDownload.suggestedFilename()==='mau-ky-thuat-hoc-phan.xlsx','Browser downloads the clearly labeled technical Excel template');
    await admin.locator('#RoundId').selectOption(roundOption);await admin.locator('#SourceReference').fill('TECHNICAL_CORRUPT_FILE');
    await admin.locator('#File').setInputFiles({name:'technical.xlsx',mimeType:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',buffer:Buffer.from('not a workbook')});
    const [badExcel]=await Promise.all([admin.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname==='/Admin/CourseEnrollments/Preview'),admin.getByRole('button',{name:'Xem trước đối chiếu',exact:true}).click()]);
    check(badExcel.status()===422&&(await admin.locator('[data-preparation-errors]').innerText()).includes('chưa hợp lệ'),'Corrupt Excel renders a useful validation error without a server exception');
    check(await admin.locator('[data-preparation-errors]').evaluate(e=>e===document.activeElement),'Server validation errors receive keyboard focus');
    await fits(admin,'Course validation error');

    for(const [route,status] of [['/missing-completion-browser',404],['/Account/AccessDenied',403],['/Home/Error',500]]){
        const response=await student.goto(host+route);check(response.status()===status && await student.getByRole('link',{name:'Về trang chủ',exact:true}).count()>0,'Friendly error page preserves '+status);await fits(student,'Error '+status);}
    await student.goto(host+'/Home/Guide#thuc-tap');check((await student.locator('#internship-panel').innerText()).includes('CV mặc định'),'Guide matches the implemented CV choices');
    check(!errors.length&&!assets.length,'No JavaScript or visual-resource errors');
    process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
}catch(e){process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`);process.exitCode=1;}
finally{
    if(browser)await browser.close();
    if(child.exitCode===null){const done=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([done,new Promise(resolve=>setTimeout(resolve,10000))]);if(child.exitCode===null){child.kill();await done;}}
    if(host){const u=new URL(host);const closed=await new Promise(resolve=>{const socket=net.createConnection({host:u.hostname,port:Number(u.port)});socket.once('error',()=>resolve(true));socket.once('connect',()=>{socket.destroy();resolve(false);});socket.setTimeout(1500,()=>{socket.destroy();resolve(false);});});assert.ok(closed,'Owned host must stop');process.stdout.write('CLEANUP: Completion host stopped; port '+u.port+' released\n');}
}})();

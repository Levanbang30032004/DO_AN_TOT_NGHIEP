const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');
const root = path.resolve(__dirname, '../..');
const dll = path.join(root, 'tests/Grading.Checks/bin/Debug/net10.0/Grading.Checks.dll');
const child = spawn('dotnet', [dll, '--browser-host'], { cwd: root, stdio: ['pipe','pipe','pipe'], windowsHide: true });
let output = '', browser, hostUrl, passed = 0;
const check = (condition, message) => { assert.ok(condition, message); passed++; process.stdout.write('PASS: ' + message + '\n'); };
const numericText = text => text.replace(/,/g,'.');
const ready = new Promise((resolve,reject) => {
    const timeout = setTimeout(() => reject(new Error('Grading browser host timed out')),60000);
    child.stdout.on('data',data => { output += data.toString(); const match=output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if(match){clearTimeout(timeout);resolve(match[1]);} });
    child.stderr.on('data',data => { output += data.toString(); });
    child.once('error',reject); child.once('exit',code => {clearTimeout(timeout);reject(new Error('Host exited '+code+'\n'+output));});
});
(async()=>{
    try {
        const base=hostUrl=await ready;
        browser=await chromium.launch({channel:'chrome',headless:true});
        const errors=[], failures=[];
        let address=1;
        async function login(name){
            const context=await browser.newContext({viewport:{width:1440,height:1000},extraHTTPHeaders:{'X-Stage1-Client':'10.28.0.'+(address++)}});
            const page=await context.newPage(); page.on('pageerror',e=>errors.push(e.message));
            page.on('response',r=>{if(['script','stylesheet','font','image'].includes(r.request().resourceType())&&r.status()>=400)failures.push(r.status()+' '+r.url());});
            await page.goto(base+'/Account/Login'); await page.locator('[name="Email"]').fill(name+'@example.invalid'); await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(url=>!url.pathname.startsWith('/Account/Login')),page.getByRole('button',{name:/Đăng nhập/}).click()]); return page;
        }
        async function responsive(page,label){for(const width of [1440,768,390,320]){
            await page.setViewportSize({width,height:1000});
            check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' has no page overflow at '+width+'px');
            check(await page.locator('.gr-panel').evaluateAll(elements=>elements.every(e=>{const b=e.getBoundingClientRect();return b.left>=-1&&b.right<=innerWidth+1;})),label+' panels fit '+width+'px');
        }}
        async function subject(page,role,name,targetName='Fixture rubric Enterprise'){
            await page.goto(base+'/'+role+'/Evaluations');
            const card=page.locator('article.gr-panel').filter({has:page.getByRole('heading',{name,exact:true})});
            await card.getByRole('link',{name:'Mở đánh giá',exact:true}).click();
            await page.locator('article.gr-panel').filter({has:page.getByRole('heading',{name:targetName,exact:true})}).getByRole('link',{name:'Chọn mẫu và chấm điểm',exact:true}).click();
        }
        const employer=await login('employer');
        await subject(employer,'Employer','Fixture student');
        check(await employer.locator('#sidebar-menu li.current-page').count()===1,'Employer scoring menu highlights once');
        await employer.locator('[name="Scores[0].Score"]').fill('5.01');
        check(!(await employer.locator('[name="Scores[0].Score"]').evaluate(input=>input.checkValidity())),'Client rejects criterion score above its maximum');
        await employer.locator('[name="Scores[0].Score"]').fill('2.5'); await employer.locator('[name="Scores[1].Score"]').fill('7.5');
        check((await employer.locator('[data-grade-total]').innerText()).includes('6.50'),'Live weighted preview normalizes unequal maximum scores correctly');
        await responsive(employer,'Employer grading');
        await Promise.all([employer.waitForURL('**/Employer/Evaluations/Details/*'),employer.getByRole('button',{name:'Lưu phiếu đánh giá',exact:true}).click()]);
        const savedTotal = await employer.locator('[data-saved-total]').innerText();
        check(numericText(savedTotal).includes('6.50'),'Server persists the same 6.50 total: ' + savedTotal);
        const saved=employer.url();
        await responsive(employer,'Saved evaluation');
        const admin=await login('admin'); const rubricPage=await admin.goto(base+'/Admin/Rubrics/Create');
        assert.equal(rubricPage.status(),200,'Rubric editor HTTP status: '+(await admin.locator('body').innerText()).slice(0,2000));
        await admin.locator('[name="TemplateName"]').fill('Mẫu rubric Chrome');
        await admin.locator('[name="ModuleType"]').selectOption('Thesis'); await admin.locator('[name="EvaluatorType"]').selectOption('ThesisReviewer');
        check(await admin.locator('[name="EvaluatorType"] option[value="Enterprise"]').isDisabled(),'Rubric client limits evaluator types to the selected module');
        await admin.locator('[data-remove-criterion]').last().click();
        check(await admin.locator('[data-criterion]').count()===2,'Admin can remove and reindex criterion rows');
        await admin.locator('[data-add-criterion]').click();
        check(await admin.locator('[data-criterion]').count()===3,'Admin can add a criterion row');
        await admin.locator('[data-remove-criterion]').last().click();
        await admin.locator('[name="Criteria[0].CriteriaName"]').fill('Tiêu chí phân số'); await admin.locator('[name="Criteria[0].MaxScore"]').fill('3'); await admin.locator('[name="Criteria[0].WeightPercent"]').fill('49.94');
        await admin.locator('[name="Criteria[1].CriteriaName"]').fill('Tiêu chí bổ sung'); await admin.locator('[name="Criteria[1].WeightPercent"]').fill('50.05');
        check(!(await admin.locator('[data-rubric-form]').evaluate(form=>form.checkValidity())),'Rubric client rejects weight sum 99.99');
        await admin.locator('[name="Criteria[0].WeightPercent"]').fill('49.95');
        check(await admin.locator('[data-rubric-form]').evaluate(form=>form.checkValidity()),'Rubric client accepts weight sum exactly 100');
        await responsive(admin,'Rubric editor');
        await Promise.all([admin.waitForURL('**/Admin/Rubrics/Details/*'),admin.getByRole('button',{name:'Lưu mẫu đánh giá',exact:true}).click()]);
        check((await admin.locator('.grading-page').innerText()).includes('Mẫu rubric Chrome'),'Admin saves rubric and criterion rows through browser');
        const reviewer=await login('reviewer');
        await subject(reviewer,'Lecturer','Grading alternate','Mẫu rubric Chrome');
        await reviewer.locator('[name="Scores[0].Score"]').fill('1'); await reviewer.locator('[name="Scores[1].Score"]').fill('0');
        check((await reviewer.locator('[data-grade-total]').innerText()).includes('1.67'),'Exact-fraction client preview rounds 1.665 to 1.67');
        await Promise.all([reviewer.waitForURL('**/Lecturer/Evaluations/Details/*'),reviewer.getByRole('button',{name:'Lưu phiếu đánh giá',exact:true}).click()]);
        check(numericText(await reviewer.locator('[data-saved-total]').innerText()).includes('1.67'),'Reviewer saves exact 1.67 result on assigned group');
        const lecturer=await login('lecturer'); await lecturer.goto(base+'/Lecturer/Evaluations');
        await lecturer.locator('article.gr-panel').filter({has:lecturer.getByRole('heading',{name:'Grading group',exact:true})}).getByRole('link',{name:'Mở đánh giá',exact:true}).click();
        await lecturer.getByRole('link',{name:/Chấm cá nhân: Fixture member/}).click();
        await lecturer.locator('article.gr-panel').filter({has:lecturer.getByRole('heading',{name:'Fixture rubric ThesisSupervisor',exact:true})}).getByRole('link',{name:'Chọn mẫu và chấm điểm',exact:true}).click();
        await lecturer.locator('[name="Scores[0].Score"]').fill('4'); await lecturer.locator('[name="Scores[1].Score"]').fill('8');
        check((await lecturer.locator('[data-grade-total]').innerText()).includes('8.00'),'Supervisor can choose and grade an active individual member');
        await Promise.all([lecturer.waitForURL('**/Lecturer/Evaluations/Details/*'),lecturer.getByRole('button',{name:'Lưu phiếu đánh giá',exact:true}).click()]);
        check(numericText(await lecturer.locator('[data-saved-total]').innerText()).includes('8.00'),'Individual component score is saved separately');
        await admin.goto(base+'/Admin/Rubrics'); await admin.getByRole('link',{name:'Fixture rubric Enterprise',exact:true}).click();
        check(await admin.getByRole('link',{name:'Chỉnh sửa mẫu',exact:true}).count()===0,'Used rubric has no content-edit action');
        await Promise.all([admin.waitForResponse(r=>r.url().includes('/SetActive/')&&r.request().method()==='POST'),admin.getByRole('button',{name:'Tắt mẫu đánh giá',exact:true}).click()]);
        await admin.getByRole('status').filter({hasText:'Đã tắt mẫu'}).waitFor();
        await employer.goto(saved); check(numericText(await employer.locator('[data-saved-total]').innerText()).includes('6.50'),'Disabling used rubric preserves saved score display');
        const student=await login('student'); await student.goto(base+'/Student/Results');
        check(await student.locator('[data-saved-total], [data-grade-form], .gr-saved-score').count()===0 && (await student.locator('.grading-page').innerText()).includes('Chưa có kết quả'),'Student receives publication notice without numeric evaluations');
        await responsive(student,'Student results boundary');
        const denied=await student.request.get(saved,{maxRedirects:0}); check([302,401,403].includes(denied.status()),'Direct evaluation URL cannot bypass Student authorization');
        await admin.goto(base+'/Admin/Evaluations');
        check(await admin.locator('.gr-saved-score').count()>=3,'Admin can inspect component results across evaluator roles');
        check(errors.length===0 && failures.length===0,'No JavaScript errors or failed visual assets');
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch(error){process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`);process.exitCode=1;}
    finally{
        if(browser)await browser.close();
        if(child.exitCode===null){const exited=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([exited,new Promise(resolve=>setTimeout(resolve,10000))]);}
        if(child.exitCode===null)child.kill();
        if(hostUrl){const u=new URL(hostUrl);const released=await new Promise(resolve=>{const socket=net.createConnection({host:u.hostname,port:Number(u.port)});socket.once('error',()=>resolve(true));socket.once('connect',()=>{socket.destroy();resolve(false);});socket.setTimeout(1500,()=>{socket.destroy();resolve(false);});});assert.ok(released,'Owned test port must be released');process.stdout.write('CLEANUP: grading test host stopped; port '+u.port+' released\n');}
    }
})();

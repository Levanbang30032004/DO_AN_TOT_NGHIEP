const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');
const child = spawn('dotnet', [path.join(__dirname, 'bin/Debug/net10.0/ThesisTopics.Checks.dll'), '--browser-host'], {
    cwd: path.resolve(__dirname, '../..'), stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true
});
let output = '', passed = 0, browser, hostUrl;
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
const ready = new Promise((resolve, reject) => {
    const timeout = setTimeout(() => reject(new Error('Topic browser host timed out')), 60000);
    child.stdout.on('data', data => { output += data.toString(); const match = output.match(/TOPICS_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (match) { clearTimeout(timeout); resolve(match[1]); } });
    child.stderr.on('data', data => { output += data.toString(); });
    child.once('error', reject);
    child.once('exit', code => { clearTimeout(timeout); reject(new Error('Host exited ' + code + '\n' + output)); });
});

(async () => {
    try {
        const base = hostUrl = await ready;
        browser = await chromium.launch({ channel: 'chrome', headless: true });
        const errors = [], assetFailures = [];
        async function signedIn(name, ip) {
            const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': ip } });
            const page = await context.newPage();
            page.on('pageerror', error => errors.push(error.message));
            page.on('response', response => { if (['stylesheet', 'script', 'font', 'image'].includes(response.request().resourceType()) && response.status() >= 400) assetFailures.push(response.status()); });
            await page.goto(base + '/Account/Login');
            await page.locator('[name="Email"]').fill(name + '@example.invalid');
            await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
            return page;
        }
        async function responsive(page, label, selector = '.topic-panel') {
            for (const width of [1440, 768, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), label + ' no horizontal overflow at ' + width + 'px');
                check(await page.locator(selector).evaluateAll(elements => elements.every(element => { const b = element.getBoundingClientRect(); return b.left >= -1 && b.right <= innerWidth + 1; })), label + ' panels fit the viewport at ' + width + 'px');
            }
        }
        const lecturer = await signedIn('lecturer', '10.26.0.1');
        await lecturer.goto(base + '/Lecturer/ThesisTopics');
        check(await lecturer.locator('#sidebar-menu li.current-page').count() === 1 && (await lecturer.locator('#sidebar-menu li.current-page').innerText()).includes('Đề tài đề xuất'), 'Lecturer menu highlights the topic workflow alone');
        await lecturer.getByRole('link', { name: 'Đề xuất đề tài', exact: true }).click();
        await lecturer.locator('[name="ThesisRoundId"]').selectOption({ label: 'Topic own round' });
        check(await lecturer.locator('[name="MaxStudentsPerGroup"]').getAttribute('max') === '3', 'Selecting a round updates its group-size limit');
        await lecturer.locator('[name="Title"]').fill('Đề tài kiểm thử Chrome');
        await lecturer.locator('[name="Description"]').fill('Phạm vi đề tài kiểm thử trên trình duyệt.');
        await lecturer.locator('[name="Requirements"]').fill('Yêu cầu thực hiện của đề xuất.');
        await lecturer.locator('[name="Technologies"]').fill('ASP.NET Core MVC, SQL Server');
        await lecturer.locator('[name="MaxGroupCount"]').fill('2');
        await lecturer.locator('[name="MaxStudentsPerGroup"]').fill('3');
        await responsive(lecturer, 'Proposal form');
        await Promise.all([lecturer.waitForURL('**/Lecturer/ThesisTopics/Details/*'), lecturer.getByRole('button', { name: 'Gửi đề xuất', exact: true }).click()]);
        check(await lecturer.locator('.topic-status').innerText() === 'Chờ duyệt', 'Lecturer proposal persists as Pending');
        const lecturerDetails = lecturer.url();
        await responsive(lecturer, 'Lecturer details');
        const admin = await signedIn('admin', '10.26.0.2');
        await admin.goto(base + '/Admin/ThesisTopics');
        check(await admin.locator('#sidebar-menu li.current-page').count() === 1 && (await admin.locator('#sidebar-menu li.current-page').innerText()).includes('Đề tài khóa luận'), 'Admin menu highlights the topic workflow alone');
        await responsive(admin, 'Admin topic cards', '.topic-card');
        await admin.getByRole('link', { name: 'Đề tài kiểm thử Chrome', exact: true }).click();
        const adminDetails = admin.url();
        await admin.locator('[name="Decision"][value="Rejected"]').check();
        check(await admin.locator('#Note').evaluate(input => input.required && !input.checkValidity()), 'Rejection requires a reason in the browser');
        await admin.locator('#Note').fill('Bổ sung phạm vi nghiên cứu.');
        await Promise.all([admin.waitForResponse(response => response.url().includes('/Review/') && response.request().method() === 'POST'), admin.getByRole('button', { name: 'Lưu kết quả xét duyệt' }).click()]);
        await admin.getByRole('status').filter({ hasText: 'Đã từ chối đề tài' }).waitFor();
        check(await admin.locator('.topic-status').innerText() === 'Từ chối', 'Admin rejection is saved');
        await lecturer.goto(lecturerDetails);
        check((await lecturer.locator('.topic-copy').allTextContents()).some(text => text.includes('Bổ sung phạm vi nghiên cứu.')), 'Lecturer can read Admin rejection feedback');
        await lecturer.getByRole('link', { name: 'Chỉnh sửa và gửi lại', exact: true }).click();
        await lecturer.locator('[name="Title"]').fill('Đề tài Chrome cập nhật');
        await lecturer.locator('[name="Description"]').fill('Phạm vi đã điều chỉnh theo phản hồi.');
        await Promise.all([lecturer.waitForURL('**/Lecturer/ThesisTopics/Details/*'), lecturer.getByRole('button', { name: 'Lưu và gửi lại' }).click()]);
        check(await lecturer.locator('.topic-status').innerText() === 'Chờ duyệt', 'Revised rejected proposal returns to Pending');
        await admin.goto(adminDetails);
        await admin.locator('[name="Decision"][value="Approved"]').check();
        await admin.locator('#Note').fill('Phạm vi phù hợp.');
        await responsive(admin, 'Admin review');
        await Promise.all([admin.waitForResponse(response => response.url().includes('/Review/') && response.request().method() === 'POST'), admin.getByRole('button', { name: 'Lưu kết quả xét duyệt' }).click()]);
        await admin.getByRole('status').filter({ hasText: 'Đã duyệt đề tài' }).waitFor();
        check(await admin.locator('.topic-status').innerText() === 'Đã duyệt' && await admin.locator('[data-topic-review]').count() === 0, 'Approved proposal has no repeated review form');
        await lecturer.goto(lecturerDetails);
        check(await lecturer.locator('.topic-status').innerText() === 'Đã duyệt' && await lecturer.getByRole('link', { name: /Cập nhật đề xuất|Chỉnh sửa và gửi lại/ }).count() === 0, 'Lecturer sees approval and cannot edit approved content');
        check(errors.length === 0 && assetFailures.length === 0, 'Workflow has no JavaScript errors or failed visual assets');
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch (error) { process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1; }
    finally {
        if (browser) await browser.close();
        if (child.exitCode === null) { const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n'); await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]); }
        if (child.exitCode === null) child.kill();
        if (hostUrl) {
            const url = new URL(hostUrl);
            const released = await new Promise(resolve => { const socket = net.createConnection({ host: url.hostname, port: Number(url.port) }); socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); }); socket.setTimeout(1500, () => { socket.destroy(); resolve(false); }); });
            assert.ok(released, 'Owned topic test port must be released');
            process.stdout.write('CLEANUP: owned topic browser host stopped; port ' + url.port + ' released\n');
        }
    }
})();

const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');
const root = path.resolve(__dirname, '../..');
const dll = process.env.FINAL_RESULTS_CHECK_DLL || path.join(root, 'tests/FinalResults.Checks/bin/Debug/net10.0/FinalResults.Checks.dll');
const child = spawn('dotnet', [dll, '--browser-host'], { cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
let output = '', browser, hostUrl, passed = 0;
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
const ready = new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Final results host timeout')), 60000);
    child.stdout.on('data', data => { output += data.toString(); const match = output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (match) { clearTimeout(timer); resolve(match[1]); } });
    child.stderr.on('data', data => output += data.toString());
    child.once('error', reject);
    child.once('exit', code => { clearTimeout(timer); reject(new Error('Host exited ' + code + '\n' + output)); });
});
(async () => {
    try {
        const base = hostUrl = await ready;
        browser = await chromium.launch({ channel: 'chrome', headless: true });
        const errors = [], assets = [];
        let address = 1;
        async function login(name) {
            const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': '10.31.0.' + address++ } });
            const page = await context.newPage();
            page.on('pageerror', e => errors.push(e.message));
            page.on('response', r => { if (['script', 'stylesheet', 'font', 'image'].includes(r.request().resourceType()) && r.status() >= 400) assets.push(r.status() + ' ' + r.url()); });
            await page.goto(base + '/Account/Login');
            await page.locator('[name="Email"]').fill(name + '@example.invalid');
            await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(u => !u.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
            return page;
        }
        async function responsive(page, label) {
            for (const width of [1440, 768, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), label + ' fits ' + width + 'px');
            }
            await page.setViewportSize({ width: 1440, height: 1000 });
        }
        async function publish(page) {
            await Promise.all([page.waitForResponse(r => r.request().method() === 'POST' && r.url().includes('/Publish/')), page.locator('[data-publish-result]').click()]);
            await page.getByRole('status').filter({ hasText: 'Đã xác nhận công bố' }).waitFor();
        }
        const admin = await login('admin'), second = await login('admin2'), student = await login('student'), peer = await login('peer');
        await student.goto(base + '/Student/Results');
        check((await student.locator('.grading-page').innerText()).includes('Chưa có kết quả') && !await student.locator('[data-published-final]').count(), 'Unpublished Student list contains no numeric results');
        await admin.goto(base + '/Admin/FinalResults');
        await responsive(admin, 'Admin result list');
        const own = admin.locator('[data-result-row]').filter({ hasText: 'STUDENT' });
        const previewUrl = new URL(await own.getByRole('link', { name: 'Xem trước' }).getAttribute('href'), base).href;
        const id = previewUrl.split('/').pop(), resultUrl = base + '/Student/Results/Internship/' + id;
        check((await student.request.get(resultUrl)).status() === 404 && (await student.request.get(resultUrl + '/Download')).status() === 404, 'Direct unpublished detail and Excel URLs are denied');
        await admin.goto(previewUrl); await second.goto(previewUrl);
        check((await admin.locator('[data-final-preview]').innerText()).includes('7,20') && await admin.locator('[data-published-component]').count() === 2, 'Internship preview shows 60/40 final and exactly two sheets');
        await responsive(admin, 'Admin publication preview');
        const stale = { Token: await second.locator('[name="Token"]').inputValue(), __RequestVerificationToken: await second.locator('form').first().locator('[name="__RequestVerificationToken"]').inputValue() };
        await publish(admin);
        check(!await admin.locator('[data-publish-result]').count() && await admin.locator('[name="Reason"]').count() === 1, 'Published UI requires withdrawal before replacing a result');
        const conflict = await second.request.post(base + '/Admin/FinalResults/Publish/Internship/' + id, { form: stale, maxRedirects: 0 });
        check(conflict.status() === 409, 'Second Admin stale confirmation is rejected in Chrome');
        await student.goto(resultUrl);
        check((await student.locator('[data-published-final]').innerText()).includes('7,20'), 'Student sees own confirmed final');
        check(await student.locator('[data-published-component]').count() === 2 && !await student.locator('script').filter({ hasText: 'memory comment' }).count(), 'Student gets two selected sheets and encoded comment text');
        await responsive(student, 'Student published result');
        const excel = await student.request.get(resultUrl + '/Download'); const bytes = await excel.body();
        check(excel.status() === 200 && bytes.subarray(0, 2).toString() === 'PK' && excel.headers()['cache-control'].includes('no-store'), 'Own Excel downloads as XLSX without caching');
        check((await peer.request.get(resultUrl)).status() === 404 && (await peer.request.get(resultUrl + '/Download')).status() === 404, 'Peer cannot read or download another Student result');
        check([302, 401, 403].includes((await student.request.get(previewUrl, { maxRedirects: 0 })).status()), 'Student cannot enter Admin preview');
        await admin.locator('[name="Reason"]').fill('Chrome synthetic correction review');
        await Promise.all([admin.waitForResponse(r => r.request().method() === 'POST' && r.url().includes('/Withdraw/')), admin.getByRole('button', { name: 'Thu hồi công bố kết quả này', exact: true }).click()]);
        await admin.getByRole('status').filter({ hasText: 'Đã thu hồi công bố' }).waitFor();
        check((await student.request.get(resultUrl)).status() === 404 && (await student.request.get(resultUrl + '/Download')).status() === 404, 'Withdrawal revokes direct Student URLs immediately');
        await student.goto(base + '/Student/Results');
        check(!await student.getByRole('link', { name: 'Xem điểm và hai phiếu thành phần' }).count(), 'Withdrawn result disappears from Student list');
        await publish(admin);
        check((await admin.locator('.rp-panel').filter({ has: admin.getByRole('heading', { name: 'Lịch sử công bố gần nhất' }) }).innerText()).includes('Chrome synthetic correction review'), 'Republish preserves withdrawal reason in history');
        await student.goto(base + '/Student/Results');
        check(await student.getByRole('link', { name: 'Xem điểm và hai phiếu thành phần' }).count() === 1, 'Fresh confirmation restores one Student result');
        await admin.goto(base + '/Admin/FinalResults?Module=Thesis');
        const thesisRow = admin.locator('[data-result-row]').filter({ hasText: 'STUDENT' });
        const thesisPreview = new URL(await thesisRow.getByRole('link', { name: 'Xem trước' }).getAttribute('href'), base).href;
        await admin.goto(thesisPreview);
        check((await admin.locator('[data-final-preview]').innerText()).includes('7,50'), 'Thesis preview prefers own individual sheet with 50/50 weights');
        await publish(admin);
        await student.goto(base + '/Student/Results/Thesis/' + thesisPreview.split('/').pop());
        check((await student.locator('[data-published-final]').innerText()).includes('7,50') && !(await student.locator('.reporting-page').innerText()).includes('PEER_PRIVATE_COMMENT'), 'Published thesis protects another member personal sheet');
        await responsive(student, 'Student thesis result');
        await admin.goto(base + '/Admin/FinalResults');
        const missing = admin.locator('[data-result-row]').filter({ hasText: 'PEER' });
        await missing.getByRole('link', { name: 'Xem trước' }).click();
        check(!await admin.locator('[data-publish-result]').count() && (await admin.locator('.reporting-page').innerText()).includes('Thiếu phiếu'), 'Missing-component preview cannot publish');
        check(errors.length === 0 && assets.length === 0, 'No JavaScript errors or failed visual assets');
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch (error) { process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1; }
    finally {
        if (browser) await browser.close();
        if (child.exitCode === null) {
            const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n');
            await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
        }
        if (child.exitCode === null) child.kill();
        if (hostUrl) {
            const u = new URL(hostUrl);
            const released = await new Promise(resolve => { const socket = net.createConnection({ host: u.hostname, port: Number(u.port) }); socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); }); socket.setTimeout(1500, () => { socket.destroy(); resolve(false); }); });
            assert.ok(released, 'Owned final-results host must stop');
            process.stdout.write('CLEANUP: final-results host stopped; port ' + u.port + ' released\n');
        }
    }
})();

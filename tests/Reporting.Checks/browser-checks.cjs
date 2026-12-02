const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const net = require('node:net');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '../..');
const child = spawn('dotnet', [path.join(root, 'tests/Reporting.Checks/bin/Debug/net10.0/Reporting.Checks.dll'), '--browser-host'], {cwd: root, windowsHide: true, stdio: ['pipe', 'pipe', 'pipe']});
let output = '', browser, base, passed = 0;
const check = (condition, message) => { assert.ok(condition, message); passed++; process.stdout.write('PASS: ' + message + '\n'); };
const ready = new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Reporting browser host timeout\n' + output)), 60000);
    child.stdout.on('data', data => { output += data; const match = output.match(/REPORTING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (match) { clearTimeout(timer); resolve(match[1]); } });
    child.stderr.on('data', data => { output += data; });
    child.once('error', reject); child.once('exit', code => { clearTimeout(timer); reject(new Error('Host exited ' + code + '\n' + output)); });
});
(async () => {
    try {
        base = await ready; browser = await chromium.launch({ channel: 'chrome', headless: true });
        const errors = [], assets = []; let address = 1;
        async function login(name) {
            const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': '10.29.0.' + address++ } });
            const page = await context.newPage(); page.on('pageerror', e => errors.push(e.message));
            page.on('response', r => { if (['script', 'stylesheet', 'image', 'font'].includes(r.request().resourceType()) && r.status() >= 400) assets.push(r.status() + ' ' + r.url()); });
            await page.goto(base + '/Account/Login'); await page.locator('[name=Email]').fill(name + '@example.invalid'); await page.locator('[name=Password]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]); return page;
        }
        async function responsive(page, label) {
            for (const width of [1440, 768, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), label + ' fits viewport at ' + width + 'px');
                check(await page.locator('.rp-panel,.rp-metric').evaluateAll(nodes => nodes.every(e => { const b = e.getBoundingClientRect(); return b.left >= -1 && b.right <= innerWidth + 1; })), label + ' cards fit at ' + width + 'px');
            }
        }
        const student = await login('student'); await student.locator('.notice-badge').click(); await student.getByRole('link', { name: 'Xem tất cả thông báo', exact: true }).click();
        check(new URL(student.url()).pathname === '/Notifications', 'Bell opens current account inbox');
        check(await student.locator('.notice-item').count() === 20, 'Notification first page shows 20 records');
        check((await student.locator('.notice-badge').getAttribute('aria-label')).includes('26 chưa đọc'), 'Unread badge has a contextual accessible name');
        check(await student.locator('.notice-item').first().getByRole('link').count() === 0, 'Unsafe historical notification URL is not rendered');
        check((await student.locator('.notice-item').first().innerText()).includes('<script>fixture-unsafe</script>'), 'Notification content displays encoded text');
        await responsive(student, 'Notification list'); await student.setViewportSize({ width: 1440, height: 1000 });
        await student.getByRole('link', { name: 'Sau', exact: true }).click();
        check(await student.locator('.notice-item').count() === 6, 'Next notification page preserves server paging');
        await Promise.all([student.waitForResponse(r => r.request().method() === 'POST' && r.url().includes('/Notifications/Read/')), student.locator('.notice-item').last().getByRole('button', { name: 'Đánh dấu đã đọc' }).click()]);
        await student.locator('[data-notice-status]').filter({ hasText: 'Đã cập nhật' }).waitFor();
        check((await student.locator('.notice-badge').getAttribute('aria-label')).includes('25 chưa đọc'), 'Mark-read updates header unread count');
        check((await student.locator('.notice-item').last().innerText()).includes('Đã đọc'), 'Successful mark-read is visible on same page');
        await student.getByRole('link', { name: 'Chỉ xem chưa đọc' }).click();
        check(await student.locator('.notice-item').count() === 20 && await student.locator('.notice-item:not(.notice-unread)').count() === 0, 'Unread-only filter shows unread items');
        const admin = await login('admin'); await admin.goto(base + '/Admin/Reports');
        check((await admin.locator('.rp-data-notice').innerText()).includes('Số liệu được tổng hợp từ dữ liệu đang quản lý trong hệ thống'), 'Report identifies the data source and access scope');
        check(await admin.locator('.rp-metric').count() >= 20, 'Dashboard shows live aggregated metrics');
        await responsive(admin, 'Statistics dashboard'); await admin.setViewportSize({ width: 1440, height: 1000 });
        await admin.locator('#Kind').selectOption('Groups');
        check((await admin.locator('#Status option').allTextContents()).includes('Chưa ghép'), 'Report type refreshes applicable status options');
        await admin.locator('#Status').selectOption('Unmatched');
        await Promise.all([admin.waitForURL(url => url.searchParams.get('Kind') === 'Groups'), admin.getByRole('button', { name: 'Áp dụng bộ lọc' }).click()]);
        check(await admin.locator('[data-report-row]').count() === 20, 'Report list pages on server');
        const exportUrl = new URL(await admin.locator('[data-report-export]').getAttribute('href'), base);
        check(exportUrl.searchParams.get('Kind') === 'Groups' && exportUrl.searchParams.get('Status') === 'Unmatched', 'Excel link carries applied report type and status');
        await admin.getByRole('link', { name: 'Sau', exact: true }).click();
        check(new URL(admin.url()).searchParams.get('Status') === 'Unmatched' && await admin.locator('[data-report-row]').count() === 5, 'Report page two preserves filter and remaining records');
        for (const kind of ['Placements', 'Groups', 'Progress', 'Evaluations']) {
            await admin.goto(base + '/Admin/Reports?Kind=' + kind);
            const downloadPromise = admin.waitForEvent('download'); await admin.locator('[data-report-export]').click(); const download = await downloadPromise;
            check(download.suggestedFilename() === 'Bao-cao-' + kind + '.xlsx' && await download.failure() === null, 'Admin downloads Excel: ' + kind);
            if (kind === 'Progress' || kind === 'Evaluations') await responsive(admin, kind + ' report');
        }
        await admin.goto(base + '/Admin/Reports?Kind=Placements&Status=Completed');
        check((await admin.locator('.rp-empty').innerText()).includes('Không có dữ liệu phù hợp'), 'Empty filter has a useful empty state');
        const teacher = await login('lecturer'); await teacher.goto(base + '/Notifications');
        check(await teacher.locator('.notice-item').count() === 0, 'Empty instructor inbox shows no other account data');
        await responsive(teacher, 'Empty inbox');
        const employer = await login('employer'); await employer.goto(base + '/Notifications');
        check(await employer.locator('.notice-item').count() === 0, 'Employer inbox is isolated');
        for (const rolePage of [student, teacher, employer]) {
            const denied = await rolePage.request.get(base + '/Admin/Reports/Export?Kind=Evaluations', { maxRedirects: 0 });
            check([302, 401, 403].includes(denied.status()), 'Direct Excel URL enforces Admin role');
        }
        await student.goto(base + '/Student/Results');
        check(await student.locator('[data-saved-total], .gr-saved-score').count() === 0, 'Student cannot see unpublished component results');
        check(errors.length === 0 && assets.length === 0, 'No JavaScript exceptions or failed visual assets: ' + JSON.stringify({ errors, assets }));
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch (e) { process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`); process.exitCode = 1; }
    finally {
        if (browser) await browser.close();
        if (child.exitCode === null) { const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n'); await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]); }
        if (child.exitCode === null) child.kill();
        if (base) { const u = new URL(base); const released = await new Promise(resolve => { const socket = net.createConnection({ host: u.hostname, port: Number(u.port) }); socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); }); socket.setTimeout(1500, () => { socket.destroy(); resolve(false); }); }); assert.ok(released, 'Owned test port must be released'); process.stdout.write('CLEANUP: reporting host stopped; port ' + u.port + ' released\n'); }
    }
})();

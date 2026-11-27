const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const net = require('node:net');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '../..');
const child = spawn('dotnet', [path.join(root, 'tests/Notifications.Checks/bin/Debug/net10.0/Notifications.Checks.dll'), '--browser-host'], { cwd: root, windowsHide: true, stdio: ['pipe', 'pipe', 'pipe'] });
let output = '', base, browser, secondBrowser, passed = 0;
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
const ready = new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Notification host timeout\n' + output)), 60000);
    child.stdout.on('data', d => { output += d; const match = output.match(/REPORTING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (match) { clearTimeout(timer); resolve(match[1]); } });
    child.stderr.on('data', d => { output += d; }); child.once('error', reject); child.once('exit', code => { clearTimeout(timer); reject(new Error('Host exit ' + code + '\n' + output)); });
});
(async () => {
    try {
        base = await ready; browser = await chromium.launch({ channel: 'chrome', headless: true }); secondBrowser = await chromium.launch({ channel: 'chrome', headless: true });
        const errors = [], assets = []; let address = 1;
        async function login(name, instance = browser) {
            const context = await instance.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': '10.30.0.' + address++ } });
            await context.addInitScript(() => {
                let value; window.__notificationSignals = [];
                Object.defineProperty(window, 'signalR', { configurable: true, get: () => value, set(next) {
                    value = next; const build = next.HubConnectionBuilder.prototype.build;
                    next.HubConnectionBuilder.prototype.build = function () {
                        const connection = build.call(this), on = connection.on.bind(connection); window.__notificationConnection = connection;
                        connection.on = (method, handler) => on(method, (...args) => { window.__notificationSignals.push({ method, args }); return handler(...args); });
                        return connection;
                    };
                } });
            });
            const page = await context.newPage(); page.on('pageerror', e => errors.push(e.message));
            page.on('response', r => { if (['script', 'stylesheet', 'font', 'image'].includes(r.request().resourceType()) && r.status() >= 400) assets.push(r.status() + ' ' + r.url()); });
            await page.goto(base + '/Account/Login'); await page.locator('[name=Email]').fill(name + '@example.invalid'); await page.locator('[name=Password]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
            return page;
        }
        async function connected(page) { await page.waitForFunction(() => window.__notificationConnection && window.__notificationConnection.state === 'Connected', null, { timeout: 25000 }); }
        const badge = async page => Number(await page.locator('[data-notice-count]').innerText());
        async function count(page, value) { await page.waitForFunction(expected => Number(document.querySelector('[data-notice-count]').textContent) === expected, value, { timeout: 20000 }); }
        async function responsive(page, label, dropdown = false) {
            for (const width of [1440, 768, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), label + ' page fits ' + width + 'px');
                if (dropdown) { const b = await page.locator('.notice-dropdown').boundingBox(); check(b && b.x >= -1 && b.x + b.width <= width + 1, label + ' dropdown fits ' + width + 'px'); }
            }
        }
        const admin = await login('admin'); await admin.goto(base + '/Notifications'); await connected(admin);
        const member = await login('member', secondBrowser); await member.goto(base + '/Notifications'); await connected(member);
        const mirror = await login('member'); await mirror.goto(base + '/Notifications'); await connected(mirror);
        const tab = await member.context().newPage(); await tab.goto(base + '/Notifications'); await connected(tab);
        const outside = await login('student2'); await outside.goto(base + '/Notifications'); await connected(outside);
        const employer = await login('employer'); await connected(employer);
        check(admin.context() !== member.context(), 'Admin and Student use separate Chrome instances and cookie profiles');
        check(await badge(admin) === 0 && await badge(member) === 0, 'Fresh recipient inboxes begin empty');
        const outsideCount = await badge(outside), memberSignals = await member.evaluate(() => window.__notificationSignals.length);
        await employer.goto(base + '/Employer/Internships/Create');
        const rounds = await employer.locator('[name=RoundId] option').evaluateAll(options => options.filter(o => o.value).map(o => o.value)); await employer.locator('[name=RoundId]').selectOption(rounds[0]);
        const title = 'Tin tuyển Chrome thông báo'; await employer.locator('[name=Title]').fill(title); await employer.locator('[name=Description]').fill('Fixture browser description'); await employer.locator('[name=Requirements]').fill('Fixture requirements'); await employer.locator('[name=Quota]').fill('5');
        await Promise.all([employer.waitForURL(url => url.pathname === '/Employer/Internships'), employer.getByRole('button', { name: 'Gửi Admin duyệt', exact: true }).click()]);
        await count(admin, 1);
        check((await admin.locator('[data-notice-list]').innerText()).includes('Tin tuyển thực tập chờ duyệt'), 'Employer submission reaches Admin live without reloading inbox');
        check(await badge(member) === 0 && await member.evaluate(() => window.__notificationSignals.length) === memberSignals, 'Pending position emits no Student signal or notification');
        await admin.goto(base + '/Admin/InternshipRounds/Positions');
        const row = admin.getByRole('row').filter({ has: admin.getByRole('link', { name: title, exact: true }) });
        await Promise.all([admin.waitForResponse(r => r.request().method() === 'POST' && r.url().includes('/ReviewPosition/')), row.getByRole('button', { name: 'Duyệt tin', exact: true }).click()]);
        await count(member, 1);
        await member.waitForFunction(() => document.querySelector('[data-notice-list]').textContent.includes('Có tin tuyển thực tập mới phù hợp'));
        await count(mirror, 1); await count(tab, 1);
        check((await member.locator('[data-notice-list]').innerText()).includes('Có tin tuyển thực tập mới phù hợp'), 'Approved position appears live in correct Student inbox');
        check(await badge(mirror) === 1 && await badge(tab) === 1, 'Same account receives realtime in two Chrome instances and a second tab');
        check(await member.locator('[data-notice-toast]').isVisible(), 'New persisted notification produces toast');
        check(await badge(outside) === outsideCount, 'Student in another department gets no position notification');
        check(await member.evaluate(() => window.__notificationSignals.some(s => s.method === 'NotificationsChanged') && window.__notificationSignals.every(s => s.args.length === 0)), 'SignalR sends only private invalidation, without notification content');
        await member.locator('[data-notice-toggle]').click();
        check(await member.locator('.notice-dropdown').isVisible(), 'Bell opens latest-notification dropdown');
        check((await member.locator('[data-notice-latest]').innerText()).includes('Có tin tuyển thực tập mới phù hợp'), 'Dropdown synchronizes latest server data');
        await responsive(member, 'Student notification center', true); await member.setViewportSize({ width: 1440, height: 1000 });
        await member.keyboard.press('Escape'); check(!(await member.locator('.notice-dropdown').isVisible()), 'Escape closes dropdown');
        await member.locator('.notice-item').first().getByRole('button', { name: 'Đánh dấu đã đọc', exact: true }).click(); await count(member, 0);
        await member.waitForFunction(() => document.querySelectorAll('.notice-unread').length === 0);
        await count(mirror, 0); await count(tab, 0);
        await tab.waitForFunction(() => document.querySelectorAll('.notice-unread').length === 0);
        check((await member.locator('.notice-item').first().innerText()).includes('Đã đọc'), 'Read state updates without page reload');
        check(await badge(mirror) === 0 && await tab.locator('.notice-unread').count() === 0, 'Read state synchronizes between browsers and tabs');
        await member.locator('.notice-item').first().getByRole('button', { name: 'Đánh dấu chưa đọc', exact: true }).click(); await count(member, 1);
        await member.waitForFunction(() => document.querySelectorAll('.notice-unread').length === 1);
        check((await member.locator('.notice-item').first().innerText()).includes('Chưa đọc'), 'Mark unread updates badge and inbox');
        await member.locator('header').filter({ has: member.getByRole('heading', { name: 'Thông báo của tôi', exact: true }) }).getByRole('button', { name: 'Đánh dấu tất cả đã đọc' }).click(); await count(member, 0);
        await member.waitForFunction(() => document.querySelectorAll('.notice-unread').length === 0);
        check(await member.locator('.notice-unread').count() === 0, 'Read all updates own rows');
        await member.context().setOffline(true); await member.evaluate(() => window.__notificationConnection.stop());
        await admin.goto(base + '/Admin/Notifications/Create'); await admin.locator('[name=Title]').fill('Thông báo chung khi offline'); await admin.locator('[name=Message]').fill('<script>fixture text only</script>'); await admin.locator('[name=Audience]').selectOption('Student'); await admin.locator('[name=Url]').selectOption('/Home/Guide');
        await responsive(admin, 'Admin composer'); await admin.setViewportSize({ width: 1440, height: 1000 });
        await admin.getByRole('button', { name: 'Xem trước và đếm người nhận' }).click();
        check((await admin.locator('.rp-panel').innerText()).includes('<script>fixture text only</script>') && await admin.locator('.rp-panel script').count() === 0, 'Preview encodes admin content');
        check(await badge(member) === 0, 'Preview does not send to offline recipient');
        const confirmation = await admin.locator('[name=Token]').inputValue();
        await responsive(admin, 'Broadcast preview'); await admin.setViewportSize({ width: 1440, height: 1000 });
        await admin.locator('[data-broadcast-send]').click(); await admin.waitForURL(url => url.pathname === '/Admin/Notifications');
        check((await admin.locator('[role=status]').filter({ hasText: 'Đã gửi' }).innerText()).includes('Đã gửi'), 'Admin confirmation persists broadcast and receipt');
        await member.context().setOffline(false); await connected(member); await count(member, 1);
        await member.waitForFunction(() => document.querySelector('[data-notice-list]').textContent.includes('Thông báo chung khi offline'));
        check((await member.locator('[data-notice-list]').innerText()).includes('Thông báo chung khi offline'), 'Offline recipient receives stored broadcast after reconnect without reload');
        check(await member.locator('.notice-item script').count() === 0, 'Realtime/inbox render never executes notification content');
        const csrf = await admin.locator('[name=__RequestVerificationToken]').first().inputValue();
        const repeated = await admin.request.post(base + '/Admin/Notifications/Send', { form: { Token: confirmation, __RequestVerificationToken: csrf }, maxRedirects: 0 });
        check(repeated.status() === 302, 'Repeated signed confirmation returns existing receipt');
        await member.reload(); await connected(member); check(await badge(member) === 1, 'Stored unread notification survives full browser page restart without duplication');
        const before = await badge(member); await admin.goto(base + '/Admin/Notifications/Create'); await admin.locator('[name=Title]').fill('Rejected private link'); await admin.locator('[name=Message]').fill('Fixture'); await admin.locator('[name=Audience]').selectOption('All'); await admin.locator('[name=Url]').selectOption('/Student/Internships');
        // The select intentionally offers only shared choices plus role-specific list links.
        await admin.getByRole('button', { name: 'Xem trước và đếm người nhận' }).click();
        check((await admin.locator('[role=alert]').innerText()).includes('Chỉ dùng liên kết chung'), 'Wrong audience link is rejected before sending'); check(await badge(member) === before, 'Rejected operation creates no new notification or unread count');
        const lecturer = await login('lecturer'); await lecturer.goto(base + '/Notifications'); await connected(lecturer); await lecturer.locator('[data-notice-toggle]').click(); await responsive(lecturer, 'Lecturer notification center', true);
        await employer.goto(base + '/Notifications'); await connected(employer); await employer.locator('[data-notice-toggle]').click(); await responsive(employer, 'Employer notification center', true);
        await admin.goto(base + '/Admin/Notifications'); await responsive(admin, 'Admin notification history');
        const forbidden = await member.request.get(base + '/Admin/Notifications', { maxRedirects: 0 }); check([302,401,403].includes(forbidden.status()), 'Student cannot enter broadcast administration');
        await member.goto(base + '/Student/Results'); check(await member.locator('[data-saved-total], .gr-saved-score').count() === 0, 'Notifications never open unpublished scores');
        check(errors.length === 0 && assets.length === 0, 'No JavaScript exceptions or failed visual assets: ' + JSON.stringify({ errors, assets }));
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch(e) { process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${e.stack}\n`); process.exitCode = 1; }
    finally {
        if (secondBrowser) await secondBrowser.close(); if (browser) await browser.close();
        if(child.exitCode===null){const exited=new Promise(resolve=>child.once('exit',resolve));child.stdin.end('STOP\n');await Promise.race([exited,new Promise(resolve=>setTimeout(resolve,10000))]);}
        if(child.exitCode===null){const exited=new Promise(resolve=>child.once('exit',resolve));child.kill();await Promise.race([exited,new Promise(resolve=>setTimeout(resolve,3000))]);}
        if(base){const u=new URL(base);const released=await new Promise(resolve=>{const socket=net.createConnection({host:u.hostname,port:Number(u.port)});socket.once('error',()=>resolve(true));socket.once('connect',()=>{socket.destroy();resolve(false);});socket.setTimeout(1500,()=>{socket.destroy();resolve(false);});});assert.ok(released,'Owned notification test port must be released');process.stdout.write('CLEANUP: notification test host stopped; port '+u.port+' released\n');}
    }
})();

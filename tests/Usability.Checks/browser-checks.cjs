const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const net = require('node:net');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '../..');
const child = spawn('dotnet', [path.join(root, 'tests/Usability.Checks/bin/Debug/net10.0/Usability.Checks.dll'), '--browser-host'], {
    cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true
});
let output = '', browser, hostUrl, passed = 0;
const check = (value, message) => { assert.ok(value, message); passed++; };
const ready = new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Isolated usability host timeout')), 60000);
    child.stdout.on('data', data => { output += data; const m = output.match(/GRADING_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (m) { clearTimeout(timer); resolve(m[1]); } });
    child.stderr.on('data', data => output += data);
    child.once('error', reject);
    child.once('exit', code => { clearTimeout(timer); reject(new Error('Host exited ' + code + '\n' + output)); });
});
const routes = {
    guest: ['/', '/Home/About', '/Home/Guide', '/Home/Error', '/Account/Login', '/Account/RegisterEmployer', '/Account/RegisterStudent', '/Account/ForgotPassword'],
    admin: ['/Admin', '/Admin/Accounts', '/Admin/Accounts/CreateLecturer', '/Admin/Students', '/Admin/Students/Create', '/Admin/Students/Import',
        ...['Departments', 'Majors', 'Classes', 'Terms'].map(kind => '/Admin/Catalogs?kind=' + kind),
        '/Admin/Registrations', '/Admin/InternshipRounds', '/Admin/InternshipRounds/Create', '/Admin/InternshipRounds/Positions', '/Admin/InternshipRounds/Applications', '/Admin/InternshipRounds/Placements',
        '/Admin/ThesisRounds', '/Admin/ThesisRounds/Create', '/Admin/ThesisTopics', '/Admin/ThesisWorkflow', '/Admin/Rubrics', '/Admin/Rubrics/Create', '/Admin/Evaluations', '/Admin/FinalResults', '/Admin/FinalResults?Module=Thesis', '/Admin/Reports', '/Admin/Notifications', '/Admin/Notifications/Create'],
    student: ['/Student', '/Student/Internships', '/Student/Internships/Applications', '/Student/Internships/Placements', '/Student/ThesisGroups', '/Student/Thesis', '/Student/Results'],
    lecturer: ['/Lecturer', '/Lecturer/Internships', '/Lecturer/ThesisTopics', '/Lecturer/ThesisTopics/Create', '/Lecturer/Thesis', '/Lecturer/Evaluations'],
    employer: ['/Employer', '/Employer/Internships', '/Employer/Internships/Create', '/Employer/Internships/Applications', '/Employer/Internships/Placements', '/Employer/Evaluations']
};
(async () => {
    try {
        const base = hostUrl = await ready;
        browser = await chromium.launch({ channel: 'chrome', headless: true });
        const errors = [], assets = [];
        let address = 1, pagesChecked = 0;
        for (const [role, entry] of Object.entries(routes)) {
            const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': '10.44.0.' + address++ } });
            const page = await context.newPage();
            page.on('pageerror', e => errors.push(role + ': ' + e.message));
            page.on('response', r => { if (['script', 'stylesheet', 'font', 'image'].includes(r.request().resourceType()) && r.status() >= 400) assets.push(r.status() + ' ' + r.url()); });
            if (role !== 'guest') {
                await page.goto(base + '/Account/Login');
                await page.locator('[name="Email"]').fill(role + '@example.invalid');
                await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
                await Promise.all([page.waitForURL(u => !u.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
                check(new URL(page.url()).pathname === '/' + (role === 'admin' ? 'Admin' : role[0].toUpperCase() + role.slice(1)), 'Actual login redirects to own role workspace');
            }
            const queue = entry.map(url => [url, 0]);
            if (role !== 'guest') queue.push(...['/Account/Profile', '/Account/EditProfile', '/Account/ChangePassword', '/Notifications'].map(url => [url, 0]));
            const seen = new Set();
            while (queue.length) {
                const [url, depth] = queue.shift();
                if (seen.has(url)) continue;
                seen.add(url);
                const probe = await page.request.get(base + url);
                check(probe.ok() || (role === 'guest' && url === '/Account/RegisterStudent' && probe.status() === 410) || (url === '/Home/Error' && probe.status() === 500), role + ' destination returns its documented status ' + url + ': ' + probe.status());
                if (!(probe.headers()['content-type'] || '').includes('text/html')) continue;
                await page.goto(base + url, { waitUntil: 'load' });
                check(await page.locator('main').isVisible(), role + ' main content is visible: ' + url);
                for (const width of [320, 390, 768, 1440]) {
                    await page.setViewportSize({ width, height: 1000 });
                    await page.waitForTimeout(80);
                    const geometry = await page.evaluate(() => {
                        const main = document.querySelector('main').getBoundingClientRect();
                        return { fits: document.documentElement.scrollWidth <= innerWidth + 1, visible: main.width > 100 && main.left < innerWidth && main.right > 0,
                            excess: document.documentElement.scrollWidth - innerWidth };
                    });
                    check(geometry.fits && geometry.visible, role + ' ' + url + ' at ' + width + 'px; overflow=' + geometry.excess);
                }
                if (depth === 0) {
                    const links = await page.locator('a[href]').evaluateAll(nodes => nodes.map(n => n.getAttribute('href')));
                    for (const href of links) {
                        if (!href.startsWith('/') || href.startsWith('//') || href.startsWith('/Account/Logout')) continue;
                        const u = new URL(href, base);
                        if (u.origin === base) queue.push([u.pathname + u.search, 1]);
                    }
                }
                pagesChecked++;
            }
            // Check the existing mobile menu controls, including keyboard operation.
            await page.goto(base + (role === 'guest' ? '/Home/Guide' : entry[0]));
            await page.setViewportSize({ width: 320, height: 1000 });
            if (role === 'guest') {
                await page.locator('#thesis-tab').focus(); await page.keyboard.press('Enter');
                await page.locator('#thesis-panel').waitFor({ state: 'visible' });
                check(await page.locator('#thesis-panel').isVisible(), 'Guide tab opens by keyboard');
                await page.locator('#internship-tab').click();
                await page.locator('#internship-panel').waitFor({ state: 'visible' });
                check(await page.locator('#internship-panel').isVisible(), 'Internship guide tab opens on mobile');
            } else {
                await page.locator('#menu_toggle').click();
                check(await page.locator('aside.left_col').isVisible(), role + ' sidebar opens on mobile');
                await page.locator('#menu_toggle').click();
            }
            process.stdout.write('RESPONSIVE: ' + role + ': ' + pagesChecked + ' cumulative HTML destinations at 320/390/768/1440px\n');
            await context.close();
        }
        check(errors.length === 0, 'No JavaScript errors: ' + errors.join('; '));
        check(assets.length === 0, 'No failed visual assets: ' + assets.join('; '));
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\nHTML destinations checked: ${pagesChecked}; widths: 320,390,768,1440.\n`);
    } catch (error) {
        process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1;
    } finally {
        if (browser) await browser.close();
        if (child.exitCode === null) {
            const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n');
            await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
            if (child.exitCode === null) { child.kill(); await exited; }
        }
        if (hostUrl) {
            const u = new URL(hostUrl);
            const released = await new Promise(resolve => { const socket = net.createConnection({ host: u.hostname, port: Number(u.port) }); socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); }); socket.setTimeout(1500, () => { socket.destroy(); resolve(false); }); });
            if (!released || child.exitCode !== 0) { process.exitCode = 1; process.stderr.write('FAIL: usability host cleanup\n'); }
            else process.stdout.write('CLEANUP: usability host stopped; port ' + u.port + ' released\n');
        }
    }
})();

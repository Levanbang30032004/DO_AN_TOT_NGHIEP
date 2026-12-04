const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');
const fs = require('node:fs/promises');

const child = spawn('dotnet', [path.resolve(__dirname, '../../artifacts/bin/Profile.Checks/debug/Profile.Checks.dll'), '--browser-host'], {
    cwd: path.resolve(__dirname, '../..'), stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true
});
let passed = 0, output = '', browser, hostUrl;
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
const ready = new Promise((resolve, reject) => {
    const timeout = setTimeout(() => reject(new Error('Profile test host timed out')), 60000);
    child.stdout.on('data', data => {
        output += data.toString();
        const match = output.match(/PROFILE_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);
        if (match) { clearTimeout(timeout); resolve(match[1]); }
    });
    child.stderr.on('data', data => { output += data.toString(); });
    child.once('error', reject);
    child.once('exit', code => { clearTimeout(timeout); reject(new Error('Test host exited: ' + code + '\n' + output)); });
});

(async () => {
    try {
        const base = hostUrl = await ready;
        browser = await chromium.launch({ channel: 'chrome', headless: true });
        const fixtureResponse = await (await browser.newContext()).request.get(base + '/__checks/avatar.png');
        const png = await fixtureResponse.body();
        for (const [index, role] of ['admin', 'student', 'lecturer', 'employer'].entries()) {
            const context = await browser.newContext({ viewport: { width: 1440, height: 1000 },
                extraHTTPHeaders: { 'X-Stage1-Client': '10.23.0.' + (index + 1) } });
            const page = await context.newPage();
            const errors = [], failedAssets = [];
            page.on('pageerror', error => errors.push(error.message));
            page.on('response', response => {
                if (['image', 'script', 'stylesheet', 'font'].includes(response.request().resourceType()) && response.status() >= 400)
                    failedAssets.push(response.status() + ' ' + response.url());
            });
            await page.goto(base + '/Account/Login');
            await page.locator('[name="Email"]').fill(role + '@example.invalid');
            await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
            await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
            await page.goto(base + '/Account/Profile');
            await page.locator('.sp-avatar img').waitFor();
            check(await page.locator('.sp-cover').evaluate(element => getComputedStyle(element).backgroundColor) === 'rgb(10, 38, 64)', role + ' profile keeps the Student navy cover');
            check(await page.locator('.sp-button-primary').first().evaluate(element => getComputedStyle(element).backgroundColor) === 'rgb(101, 228, 163)', role + ' profile uses mint actions');
            for (const width of [1440, 768, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), role + ' Profile has no horizontal overflow at ' + width + 'px');
                check(await page.locator('.sp-card').evaluateAll(cards => cards.every(card => { const box = card.getBoundingClientRect(); return box.left >= -1 && box.right <= innerWidth + 1 && box.width >= 250; })), role + ' profile cards fit visibly within ' + width + 'px viewport');
                check(await page.locator('.sp-avatar img').evaluate(image => image.complete && image.naturalWidth > 0 && getComputedStyle(image).borderRadius === '50%'), role + ' avatar is loaded and round at ' + width + 'px');
            }
            await page.locator('[data-avatar-editor] summary').click();
            const save = page.getByRole('button', { name: 'Lưu ảnh', exact: true });
            await page.locator('#profile-avatar').setInputFiles({ name: 'avatar.png', mimeType: 'image/png', buffer: png });
            await page.locator('[data-avatar-preview]:not([hidden])').waitFor();
            check(await save.isEnabled(), role + ' valid avatar shows preview and enables save');
            await page.getByRole('button', { name: 'Hủy', exact: true }).click();
            check(await page.locator('#profile-avatar').evaluate(input => input.files.length === 0) && await page.locator('[data-avatar-preview]').isHidden(), role + ' cancel clears the chosen image and preview');
            await page.locator('[data-avatar-editor] summary').click();
            await page.locator('#profile-avatar').setInputFiles({ name: 'bad.svg', mimeType: 'image/svg+xml', buffer: Buffer.from('<svg/>') });
            check(await save.isDisabled() && (await page.locator('[data-avatar-message]').innerText()).includes('JPG'), role + ' SVG gets clear client feedback');
            await page.locator('#profile-avatar').setInputFiles({ name: 'large.png', mimeType: 'image/png', buffer: Buffer.alloc(2 * 1024 * 1024 + 1) });
            check(await save.isDisabled() && (await page.locator('[data-avatar-message]').innerText()).includes('2 MB'), role + ' oversize image cannot be submitted');
            await page.locator('#profile-avatar').setInputFiles({ name: 'avatar.png', mimeType: 'image/png', buffer: png });
            await page.locator('[data-avatar-preview]:not([hidden])').waitFor();
            await Promise.all([page.waitForResponse(response => response.url().endsWith('/Account/UploadAvatar') && response.request().method() === 'POST'), save.click()]);
            await page.getByRole('status').filter({ hasText: 'Đã cập nhật ảnh đại diện' }).waitFor();
            check((await page.locator('.sp-avatar img').getAttribute('src')).startsWith('/Account/Avatar?v='), role + ' browser upload persists and switches to protected avatar');
            await page.getByRole('link', { name: 'Chỉnh sửa thông tin', exact: true }).click();
            if (role === 'lecturer') {
                await page.locator('[name="FullName"]').fill('Giảng viên kiểm thử Chrome');
                await page.locator('[name="AcademicDegree"]').fill('Tiến sĩ');
                await page.locator('[name="Specialization"]').fill('Kiểm thử phần mềm và ứng dụng web');
                check(await page.locator('[name="Email"]').isEditable() && await page.locator('[name="CurrentPassword"]').getAttribute('type') === 'password', 'Lecturer can edit email and receives a protected current-password field');
                check(await page.locator('[name="LecturerCode"], [name="DepartmentId"], [name="MaxThesisQuota"]').count() === 0, 'Lecturer cannot edit school-managed identity or quotas');
            }
            await page.locator('[name="PhoneNumber"]').fill('0900765432');
            if (role === 'student') await page.locator('[name="Skills"]').fill('Kiểm thử trên Chrome, MVC');
            if (role === 'employer') {
                await page.locator('[name="ContactPerson"]').fill('Liên hệ Chrome');
                await page.locator('[name="Website"]').fill('https://example.invalid/browser');
                await page.locator('[name="Description"]').fill('Giới thiệu doanh nghiệp\nKiểm tra trên trình duyệt');
            }
            for (const width of [1440, 390, 320]) {
                await page.setViewportSize({ width, height: 1000 });
                check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), role + ' EditProfile has no horizontal overflow at ' + width + 'px');
            }
            if (role === 'lecturer' && process.env.PROFILE_CHECKS_SCREENSHOTS) {
                await fs.mkdir(process.env.PROFILE_CHECKS_SCREENSHOTS, { recursive: true });
                for (const [label, width, height] of [['Desktop', 1920, 1080], ['Mobile', 390, 844]]) {
                    await page.setViewportSize({ width, height });
                    await page.screenshot({ path: path.join(process.env.PROFILE_CHECKS_SCREENSHOTS, 'Lecturer_EditProfile_' + label + '.png'), fullPage: true });
                }
            }
            await Promise.all([page.waitForURL('**/Account/Profile'), page.getByRole('button', { name: 'Lưu thay đổi', exact: true }).click()]);
            check((await page.locator('.student-profile-page').innerText()).includes('0900765432'), role + ' contact edit persists through browser form');
            if (role === 'lecturer') {
                check((await page.locator('.student-profile-page').innerText()).includes('Giảng viên kiểm thử Chrome') && (await page.locator('.student-profile-page').innerText()).includes('Tiến sĩ'), 'Lecturer name and degree persist through the real form');
                await page.getByRole('link', { name: 'Chỉnh sửa thông tin', exact: true }).click();
                await page.locator('[name="Email"]').fill('lecturer.chrome@example.invalid');
                await page.getByRole('button', { name: 'Lưu thay đổi', exact: true }).click();
                await page.locator('[data-profile-errors]').waitFor();
                check((await page.locator('[data-profile-errors]').innerText()).includes('mật khẩu hiện tại') && await page.locator('[name="CurrentPassword"]').inputValue() === '', 'Email change shows clear feedback when current password is missing');
                await page.locator('[name="CurrentPassword"]').fill('Stage1_Checks_2026!');
                await Promise.all([page.waitForURL('**/Account/Login'), page.getByRole('button', { name: 'Lưu thay đổi', exact: true }).click()]);
                await page.locator('[name="Email"]').fill('lecturer.chrome@example.invalid');
                await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
                await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: /Đăng nhập/ }).click()]);
                await page.goto(base + '/Account/Profile');
                check((await page.locator('.student-profile-page').innerText()).includes('lecturer.chrome@example.invalid'), 'Lecturer can sign back in using the new email and unchanged password');
            }
            check(errors.length === 0 && failedAssets.length === 0, role + ' has no JavaScript errors or failed visual assets');
            await context.close();
        }
        process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
    } catch (error) {
        process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`);
        process.exitCode = 1;
    } finally {
        if (browser) await browser.close();
        if (child.exitCode === null) {
            const exited = new Promise(resolve => child.once('exit', resolve));
            child.stdin.end('STOP\n');
            await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
        }
        if (child.exitCode === null) child.kill();
        if (hostUrl) {
            const url = new URL(hostUrl);
            const released = await new Promise(resolve => {
                const socket = net.createConnection({ host: url.hostname, port: Number(url.port) });
                socket.once('error', () => resolve(true));
                socket.once('connect', () => { socket.destroy(); resolve(false); });
                socket.setTimeout(1500, () => { socket.destroy(); resolve(false); });
            });
            assert.ok(released, 'Owned browser test host must stop and release its port');
            process.stdout.write('CLEANUP: owned browser test host stopped; loopback port ' + url.port + ' released\n');
        }
    }
})();

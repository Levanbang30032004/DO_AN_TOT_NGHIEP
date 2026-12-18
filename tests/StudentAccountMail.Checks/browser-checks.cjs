const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { randomBytes } = require('node:crypto');
const { chromium } = require('playwright');

const root = 'http://localhost:5127';
const results = process.argv[2];
if (!results) throw new Error('Supply an evidence folder.');
const fixturePassword = process.env.STUDENT_MAIL_FIXTURE_PASSWORD;
if (!fixturePassword) throw new Error('Supply the synthetic fixture password locally.');
const setupPassword = randomBytes(24).toString('base64url') + 'Aa1!';
fs.mkdirSync(results, { recursive: true });

async function main() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const admin = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
        const errors = [];
        admin.on('pageerror', error => errors.push(error.name));
        await admin.goto(root + '/Account/Login');
        await admin.locator('#Email').fill('admin@example.invalid');
        await admin.locator('#Password').fill(fixturePassword);
        await admin.locator('button[type="submit"]').click();
        await admin.waitForURL(url => url.pathname.startsWith('/Admin'));
        await admin.goto(root + '/Admin/Students/Create');
        await admin.locator('#StudentCode').fill('MAIL_BROWSER');
        await admin.locator('#FullName').fill('Sinh viên kiểm thử email');
        await admin.locator('#Email').fill('browser.student@example.invalid');
        await admin.locator('#PhoneNumber').fill('0900123456');
        await admin.locator('#ClassId').selectOption({ label: 'TEST_A' });
        await admin.getByRole('button', { name: 'Thêm sinh viên', exact: true }).click();
        await admin.getByRole('link', { name: 'Gửi email cấp tài khoản' }).click();
        await admin.getByRole('checkbox', { name: 'Gửi thông tin tài khoản qua email cho sinh viên' }).check();
        await admin.screenshot({ path: path.join(results, 'admin-xac-nhan-gui.png'), fullPage: true });
        await admin.getByRole('button', { name: 'Xác nhận gửi email' }).click();
        await admin.getByText('Đã ghi nhận yêu cầu gửi', { exact: false }).waitFor();

        const student = await browser.newPage({ viewport: { width: 900, height: 900 } });
        student.on('pageerror', error => errors.push(error.name));
        let response;
        for (let i = 0; i < 25; i++) {
            response = await student.goto(root + '/__synthetic-mailbox');
            if (response.ok()) break;
            await new Promise(resolve => setTimeout(resolve, 500));
        }
        assert.ok(response && response.ok(), 'Synthetic SMTP capture has a message');
        await student.getByText('browser.student@example.invalid').waitFor();
        await student.screenshot({ path: path.join(results, 'email-smtp-gia-lap.png'), fullPage: true });
        await student.getByRole('link', { name: 'Thiết lập mật khẩu' }).click();
        await student.locator('#NewPassword').fill(setupPassword);
        await student.locator('#ConfirmPassword').fill(setupPassword);
        await student.getByRole('button', { name: 'Lưu mật khẩu' }).click();
        await student.waitForURL('**/Account/Login');
        await student.locator('#Email').fill('browser.student@example.invalid');
        await student.locator('#Password').fill(setupPassword);
        await student.locator('button[type="submit"]').click();
        await student.waitForURL(url => url.pathname.startsWith('/Student'));

        await admin.getByRole('link', { name: 'Làm mới trạng thái' }).click();
        await admin.getByRole('cell', { name: 'SMTP đã tiếp nhận' }).waitFor();
        await admin.getByRole('cell', { name: 'Đã thiết lập' }).waitFor();
        await admin.screenshot({ path: path.join(results, 'admin-ket-qua-email.png'), fullPage: true });
        await admin.setViewportSize({ width: 390, height: 844 });
        const overflow = await admin.evaluate(() => document.documentElement.scrollWidth > window.innerWidth + 1);
        assert.equal(overflow, false, 'Admin status stays inside a narrow viewport');
        assert.deepEqual(errors, []);
        console.log('Chrome passed: consent, individually addressed synthetic email, password setup, login, status, and no page-level mobile overflow.');
    } finally {
        await browser.close();
    }
}
main().catch(error => { console.error(error.name + ': ' + error.message.replace(/SetStudentAccountPassword#[A-Za-z0-9_-]+/g, 'SetStudentAccountPassword#[hidden]')); process.exitCode = 1; });

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, target, evidence, fixture, route, login, success, clickPost, add, report, fillForm, pdf } = require('./browser.cjs');
const { requestId } = JSON.parse(fs.readFileSync(path.join(evidence, 'browser-result.json'), 'utf8'));

async function run() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const allocated = await login(browser, 'student', 'Student');
        await success(allocated, route('Student', '/New?roundId=' + fixture.RoundId));
        await fillForm(allocated);
        await allocated.locator('#Form_Acceptance').setInputFiles(pdf);
        await clickPost(allocated, allocated.locator('button[value=submit]'), 409);
        add('Chặn hồ sơ mới khi sinh viên đã có nơi thực tập');
        await allocated.close();

        const other = await login(browser, 'other-student', 'Student');
        const start = route('Student', '/New?roundId=' + fixture.RoundId);
        await success(other, start);
        assert.match(await other.locator('body').innerText(), /hồ sơ ứng tuyển chưa kết thúc/);
        await fillForm(other);
        await other.locator('#Form_Acceptance').setInputFiles(pdf);
        await clickPost(other, other.locator('button[value=submit]'), 302);
        await other.waitForURL(/SelfFoundInternships\/\d+$/);
        const id = new URL(other.url()).pathname.split('/').pop();
        const admin = await login(browser, 'admin', 'Admin');
        await success(admin, route('Admin', '/' + id));
        await admin.locator('input[name=confirmed]').check();
        await clickPost(admin, admin.locator('button[value=Approved]'), 409);
        assert.match(await admin.locator('body').innerText(), /Còn hồ sơ ứng tuyển cần xử lý/);
        add('Phát hiện ứng tuyển đang chờ và chặn phê duyệt');
        await admin.locator('#self-found-reason').fill('Hồ sơ kiểm thử còn ứng tuyển cần xử lý.');
        await clickPost(admin, admin.locator('button[value=Rejected]'), 302);
        await success(other, route('Student', '/' + id));
        assert.match(await other.locator('.self-found-badge').innerText(), /Đã từ chối/);
        add('Từ chối có lý do, sinh viên xem được');
        await success(other, start);
        await fillForm(other);
        await clickPost(other, other.locator('button[value=save]'), 302);
        await other.waitForURL(/SelfFoundInternships\/\d+$/);
        await clickPost(other, other.getByRole('button', { name: 'Thu hồi yêu cầu' }), 302);
        assert.match(await other.locator('.self-found-badge').innerText(), /Đã thu hồi/);
        add('Thu hồi bản nháp giữ lịch sử');
        await success(admin, target + '/Admin/Dashboard');
        assert.match(await admin.locator('body').innerText(), /Tự tìm đã phê duyệt/);
        await success(admin, route('Admin', '/' + requestId));
        add('Dashboard quản trị và nơi tự tìm còn hiệu lực');
        fs.writeFileSync(path.join(evidence, 'conflicts-result.json'), JSON.stringify({ passed: report }, null, 2));
    } finally { await browser.close(); }
}

run().catch(error => { console.error(error.stack); process.exitCode = 1; });

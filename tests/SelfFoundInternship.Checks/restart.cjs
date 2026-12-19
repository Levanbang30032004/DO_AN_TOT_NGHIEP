const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, target, evidence, fixture, route, login, success, clickPost, add, report } = require('./browser.cjs');
const { placement, requestId } = JSON.parse(fs.readFileSync(path.join(evidence, 'browser-result.json'), 'utf8'));

async function run() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const admin = await login(browser, 'admin', 'Admin');
        if (!process.argv.includes('--allocation-only')) {
        const student = await login(browser, 'student', 'Student');
        await success(student, route('Student', '/New?roundId=' + fixture.RoundId));
        await student.screenshot({ path: path.join(evidence, 'student-desktop.png'), fullPage: true });
        await success(student, target + '/Student/Internships/Placement/' + placement);
        await student.screenshot({ path: path.join(evidence, 'student-placement.png'), fullPage: true });
        await success(student, target + '/Student/Results');
        assert.match(await student.locator('body').innerText(), /8[.,]50/);
        await success(student, target + '/Notifications');
        assert.match(await student.locator('body').innerText(), /Kết quả xét duyệt nơi thực tập tự tìm/);
        add('Sau restart, sinh viên vẫn thấy kết quả công bố, nơi thực tập và thông báo');

        const lecturer = await login(browser, 'lecturer', 'Lecturer', 1366);
        await success(lecturer, target + '/Lecturer/Progress/Internship/' + placement);
        assert.match(await lecturer.locator('body').innerText(), /Đã thẩm định/);
        await lecturer.screenshot({ path: path.join(evidence, 'lecturer-progress.png'), fullPage: true });
        add('Sau restart, thẩm định và tiến độ được giữ');

        await success(admin, target + '/Admin');
        assert.match(await admin.locator('body').innerText(), /Tự tìm đã phê duyệt/);
        await success(admin, route('Admin', '?roundId=' + fixture.RoundId));
        await admin.screenshot({ path: path.join(evidence, 'admin-review.png'), fullPage: true });
        await success(admin, route('Admin', '/' + requestId + '/Assessment'));
        assert.match(await admin.locator('body').innerText(), /Đã nhập điểm theo phiếu/);
        await admin.screenshot({ path: path.join(evidence, 'admin-assessment.png'), fullPage: true });
        const reports = target + '/Admin/Reports?Kind=Placements&Module=Internship&InternshipRoundId=' + fixture.RoundId;
        await success(admin, reports);
        assert.match(await admin.locator('body').innerText(), /Tự tìm đã được duyệt/);
        add('Dashboard, báo cáo và phiếu đã nhập điểm nhất quán sau restart');

        const other = await login(browser, 'other-student', 'Student', 390);
        await success(other, route('Student', '/New?roundId=' + fixture.RoundId));
        assert.ok(await other.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        await other.screenshot({ path: path.join(evidence, 'student-mobile.png'), fullPage: true });
        await success(other, target + '/Student/Internships/Applications?roundId=' + fixture.RoundId);
        assert.match(await other.locator('body').innerText(), /Hồ sơ tuyển dụng đang chờ/);
        add('Mobile không tràn trang và hồ sơ ứng tuyển cũ còn xem được');
        }

        const list = target + '/Admin/InternshipAllocation?roundId=' + fixture.RoundId + '&search=SFT-SV01';
        await success(admin, list);
        const manual = admin.locator('form[action$="/Preview"]');
        const options = manual.locator('select[name=PositionId] option');
        assert.ok(await options.count() >= 2);
        await manual.locator('select[name=PositionId]').selectOption({ index: 1 });
        await manual.locator('input[name=Reference]').fill('Kiểm thử sau phê duyệt');
        await manual.locator('input[name=Reason]').fill('Xác minh không phân bổ lại sinh viên đã có nơi tự tìm.');
        await manual.getByRole('checkbox', { name: 'Chọn SFT-SV01' }).check();
        await clickPost(admin, manual.getByRole('button', { name: 'Xem trước phân bổ' }), 302);
        await admin.waitForURL(/InternshipAllocation\/Review\//);
        assert.match(await admin.locator('body').innerText(), /đã có bố trí|bố trí còn hiệu lực/i);
        assert.equal(await admin.locator('form[action*="/Confirm/"]').count(), 0);
        add('Phương án phân bổ thủ công loại sinh viên đã có nơi tự tìm');
        fs.writeFileSync(path.join(evidence, 'restart-result.json'), JSON.stringify({ passed: report }, null, 2));
    } finally { await browser.close(); }
}

run().catch(error => { console.error(error.stack); process.exitCode = 1; });

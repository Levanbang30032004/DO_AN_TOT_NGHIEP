const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');

const target = 'http://localhost:7187';
const evidence = process.argv[2];
const fixture = JSON.parse(fs.readFileSync(path.join(evidence, 'fixture-private.json'), 'utf8'));
const round = fixture.RoundId;
const pdf = { name: 'xac-nhan-kiem-thu.pdf', mimeType: 'application/pdf',
    buffer: Buffer.from('%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n') };
const invalid = { name: 'khong-phai-pdf.pdf', mimeType: 'application/pdf', buffer: Buffer.from('not a valid PDF') };
const report = [];
const add = (name) => { report.push(name); console.log('PASS ' + name); };
const route = (role, tail = '') => target + '/' + role + '/SelfFoundInternships' + tail;

async function login(browser, username, role, width = 1440) {
    const page = await browser.newPage({ viewport: { width, height: 1000 } });
    page.on('pageerror', error => console.error('JavaScript ' + error.name + ': ' + error.message));
    page.on('dialog', dialog => dialog.accept());
    await page.goto(target + '/Account/Login');
    await page.locator('#Email').fill('self-found-' + username + '@example.invalid');
    await page.locator('#Password').fill(fixture.Password);
    await page.locator('button[type=submit]').click();
    await page.waitForURL(url => url.pathname.startsWith('/' + role));
    return page;
}

async function success(page, url) {
    const response = await page.goto(url);
    if (response.status() !== 200) throw new Error('HTTP ' + response.status() + ' ' + url + ' ' + (await page.locator('body').innerText()).slice(0, 1400));
}

async function clickPost(page, button, status) {
    const response = page.waitForResponse(r => r.request().method() === 'POST');
    await button.click();
    const result = await response;
    const landed = status === 302 && result.status() === 200 &&
        (await page.locator('.alert-success').filter({ hasText: 'Đã lưu thay đổi.' }).count()) > 0;
    if (result.status() !== status && !(status === 302 && result.status() === 303) && !landed)
        throw new Error('Expected ' + status + ' got ' + result.status() + ' ' + (await page.locator('body').innerText()).slice(0, 1800));
    return result;
}

async function fillForm(page) {
    for (const [key, value] of Object.entries({
        CompanyName: 'Đơn vị kiểm thử ngoài hệ thống', Address: 'Địa chỉ tổng hợp', Position: 'Thực tập phát triển ứng dụng',
        WorkDescription: 'Kiểm thử chức năng, ghi nhật ký và nộp báo cáo.', MentorName: 'Người hướng dẫn kiểm thử',
        MentorPhone: '0900000000', MentorEmail: 'mentor@example.invalid', StartDate: fixture.Today, EndDate: fixture.Today
    })) await page.locator('#Form_' + key).fill(value);
    await page.locator('#Form_Pledged').check();
}

async function main() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const student = await login(browser, 'student', 'Student');
        await success(student, route('Student'));
        assert.match(await student.locator('body').innerText(), /Đăng ký nơi thực tập tự tìm/);
        let requestId = process.argv[3];
        if (!requestId) {
            await success(student, route('Student', '/New?roundId=' + round));
            await student.screenshot({ path: path.join(evidence, 'student-desktop.png'), fullPage: true });
            await clickPost(student, student.locator('button[value=submit]'), 422);
            add('Thiếu trường bắt buộc');
            await fillForm(student);
            await clickPost(student, student.locator('button[value=preview]'), 200);
            assert.match(await student.locator('body').innerText(), /Xem trước hồ sơ chưa lưu/);
            add('Xem trước');
            await clickPost(student, student.locator('button[value=save]'), 302);
            await student.waitForURL(/SelfFoundInternships\/\d+$/);
            requestId = new URL(student.url()).pathname.split('/').pop();
        } else {
            await success(student, route('Student', '/' + requestId));
            assert.match(await student.locator('.self-found-badge').innerText(), /Bản nháp/);
        }
        add('Bản nháp');
        await clickPost(student, student.locator('button[value=submit]'), 422);
        assert.match(await student.locator('body').innerText(), /giấy xác nhận tiếp nhận/);
        add('Thiếu giấy tiếp nhận');
        await student.locator('#Form_Acceptance').setInputFiles(invalid);
        await clickPost(student, student.locator('button[value=submit]'), 422);
        add('Chặn tệp sai định dạng');
        await student.locator('#Form_StartDate').fill('2100-01-01');
        await student.locator('#Form_Acceptance').setInputFiles(pdf);
        await clickPost(student, student.locator('button[value=submit]'), 422);
        add('Ngày thực tập sai');
        await student.locator('#Form_StartDate').fill(fixture.Today);
        await student.locator('#Form_Acceptance').setInputFiles(pdf);
        await clickPost(student, student.locator('button[value=submit]'), 302);
        await student.waitForURL(route('Student', '/' + requestId));
        add('Gửi hợp lệ');
        await success(student, route('Student', '/New?roundId=' + round));
        await fillForm(student);
        await clickPost(student, student.locator('button[value=save]'), 409);
        add('Chặn hồ sơ trùng');

        const noCourse = await login(browser, 'no-enrollment', 'Student');
        assert.equal((await noCourse.goto(route('Student', '/New?roundId=' + round))).status(), 404);
        await noCourse.close();
        add('Chặn thiếu học phần');
        const other = await login(browser, 'other-student', 'Student', 390);
        assert.equal((await other.goto(route('Student', '/' + requestId))).status(), 404);
        await success(other, route('Student', '/New?roundId=' + round));
        await other.screenshot({ path: path.join(evidence, 'student-mobile.png'), fullPage: true });
        const width = await other.evaluate(() => [document.documentElement.scrollWidth, innerWidth]);
        assert.ok(width[0] <= width[1], 'No page overflow at 390px');
        await other.close();
        add('Student khác bị chặn và kiểm màn hình 390 px');

        const admin = await login(browser, 'admin', 'Admin');
        await success(admin, route('Admin', '?roundId=' + round));
        await admin.screenshot({ path: path.join(evidence, 'admin-review.png'), fullPage: true });
        const excel = await admin.request.get(route('Admin', '/Export?roundId=' + round + '&status=PendingApproval'));
        assert.equal(excel.status(), 200);
        fs.writeFileSync(path.join(evidence, 'requests.xlsx'), await excel.body());
        await success(admin, route('Admin', '/' + requestId));
        const file = await admin.request.get(route('Admin', '/' + requestId + '/File/acceptance'));
        assert.equal(file.status(), 200);
        assert.deepEqual(await file.body(), pdf.buffer);
        add('Admin tải đúng minh chứng');
        await admin.locator('#self-found-reason').fill('Cần thêm kế hoạch thực tập.');
        await clickPost(admin, admin.locator('button[value=NeedRevision]'), 302);
        await success(student, route('Student', '/' + requestId));
        assert.match(await student.locator('body').innerText(), /Cần thêm kế hoạch/);
        await student.locator('#Form_Plan').setInputFiles(pdf);
        await clickPost(student, student.locator('button[value=submit]'), 302);
        add('Yêu cầu bổ sung và gửi lại');

        await success(admin, route('Admin', '/' + requestId));
        const approval = admin.locator('form[action$="/Decision"]');
        const body = { __RequestVerificationToken: await approval.locator('input[name=__RequestVerificationToken]').inputValue(),
            version: await approval.locator('input[name=version]').inputValue(), decision: 'Approved', confirmed: 'true' };
        const responses = await Promise.all([1, 2].map(() => admin.request.post(route('Admin', '/' + requestId + '/Decision'),
            { form: body, maxRedirects: 0 })));
        assert.deepEqual(responses.map(r => r.status()).sort(), [302, 409]);
        add('Hai lượt duyệt đồng thời chỉ một thành công');
        await success(student, route('Student', '/' + requestId));
        const placementHref = await student.getByRole('link', { name: 'Mở nơi thực tập chính thức' }).getAttribute('href');
        const placement = placementHref.split('/').pop();
        await success(student, target + placementHref);
        await student.screenshot({ path: path.join(evidence, 'student-placement.png'), fullPage: true });
        add('Nơi thực tập đã duyệt hiển thị trong luồng chính thức');

        const lecturer = await login(browser, 'lecturer', 'Lecturer');
        await success(lecturer, route('Lecturer', '/' + requestId));
        await success(lecturer, target + '/Lecturer/Progress/Internship/' + placement);
        await lecturer.screenshot({ path: path.join(evidence, 'lecturer-progress.png'), fullPage: true });
        const unrelatedLecturer = await login(browser, 'other-lecturer', 'Lecturer');
        assert.equal((await unrelatedLecturer.goto(route('Lecturer', '/' + requestId))).status(), 404);
        await unrelatedLecturer.close();
        add('GVHD đúng phạm vi và GVHD khác bị chặn');

        await success(student, target + '/Student/Internships/Diary/' + placement);
        await student.locator('#Tasks').fill('Thực hành kiểm thử nghiệp vụ.');
        await student.locator('#Results').fill('Hoàn thành trường hợp nộp hồ sơ.');
        await student.locator('#Evidence').setInputFiles(pdf);
        await clickPost(student, student.getByRole('button', { name: 'Nộp nhật ký tuần' }), 302);
        add('Nộp nhật ký');
        for (const type of ['Outline', 'Midterm', 'Final']) {
            await success(student, target + '/Student/Internships/Report/' + placement + '?type=' + type);
            await student.locator('#File').setInputFiles(pdf);
            await clickPost(student, student.getByRole('button', { name: 'Nộp phiên bản mới' }), 302);
        }
        add('Nộp đủ ba loại báo cáo');
        await success(student, route('Student', '/' + requestId + '/Assessment'));
        const template = await student.locator('select[name=templateId] option').first().getAttribute('value');
        const sample = await student.request.get(route('Student', '/' + requestId + '/Assessment/Template?templateId=' + template));
        assert.equal(sample.status(), 200);
        fs.writeFileSync(path.join(evidence, 'assessment.xlsx'), await sample.body());
        await student.locator('input[name=evidence]').setInputFiles(pdf);
        await clickPost(student, student.getByRole('button', { name: 'Nộp phiếu đã ký' }), 302);
        assert.notEqual((await student.request.post(route('Student', '/' + requestId + '/Assessment/Record'))).status(), 200);
        await success(admin, route('Admin', '/' + requestId + '/Assessment'));
        await admin.screenshot({ path: path.join(evidence, 'admin-assessment.png'), fullPage: true });
        add('Tải mẫu và nộp phiếu có ký, Student bị chặn nhập điểm');
        fs.writeFileSync(path.join(evidence, 'browser-result.json'), JSON.stringify({ requestId, placement, passed: report }, null, 2));
    } finally {
        await browser.close();
    }
}

module.exports = { chromium, target, evidence, fixture, route, login, success, clickPost, add, report, fillForm, pdf };
if (require.main === module) main().catch(err => { console.error(err.stack); process.exitCode = 1; });

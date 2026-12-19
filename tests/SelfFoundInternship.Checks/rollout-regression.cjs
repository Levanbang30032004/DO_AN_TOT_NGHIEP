const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, target, evidence, route, login, success, clickPost, add, report, fillForm, pdf } = require('./browser.cjs');
const data = JSON.parse(fs.readFileSync(path.join(evidence, 'rollout-fixture.json'), 'utf8'));
const preferences = data.find(row => row.Channel === 'Preferences');
const recruitment = data.find(row => row.Channel === 'Recruitment');

async function savePreference(page, round) {
    await success(page, target + '/Student/InternshipPreferences/Mine?roundId=' + round.RoundId + '&positionId=' + round.PositionId);
    const form = page.locator('#preference-editor');
    const values = {};
    for (const field of ['__RequestVerificationToken', 'RoundId', 'ExpectedVersion', 'RequestId', 'SourceVersion'])
        values[field] = await form.locator('input[name=' + field + ']').inputValue();
    values.ChoicesJson = JSON.stringify([{ Priority: 1, PositionId: round.PositionId }]);
    const response = await page.request.post(target + '/Student/InternshipPreferences/Mine', { form: values, maxRedirects: 0 });
    assert.equal(response.status(), 302, (await response.text()).replace(/<[^>]*>/g, ' ').slice(-650));
}

async function allocation(browser) {
    const admin = await login(browser, 'admin', 'Admin');
    const overview = target + '/Admin/InternshipAllocation?workflow=Preferences&roundId=' + preferences.RoundId;
    let selfFoundId = process.env.SFT_RESUME_REQUEST;
    if (!selfFoundId) {
        const student = await login(browser, 'student', 'Student');
        const other = await login(browser, 'other-student', 'Student');
        await savePreference(student, preferences);
        await savePreference(other, preferences);
        if (Date.now() < new Date(preferences.DeadlineUtc)) {
            await success(admin, overview);
            assert.equal(await admin.getByRole('button', { name: 'Tạo phương án theo nguyện vọng' }).count(), 0);
            add('Phân bổ theo nguyện vọng khóa trước hạn đăng ký');
        }
        await success(student, route('Student', '/New?roundId=' + preferences.RoundId));
        await fillForm(student);
        await student.locator('#Form_Acceptance').setInputFiles(pdf);
        await clickPost(student, student.locator('button[value=submit]'), 302);
        await student.waitForURL(/SelfFoundInternships\/\d+$/);
        selfFoundId = new URL(student.url()).pathname.split('/').pop();
        await success(admin, route('Admin', '/' + selfFoundId));
        assert.match(await admin.locator('body').innerText(), /đã đăng ký nguyện vọng/);
        await admin.locator('input[name=confirmed]').check();
        await clickPost(admin, admin.locator('button[value=Approved]'), 302);
        await student.close();
        await other.close();
    } else {
        await success(admin, route('Admin', '/' + selfFoundId));
        assert.match(await admin.locator('.self-found-badge').innerText(), /Đã phê duyệt/);
    }
    const wait = Math.max(0, new Date(preferences.DeadlineUtc).getTime() - Date.now() + 1000);
    if (wait > 180000) throw new Error('Fixture deadline must be within three minutes.');
    await new Promise(resolve => setTimeout(resolve, wait));
    if (!process.env.SFT_RESUME_SCHOOL) {
        await success(admin, overview);
        const form = admin.locator('form[action$="/Preview"]');
        await form.locator('input[name=Reference]').fill('Regression isolated');
        await form.locator('input[name=Reason]').fill('Giữ nơi đã tự tìm và nguyện vọng đã lưu.');
        await admin.getByRole('button', { name: 'Tạo phương án theo nguyện vọng' }).click();
        await admin.waitForURL(/InternshipAllocation\/Review\//);
        const self = admin.locator('tr').filter({ hasText: 'SFT-SV01' });
        const selected = admin.locator('tr').filter({ hasText: 'SFT-SV02' });
        assert.match(await self.innerText(), /đã có bố trí/i);
        assert.match(await selected.innerText(), /NV\s*1|nguyện vọng\s*1/i);
        await admin.screenshot({ path: path.join(evidence, 'rollout-fixlab06-conflict.png'), fullPage: true });
        await clickPost(admin, admin.locator('#allocation-confirm'), 302);
    }
    const employer = await login(browser, 'employer', 'Employer');
    await success(employer, target + '/Employer/Allocations?roundId=' + preferences.RoundId);
    const row = employer.locator('[data-round-id="' + preferences.RoundId + '"]').filter({ hasText: 'SFT-SV02' });
    if (await row.locator('button[value=Accepted]').count()) {
        await row.locator('details summary').click();
        const review = row.locator('form').filter({ has: employer.locator('button[value=Accepted]') });
        await review.locator('input[name=SupervisorName]').fill('Người hướng dẫn giả');
        await clickPost(employer, review.locator('button[value=Accepted]'), 302);
        await success(employer, target + '/Employer/Allocations?status=Accepted');
    }
    assert.match(await row.innerText(), /Đã tiếp nhận/);
    await employer.close();
    const input = await admin.request.get(target + '/Admin/InternshipPreferences/AllocationInput?roundId=' + preferences.RoundId);
    assert.equal(input.status(), 200);
    const saved = await input.json();
    const retained = Object.values(saved).find(value => Array.isArray(value) && value.some(row => row.Code === 'SFT-SV01'));
    assert.ok(retained?.find(row => row.Code === 'SFT-SV01').Choices.length > 0);
    await admin.close();
    add('16 và 33: nguyện vọng giữ lại, nơi tự tìm không bị phân bổ lại, bạn còn lại được tiếp nhận từ NV1');
    return selfFoundId;
}

async function recruitmentAndGrade(browser) {
    const student = await login(browser, 'other-student', 'Student');
    await success(student, target + '/Student/Internships/Apply/' + recruitment.PositionId);
    await student.locator('#Cv').setInputFiles(pdf);
    await student.locator('#CoverLetter').fill('Hồ sơ ứng tuyển kiểm thử sau nâng cấp.');
    await clickPost(student, student.getByRole('button', { name: 'Nộp hồ sơ' }), 302);
    const employer = await login(browser, 'employer', 'Employer');
    await success(employer, target + '/Employer/Internships/Applications?roundId=' + recruitment.RoundId);
    await clickPost(employer, employer.locator('button[value=Confirmed]'), 302);
    await success(student, target + '/Student/Internships/Placements?roundId=' + recruitment.RoundId);
    const href = await student.locator('a[href*="/Placement/"]').first().getAttribute('href');
    const placement = href.split('/').pop();
    add('32: Student nộp CV, Employer tiếp nhận và nơi thực tập chính thức xuất hiện');
    await success(student, route('Student', '/New?roundId=' + recruitment.RoundId));
    await fillForm(student);
    await student.locator('#Form_Acceptance').setInputFiles(pdf);
    await clickPost(student, student.locator('button[value=submit]'), 409);
    add('Đã có nơi qua ứng tuyển thì không đăng ký tự tìm trong cùng đợt');

    await success(student, target + '/Student/Internships/Diary/' + placement);
    await student.locator('#Tasks').fill('Nhật ký kiểm thử chấm trực tuyến.');
    await student.locator('#Results').fill('Đã hoàn thành.');
    await clickPost(student, student.getByRole('button', { name: 'Nộp nhật ký tuần' }), 302);
    for (const type of ['Outline', 'Midterm', 'Final']) {
        await success(student, target + '/Student/Internships/Report/' + placement + '?type=' + type);
        await student.locator('#File').setInputFiles(pdf);
        await clickPost(student, student.getByRole('button', { name: 'Nộp phiên bản mới' }), 302);
    }
    await student.close();
    await success(employer, target + '/Employer/Internships/Placement/' + placement);
    const diary = employer.locator('form[action*="/ReviewDiary/"]');
    await diary.locator('textarea').fill('Doanh nghiệp xác nhận nhật ký.');
    await diary.locator('input[name=Confirm]').check();
    await clickPost(employer, diary.locator('button'), 302);

    const lecturer = await login(browser, 'lecturer', 'Lecturer');
    const work = target + '/Lecturer/Internships/Placement/' + placement;
    for (let i = 0; i < 3; i++) {
        await success(lecturer, work);
        const review = lecturer.locator('form[action*="/ReviewReport/"]').filter({ hasText: 'duyệt phiên bản' }).first();
        await review.locator('textarea').fill('Duyệt báo cáo trong hồ sơ kiểm thử.');
        await clickPost(lecturer, review.locator('button'), 302);
    }
    await success(lecturer, target + '/Lecturer/Progress/Internship/' + placement);
    const appraisal = lecturer.locator('form[action$="/Appraise"]');
    await appraisal.locator('textarea').fill('Đủ tài liệu và xác nhận của doanh nghiệp.');
    await clickPost(lecturer, appraisal.locator('button'), 302);
    await lecturer.close();

    const admin = await login(browser, 'admin', 'Admin');
    await success(admin, target + '/Admin/InternshipGrading/Policy/' + recruitment.RoundId);
    await admin.locator('#reference').fill('Regression 50/50 trên đợt giả.');
    await admin.locator('input[name=Confirm]').check();
    await clickPost(admin, admin.getByRole('button', { name: 'Xác nhận áp dụng' }), 302);
    await admin.close();

    const select = target + '/Employer/Evaluations/Select?target=InternshipStudent&targetId=' + placement;
    await success(employer, select);
    await employer.getByRole('link', { name: 'Chọn mẫu và chấm điểm' }).first().click();
    const points = employer.locator('[data-score]');
    for (let i = 0; i < await points.count(); i++) await points.nth(i).fill(await points.nth(i).getAttribute('max'));
    await clickPost(employer, employer.getByRole('button', { name: 'Lưu phiếu đánh giá' }), 302);
    await success(employer, select);
    assert.match(await employer.locator('body').innerText(), /Đã có phiếu cho vai trò này/);
    add('34: Employer chấm trực tuyến sau thẩm định và không tạo được phiếu trùng');
    return placement;
}

async function main() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const selfFoundId = await allocation(browser);
        const placement = await recruitmentAndGrade(browser);
        fs.writeFileSync(path.join(evidence, 'rollout-regression-result.json'), JSON.stringify({
            Database: 'DO_AN_STAGE1_TEST_SELF_FOUND_20261219', PassedCases: [16, 32, 33, 34], selfFoundId, placement, passed: report
        }, null, 2));
    } finally { await browser.close(); }
}

main().catch(error => { console.error(error.stack); process.exitCode = 1; });

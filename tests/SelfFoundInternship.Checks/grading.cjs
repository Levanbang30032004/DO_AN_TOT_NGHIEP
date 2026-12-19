const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, target, evidence, fixture, route, login, success, clickPost, add, report } = require('./browser.cjs');
const { placement, requestId } = JSON.parse(fs.readFileSync(path.join(evidence, 'browser-result.json'), 'utf8'));

async function run() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        const lecturer = await login(browser, 'lecturer', 'Lecturer');
        const placementUrl = target + '/Lecturer/Internships/Placement/' + placement;
        await success(lecturer, placementUrl);
        const verify = lecturer.locator('form[action*="/VerifyDiary/"]');
        if (await verify.count()) {
            await verify.locator('input[name=reason]').fill('Đã đối chiếu chữ ký người hướng dẫn trên nhật ký kiểm thử.');
            await clickPost(lecturer, verify.locator('button'), 302);
            await lecturer.waitForURL(url => url.pathname === new URL(placementUrl).pathname && url.hash.startsWith('#diary'));
        }
        for (let i = 0; i < 3; i++) {
            await success(lecturer, placementUrl);
            const review = lecturer.locator('form[action*="/ReviewReport/"] button').filter({ hasText: /duyệt phiên bản/ }).first();
            if (!(await review.count())) break;
            const reviewForm = review.locator('..');
            await reviewForm.locator('textarea[name=Note]').fill('Đã đối chiếu báo cáo kiểm thử, nội dung đầy đủ.');
            await clickPost(lecturer, review, 302);
        }
        const progress = target + '/Lecturer/Progress/Internship/' + placement;
        await success(lecturer, progress);
        const appraisal = lecturer.locator('form[action$="/Appraise"]');
        if (await appraisal.count()) {
            await appraisal.locator('textarea').fill('Đã đối chiếu đủ nhật ký và ba báo cáo kiểm thử.');
            await clickPost(lecturer, appraisal.locator('button'), 302);
            await success(lecturer, progress);
        }
        assert.match(await lecturer.locator('body').innerText(), /Đã thẩm định/);
        await lecturer.screenshot({ path: path.join(evidence, 'lecturer-appraisal.png'), fullPage: true });
        add('GVHD đối chiếu nhật ký, duyệt ba báo cáo và thẩm định');

        const admin = await login(browser, 'admin', 'Admin');
        const policy = target + '/Admin/InternshipGrading/Policy/' + fixture.RoundId;
        await success(admin, policy);
        const confirm = admin.locator('form input[name=Confirm]');
        if (await confirm.count()) {
            await admin.locator('#reference').fill('Chính sách 50/50 cho đợt kiểm thử.');
            await confirm.check();
            await clickPost(admin, admin.getByRole('button', { name: 'Xác nhận áp dụng' }), 302);
        }
        const assessment = route('Admin', '/' + requestId + '/Assessment');
        await success(admin, assessment);
        const record = admin.locator('form[action$="/Assessment/Record"]');
        if (await record.locator('input[name="Recording.PreviousId"]').inputValue() === '') {
            const points = record.locator('input[name$=".Score"]');
            for (let i = 0; i < await points.count(); i++) {
                const label = await points.nth(i).locator('..').innerText();
                const max = Number(label.match(/tối đa\s*(\d+(?:[.,]\d+)?)/)[1].replace(',', '.'));
                await points.nth(i).fill(String(Math.round(max * 80) / 100));
            }
            await record.locator('textarea').fill('Nhập đúng điểm theo phiếu ký giả lập.');
            await clickPost(admin, record.getByRole('button'), 302);
        }
        add('Admin nhập điểm doanh nghiệp theo phiếu và lưu nguồn');

        const select = target + '/Lecturer/Evaluations/Select?target=InternshipStudent&targetId=' + placement;
        await success(lecturer, select);
        const gradeLink = lecturer.getByRole('link', { name: 'Chọn mẫu và chấm điểm' }).first();
        if (await gradeLink.count()) {
            await gradeLink.click();
            const scores = lecturer.locator('[data-score]');
            for (let i = 0; i < await scores.count(); i++) {
                const max = Number(await scores.nth(i).getAttribute('max'));
                await scores.nth(i).fill(String(Math.round(max * 90) / 100));
            }
            await clickPost(lecturer, lecturer.getByRole('button', { name: 'Lưu phiếu đánh giá' }), 302);
        }
        add('GVHD nhập phiếu thành phần riêng');
        const preview = target + '/Admin/FinalResults/Preview/Internship/' + placement;
        await success(admin, preview);
        const total = await admin.locator('[data-final-preview]').innerText();
        assert.match(total, /8[.,]50\s*\/\s*10/);
        await admin.screenshot({ path: path.join(evidence, 'admin-grade-preview.png'), fullPage: true });
        const publish = admin.locator('[data-publish-result]');
        if (await publish.count()) await clickPost(admin, publish, 302);
        const student = await login(browser, 'student', 'Student');
        await success(student, target + '/Student/Results');
        assert.match(await student.locator('body').innerText(), /8[.,]50/);
        add('Điểm 8 và 9 tổng hợp 8,50 theo tỷ lệ 50/50 và sinh viên xem sau công bố');
        fs.writeFileSync(path.join(evidence, 'grading-result.json'), JSON.stringify({ placement, passed: report }, null, 2));
    } finally {
        await browser.close();
    }
}

run().catch(error => { console.error(error.stack); process.exitCode = 1; });

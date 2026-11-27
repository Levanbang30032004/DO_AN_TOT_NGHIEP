const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');

const root = path.resolve(__dirname, '../..');
const dll = process.env.STAGE2_CHECKS_DLL || path.join(__dirname, 'bin/Debug/net10.0/Stage2.Checks.dll');
const child = spawn('dotnet', [dll, '--browser-host'], { cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
let passed = 0, output = '', browser, hostUrl;
const errors = [], assets = [];
const diagnosticPages = [];
function check(value, message) { assert.ok(value, message); passed++; process.stdout.write('PASS: ' + message + '\n'); }
const ready = new Promise((resolve, reject) => {
  const timeout = setTimeout(() => reject(new Error('Isolated host readiness timed out')), 60000);
  child.stdout.on('data', bytes => {
    output += bytes.toString();
    const match = output.match(/STAGE2_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);
    if (match) { clearTimeout(timeout); resolve(match[1]); }
  });
  child.stderr.on('data', bytes => { output += bytes.toString(); });
  child.once('error', error => { clearTimeout(timeout); reject(error); });
  child.once('exit', code => { clearTimeout(timeout); reject(new Error('Host exited: ' + code + '\n' + output)); });
});

(async () => {
  try {
    const base = await ready; hostUrl = base;
    browser = await chromium.launch({ channel: 'chrome', headless: true });
    async function login(name, role, ip) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, acceptDownloads: true,
        extraHTTPHeaders: { 'X-Stage1-Client': '10.24.0.' + ip } });
      const page = await context.newPage();
      diagnosticPages.push(page);
      page.on('pageerror', error => errors.push(error.message));
      page.on('response', response => {
        if (['stylesheet', 'script', 'font', 'image'].includes(response.request().resourceType()) && response.status() >= 400) assets.push(response.status());
      });
      await page.goto(base + '/Account/Login');
      await page.locator('[name="Email"]').fill(name + '@example.invalid');
      await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
      await Promise.all([page.waitForURL('**/' + role), page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()]);
      return { context, page };
    }
    async function submit(page, button) { await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), button.click()]); }
    const admin = await login('admin', 'Admin', 1), employer = await login('employer', 'Employer', 2);
    const student = await login('student', 'Student', 3), lecturer = await login('lecturer', 'Lecturer', 4);
    const other = await login('student2', 'Student', 5);
    const local = offset => new Date(Date.now() + 7 * 3600000 + offset * 86400000).toISOString().slice(0, 16);
    const day = offset => local(offset).slice(0, 10);
    await admin.page.goto(base + '/Admin/InternshipRounds/Create');
    await admin.page.locator('[name="Name"]').fill('BROWSER_STAGE2_ROUND');
    await admin.page.locator('[name="TermId"]').selectOption({ label: 'Stage2 fixture term' });
    await admin.page.locator('[name="DepartmentId"]').selectOption({ label: 'Khoa kiểm tra A' });
    await admin.page.locator('[name="RegistrationStart"]').fill(local(-20));
    await admin.page.locator('[name="RegistrationEnd"]').fill(local(10));
    await admin.page.locator('[name="Start"]').fill(day(-14));
    await admin.page.locator('[name="End"]').fill(day(45));
    await submit(admin.page, admin.page.getByRole('button', { name: 'Lưu bản nháp' }));
    check((await admin.page.locator('tbody').innerText()).includes('BROWSER_STAGE2_ROUND'), 'Admin creates a draft round using the real browser form');
    await submit(admin.page, admin.page.getByRole('button', { name: 'Mở đăng ký', exact: true }));
    check((await admin.page.locator('tbody').innerText()).includes('Mở đăng ký'), 'Admin opens a round with configured synthetic GPA/credit conditions');
    await employer.page.goto(base + '/Employer/Internships/Create');
    await employer.page.locator('[name="RoundId"]').selectOption({ label: 'BROWSER_STAGE2_ROUND' });
    await employer.page.locator('[name="Title"]').fill('BROWSER_STAGE2_POSITION');
    await employer.page.locator('[name="Description"]').fill('Browser fixture work description');
    await employer.page.locator('[name="Requirements"]').fill('Browser fixture requirements');
    await employer.page.locator('[name="Deadline"]').fill(local(5));
    await submit(employer.page, employer.page.getByRole('button', { name: 'Gửi Admin duyệt' }));
    check((await employer.page.locator('tbody').innerText()).includes('Chờ xử lý'), 'Employer position waits for Admin review');
    await admin.page.goto(base + '/Admin/InternshipRounds/Positions');
    await submit(admin.page, admin.page.getByRole('button', { name: 'Duyệt tin', exact: true }));
    await student.page.goto(base + '/Student/Internships');
    check((await student.page.locator('tbody').innerText()).includes('BROWSER_STAGE2_POSITION'), 'Student finds the approved position in its department');
    await other.page.goto(base + '/Student/Internships');
    check(!(await other.page.locator('tbody').innerText()).includes('BROWSER_STAGE2_POSITION'), 'Another department does not see this position');
    await student.page.getByRole('link', { name: 'Ứng tuyển', exact: true }).click();
    const pdf = Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\n%%EOF\n');
    await student.page.locator('[name="Cv"]').setInputFiles({ name: 'fixture-cv.pdf', mimeType: 'application/pdf', buffer: pdf });
    await student.page.locator('[name="CoverLetter"]').fill('Browser fixture cover letter');
    await submit(student.page, student.page.getByRole('button', { name: 'Nộp hồ sơ', exact: true }));
    check((await student.page.locator('tbody').innerText()).includes('Chờ xử lý'), 'Student submits a private PDF CV from Chrome');
    await employer.page.goto(base + '/Employer/Internships/Applications');
    await submit(employer.page, employer.page.getByRole('button', { name: 'Tiếp nhận', exact: true }));
    check((await employer.page.locator('tbody').innerText()).includes('Đã tiếp nhận'), 'Employer accepts the application in the browser');
    await admin.page.goto(base + '/Admin/InternshipRounds/Placements');
    await admin.page.getByRole('link', { name: 'Nhật ký và báo cáo', exact: true }).click();
    const placementId = new URL(admin.page.url()).pathname.split('/').at(-1);
    await admin.page.locator('[name="LecturerId"]').selectOption({ label: 'Fixture lecturer — hạn mức 2' });
    await submit(admin.page, admin.page.getByRole('button', { name: 'Lưu phân công', exact: true }));
    check((await admin.page.locator('#admin-main').innerText()).includes('Fixture lecturer'), 'Admin assigns the Lecturer within quota');
    await student.page.goto(base + '/Student/Internships/Diary/' + placementId);
    await student.page.locator('[name="Tasks"]').fill('BROWSER_STAGE2_DIARY');
    await student.page.locator('[name="Results"]').fill('Browser fixture outcome');
    await submit(student.page, student.page.getByRole('button', { name: 'Nộp nhật ký tuần', exact: true }));
    check((await student.page.locator('#admin-main').innerText()).includes('BROWSER_STAGE2_DIARY'), 'Student submits a weekly diary');
    await employer.page.goto(base + '/Employer/Internships/Placement/' + placementId);
    const enterpriseDiary = employer.page.locator('form[action*="/ReviewDiary/"]');
    await enterpriseDiary.locator('[name="Note"]').fill('BROWSER_ENTERPRISE_CONFIRMED');
    await enterpriseDiary.locator('[name="Confirm"]').check();
    await submit(employer.page, enterpriseDiary.getByRole('button', { name: 'Lưu nhận xét', exact: true }));
    check((await employer.page.locator('#admin-main').innerText()).includes('Đã xác nhận'), 'Employer confirms the diary');
    await lecturer.page.goto(base + '/Lecturer/Internships/Placement/' + placementId);
    const lecturerDiary = lecturer.page.locator('form[action*="/ReviewDiary/"]');
    await lecturerDiary.locator('[name="Note"]').fill('BROWSER_LECTURER_FEEDBACK');
    await submit(lecturer.page, lecturerDiary.getByRole('button', { name: 'Lưu nhận xét', exact: true }));
    check((await lecturer.page.locator('#admin-main').innerText()).includes('BROWSER_LECTURER_FEEDBACK'), 'Assigned Lecturer records feedback');
    for (let version = 1; version <= 2; version++) {
      await student.page.goto(base + '/Student/Internships/Report/' + placementId);
      await student.page.locator('[name="File"]').setInputFiles({ name: 'report.pdf', mimeType: 'application/pdf', buffer: pdf });
      await student.page.locator('[name="Note"]').fill('Browser report version ' + version);
      await submit(student.page, student.page.getByRole('button', { name: 'Nộp phiên bản mới', exact: true }));
      check(await student.page.getByRole('heading', { name: 'Cuối kỳ · Phiên bản ' + version, exact: true }).count() === 1, 'Chrome preserves report version ' + version);
    }
    await lecturer.page.goto(base + '/Lecturer/Internships/Placement/' + placementId);
    const reportReview = lecturer.page.locator('form[action*="/ReviewReport/"]').first();
    await reportReview.locator('[name="Note"]').fill('BROWSER_REPORT_APPROVED');
    await submit(lecturer.page, reportReview.getByRole('button'));
    check((await lecturer.page.locator('#admin-main').innerText()).includes('BROWSER_REPORT_APPROVED'), 'Lecturer reviews a specific report version');
    const denied = await other.context.request.get(base + '/Student/Internships/Placement/' + placementId);
    check(denied.status() === 404, 'Browser session cannot inspect another Student placement');
    for (const [actor, url] of [[admin, '/Admin/InternshipRounds'], [employer, '/Employer/Internships/Applications'], [student, '/Student/Internships/Placement/' + placementId], [lecturer, '/Lecturer/Internships/Placement/' + placementId]]) {
      for (const width of [320, 390, 1440]) {
        await actor.page.setViewportSize({ width, height: 950 }); await actor.page.goto(base + url);
        check(await actor.page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1), url.split('/')[1] + ' internship UI fits ' + width + 'px');
      }
    }
    check(await admin.page.locator('.left_col').first().evaluate(el => getComputedStyle(el).backgroundColor) === 'rgb(42, 63, 84)', 'Internship pages preserve the navy template');
    check(errors.length === 0, 'No browser JavaScript errors in the four-role workflow');
    check(assets.length === 0, 'Internship styles/scripts/fonts/images load successfully');
    process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
  } catch (error) {
    process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1;
    for (const page of diagnosticPages) {
      process.stderr.write('PAGE: ' + page.url() + '\n');
      process.stderr.write((await page.locator('.validation-summary-errors').allTextContents()).join('\n') + '\n');
    }
  } finally {
    if (browser) await browser.close();
    if (child.exitCode === null) {
      const exited = new Promise(resolve => child.once('exit', resolve));
      child.stdin.end('STOP\n');
      await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
      if (child.exitCode === null) { child.kill(); await exited; }
    }
    if (hostUrl) {
      const url = new URL(hostUrl);
      const released = await new Promise(resolve => {
        const socket = net.createConnection({ host: url.hostname, port: Number(url.port) });
        socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); });
        socket.setTimeout(1500, () => { socket.destroy(); resolve(false); });
      });
      if (!released) { process.exitCode = 1; process.stderr.write('FAILED: browser host still listening\n'); }
      else process.stdout.write('CLEANUP: Stage2 host stopped and loopback port ' + url.port + ' released\n');
    }
  }
})();

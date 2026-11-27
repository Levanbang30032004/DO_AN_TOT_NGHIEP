const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');

const root = path.resolve(__dirname, '../..');
const dll = process.env.THESIS_WORKFLOW_CHECKS_DLL || path.join(__dirname, 'bin/Debug/net10.0/ThesisWorkflow.Checks.dll');
const child = spawn('dotnet', [dll, '--browser-host'], { cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
process.stdout.write('HOST_PID: ' + child.pid + '\n');
let passed = 0, output = '', browser, hostUrl;
const errors = [], assets = [], pages = [];
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
const ready = new Promise((resolve, reject) => {
  const timer = setTimeout(() => reject(new Error('Thesis workflow host timed out')), 60000);
  child.stdout.on('data', bytes => {
    output += bytes.toString(); const match = output.match(/THESIS_WORKFLOW_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);
    if (match) { clearTimeout(timer); resolve(match[1]); }
  });
  child.stderr.on('data', bytes => { output += bytes.toString(); });
  child.once('error', error => { clearTimeout(timer); reject(error); });
  child.once('exit', code => { clearTimeout(timer); reject(new Error('Host exited ' + code + '\n' + output)); });
});

(async () => {
  try {
    const base = hostUrl = await ready;
    process.stdout.write('HOST_URL: ' + base + '\n');
    browser = await chromium.launch({ channel: 'chrome', headless: true });
    async function login(name, ip) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, acceptDownloads: true,
        extraHTTPHeaders: { 'X-Stage1-Client': '10.29.0.' + ip } });
      const page = await context.newPage(); pages.push(page);
      page.setDefaultTimeout(15000);
      page.on('pageerror', error => errors.push(error.message));
      page.on('response', response => { if (['stylesheet', 'script', 'font', 'image'].includes(response.request().resourceType()) && response.status() >= 400) assets.push(response.status()); });
      await page.goto(base + '/Account/Login');
      await page.locator('[name="Email"]').fill(name + '@example.invalid');
      await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
      await Promise.all([page.waitForURL(url => !url.pathname.startsWith('/Account/Login')), page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()]);
      return { context, page };
    }
    async function submit(page, button) { await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), button.click()]); }
    const student = await login('student', 1), admin = await login('admin', 2), lecturer = await login('lecturer', 3);
    const member = await login('wmember', 4), b = await login('wstudentb', 5), other = await login('wstudentc', 6);
    const groupIds = [];
    for (const person of [student, b, other]) {
      await person.page.goto(base + '/Student/Thesis');
      await person.page.getByRole('link', { name: 'Nguyện vọng', exact: true }).click();
      groupIds.push(new URL(person.page.url()).pathname.split('/').at(-1));
      await person.page.locator('#FirstTopicId').selectOption({ label: 'Topic one · tối đa 3 thành viên · 1 nhóm' });
      await person.page.locator('#SecondTopicId').selectOption({ label: 'Topic two · tối đa 3 thành viên · 1 nhóm' });
      await submit(person.page, person.page.getByRole('button', { name: 'Lưu nguyện vọng của nhóm', exact: true }));
      check((await person.page.locator('.workflow-panel').filter({has:person.page.getByRole('heading',{name:'Nguyện vọng hiện tại',exact:true})}).innerText()).includes('Chờ xét'), 'Representative saves preferences for fixture group ' + groupIds.at(-1));
    }
    const groupId = groupIds[0];
    await member.page.goto(base + '/Student/Thesis/Preferences/' + groupId);
    check(await member.page.locator('#FirstTopicId').count() === 0, 'Ordinary member can inspect wishes but has no representative form');
    await admin.page.goto(base + '/Admin/ThesisWorkflow');
    const roundId = await admin.page.locator('#roundId option').filter({ hasText: /^Workflow fixture$/ }).getAttribute('value');
    await admin.page.locator('#roundId').selectOption(roundId);
    await submit(admin.page, admin.page.getByRole('button', { name: 'Lọc', exact: true }));
    await admin.page.getByRole('link', { name: 'Ghép tự động', exact: true }).click();
    check(await admin.page.getByRole('button', { name: /Xác nhận ghép/ }).count() === 0, 'Preview has no confirm action before registration closes');
    await admin.context.request.post(base + '/__checks/advance-registration');
    await admin.page.reload();
    check(await admin.page.locator('[data-outcome="Matched"]').count() === 2 && await admin.page.locator('[data-outcome="Unmatched"]').count() === 1, 'Preview shows two matches and one group without capacity');
    check((await admin.page.locator('[data-matching-group="' + groupIds[1] + '"]').innerText()).includes('Nguyện vọng 2'), 'Second group falls back to preference two in Chrome');
    check(await admin.page.locator('#sidebar-menu li.current-page').count() === 1, 'Matching keeps one active navigation item');
    for (const width of [320, 390, 768, 1440]) {
      await admin.page.setViewportSize({ width, height: 1000 });
      check(await admin.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), 'Matching preview fits ' + width + 'px');
    }
    admin.page.once('dialog', dialog => dialog.dismiss());
    await admin.page.getByRole('button', { name: /Xác nhận ghép/ }).click();
    check(await admin.page.locator('[data-outcome="Matched"]').count() === 2, 'Cancelling confirmation leaves the preview unchanged');
    admin.page.once('dialog', dialog => dialog.accept());
    await submit(admin.page, admin.page.getByRole('button', { name: /Xác nhận ghép/ }));
    check(await admin.page.locator('[data-outcome="Preserved"]').count() === 2 && await admin.page.getByRole('button', { name: /Xác nhận ghép/ }).count() === 0, 'Confirmed results are preserved and the exhausted preview has no submit button');
    await admin.page.goto(base + '/Admin/ThesisWorkflow/Assignment/' + groupId);
    await admin.page.locator('#ReviewerId').selectOption({ label: 'Fixture wreviewer · hạn mức hướng dẫn 0' });
    await submit(admin.page, admin.page.getByRole('button', { name: 'Lưu phân công', exact: true }));
    check(await admin.page.locator('#ReviewerId').inputValue() !== '', 'Admin assigns a distinct reviewer after automatic matching');
    await admin.page.goto(base + '/Admin/ThesisWorkflow/Milestones/' + roundId);
    for (const [name, days] of [['Browser progress', 1], ['Browser final', 2]]) {
      const form = admin.page.locator('form[action$="/Save/0"]');
      await form.locator('[name="Name"]').fill(name);
      await form.locator('[name="DueDate"]').fill(new Date(Date.now() + (7 + days * 24) * 3600000).toISOString().slice(0, 16));
      await submit(admin.page, form.getByRole('button', { name: 'Thêm mốc', exact: true }));
      check((await admin.page.locator('#admin-main').innerText()).includes(name), 'Admin creates ' + name + ' milestone in Chrome');
    }
    await admin.page.goto(base + '/Admin/ThesisRounds?search=Workflow%20fixture');
    await submit(admin.page, admin.page.getByRole('button', { name: 'Chuyển sang thực hiện: Workflow fixture', exact: true }));
    check((await admin.page.locator('tbody').innerText()).includes('Đang thực hiện'), 'Admin starts the round after automatic assignment');
    const reportUrl = base + '/Student/Thesis/Reports/' + groupId;
    const pdf = Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\n%%EOF\n');
    async function report(version, final = false) {
      await student.page.goto(reportUrl);
      await student.page.locator('#MilestoneId').selectOption({ label: final ? 'Browser final (Nộp cuối, cần ZIP)' : 'Browser progress' });
      await student.page.locator('#WorkCompleted').fill('Browser work v' + version);
      await student.page.locator('#Difficulties').fill('Browser difficulties v' + version);
      await student.page.locator('#NextPlan').fill('Browser next plan v' + version);
      await student.page.locator('#Report').setInputFiles({ name: 'report.pdf', mimeType: 'application/pdf', buffer: pdf });
      if (final) await student.page.locator('#Source').setInputFiles({ name: 'source.zip', mimeType: 'application/zip', buffer: zipFixture() });
      await submit(student.page, student.page.getByRole('button', { name: 'Nộp báo cáo chung của nhóm', exact: true }));
    }
    await report(1);
    check((await student.page.locator('[data-submission-id]').innerText()).includes('Browser work v1'), 'Representative uploads PDF and three progress fields');
    await member.page.goto(reportUrl);
    check(await member.page.locator('#Report').count() === 0 && await member.page.locator('[data-submission-id]').count() === 1, 'Member reads the shared report without an upload form');
    const fileLink = await member.page.getByRole('link', { name: 'Tải PDF v1', exact: true }).getAttribute('href');
    const fileResponse = await member.context.request.get(base + fileLink);
    check(fileResponse.status() === 200 && fileResponse.headers()['content-disposition']?.startsWith('attachment') &&
      (await fileResponse.body()).subarray(0, 5).toString() === '%PDF-', 'Private file endpoint returns attachment PDF for the member browser session');
    const [download] = await Promise.all([member.page.waitForEvent('download'), member.page.getByRole('link', { name: 'Tải PDF v1', exact: true }).click()]);
    check(download.suggestedFilename().endsWith('.pdf'), 'Authorized member downloads the private PDF');
    await lecturer.page.goto(base + '/Lecturer/Thesis/Reports/' + groupId);
    let review = lecturer.page.locator('form[action*="/Feedback/"]').first();
    await review.locator('[name="Content"]').fill('Browser revision requested');
    await review.locator('[name="Decision"]').selectOption('NeedsRevision');
    await submit(lecturer.page, review.getByRole('button', { name: 'Lưu phản hồi', exact: true }));
    check((await lecturer.page.locator('[data-submission-id]').innerText()).includes('Browser revision requested'), 'Assigned supervisor requests revision for the current version');
    await report(2);
    check(await student.page.locator('[data-submission-id]').count() === 2 && (await student.page.locator('#admin-main').innerText()).includes('Browser revision requested'), 'Resubmission preserves old version and feedback');
    await report(1, true);
    check(await student.page.getByRole('link', { name: 'Tải mã nguồn ZIP', exact: true }).count() === 1, 'Final milestone accepts PDF plus ZIP');
    const denial = await other.context.request.get(reportUrl);
    check(denial.status() === 404, 'Another group cannot read shared reports');
    await admin.page.goto(base + '/Admin/ThesisWorkflow/Progress/' + roundId);
    check((await admin.page.locator('#admin-main').innerText()).includes('Browser progress'), 'Admin views progress summary after automatic matching and submissions');
    for (const person of [student, member, lecturer, admin]) {
      await person.page.setViewportSize({ width: 320, height: 1000 });
      check(await person.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), 'Report/progress page fits mobile: ' + new URL(person.page.url()).pathname.split('/')[1]);
    }
    check(await admin.page.locator('.left_col').first().evaluate(el => getComputedStyle(el).backgroundColor) === 'rgb(42, 63, 84)', 'Workflow preserves the navy template');
    check(errors.length === 0 && assets.length === 0, 'Workflow has no JavaScript errors or failed static assets');
    process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
  } catch (error) {
    process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1;
    for (const page of pages) if (!page.isClosed()) process.stderr.write(page.url() + '\n' + (await page.locator('.validation-summary-errors').allTextContents()).join('\n') + '\n');
  } finally {
    if (browser) await browser.close();
    if (child.exitCode === null) {
      const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n');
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
      if (!released || child.exitCode !== 0) { process.exitCode = 1; process.stderr.write('FAILED: browser host cleanup\n'); }
      else process.stdout.write('CLEANUP: Thesis host stopped and loopback port ' + url.port + ' released\n');
    }
  }
})();

// Valid, uncompressed ZIP with one source file; no package or filesystem fixture needed.
function zipFixture() {
  const name = Buffer.from('src/app.txt'), content = Buffer.from('Browser source fixture');
  let crc = 0xffffffff;
  for (const byte of content) { crc ^= byte; for (let bit = 0; bit < 8; bit++) crc = (crc >>> 1) ^ (0xedb88320 & -(crc & 1)); }
  crc = (crc ^ 0xffffffff) >>> 0;
  const local = Buffer.alloc(30); local.writeUInt32LE(0x04034b50); local.writeUInt16LE(20, 4); local.writeUInt32LE(crc, 14);
  local.writeUInt32LE(content.length, 18); local.writeUInt32LE(content.length, 22); local.writeUInt16LE(name.length, 26);
  const central = Buffer.alloc(46); central.writeUInt32LE(0x02014b50); central.writeUInt16LE(20, 4); central.writeUInt16LE(20, 6);
  central.writeUInt32LE(crc, 16); central.writeUInt32LE(content.length, 20); central.writeUInt32LE(content.length, 24); central.writeUInt16LE(name.length, 28);
  const end = Buffer.alloc(22); end.writeUInt32LE(0x06054b50); end.writeUInt16LE(1, 8); end.writeUInt16LE(1, 10);
  end.writeUInt32LE(central.length + name.length, 12); end.writeUInt32LE(local.length + name.length + content.length, 16);
  return Buffer.concat([local, name, content, central, name, end]);
}

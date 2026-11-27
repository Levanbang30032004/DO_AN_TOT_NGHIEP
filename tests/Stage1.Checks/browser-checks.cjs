const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');

const root = path.resolve(__dirname, '../..');
const child = spawn('dotnet', [path.join(__dirname, 'bin/Debug/net10.0/Stage1.Checks.dll'), '--browser-host'], {
  cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true
});
let passed = 0;
let output = '';
let browser;
let hostUrl;
function check(value, message) { assert.ok(value, message); passed++; process.stdout.write('PASS: ' + message + '\n'); }
const ready = new Promise((resolve, reject) => {
  const timeout = setTimeout(() => reject(new Error('Timed out starting the isolated browser host')), 60000);
  child.stdout.on('data', data => {
    output += data.toString();
    const match = output.match(/STAGE1_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/);
    if (match) { clearTimeout(timeout); resolve(match[1]); }
  });
  child.stderr.on('data', data => { output += data.toString(); });
  child.once('error', reject);
  child.once('exit', code => { clearTimeout(timeout); reject(new Error('Host exited before readiness, code ' + code + ': ' + output)); });
});

(async () => {
  try {
    const base = await ready;
    hostUrl = base;
    browser = await chromium.launch({ channel: 'chrome', headless: true });
    const errors = [];
    const assetFailures = [];
    const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, acceptDownloads: true,
      extraHTTPHeaders: { 'X-Stage1-Client': '10.21.0.1' } });
    const page = await context.newPage();
    page.on('pageerror', error => errors.push(error.message));
    page.on('response', response => {
      if (['stylesheet', 'script', 'font', 'image'].includes(response.request().resourceType()) && response.status() >= 400)
        assetFailures.push(response.status());
    });
    async function login(target, name) {
      await target.goto(base + '/Account/Login');
      await target.locator('[name="Email"]').fill(name + '@example.invalid');
      await target.locator('[name="Password"]').fill('Stage1_Checks_2026!');
      await Promise.all([target.waitForURL('**/Admin'), target.getByRole('button', { name: /Đăng nhập/ }).click()]);
    }
    await login(page, 'admin');
    await page.goto(base + '/Admin/Students');
    const headers = await page.locator('table thead th').allTextContents();
    check(headers.includes('Ngành') && headers.includes('Khoa') && headers.length === 8, 'The real Admin table has the academic columns');
    check((await page.locator('tbody').innerText()).includes('Khoa kiểm tra B'), 'Academic data from the second class renders in Chrome');
    check(await page.locator('.left_col').first().evaluate(el => getComputedStyle(el).backgroundColor) === 'rgb(42, 63, 84)', 'The navy template sidebar is preserved');
    await page.goto(base + '/Admin/Students/Create');
    check(await page.locator('[name="MajorId"], [name="DepartmentId"]').count() === 0, 'Student provisioning asks for the existing class rather than duplicate major/department fields');
    await page.locator('[name="StudentCode"]').fill('BROW_MANUAL');
    await page.locator('[name="FullName"]').fill('Browser manual fixture');
    await page.locator('[name="Email"]').fill('browser-manual@example.invalid');
    await page.locator('[name="ClassId"]').selectOption({ label: 'TEST_A' });
    await Promise.all([page.waitForResponse(response => response.url().endsWith('/Admin/Students/Create') && response.request().method() === 'POST'),
      page.getByRole('button', { name: 'Thêm sinh viên', exact: true }).click()]);
    check(await page.locator('[name="token"]').count() === 1, 'Manual creation displays the one-time handover UI');
    await page.goto(base + '/Admin/Students/Import');
    const fixture = await context.request.get(base + '/__checks/fixture.xlsx');
    await page.locator('input[type="file"]').setInputFiles({ name: 'students.xlsx', mimeType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', buffer: await fixture.body() });
    await Promise.all([page.waitForResponse(response => response.url().endsWith('/Admin/Students/Preview')),
      page.getByRole('button', { name: 'Kiểm tra dữ liệu', exact: true }).click()]);
    check((await page.locator('body').innerText()).includes('1 dòng hợp lệ') && (await page.locator('body').innerText()).includes('3 dòng lỗi'), 'Chrome import preview displays per-row validation');
    const previewId = await page.locator('[name="previewId"]').inputValue();
    const previewCsrf = await page.locator('[name="__RequestVerificationToken"]').first().inputValue();
    await Promise.all([page.waitForResponse(response => response.url().endsWith('/Admin/Students/ConfirmImport')),
      page.getByRole('button', { name: 'Xác nhận import các dòng hợp lệ', exact: true }).click()]);
    check((await page.locator('body').innerText()).includes('Đã lưu 1 sinh viên'), 'Browser confirmation saves the valid row');
    const token = await page.locator('[name="token"]').inputValue();
    const csrf = await page.locator('[name="__RequestVerificationToken"]').first().inputValue();
    const replay = await context.request.post(base + '/Admin/Students/ConfirmImport', { form: { previewId, __RequestVerificationToken: previewCsrf } });
    const replayText = await page.evaluate(html => new DOMParser().parseFromString(html, 'text/html').body.textContent, await replay.text());
    check(replayText.includes('Bản xem trước đã hết hạn'), 'The UI preview cannot be confirmed a second time');
    const other = await browser.newContext({ extraHTTPHeaders: { 'X-Stage1-Client': '10.21.0.2' } });
    const otherPage = await other.newPage(); await login(otherPage, 'admin2');
    await otherPage.goto(base + '/Admin/Students/Import');
    const otherCsrf = await otherPage.locator('[name="__RequestVerificationToken"]').first().inputValue();
    const forbidden = await other.request.post(base + '/Admin/Students/DownloadHandover', { form: { token, __RequestVerificationToken: otherCsrf } });
    check(forbidden.status() === 410, 'Another browser logged in as a different Admin cannot download the file');
    const downloadPromise = page.waitForEvent('download');
    await page.getByRole('button', { name: /Tải Excel bàn giao một lần/ }).click();
    const download = await downloadPromise;
    const chunks = [];
    for await (const chunk of await download.createReadStream()) chunks.push(chunk);
    const inspected = await context.request.post(base + '/__checks/inspect-workbook', { data: Buffer.concat(chunks) });
    const credentials = await inspected.json();
    const leaked = await page.evaluate(password => document.documentElement.textContent.includes(password) ||
      [...document.querySelectorAll('*')].some(element => [...element.attributes].some(attribute => attribute.value.includes(password))), credentials[0].password);
    check(credentials.length === 1 && credentials[0].email === 'browser-import@example.invalid' && !leaked, 'Downloaded Excel contains only the created account and its password is absent from HTML text and attributes');
    const again = await context.request.post(base + '/Admin/Students/DownloadHandover', { form: { token, __RequestVerificationToken: csrf } });
    check(again.status() === 410, 'The real browser handover cannot be downloaded twice');
    await page.goto(base + '/Admin/Students/Create');
    await page.locator('[name="StudentCode"]').fill('BROW_EXPIRE');
    await page.locator('[name="FullName"]').fill('Browser expiry fixture');
    await page.locator('[name="Email"]').fill('browser-expiry@example.invalid');
    await page.locator('[name="ClassId"]').selectOption({ label: 'TEST_A' });
    await Promise.all([page.waitForResponse(response => response.url().endsWith('/Admin/Students/Create') && response.request().method() === 'POST'),
      page.getByRole('button', { name: 'Thêm sinh viên', exact: true }).click()]);
    const expiring = await page.locator('[name="token"]').inputValue();
    const expiryCsrf = await page.locator('[name="__RequestVerificationToken"]').first().inputValue();
    await context.request.post(base + '/__checks/advance');
    const expired = await context.request.post(base + '/Admin/Students/DownloadHandover', { form: { token: expiring, __RequestVerificationToken: expiryCsrf } });
    check(expired.status() === 410, 'The browser handover is unavailable after fifteen minutes');
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(base + '/Admin/Students');
    check(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1), 'The Admin student list has no page-wide horizontal overflow at 390px');
    await page.setViewportSize({ width: 320, height: 800 });
    check(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1), 'The Admin student list has no page-wide horizontal overflow at 320px');
    check(errors.length === 0, 'The Admin workflows produce no browser JavaScript errors');
    check(assetFailures.length === 0, 'Admin styles, scripts, fonts and images load without resource errors');
    await other.close(); await context.close();
    process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
  } catch (error) {
    process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`);
    process.exitCode = 1;
  } finally {
    if (browser) await browser.close();
    const exited = new Promise(resolve => child.once('exit', resolve));
    if (child.exitCode === null) child.stdin.end('STOP\n');
    await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
    if (child.exitCode === null) child.kill();
    if (hostUrl) {
      const net = require('node:net');
      const url = new URL(hostUrl);
      const released = await new Promise(resolve => {
        const socket = net.createConnection({ host: url.hostname, port: Number(url.port) });
        socket.once('error', () => resolve(true));
        socket.once('connect', () => { socket.destroy(); resolve(false); });
        socket.setTimeout(1500, () => { socket.destroy(); resolve(false); });
      });
      if (!released) { process.exitCode = 1; process.stderr.write('FAILED: browser host port still listening\n'); }
      else process.stdout.write('CLEANUP: browser host stopped and loopback port ' + url.port + ' released\n');
    }
  }
})();

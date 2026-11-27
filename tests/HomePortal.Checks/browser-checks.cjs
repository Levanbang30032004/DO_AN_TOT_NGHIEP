const { chromium } = require('playwright');
const { spawn } = require('node:child_process');
const path = require('node:path');
const assert = require('node:assert/strict');
const net = require('node:net');

const root = path.resolve(__dirname, '../..');
const dll = process.env.HOME_PORTAL_CHECKS_DLL || path.join(__dirname, 'bin/Debug/net10.0/HomePortal.Checks.dll');
const child = spawn('dotnet', [dll, '--browser-host'], { cwd: root, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
let passed = 0, output = '', browser, hostUrl;
const errors = [], assetFailures = [], pages = [];
const check = (condition, label) => { assert.ok(condition, label); passed++; process.stdout.write('PASS: ' + label + '\n'); };
process.stdout.write('HOST_PID: ' + child.pid + '\n');
const ready = new Promise((resolve, reject) => {
  const timer = setTimeout(() => reject(new Error('Portal host timed out')), 60000);
  child.stdout.on('data', bytes => { output += bytes.toString(); const found = output.match(/HOME_PORTAL_BROWSER_READY (http:\/\/127\.0\.0\.1:\d+)/); if (found) { clearTimeout(timer); resolve(found[1]); } });
  child.stderr.on('data', bytes => { output += bytes.toString(); });
  child.once('error', error => { clearTimeout(timer); reject(error); });
  child.once('exit', code => { clearTimeout(timer); reject(new Error('Portal host exited ' + code + '\n' + output)); });
});

(async () => {
  try {
    const base = hostUrl = await ready; process.stdout.write('HOST_URL: ' + base + '\n');
    browser = await chromium.launch({ channel: 'chrome', headless: true });
    async function session(name, ip) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, extraHTTPHeaders: { 'X-Stage1-Client': '10.31.0.' + ip } });
      const page = await context.newPage(); pages.push(page); page.setDefaultTimeout(12000);
      page.on('pageerror', error => errors.push(error.message));
      page.on('response', response => { if (['stylesheet', 'script', 'font', 'image'].includes(response.request().resourceType()) && response.status() >= 400) assetFailures.push(response.url()); });
      if (name !== 'Guest') {
        await page.goto(base + '/Account/Login');
        await page.locator('[name="Email"]').fill(name.toLowerCase() + '@example.invalid');
        await page.locator('[name="Password"]').fill('Stage1_Checks_2026!');
        await Promise.all([page.waitForURL(url => url.pathname === '/' + name), page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()]);
        check(await page.locator('#admin-main').isVisible(), name + ' signs in to its existing dashboard');
      }
      return { context, page };
    }
    const sessions = {};
    for (const [i, role] of ['Guest', 'Student', 'Lecturer', 'Employer', 'Admin'].entries()) {
      const actor = sessions[role] = await session(role, i + 1);
      for (const url of ['/', '/Home/About', '/Home/Guide']) {
        for (const width of [320, 390, 768, 1440]) {
          await actor.page.setViewportSize({ width, height: 1000 });
          const response = await actor.page.goto(base + url);
          const fits = await actor.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1);
          if (!fits) process.stdout.write('OVERFLOW: ' + JSON.stringify(await actor.page.evaluate(() => ({ viewport: innerWidth, width: document.documentElement.scrollWidth,
            elements: [...document.querySelectorAll('body *')].filter(node => { const box = node.getBoundingClientRect(); return box.width > 0 && (box.right > innerWidth + 1 || box.left < -1); })
              .slice(0, 16).map(node => ({ tag: node.tagName, css: node.className, left: node.getBoundingClientRect().left, right: node.getBoundingClientRect().right })) }))) + '\n');
          check(response.status() === 200 && fits, role + ' ' + url + ' fits ' + width + 'px');
          if (width === 320) {
            const toggle = actor.page.locator('.navbar-toggler');
            await toggle.click(); await actor.page.locator('#main-navigation.show').waitFor();
            check(await toggle.getAttribute('aria-expanded') === 'true' && await actor.page.getByRole('navigation', { name: 'Điều hướng chính' }).isVisible(), 'Mobile menu works for ' + role + url);
            await toggle.click(); await actor.page.locator('#main-navigation.show').waitFor({ state: 'hidden' });
          }
        }
        check(await actor.page.locator('h1').count() === 1 && await actor.page.locator('.site-header .active').count() === 1, role + ' has one page heading and active public menu on ' + url);
      }
      await actor.page.goto(base + '/');
      if (role === 'Guest') {
        check(await actor.page.locator('[data-portal-role]').count() === 0 && await actor.page.locator('a[href*="RegisterStudent"]').count() === 0, 'Guest has no work shortcuts or student signup');
        check(await actor.page.locator('.hero-actions a[href="/Account/Login"]').first().isVisible() && await actor.page.locator('a[href="/Account/RegisterEmployer"]').count() > 0, 'Guest sees login and employer registration');
      } else {
        check(await actor.page.locator('[data-portal-role]').count() === 1 && await actor.page.locator('[data-portal-role="' + role + '"]').count() === 1, role + ' sees only its authorized shortcuts');
        const links = await actor.page.locator('#khong-gian a').evaluateAll(nodes => [...new Set(nodes.map(node => node.getAttribute('href')))]);
        for (const link of links) {
          const response = await actor.context.request.get(base + link);
          check(response.status() === 200, role + ' work link resolves: ' + link);
        }
        const firstLink = actor.page.locator('.portal-actions li a').first(); const destination = await firstLink.getAttribute('href');
        await Promise.all([actor.page.waitForURL(base + destination), firstLink.click()]);
        check(await actor.page.locator('#admin-main').isVisible(), role + ' opens a real workflow from its homepage');
        await actor.page.setViewportSize({ width: 320, height: 1000 });
        await actor.page.goto(base + '/' + role);
        check(await actor.page.locator('#admin-main').isVisible() && await actor.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), role + ' dashboard still works at 320px');
      }
    }
    const guest = sessions.Guest.page;
    await guest.goto(base + '/'); await guest.keyboard.press('Tab');
    check(await guest.locator('.skip-link').evaluate(node => node === document.activeElement), 'Keyboard reaches the skip link first');
    await guest.keyboard.press('Enter');
    check(await guest.locator('#main-content').evaluate(node => node === document.activeElement), 'Skip link moves focus to public main content');
    await guest.goto(base + '/Home/Guide#khoa-luan'); await guest.locator('#thesis-panel.show.active').waitFor();
    check(await guest.locator('#thesis-tab').getAttribute('aria-selected') === 'true', 'Thesis deep link opens its real guide tab');
    await Promise.all([guest.waitForURL(url => url.hash === '#thuc-tap'), guest.locator('#internship-tab').click()]);
    check(await guest.locator('#internship-tab').getAttribute('aria-selected') === 'true' && new URL(guest.url()).hash === '#thuc-tap', 'Guide tab switch updates its fragment');
    for (const [fragment, panel] of [['sinh-vien', 'student-role'], ['giang-vien', 'lecturer-role'], ['doanh-nghiep', 'employer-role'], ['quan-tri', 'admin-role'], ['quan-ly', 'admin-role']]) {
      await guest.goto(base + '/Home/Guide#' + fragment); await guest.locator('#' + panel + '.show').waitFor();
      check(await guest.locator('#' + panel).isVisible(), 'Role guide deep link opens ' + fragment);
    }
    await guest.goto(base + '/Account/RegisterEmployer');
    check(await guest.locator('form').count() > 0 && await guest.locator('.account-shell').isVisible(), 'Employer registration still uses the existing account form');
    await guest.goto(base + '/Account/Login');
    for (const width of [320, 390, 768, 1440]) {
      await guest.setViewportSize({ width, height: 1000 });
      check(await guest.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1) && await guest.locator('[name="Email"]').isVisible(), 'Login layout is preserved at ' + width + 'px');
    }
    await guest.goto(base + '/');
    check(await guest.locator('.site-header').evaluate(node => getComputedStyle(node).backgroundColor) === 'rgb(10, 38, 64)' &&
      await guest.locator('.hero-actions .btn-success').first().evaluate(node => getComputedStyle(node).backgroundColor) === 'rgb(101, 228, 163)', 'Public portal preserves Boldo navy and mint');
    check(errors.length === 0 && assetFailures.length === 0, 'Public/account/dashboard assets load without JavaScript errors');
    process.stdout.write(`Passed: ${passed}, Failed: 0, Skipped: 0\n`);
  } catch (error) {
    process.stderr.write(`Passed: ${passed}, Failed: 1, Skipped: 0\n${error.stack}\n`); process.exitCode = 1;
    for (const page of pages) if (!page.isClosed()) process.stderr.write('PAGE: ' + page.url() + '\n');
  } finally {
    if (browser) await browser.close();
    if (child.exitCode === null) {
      const exited = new Promise(resolve => child.once('exit', resolve)); child.stdin.end('STOP\n');
      await Promise.race([exited, new Promise(resolve => setTimeout(resolve, 10000))]);
      if (child.exitCode === null) { child.kill(); await exited; }
    }
    if (hostUrl) {
      const url = new URL(hostUrl); const released = await new Promise(resolve => {
        const socket = net.createConnection({ host: url.hostname, port: Number(url.port) });
        socket.once('error', () => resolve(true)); socket.once('connect', () => { socket.destroy(); resolve(false); });
        socket.setTimeout(1500, () => { socket.destroy(); resolve(false); });
      });
      if (!released || child.exitCode !== 0) { process.exitCode = 1; process.stderr.write('FAILED: portal host cleanup\n'); }
      else process.stdout.write('CLEANUP: Portal host stopped and loopback port ' + url.port + ' released\n');
    }
  }
})();

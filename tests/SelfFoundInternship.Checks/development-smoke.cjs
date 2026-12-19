const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const [credentialPath, evidence] = process.argv.slice(2);
const entries = JSON.parse(fs.readFileSync(credentialPath, 'utf8').replace(/^\uFEFF/, ''));
const base = 'http://localhost:7176';

async function open(page, route) {
    const response = await page.goto(base + route, { waitUntil: 'domcontentloaded' });
    assert.equal(response.status(), 200, route);
    await page.waitForLoadState('load');
}

async function main() {
    const browser = await chromium.launch({ channel: 'chrome', headless: true, args: ['--disable-gpu', '--renderer-process-limit=2'] });
    const outcomes = [];
    try {
        for (const role of ['Admin', 'Student', 'Lecturer', 'Employer']) {
            const account = entries.find(entry => entry.Role === role);
            assert.ok(account, 'Missing existing synthetic credential for ' + role);
            const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
            try {
                await open(page, '/Account/Login');
                await page.locator('#Email').fill(account.Email);
                await page.locator('#Password').fill(account.Password);
                await Promise.all([
                    page.waitForURL(url => url.pathname === '/' + role, { timeout: 15000 }),
                    page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
                ]);
                if (role === 'Employer') {
                    const response = await page.request.get(base + '/Employer/Internships/Applications');
                    assert.equal(response.status(), 200);
                    const forbidden = await page.request.get(base + '/Admin/SelfFoundInternships');
                    assert.equal(forbidden.status(), 403);
                } else {
                    await open(page, '/' + role + '/SelfFoundInternships');
                    assert.match(await page.locator('h1').innerText(), /tự tìm/i);
                    if (role === 'Student') {
                        const rounds = page.locator('select[name=roundId] option');
                        assert.ok(await rounds.count() > 0);
                        const round = await rounds.first().getAttribute('value');
                        await open(page, '/Student/SelfFoundInternships/New?roundId=' + round);
                        assert.ok(await page.locator('#Form_CompanyName').isVisible());
                    }
                    if (role === 'Admin') {
                        const excel = await page.request.get(base + '/Admin/SelfFoundInternships/Export');
                        assert.equal(excel.status(), 200);
                        fs.writeFileSync(path.join(evidence, 'development-empty-export.xlsx'), await excel.body());
                    }
                    await page.screenshot({ path: path.join(evidence, 'development-' + role.toLowerCase() + '.png'), fullPage: true });
                }
                outcomes.push(role);
                console.log(role + ' PASS');
            } finally { await page.close(); }
        }
        fs.writeFileSync(path.join(evidence, 'development-ui-smoke.json'), JSON.stringify({ Origin: base, Passed: outcomes, BusinessWrites: false }, null, 2));
    } finally { await browser.close(); }
}

main().catch(error => {
    let message = error.message;
    for (const account of entries) {
        for (const value of [account.Email, account.Password]) if (value) message = message.replaceAll(value, '[credential]');
    }
    console.error(message);
    process.exitCode = 1;
});

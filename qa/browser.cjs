const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { execFileSync } = require('node:child_process');

const baseURL = process.env.QAHWET_QA_URL || 'http://127.0.0.1:5081';
const output = process.env.QAHWET_QA_OUTPUT || '/tmp/opencode/ahwa-qa';
const qaDatabase = process.env.QAHWET_QA_DB;
const executablePath = process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE;
const pin = process.env.QAHWET_QA_PIN || '1234';

// Run against a separate app/database. This suite creates real orders and payments.
assert.notEqual(new URL(baseURL).port, '5080', 'Use the isolated QA server, not the shop server');
fs.mkdirSync(output, { recursive: true });
const errors = [];
const checks = [];
let browser;

function watch(page) {
  page.on('pageerror', error => errors.push(error.message));
  page.on('response', response => { if (response.status() >= 500) errors.push(`${response.status()} ${response.url()}`); });
}
async function text(locator, value) { assert.ok((await locator.innerText()).includes(value), `Missing text: ${value}`); }
async function noOverflow(page, label) {
  const result = await page.evaluate(() => ({
    viewport: innerWidth, width: document.documentElement.scrollWidth,
    overflowing: Array.from(document.querySelectorAll('body *')).filter(el => {
      if (el.closest('[hidden]') || getComputedStyle(el).position === 'fixed') return false;
      const rect = el.getBoundingClientRect();
      return rect.width && (rect.left < -1 || rect.right > innerWidth + 1);
    }).slice(0, 8).map(el => `${el.tagName}.${el.className}`)
  }));
  assert.ok(result.width <= result.viewport, `${label}: horizontal overflow ${JSON.stringify(result)}`);
}
async function token(page) { return page.locator('input[name="__RequestVerificationToken"]').first().inputValue(); }
async function post(context, page, route, form = {}, ajax = false, follow = true) {
  const response = await context.request.post(route, {
    form: { ...form, __RequestVerificationToken: await token(page) },
    headers: ajax ? { 'X-Requested-With': 'XMLHttpRequest' } : {},
    maxRedirects: ajax || !follow ? 0 : 10
  });
  assert.ok(response.status() < 500, `${route}: ${response.status()}`);
  return response;
}
async function waitForCount(page, expected) {
  await page.waitForFunction(count => document.querySelector('[data-cart-count]')?.textContent === String(count), expected);
}
async function capture(page, name) {
  // Full-page capture does not scroll for IntersectionObserver. Reveal each region.
  await page.evaluate(async () => {
    for (let y = 0; y < document.documentElement.scrollHeight; y += innerHeight * .8) {
      window.scrollTo({ top: y, behavior: 'instant' });
      await new Promise(requestAnimationFrame);
      await new Promise(requestAnimationFrame);
    }
    window.scrollTo({ top: 0, behavior: 'instant' });
  });
  await page.waitForTimeout(350);
  assert.equal(await page.locator('main .fade-up:not(.is-visible)').count(), 0, 'Every reveal region must become visible when scrolled into view');
  await page.screenshot({ path: path.join(output, name), fullPage: true, animations: 'disabled' });
}
async function login(page) {
  await page.goto('/Staff/Login');
  await page.locator('#Pin').fill(pin);
  await Promise.all([page.waitForURL('**/Staff/Orders'), page.locator('main button[type="submit"]').click()]);
}

(async () => {
  browser = await chromium.launch({ executablePath, headless: true, args: ['--no-sandbox'] });
  const customer = await browser.newContext({ baseURL, viewport: { width: 360, height: 900 } });
  const page = await customer.newPage();
  watch(page);
  await page.goto('/');
  assert.equal(await page.locator('html').getAttribute('dir'), 'rtl');
  assert.equal(await page.locator('html').getAttribute('data-theme'), null);
  assert.equal(await page.locator('.menu-card[data-item-id]').count(), 20);
  assert.equal(await page.locator('[data-category-group]').count(), 4);
  assert.equal(await page.locator('link[href*="fonts.googleapis.com/css"]').count(), 1);
  assert.equal(await page.locator('main [style]').count(), 0);
  await noOverflow(page, '360 home');
  const csrf = await customer.request.post('/Cart/Add', { form: { itemId: 1 } });
  assert.equal(csrf.status(), 400);

  // The exported category anchors remain useful without JS; JS filters in place.
  await page.locator('[data-category-chip="cold-drinks"]').click();
  assert.equal(await page.locator('[data-category-group]:visible').count(), 1);
  await page.locator('[data-category-chip="all"]').click();
  assert.equal(await page.locator('[data-category-group]:visible').count(), 4);
  checks.push('RTL, light theme, single font import, menu bindings, category filters, antiforgery');

  const add = page.locator('.menu-card[data-item-id="1"] button[type="submit"]');
  const initialUrl = page.url();
  await add.click();
  await waitForCount(page, 1);
  assert.equal(page.url(), initialUrl);
  await text(add, 'اتضاف');
  await page.locator('.header-actions [data-drawer-open]').click();
  const drawer = page.locator('#cart-drawer');
  assert.equal(await drawer.getAttribute('aria-hidden'), 'false');
  assert.equal(await page.locator('main').evaluate(el => el.inert), true);
  const drawerLast = drawer.locator('a').last();
  await drawerLast.focus();
  await page.keyboard.press('Tab');
  assert.equal(await page.evaluate(() => document.activeElement.hasAttribute('data-drawer-close')), true);
  await page.keyboard.press('Escape');
  assert.equal(await page.locator('main').evaluate(el => el.inert), false);
  assert.equal(await page.evaluate(() => document.activeElement.hasAttribute('data-drawer-open')), true);
  checks.push('AJAX add, badge/total/drawer updates, keyboard trap, Escape and focus restoration');

  await page.goto('/Cart');
  const mainLines = page.locator('main [data-cart-items-container]');
  await mainLines.locator('form[action="/Cart/Increase"] button').click();
  await waitForCount(page, 2);
  await mainLines.locator('form[action="/Cart/Decrease"] button').click();
  await waitForCount(page, 1);
  await post(customer, page, '/Cart/Add', { itemId: 4 }, true);
  await post(customer, page, '/Cart/Add', { itemId: 13 }, true);
  await page.reload();
  await waitForCount(page, 3);
  await noOverflow(page, '360 populated cart');
  await capture(page, 'cart-populated-360.png');
  assert.equal(await page.locator('#CustomerName').getAttribute('name'), 'CustomerName');
  assert.equal(await page.locator('#TableNumber').getAttribute('name'), 'TableNumber');
  assert.equal(await page.locator('#IsTakeaway').getAttribute('name'), 'IsTakeaway');
  assert.equal(await page.locator('#CustomerName').getAttribute('maxlength'), '60');
  const badCheckout = await post(customer, page, '/Order/Create', { CustomerName: 'أحمد' }, false, false);
  assert.equal(badCheckout.status(), 302);
  assert.equal(badCheckout.headers().location, '/Cart');
  await page.goto('/Cart');
  await text(page.locator('.validation-summary-errors'), 'اكتب رقم الترابيزة');
  assert.equal(await page.locator('#CustomerName').inputValue(), 'أحمد');
  await page.locator('#TableNumber').fill('7');
  await Promise.all([page.waitForURL('**/Order/Confirm/*'), page.locator('[data-checkout-submit]').click()]);
  const orderId = Number(page.url().split('/').pop());
  await text(page.locator('h1'), 'تمام يا غالي');
  assert.equal(await page.locator('.step[aria-current="step"]').getAttribute('data-status'), 'New');
  const confirmUrl = page.url();
  checks.push('AJAX quantities, exact input names, 60-character limit, PRG errors and input retention, dine-in checkout');

  const staff = await browser.newContext({ baseURL, viewport: { width: 1280, height: 900 } });
  const staffPage = await staff.newPage();
  watch(staffPage);
  for (const route of ['/Staff/Orders', `/Staff/Bill/${orderId}`, '/Staff/Today']) {
    await staffPage.goto(route);
    assert.match(staffPage.url(), /\/Staff\/Login$/);
  }
  assert.equal((await staff.request.get(`/Order/Confirm/${orderId}`)).status(), 404);
  await staffPage.locator('#Pin').fill('9999');
  await Promise.all([staffPage.waitForNavigation(), staffPage.locator('main button[type="submit"]').click()]);
  await text(staffPage.locator('.pin-error'), 'معلش');
  assert.equal(await staffPage.locator('#Pin').inputValue(), '');
  assert.equal(await staffPage.locator('.pin-dots .pin-dot').count(), 4);
  await staffPage.locator('[data-pin-key="1"]').click();
  await staffPage.locator('[data-pin-key="2"]').click();
  assert.equal(await staffPage.locator('.pin-dot.is-filled').count(), 2);
  await login(staffPage);
  const staffCard = () => staffPage.locator(`.order-card[data-order-id="${orderId}"]`);
  await text(staffCard(), 'أحمد');
  await staffPage.goto('/Staff/Today');
  const baselineRevenue = Number(await staffPage.locator('[data-count-up]').nth(0).getAttribute('data-count-up'));
  const baselinePaid = Number(await staffPage.locator('[data-count-up]').nth(1).getAttribute('data-count-up'));
  checks.push('Staff authorization, confirmation privacy, wrong-PIN PRG, four PIN dots and keypad');

  // Responsive QA covers every supplied page at all requested viewport widths.
  const routes = [
    [page, '/', 'home'], [page, '/Cart', 'empty-cart'], [page, confirmUrl, 'confirm'],
    [page, '/Staff/Login', 'login'], [page, '/missing-ahwa-page', '404'],
    [staffPage, '/Staff/Orders', 'orders'], [staffPage, `/Staff/Bill/${orderId}`, 'bill'],
    [staffPage, '/Staff/Today', 'today']
  ];
  for (const width of [360, 768, 1280]) {
    for (const [target, route, name] of routes) {
      await target.setViewportSize({ width, height: 900 });
      const response = await target.goto(route);
      assert.equal(response.status(), name === '404' ? 404 : 200);
      await target.evaluate(() => document.fonts.ready);
      await target.locator('main').evaluate(el => el.scrollIntoView());
      await target.waitForTimeout(250);
      await noOverflow(target, `${width} ${name}`);
      await capture(target, `${name}-${width}.png`);
    }
  }
  checks.push('360/768/1280px: Home, empty Cart, Confirm, Login, Orders, Bill, Today and real HTTP 404');

  await staffPage.goto('/Staff/Orders');
  await staffCard().locator('button[type="submit"]').click();
  await staffPage.waitForSelector(`[data-kanban-col="Preparing"] .order-card[data-order-id="${orderId}"]`);
  const rejected = await post(staff, staffPage, `/Staff/Advance/${orderId}`, { expectedStatus: 'New' }, true);
  assert.equal((await rejected.json()).ok, false);
  await staffCard().locator('button[type="submit"]').click();
  await staffPage.waitForSelector(`[data-kanban-col="Served"] .order-card[data-order-id="${orderId}"]`);
  assert.match(await staffCard().locator('form').getAttribute('action'), /CloseBill/);
  const cannotAdvanceToPaid = await post(staff, staffPage, `/Staff/Advance/${orderId}`, { expectedStatus: 'Served' }, true);
  assert.equal((await cannotAdvanceToPaid.json()).ok, false);
  await staffPage.goto(`/Staff/Bill/${orderId}`);
  await text(staffPage.locator('.invoice-total'), '105 ج.م');
  await Promise.all([staffPage.waitForNavigation(), staffPage.locator('form[action*="CloseBill"] button').click()]);
  await text(staffPage.locator('.paid-stamp'), 'اتدفع');
  assert.equal(await staffPage.locator('form[action*="CloseBill"] button').isDisabled(), true);
  await staffPage.emulateMedia({ media: 'print' });
  assert.equal(await staffPage.locator('.site-header').isVisible(), false);
  assert.equal(await staffPage.locator('.invoice-actions').isVisible(), false);
  assert.equal(await staffPage.locator('.invoice-card').evaluate(el => getComputedStyle(el).boxShadow), 'none');
  await capture(staffPage, 'bill-print.png');
  await staffPage.emulateMedia({ media: 'screen' });
  await staffPage.goto('/Staff/Today');
  assert.equal(Number(await staffPage.locator('[data-count-up]').nth(0).getAttribute('data-count-up')), baselineRevenue + 105);
  assert.equal(Number(await staffPage.locator('[data-count-up]').nth(1).getAttribute('data-count-up')), baselinePaid + 1);
  await staffPage.goto('/Staff/Orders');
  assert.equal(await staffCard().count(), 0);
  checks.push('AJAX New → Preparing → Served, stale-status rejection, CloseBill-only payment, paid stamp, daily totals, print CSS');

  for (const range of ['today', 'week', 'all']) {
    await page.goto(`/?range=${range}`);
    assert.equal(await page.locator('.filter-tab.is-active').getAttribute('href'), `/?range=${range}#top-sellers`);
    await text(page.locator('.top-seller-card').first(), 'شاي على الفحم');
    await noOverflow(page, `${range} with populated top sellers`);
  }
  // Populated top sellers use a three-column export layout at 768px.
  await page.setViewportSize({ width: 768, height: 900 });
  await noOverflow(page, '768 populated top sellers');
  await capture(page, 'home-populated-768.png');
  checks.push('today/week/all report links and populated top-seller bindings');

  const noJs = await browser.newContext({ baseURL, javaScriptEnabled: false, viewport: { width: 360, height: 900 } });
  const plain = await noJs.newPage();
  watch(plain);
  await plain.goto('/');
  assert.equal(await plain.locator('html').getAttribute('class'), null);
  assert.equal(await plain.locator('h1').evaluate(el => getComputedStyle(el).opacity), '1');
  await plain.locator('.menu-card[data-item-id="1"] button').click();
  await plain.goto('/Cart');
  await text(plain.locator('main .cart-line'), 'شاي على الفحم');
  await plain.locator('#CustomerName').fill('منى');
  await plain.locator('#IsTakeaway').check();
  await Promise.all([plain.waitForURL('**/Order/Confirm/*'), plain.locator('[data-checkout-submit]').click()]);
  await text(plain.locator('main'), 'تيك أواي');
  const plainId = Number(plain.url().split('/').pop());
  const plainStaff = await noJs.newPage();
  await login(plainStaff);
  for (let i = 0; i < 3; i++) {
    const card = plainStaff.locator(`.order-card[data-order-id="${plainId}"]`);
    await Promise.all([plainStaff.waitForNavigation(), card.locator('button[type="submit"]').click()]);
  }
  assert.equal(await plainStaff.locator(`.order-card[data-order-id="${plainId}"]`).count(), 0);
  checks.push('No JS: visible content, native cart forms, takeaway checkout, PIN, every staff transition and CloseBill');

  const reduced = await browser.newContext({ baseURL, reducedMotion: 'reduce', viewport: { width: 360, height: 900 } });
  const quiet = await reduced.newPage();
  watch(quiet);
  await quiet.goto('/');
  await quiet.waitForTimeout(100);
  assert.equal(await quiet.locator('.hero-title').evaluate(el => getComputedStyle(el).transform), 'none');
  assert.equal(await quiet.locator('.hero-title').evaluate(el => getComputedStyle(el).animationDuration), '0.001s');
  const reducedCounts = await quiet.locator('[data-count-up]').evaluateAll(els => els.every(el => Number(el.textContent.replace(/,/g, '')) === Number(el.dataset.countUp)));
  assert.equal(reducedCounts, true);
  await quiet.locator('.header-actions [data-drawer-open]').click();
  await noOverflow(quiet, 'reduced motion drawer');
  await quiet.keyboard.press('Escape');
  checks.push('Reduced motion: final counts, no hero transforms, 1ms fades and usable drawer');

  const fallback = await browser.newContext({ baseURL });
  const fallbackPage = await fallback.newPage();
  await fallbackPage.goto('/');
  await fallbackPage.route('**/Cart/Add', route => {
    if (route.request().headers()['x-requested-with'] === 'XMLHttpRequest') return route.abort();
    return route.continue();
  });
  await Promise.all([fallbackPage.waitForNavigation(), fallbackPage.locator('.menu-card[data-item-id="1"] button').click()]);
  await fallbackPage.goto('/Cart');
  await text(fallbackPage.locator('main .cart-line'), 'شاي على الفحم');
  checks.push('Fetch failure falls back to native form submission');

  if (qaDatabase) {
    assert.ok(path.resolve(qaDatabase).startsWith('/tmp/opencode/') && path.basename(qaDatabase).includes('qa'), 'Only mutate the isolated temporary QA database');
    const availability = value => execFileSync('python3', ['-c',
      'import sqlite3,sys; db=sqlite3.connect(sys.argv[1]); db.execute("UPDATE MenuItems SET IsAvailable=? WHERE Id=20", (int(sys.argv[2]),)); db.commit()', qaDatabase, String(value)]);
    availability(0);
    try {
      await page.goto('/');
      const unavailable = page.locator('.menu-card[data-item-id="20"]');
      await text(unavailable, 'طنش');
      assert.equal(await unavailable.locator('button').isDisabled(), true);
      assert.ok((await unavailable.getAttribute('class')).includes('is-out-of-stock'));
      const rejected = await post(customer, page, '/Cart/Add', { itemId: 20 }, true);
      assert.equal((await rejected.json()).ok, false);
      await page.setViewportSize({ width: 360, height: 900 });
      await unavailable.scrollIntoViewIfNeeded();
      await noOverflow(page, 'unavailable row');
      await capture(page, 'unavailable-360.png');
      checks.push('Unavailable row sign/strikethrough/disabled action and server-side availability rejection');
    } finally { availability(1); }
  }

  await staffPage.goto('/Staff/Orders');
  await Promise.all([staffPage.waitForURL('**/Staff/Login'), staffPage.locator('.header-actions button').click()]);
  await staffPage.goto('/Staff/Today');
  assert.match(staffPage.url(), /\/Staff\/Login$/);
  checks.push('Logout removes staff access');
  assert.deepEqual(errors, []);
  fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify({ baseURL, checks, errors, screenshots: fs.readdirSync(output).filter(name => name.endsWith('.png')) }, null, 2));
  await Promise.all(browser.contexts().map(context => context.close()));
  await browser.close();
  console.log(JSON.stringify({ passed: checks.length, checks, output }, null, 2));
})().catch(async error => {
  console.error(error);
  if (browser) await browser.close();
  process.exitCode = 1;
});

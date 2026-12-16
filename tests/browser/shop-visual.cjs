const assert = require('node:assert/strict');
const path = require('node:path');

async function assertFitsViewport(page) {
  const fits = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth);
  assert.ok(fits, 'The storefront scrolls horizontally at the current viewport.');
}

async function shopHome(browser, desktop, origin) {
  await desktop.goto(origin);
  await desktop.getByRole('heading', { name: 'Everyday gear for time outside.' }).waitFor();
  await desktop.waitForFunction(() => document.querySelector('.shop-hero img')?.naturalWidth > 0);
  await desktop.screenshot({path: path.join('artifacts', 'visual-home.png')});

  const mobile = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  try {
    await mobile.goto(origin);
    await mobile.waitForFunction(() => document.querySelector('.shop-hero img')?.naturalWidth > 0);
    await assertFitsViewport(mobile);
    await mobile.screenshot({path: path.join('artifacts', 'visual-home-phone.png'), fullPage: true});
    const skip = mobile.getByRole('link', { name: 'Skip to content' });
    await skip.focus();
    assert.ok((await skip.boundingBox()).y >= 0, 'Keyboard focus should reveal the skip link.');
    await skip.press('Enter');
    await mobile.waitForURL('**/#shop-main');
    await mobile.getByRole('link', { name: 'Drinkware' }).click();
    await mobile.getByText('2 products', { exact: true }).waitFor();
  } finally {
    await mobile.close();
  }
}

module.exports = { assertFitsViewport, shopHome };

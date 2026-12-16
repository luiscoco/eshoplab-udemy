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
    await mobile.getByText('6 products', { exact: true }).waitFor();
  } finally {
    await mobile.close();
  }
}

async function shopProducts(browser, desktop, origin) {
  await desktop.goto(origin + '/products');
  await desktop.getByText('14 products', { exact: true }).waitFor();
  const thumbnails = desktop.locator('.shop-card img');
  await thumbnails.first().waitFor();
  assert.equal(await thumbnails.count(), 8);
  await thumbnails.evaluateAll(images => Promise.all(images.map(image => image.decode())));
  await desktop.screenshot({path: path.join('artifacts', 'visual-catalog.png')});
  await desktop.getByRole('link', { name: 'Next page' }).click();
  await desktop.getByRole('link', { name: /Summit Bottle/ }).waitFor();
  assert.equal(await thumbnails.count(), 6);
  await thumbnails.evaluateAll(images => Promise.all(images.map(image => image.decode())));
  await desktop.getByRole('link', { name: 'Previous page' }).click();
  await desktop.getByRole('link', { name: /Canyon Mug/ }).click();
  await desktop.getByRole('link', { name: 'Lifestyle view' }).click();
  await desktop.waitForURL(url => url.searchParams.get('view') === 'lifestyle');
  await desktop.locator('.shop-image-options [aria-current="true"]').filter({ hasText: 'Lifestyle view' }).waitFor();
  await desktop.getByRole('img', { name: /Speckled Canyon Mug on a wooden table/ }).evaluate(image => image.decode());
  await desktop.screenshot({path: path.join('artifacts', 'visual-product.png')});

  const mobile = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  try {
    await mobile.goto(origin + '/products?category=Carry&brand=Canyon');
    await mobile.getByRole('heading', { name: 'No matching products' }).waitFor();
    await mobile.getByRole('link', { name: 'Clear filters' }).click();
    await assertFitsViewport(mobile);
    await mobile.getByRole('link', { name: 'Next page' }).click();
    await mobile.getByRole('link', { name: /Paper Desk Kit/ }).click();
    await mobile.getByText('Out of stock').waitFor();
    assert.equal(await mobile.getByRole('button', { name: 'Add to bag' }).count(), 0);
    await assertFitsViewport(mobile);
  } finally {
    await mobile.close();
  }
}

module.exports = { assertFitsViewport, shopHome, shopProducts };

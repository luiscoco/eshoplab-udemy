const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const password = process.env.ESHOP_SHOPPER_PASSWORD;

async function purchase(page, decline) {
  await page.goto(`${origin}/products?category=Drinkware&page=1`);
  await page.getByText('2 products', { exact: true }).waitFor();
  await page.getByRole('link', { name: /Canyon Mug/ }).click();
  await page.getByRole('button', { name: 'Add to bag' }).click();
  await page.getByRole('heading', { name: 'Your basket' }).waitFor();
  await page.getByRole('link', { name: 'Checkout' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Demo Shopper');
  await page.getByLabel('Street address').fill('1 Demo Lane');
  await page.getByLabel('City', { exact: true }).fill('Madrid');
  await page.getByLabel('Postal code').fill('28001');
  await page.getByLabel('Country code').fill('ES');
  if (decline) await page.getByLabel('Simulate a declined payment').check();
  await page.getByRole('button', { name: 'Place demo order' }).click();
  const status = decline ? 'Cancelled' : 'Paid';
  await page.getByRole('heading', { name: `Order ${status}` }).waitFor({ timeout: 45000 });
  await page.screenshot({path: path.join('artifacts', `browser-${status.toLowerCase()}.png`)});
  return new URL(page.url()).pathname;
}

async function main() {
  if (!password) throw new Error('Set ESHOP_SHOPPER_PASSWORD to the running development shopper password.');
  await fs.mkdir('artifacts', { recursive: true });
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.ESHOP_BROWSER_EXECUTABLE || undefined,
  });
  try {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await page.goto(`${origin}/products`);
    await page.getByText('4 products', { exact: true }).waitFor();
    await page.goto(`${origin}/account`);
    await page.locator('#username').fill('student');
    await page.locator('#password').fill(password);
    await page.locator('#kc-login').click();
    await page.getByText('Authenticated shopper').waitFor({ timeout: 35000 });
    const paid = await purchase(page, false);
    const cancelled = await purchase(page, true);
    assert.notEqual(paid, cancelled);
    await page.goto(`${origin}/orders`);
    await page.locator(`a[href="${paid}"]`).waitFor();
    await page.locator(`a[href="${cancelled}"]`).waitFor();
    console.log('Catalog, sign-in, paid checkout, declined checkout, and order history passed.');
  } finally {
    await browser.close();
  }
}

main().catch(error => { console.error(error.message); process.exitCode = 1; });

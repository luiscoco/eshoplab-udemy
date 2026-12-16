const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
const { chromium } = require('playwright');
const { mobileShopping } = require('./shop-mobile.cjs');
const { assertFitsViewport, shopHome, shopProducts } = require('./shop-visual.cjs');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const password = process.env.ESHOP_SHOPPER_PASSWORD;

async function purchase(page, decline, cancelEarly = false) {
  await page.goto(`${origin}/products?category=Drinkware&page=1`);
  await page.getByText('2 products', { exact: true }).waitFor();
  await page.getByRole('link', { name: /Canyon Mug/ }).click();
  await page.getByRole('button', { name: 'Add to bag' }).click();
  await page.getByRole('heading', { name: 'Your basket' }).waitFor();
  if (!decline && !cancelEarly) {
    await page.setViewportSize({ width: 390, height: 844 });
    await assertFitsViewport(page);
    await page.getByLabel('Quantity').fill('2');
    await page.getByRole('button', { name: 'Update' }).click();
    await page.getByText('29.80 EUR', { exact: true }).waitFor();
    await page.getByLabel('Quantity').fill('1');
    await page.getByRole('button', { name: 'Update' }).click();
    await page.getByText('14.90 EUR', { exact: true }).waitFor();
    await page.waitForFunction(() => document.querySelector('.shop-line img')?.naturalWidth > 0);
    await page.screenshot({path: path.join('artifacts', 'visual-basket-phone.png'), fullPage: true});
  }
  await page.getByRole('link', { name: 'Checkout' }).click();
  await page.getByRole('heading', { name: 'Checkout review' }).waitFor();
  if (!decline && !cancelEarly) {
    await assertFitsViewport(page);
    await page.screenshot({path: path.join('artifacts', 'visual-checkout-phone.png'), fullPage: true});
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.screenshot({path: path.join('artifacts', 'browser-checkout-review.png')});
  }
  await page.getByLabel('Name', { exact: true }).fill('Demo Shopper');
  await page.getByLabel('Street address').fill('1 Demo Lane');
  await page.getByLabel('City', { exact: true }).fill('Madrid');
  await page.getByLabel('Postal code').fill('28001');
  if (!decline && !cancelEarly) {
    await page.getByLabel('Country code').fill('ZZ');
    await page.getByRole('button', { name: 'Place demo order' }).click();
    await page.getByRole('alert').filter({ hasText: 'Enter a complete shipping address and a supported country.' }).waitFor();
    await page.getByRole('heading', { name: 'Checkout review' }).waitFor();
    assert.equal(await page.getByLabel('Name', { exact: true }).inputValue(), 'Demo Shopper');
  }
  await page.getByLabel('Country code').fill('ES');
  if (decline) await page.getByLabel('Simulate a declined payment').check();
  await page.getByRole('button', { name: 'Place demo order' }).click();
  if (cancelEarly) await page.getByRole('button', { name: 'Cancel order' }).click();
  const status = decline || cancelEarly ? 'Cancelled' : 'Paid';
  await page.getByRole('heading', { name: `Order ${status}` }).waitFor({ timeout: 45000 });
  await page.screenshot({path: path.join('artifacts', `browser-${cancelEarly ? 'shopper-cancelled' : status.toLowerCase()}.png`)});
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
    await shopHome(browser, page, origin);
    await shopProducts(browser, page, origin);
    await page.goto(`${origin}/products`);
    await page.getByText('4 products', { exact: true }).waitFor();
    await page.goto(`${origin}/products?brand=Trail`);
    await page.getByText('2 products', { exact: true }).waitFor();
    await page.getByRole('link', { name: /Trail Flask/ }).waitFor();
    assert.equal(await page.getByRole('link', { name: /Canyon Mug/ }).count(), 0);
    await page.screenshot({path: path.join('artifacts', 'browser-catalog-facets.png')});
    const catalogUrl = 'http://localhost:5181/api/v1/products';
    const [existing, missing] = ['6f83c410-5c95-47fb-8dcb-26d584ff0101', randomUUID()];
    const batch = await page.request.post(catalogUrl + '/batch', {data: {ids: [existing, missing, existing]}});
    assert.ok(batch.ok(), 'Catalog batch lookup failed.');
    const found = await batch.json();
    assert.deepEqual(found.items.map(item => item.id), [existing]);
    assert.deepEqual(found.missingIds, [missing]);
    const unauthorized = await page.request.post(catalogUrl, {data: {}});
    assert.equal(unauthorized.status(), 401);
    await page.goto(`${origin}/account`);
    await page.locator('#username').fill('student');
    await page.locator('#password').fill(password);
    await page.locator('#kc-login').click();
    await page.getByText('Authenticated shopper').waitFor({ timeout: 35000 });
    await page.goto(`${origin}/webhooks`);
    for (const [destination, event] of [['local', 'order.paid'], ['secondary', 'order.paid'], ['local', 'order.shipped']]) {
      await page.getByLabel('Destination').selectOption(destination);
      await page.getByLabel('Event', { exact: true }).selectOption(event);
      await page.getByRole('button', { name: 'Add subscription' }).click();
      await page.locator(`[data-destination="${destination}"][data-event="${event}"]`).waitFor();
    }
    await page.getByRole('heading', { name: 'Delivery attempts' }).waitFor();
    const paid = await purchase(page, false);
    await page.getByRole('heading', { name: 'Order timeline' }).waitFor();
    for (const step of ['Submitted', 'Awaiting validation', 'Stock confirmed', 'Paid']) {
      await page.getByRole('listitem').filter({ hasText: new RegExp(`^${step}$`) }).waitFor();
    }
    const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
    if (operatorPassword) {
      const operations = await browser.newPage({ viewport: { width: 1440, height: 900 } });
      await operations.goto(`${origin}/operator/orders`);
      await operations.locator('#username').fill('operator');
      await operations.locator('#password').fill(operatorPassword);
      await operations.locator('#kc-login').click();
      await operations.locator(`[data-order="${paid.split('/').at(-1)}"]`).getByRole('button', {name:'Ship order'}).click();
      await operations.getByRole('heading', {name:'Orders ready to ship'}).waitFor();
      await page.goto(origin + paid);
      await page.getByRole('heading', { name: 'Order Shipped' }).waitFor();
      await page.screenshot({path: path.join('artifacts', 'browser-shipped.png')});
      await operations.close();
    }
    const paidId = paid.split('/').at(-1);
    const deliveryDeadline = Date.now() + 45000;
    const primaryPaid = page.locator(`[data-destination="local"][data-event="order.paid"] [data-order="${paidId}"]`);
    const primaryShipped = page.locator(`[data-destination="local"][data-event="order.shipped"] [data-order="${paidId}"]`);
    const secondaryPaid = page.locator(`[data-destination="secondary"][data-event="order.paid"] [data-order="${paidId}"]`);
    let deliveryRecorded = false;
    while (Date.now() < deliveryDeadline) {
      await page.goto(`${origin}/webhooks`);
      const expectedSecondary = process.env.ESHOP_TEST_SECONDARY_FAILURE === '1' ? 'Failed' : 'Delivered';
      if (await primaryPaid.filter({ hasText: 'Delivered · Attempts 1' }).count() &&
          await primaryShipped.filter({ hasText: 'Delivered' }).count() &&
          await secondaryPaid.filter({ hasText: expectedSecondary }).count()) {
        deliveryRecorded = true;
        break;
      }
      await page.waitForTimeout(500);
    }
    assert.ok(deliveryRecorded, 'Payment and shipment webhook attempts did not match their destination outcomes.');
    if (process.env.ESHOP_TEST_SECONDARY_FAILURE === '1')
      assert.match(await secondaryPaid.innerText(), /Attempts 4.*HTTP 503/);
    await page.getByRole('heading', { name: 'Delivery attempts' }).evaluate(heading => heading.scrollIntoView({ block: 'start' }));
    await page.screenshot({path: path.join('artifacts', 'browser-webhooks.png')});
    for (const [destination, event] of [['local', 'order.paid'], ['secondary', 'order.paid'], ['local', 'order.shipped']]) {
      const subscription = page.locator(`[data-destination="${destination}"][data-event="${event}"]`);
      await subscription.getByRole('button', { name: 'Remove subscription' }).click();
      await subscription.waitFor({ state: 'detached' });
    }
    const cancelled = await purchase(page, true);
    assert.notEqual(paid, cancelled);
    let shopperCancelled;
    if (process.env.ESHOP_TEST_CANCELLATION === '1') {
      shopperCancelled = await purchase(page, false, true);
      await page.getByText('The shopper cancelled this order before validation.').waitFor();
      assert.notEqual(shopperCancelled, cancelled);
    }
    await page.goto(`${origin}/orders`);
    await page.locator(`a[href="${paid}"]`).waitFor();
    await page.locator(`a[href="${cancelled}"]`).waitFor();
    if (shopperCancelled) await page.locator(`a[href="${shopperCancelled}"]`).waitFor();
    console.log('Catalog, sign-in, payment outcomes, shipment, and order timeline passed.');
    console.log('Webhook registration, signed delivery, attempt history, and removal passed.');
    if (shopperCancelled) console.log('Shopper cancellation during the grace period passed.');
    if (process.env.ESHOP_OPERATOR_PASSWORD) {
      const operator = await browser.newPage({ viewport: { width: 1440, height: 900 } });
      await operator.goto(`${origin}/account`);
      await operator.locator('#username').fill('operator');
      await operator.locator('#password').fill(process.env.ESHOP_OPERATOR_PASSWORD);
      await operator.locator('#kc-login').click();
      await operator.getByRole('link', { name: 'Manage catalog' }).click();
      const sku = 'DEMO-' + randomUUID().slice(0, 8);
      const name = 'Catalog operator fixture ' + sku;
      await operator.getByLabel('SKU').fill(sku);
      await operator.getByLabel('Product name').fill(name);
      await operator.getByLabel('Product type').fill('Carry');
      await operator.getByLabel('Brand').fill('Trail');
      await operator.getByLabel('Price in euro cents').fill('1200');
      await operator.getByRole('button', { name: 'Save product' }).click();
      await operator.getByRole('link', { name, exact: true }).click();
      await operator.getByLabel('Product name').fill(name + ' updated');
      await operator.getByRole('button', { name: 'Save product' }).click();
      await operator.getByRole('link', { name: name + ' updated', exact: true }).click();
      await operator.getByRole('button', { name: 'Retire product' }).click();
      await operator.getByRole('heading', { name: 'Manage catalog' }).waitFor();
      assert.equal(await operator.getByRole('link', { name: name + ' updated', exact: true }).count(), 0);
      await operator.close();
    }
    console.log('Catalog facets, batch lookup, and operator authorization passed.');
    await mobileShopping(page, origin, existing);
  } finally {
    await browser.close();
  }
}

main().catch(error => { console.error(error.message); process.exitCode = 1; });

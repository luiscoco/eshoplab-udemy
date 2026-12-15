const assert = require('node:assert/strict');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
const { setTimeout: delay } = require('node:timers/promises');

async function mobileShopping(page, storefront, product) {
  const identity = 'http://localhost:5184/realms/shop/protocol/openid-connect';
  const gateway = 'http://localhost:5186/mobile/v1';
  assert.equal((await page.request.get(gateway + '/basket')).status(), 401);
  const start = await page.request.post(identity + '/auth/device', {
    form: { client_id: 'mobile', scope: 'openid basket orders' },
  });
  assert.ok(start.ok(), 'Keycloak did not issue a mobile device code.');
  const device = await start.json();
  await page.goto(device.verification_uri_complete || device.verification_uri);
  const code = page.locator('input[name="user_code"]');
  if (await code.isVisible()) {
    await code.fill(device.user_code);
    await page.locator('form').filter({ has: code }).locator('button[type="submit"],input[type="submit"]').first().click();
  }
  if (await page.locator('#username').isVisible()) {
    await page.locator('#username').fill('student');
    await page.locator('#password').fill(process.env.ESHOP_SHOPPER_PASSWORD);
    await page.locator('#kc-login').click();
  }
  const allow = page.getByRole('button', { name: /^(yes|accept|confirm|allow|continue)$/i }).first();
  if (await allow.isVisible()) await allow.click();
  let token;
  const deadline = Date.now() + 35_000;
  let period = Math.max(1, device.interval || 5);
  while (Date.now() < deadline) {
    await delay(period * 1000);
    const response = await page.request.post(identity + '/token', {
      form: { client_id: 'mobile', device_code: device.device_code,
        grant_type: 'urn:ietf:params:oauth:grant-type:device_code' },
    });
    const result = await response.json();
    if (response.ok()) { token = result.access_token; break; }
    if (result.error === 'slow_down') period += 5;
    else assert.equal(result.error, 'authorization_pending');
  }
  assert.ok(token, 'The mobile device session was not authorized.');
  const headers = { Authorization: 'Bearer ' + token };
  const snapshot = await page.request.get(gateway + '/basket', { headers });
  assert.ok(snapshot.ok(), 'The authenticated gRPC basket read failed.');
  const { version } = await snapshot.json();
  const update = await page.request.put(gateway + '/basket', { headers, data: { version, lines: [{ productId: product, quantity: 1 }] } });
  assert.ok(update.ok(), 'The authenticated gRPC basket write failed.');
  assert.equal((await page.request.put(gateway + '/basket', { headers, data: { version, lines: [] } })).status(), 409);
  const quote = await page.request.post(gateway + '/orders/draft', { headers });
  assert.ok(quote.ok(), 'The mobile gateway could not quote the basket.');
  const draft = await quote.json();
  assert.equal(draft.lines[0].productId, product);
  const data = { basketVersion: draft.basketVersion, shippingAddress: {
    recipient: 'Demo Shopper', street: '1 Demo Lane', city: 'Madrid', postalCode: '28001', countryCode: 'ES',
  } };
  const idempotencyKey = randomUUID();
  const checkoutHeaders = { ...headers, 'Idempotency-Key': idempotencyKey };
  const checkout = await page.request.post(gateway + '/orders', { headers: checkoutHeaders, data });
  assert.ok(checkout.ok(), 'The mobile order submission failed.');
  const { orderId } = await checkout.json();
  assert.match(orderId, /^[a-f0-9-]{36}$/i);
  const repeat = await page.request.post(gateway + '/orders', { headers: checkoutHeaders, data });
  assert.ok(repeat.ok(), 'The gateway did not preserve the checkout idempotency key.');
  assert.equal((await repeat.json()).orderId, orderId);
  assert.ok((await (await page.request.get(gateway + '/orders', { headers })).json()).some(item => item.id === orderId));
  await page.goto(storefront + '/orders/' + orderId);
  await page.getByRole('heading', { name: 'Order Paid' }).waitFor({ timeout: 45_000 });
  const latest = await page.request.get(gateway + '/orders/' + orderId, { headers });
  assert.equal((await latest.json()).status, 'Paid');
  await page.screenshot({path: path.join('artifacts', 'browser-mobile-order.png')});
  console.log('Mobile device authorization, basket conflict, checkout retry, and paid order history passed.');
}

module.exports = { mobileShopping };

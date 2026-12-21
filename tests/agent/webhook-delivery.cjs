const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const shopperPassword = process.env.ESHOP_SHOPPER_PASSWORD;
const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
const viewport = {width:1600,height:900};

async function signIn(page, name, password) {
  await page.goto(origin+'/account');
  await page.locator('#username').fill(name);
  await page.locator('#password').fill(password);
  await page.locator('#kc-login').click();
  await page.getByText('Authenticated shopper').waitFor({timeout:60_000});
}

async function shot(page, name) {
  if (!capture) return;
  await page.screenshot({path:path.join(capture,name+'.png'),animations:'disabled'});
  await page.waitForTimeout(1700);
}

async function order(page) {
  await page.goto(origin+'/products?category=Drinkware');
  await page.getByRole('link',{name:/Canyon Mug/}).click();
  await page.getByRole('button',{name:'Add to bag'}).click();
  await page.getByRole('link',{name:'Checkout',exact:true}).click();
  await page.getByLabel('Name',{exact:true}).fill('Demo Shopper');
  await page.getByLabel('Street address').fill('1 Demo Lane');
  await page.getByLabel('City',{exact:true}).fill('Madrid');
  await page.getByLabel('Postal code').fill('28001');
  await page.getByLabel('Country code').fill('ES');
  await page.getByRole('button',{name:'Place demo order'}).click();
  await page.getByRole('heading',{name:'Order Paid',exact:true}).waitFor({timeout:60_000});
  const uri = new URL(page.url()).pathname;
  assert.match(uri,/^\/orders\/[a-f0-9-]{36}$/);
  return uri.split('/').at(-1);
}

async function checkFacts(page, facts) {
  await page.getByRole('heading',{name:'Webhook delivery',exact:true}).waitFor();
  for (const [name,text] of Object.entries(facts))
    assert.equal(await page.getByTestId(`webhook-${name}`).innerText(),String(text));
}

async function explain(page, guidance) {
  await page.getByRole('button',{name:'Explain this delivery'}).click();
  await page.getByRole('heading',{name:'Delivery explanation',exact:true}).waitFor({timeout:42_000});
  const provider = await page.getByTestId('webhook-provider').innerText();
  const trace = await page.getByTestId('webhook-trace').innerText();
  const explanation = await page.getByTestId('webhook-guidance').innerText();
  assert.match(provider,/^OpenAI Agents SDK · \S/);
  assert.match(trace,/^read_delivery_snapshot · 1 tool call · [23] model turns$/);
  assert.match(explanation,guidance);
  return {provider,trace,explanation};
}

async function receipts(browser) {
  const primary = process.env.ESHOP_PRIMARY_RECEIVER_URL;
  const secondary = process.env.ESHOP_SECONDARY_RECEIVER_URL;
  if (!primary || !secondary) return null;
  const context = await browser.newContext();
  try {
    for (const [url,count] of [[primary,1],[secondary,0]]) {
      const response = await context.request.get(url);
      assert.equal(response.status(),200);
      assert.match(await response.text(),new RegExp(`Verified callbacks: ${count}<`));
    }
    return [1,0];
  } finally { await context.close(); }
}

async function main() {
  assert.ok(shopperPassword && operatorPassword,'Set the sample operator and shopper passwords.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const recording = capture ? {recordVideo:{dir:capture,size:viewport}} : {};
  const ownerContext = await browser.newContext({viewport,locale:'en-US',...recording});
  const otherContext = await browser.newContext({viewport,locale:'en-US'});
  const owner = await ownerContext.newPage();
  const other = await otherContext.newPage();
  let proof;
  try {
    await signIn(owner,'student',shopperPassword);
    await owner.goto(origin+'/webhooks');
    for (const destination of ['local','secondary']) {
      await owner.getByLabel('Destination',{exact:true}).selectOption(destination);
      await owner.getByLabel('Event',{exact:true}).selectOption('order.paid');
      await owner.getByRole('button',{name:'Add subscription'}).click();
      await owner.locator(`[data-destination="${destination}"][data-event="order.paid"]`).waitFor();
    }
    const id = await order(owner);
    const primaryRow = owner.locator(`[data-destination="local"] [data-order="${id}"]`);
    const secondaryRow = owner.locator(`[data-destination="secondary"] [data-order="${id}"]`);
    const deadline = Date.now()+45_000;
    do {
      await owner.goto(origin+'/webhooks');
      if (await primaryRow.filter({hasText:/Delivered.*Attempts 1.*HTTP 201/s}).count() &&
          await secondaryRow.filter({hasText:/Failed.*Attempts 4.*HTTP 503/s}).count()) break;
      await owner.waitForTimeout(500);
    } while (Date.now()<deadline);
    assert.match(await primaryRow.innerText(),/Delivered.*Attempts 1.*HTTP 201/s);
    assert.match(await secondaryRow.innerText(),/Failed.*Attempts 4.*HTTP 503/s);
    await shot(owner,'delivery-history');
    await secondaryRow.getByRole('link',{name:'View delivery details'}).click();
    const secondaryPath = new URL(owner.url()).pathname;
    const secondary = {state:'Failed',attempts:4,response:'HTTP 503'};
    await checkFacts(owner,secondary);
    await shot(owner,'failed-delivery');
    await signIn(other,'operator',operatorPassword);
    assert.equal((await other.request.get(origin+secondaryPath)).status(),404);

    const failed = await explain(owner,/reached the retry limit/);
    await checkFacts(owner,secondary);
    await shot(owner,'failure-guidance');
    const related = owner.getByTestId('webhook-related');
    assert.match(await related.innerText(),/Primary receiver.*Delivered.*Attempts 1.*HTTP 201/s);
    await related.getByRole('link',{name:'Primary receiver'}).click();
    const primaryPath = new URL(owner.url()).pathname;
    assert.equal(primaryPath.split('/').at(-1),secondaryPath.split('/').at(-1));
    const primary = {state:'Delivered',attempts:1,response:'HTTP 201'};
    await checkFacts(owner,primary);
    assert.match(await owner.getByTestId('webhook-related').innerText(),/Secondary receiver.*Failed.*Attempts 4.*HTTP 503/s);
    await shot(owner,'receiver-outcomes');
    const delivered = await explain(owner,/receiver accepted this event/);
    await checkFacts(owner,primary);
    await shot(owner,'delivered-guidance');
    proof = {primary,secondary,failed,delivered,sameEvent:true,otherAccount:404,receipts:await receipts(browser)};
    console.log('Verified owner isolation, both hosted explanations, and independent receiver outcomes.');
  } finally {
    await Promise.all([ownerContext.close(),otherContext.close()]);
    if (capture) await fs.rename(await owner.video().path(),path.join(capture,'owner.webm'));
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'webhook-proof.json'),JSON.stringify(proof,null,2));
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

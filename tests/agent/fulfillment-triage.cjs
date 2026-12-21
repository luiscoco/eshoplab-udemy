const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const shopperPassword = process.env.ESHOP_SHOPPER_PASSWORD;
const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
const viewport = {width:1600,height:900};

async function signIn(page, username, password) {
  await page.goto(origin+'/account');
  await page.locator('#username').fill(username);
  await page.locator('#password').fill(password);
  await page.locator('#kc-login').click();
  await page.getByText('Authenticated shopper').waitFor({timeout:60_000});
}

async function shot(page, name) {
  if (!capture) return;
  await page.screenshot({path:path.join(capture,name+'.png'),animations:'disabled'});
  await page.waitForTimeout(1500);
}

async function purchase(page, units) {
  await page.goto(origin+'/products?category=Drinkware&page=1');
  await page.getByRole('link',{name:/Canyon Mug/}).click();
  await page.getByRole('button',{name:'Add to bag'}).click();
  await page.getByRole('heading',{name:'Your basket'}).waitFor();
  if (units > 1) {
    await page.getByLabel('Quantity').fill(String(units));
    await page.getByRole('button',{name:'Update'}).click();
    assert.equal(await page.getByLabel('Quantity').inputValue(),String(units));
  }
  await page.getByRole('link',{name:'Checkout',exact:true}).click();
  await page.getByLabel('Name',{exact:true}).fill('Demo Shopper');
  await page.getByLabel('Street address').fill('1 Demo Lane');
  await page.getByLabel('City',{exact:true}).fill('Madrid');
  await page.getByLabel('Postal code').fill('28001');
  await page.getByLabel('Country code').fill('ES');
  await page.getByRole('button',{name:'Place demo order'}).click();
  await page.getByRole('heading',{name:'Order Paid',exact:true}).waitFor({timeout:65_000});
  const orderPath = new URL(page.url()).pathname;
  assert.match(orderPath,/^\/orders\/[a-f0-9-]{36}$/);
  await page.goto(origin+'/basket');
  await page.getByText('Your basket is empty.',{exact:true}).waitFor({timeout:20_000});
  return orderPath;
}

async function verifyStatus(page, order, status) {
  await page.goto(origin+order);
  await page.getByRole('heading',{name:`Order ${status}`,exact:true}).waitFor();
}

async function main() {
  assert.ok(shopperPassword && operatorPassword,'Set the sample shopper and operator passwords.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const recordOptions = capture ? {recordVideo:{dir:capture,size:viewport}} : {};
  const shopperContext = await browser.newContext({viewport,locale:'en-US',...recordOptions});
  const operatorContext = await browser.newContext({viewport,locale:'en-US',...recordOptions});
  const shopper = await shopperContext.newPage();
  const operator = await operatorContext.newPage();
  let proof;
  try {
    await signIn(shopper,'student',shopperPassword);
    const denied = await shopper.request.get(origin+'/operator/orders/triage',{maxRedirects:0});
    if (denied.status() === 302)
      assert.match(denied.headers().location,/\/Account\/AccessDenied/i);
    else
      assert.equal(denied.status(),403);
    const older = await purchase(shopper,3);
    const newer = await purchase(shopper,1);
    assert.notEqual(older,newer);
    const olderId = older.split('/').at(-1);
    const newerId = newer.split('/').at(-1);

    await signIn(operator,'operator',operatorPassword);
    await operator.getByRole('link',{name:'Orders ready to ship',exact:true}).click();
    await operator.getByRole('button',{name:'Ship order',exact:true}).first().waitFor();
    await shot(operator,'shipping-queue');
    await operator.getByRole('link',{name:'Open fulfillment review'}).click();
    const candidates = operator.getByTestId('fulfillment-candidate');
    assert.deepEqual(await candidates.evaluateAll(rows=>rows.map(row=>row.dataset.order)),[olderId,newerId]);
    assert.match(await candidates.nth(0).innerText(),/Queue position 1.*3 units/s);
    assert.match(await candidates.nth(1).innerText(),/Queue position 2.*1 unit/s);
    await shot(operator,'paid-candidates');

    await operator.getByLabel('Priority rule').selectOption('fewest_units');
    await shot(operator,'fewest-units');
    await operator.getByRole('button',{name:'Suggest an order',exact:true}).click();
    await operator.getByRole('heading',{name:'Suggested order',exact:true}).waitFor({timeout:45_000});
    assert.equal(await operator.getByLabel('Priority rule').inputValue(),'fewest_units');
    const provider = await operator.getByTestId('fulfillment-provider').innerText();
    assert.match(provider,/^OpenAI Agents SDK · \S/);
    const trace = await operator.getByTestId('fulfillment-trace').innerText();
    assert.match(trace,/get_fulfillment_candidates · 1 tool call · [23] model turns/);
    const selection = await operator.getByTestId('fulfillment-selection').innerText();
    assert.match(selection,/^Queue position 2 · 1 unit$/);
    await shot(operator,'hosted-selection');
    await verifyStatus(shopper,older,'Paid');
    await verifyStatus(shopper,newer,'Paid');

    await operator.getByRole('link',{name:'Review this order in the shipping queue'}).click();
    assert.equal(new URL(operator.url()).hash,`#ship-${newerId}`);
    const selected = operator.locator(`[data-order="${newerId}"]`);
    await selected.getByRole('button',{name:'Ship order',exact:true}).waitFor();
    await operator.evaluate(()=>window.scrollTo(0,0));
    await shot(operator,'shipping-action');
    await selected.getByRole('button',{name:'Ship order',exact:true}).click();
    await operator.locator(`[data-order="${olderId}"]`).getByRole('button',{name:'Ship order',exact:true}).waitFor();
    assert.equal(await selected.count(),0);
    await verifyStatus(shopper,older,'Paid');
    await verifyStatus(shopper,newer,'Shipped');
    await shot(shopper,'shipped-timeline');

    proof = {provider,trace,selection,shopperDenied:true,initialUnits:[3,1],
             beforeShipping:['Paid','Paid'],afterShipping:['Paid','Shipped']};
    console.log('Verified restricted review, hosted recommendation, and shipment through a separate operator action.');
  } finally {
    await Promise.all([shopperContext.close(),operatorContext.close()]);
    if (capture) {
      for (const [page,name] of [[shopper,'shopper'],[operator,'operator']]) {
        const recording = await page.video().path();
        await fs.rename(recording,path.join(capture,name+'.webm'));
      }
    }
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'fulfillment-proof.json'),JSON.stringify(proof,null,2));
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

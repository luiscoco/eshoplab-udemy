const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const shopperPassword = process.env.ESHOP_SHOPPER_PASSWORD;
const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
const viewport = {width:1600,height:900};
const resolution = 'I reviewed the dispatch record. Please check the delivery location shown on your order.';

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

async function checkout(page) {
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
  await page.getByRole('heading',{name:'Order Paid',exact:true}).waitFor({timeout:70_000});
  const uri = new URL(page.url()).pathname;
  assert.match(uri,/^\/orders\/[a-f0-9-]{36}$/);
  return uri;
}

async function formRequest(button) {
  return button.evaluate(element=>({url:element.form.action,form:Object.fromEntries(new FormData(element.form))}));
}

async function main() {
  assert.ok(shopperPassword && operatorPassword,'Set the sample shopper and operator credentials.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const recording = capture ? {recordVideo:{dir:capture,size:viewport}} : {};
  const ownerContext = await browser.newContext({viewport,locale:'en-US',...recording});
  const operatorContext = await browser.newContext({viewport,locale:'en-US',...recording});
  const owner = await ownerContext.newPage();
  const operator = await operatorContext.newPage();
  let proof;
  try {
    await signIn(owner,'student',shopperPassword);
    await signIn(operator,'operator',operatorPassword);
    const order = await checkout(owner);
    const id = order.split('/').at(-1);
    await operator.getByRole('link',{name:'Orders ready to ship',exact:true}).click();
    await operator.locator(`[data-order="${id}"]`).getByRole('button',{name:'Ship order',exact:true}).click();
    await operator.getByRole('heading',{name:'Orders ready to ship'}).waitFor();
    await owner.goto(origin+order);
    await owner.getByRole('heading',{name:'Order Shipped',exact:true}).waitFor();
    await shot(owner,'shipped-order');

    await owner.getByRole('link',{name:'Get order help'}).click();
    await owner.getByRole('link',{name:'Report a missing shipment'}).click();
    const caseUrl = owner.url();
    await owner.getByRole('button',{name:'Draft support case'}).click();
    await owner.getByRole('heading',{name:'Review support case draft'}).waitFor({timeout:42_000});
    const provider = await owner.getByTestId('case-provider').innerText();
    const trace = await owner.getByTestId('case-trace').innerText();
    assert.match(provider,/^OpenAI Agents SDK · \S/);
    assert.match(trace,/get_verified_order_status · 1 tool call · [23] model turns/);
    await shot(owner,'case-draft');
    await operator.goto(origin+'/operator/support');
    await operator.getByText('No open support cases.',{exact:true}).waitFor();
    assert.equal((await operator.request.get(caseUrl)).status(),404);
    const denied = await owner.request.get(origin+'/operator/support',{maxRedirects:0});
    if (denied.status() === 302)
      assert.match(denied.headers().location,/\/Account\/AccessDenied/i);
    else
      assert.equal(denied.status(),403);

    const submit = owner.getByRole('button',{name:'Submit support case'});
    const retry = await formRequest(submit);
    await submit.click();
    await owner.getByTestId('case-state').filter({hasText:'Open'}).waitFor();
    const caseId = await owner.getByTestId('case-id').innerText();
    await shot(owner,'open-case');
    assert.equal((await owner.request.post(retry.url,{form:retry.form,maxRedirects:0})).status(),302);
    await owner.reload();
    assert.equal(await owner.getByTestId('case-id').innerText(),caseId);
    assert.equal((await operator.request.get(caseUrl)).status(),404);

    await operator.reload();
    const row = operator.locator(`[data-case="${caseId}"]`);
    await row.waitFor();
    assert.equal(await operator.locator('[data-case]').count(),1);
    await row.getByLabel('Resolution for the shopper').fill(resolution);
    const resolve = row.getByRole('button',{name:'Resolve support case'});
    const repeat = await formRequest(resolve);
    await shot(operator,'operator-inbox');
    await resolve.click();
    await operator.getByText('No open support cases.',{exact:true}).waitFor();
    const stale = await operator.request.post(repeat.url,{form:{...repeat.form,resolution:'Another resolution'},maxRedirects:0});
    assert.equal(stale.status(),409);
    await owner.goto(caseUrl);
    await owner.getByTestId('case-state').filter({hasText:'Resolved'}).waitFor();
    assert.equal(await owner.getByTestId('case-id').innerText(),caseId);
    assert.equal(await owner.getByTestId('case-resolution').innerText(),resolution);
    await shot(owner,'resolved-case');
    await owner.getByRole('link',{name:'View order timeline'}).click();
    await owner.getByRole('heading',{name:'Order Shipped',exact:true}).waitFor();

    proof = {provider,trace,emptyBeforeSubmit:true,idempotent:true,otherAccount:404,
             shopperDeniedInbox:true,repeatResolution:409,caseStates:['Open','Resolved'],orderStatus:'Shipped',resolution};
    console.log('Verified the live case draft, one submitted case, operator resolution and shopper readback.');
  } finally {
    await Promise.all([ownerContext.close(),operatorContext.close()]);
    if (capture) {
      for (const [page,name] of [[owner,'owner'],[operator,'operator']])
        await fs.rename(await page.video().path(),path.join(capture,name+'.webm'));
    }
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'support-case-proof.json'),JSON.stringify(proof,null,2));
}

if (require.main === module)
  main().catch(error=>{console.error(error.message);process.exitCode=1;});

module.exports = {signIn,shot,checkout,formRequest};

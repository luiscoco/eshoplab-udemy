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
  await page.waitForTimeout(1600);
}

async function readPair(page, expectedPrice) {
  for (const [side, name, price, quantity] of [
    ['left','Canyon Mug','14.90 EUR',48],
    ['right','Trail Flask',expectedPrice,30],
  ]) {
    const card = page.getByTestId('comparison-'+side);
    await card.getByRole('heading',{name,exact:true}).waitFor();
    assert.equal(await card.getByTestId('comparison-price').innerText(),price);
    assert.equal(await card.getByTestId('comparison-stock').innerText(),`Available units: ${quantity}`);
  }
}

async function ask(page, cheaper) {
  await page.getByRole('button',{name:'Ask the comparison specialist'}).click();
  await page.getByRole('heading',{name:'Specialist comparison',exact:true}).waitFor({timeout:48_000});
  const provider = await page.getByTestId('comparison-provider').innerText();
  const trace = await page.getByTestId('comparison-trace').innerText();
  const turns = await page.getByTestId('comparison-turns').innerText();
  assert.match(provider,/^OpenAI Agents SDK · \S/);
  assert.equal(trace,'compare_catalog_pair · 1 specialist run · 1 snapshot read');
  assert.match(turns,/^Lead: [23] model turns · Specialist: [23] model turns$/);
  assert.equal(await page.getByTestId('comparison-lower-price').innerText(),`Lower price: ${cheaper}`);
  assert.equal(await page.getByTestId('comparison-higher-stock').innerText(),'More available units: Canyon Mug');
  return {provider,trace,turns,cheaper,moreStock:'Canyon Mug'};
}

async function main() {
  assert.ok(shopperPassword && operatorPassword,'Set the sample operator and shopper passwords.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const recording = capture ? {recordVideo:{dir:capture,size:viewport}} : {};
  const shopperContext = await browser.newContext({viewport,locale:'en-US',...recording});
  const operatorContext = await browser.newContext({viewport,locale:'en-US',...recording});
  const shopper = await shopperContext.newPage();
  const operator = await operatorContext.newPage();
  let refreshed;
  let proof;
  try {
    await signIn(shopper,'student',shopperPassword);
    await shopper.goto(origin+'/products?category=Drinkware');
    await shopper.getByRole('link',{name:/Canyon Mug/}).click();
    await shopper.getByRole('link',{name:'Compare with another product'}).click();
    await shopper.getByLabel('Second product').selectOption({label:'Trail Flask'});
    await shot(shopper,'choose-pair');
    await shopper.getByRole('button',{name:'Compare selected product'}).click();
    await readPair(shopper,'27.50 EUR');
    const pair = new URL(shopper.url());
    const first = pair.searchParams.get('first');
    const second = pair.searchParams.get('second');
    assert.notEqual(first,second);
    const same = new URL(pair);
    same.searchParams.set('second',first);
    assert.equal((await shopper.request.get(same.toString())).status(),400);
    await shot(shopper,'catalog-pair');
    const before = await ask(shopper,'Canyon Mug');
    await readPair(shopper,'27.50 EUR');
    await shot(shopper,'specialist-evidence');

    await signIn(operator,'operator',operatorPassword);
    await operator.goto(origin+`/operator/catalog/${second}`);
    await operator.getByLabel('Price in euro cents').fill('1200');
    await shot(operator,'edit-flask');
    await operator.getByRole('button',{name:'Save product'}).click();
    await operator.getByRole('heading',{name:'Manage catalog',exact:true}).waitFor();

    refreshed = await shopperContext.newPage();
    await refreshed.goto(pair.toString());
    await readPair(refreshed,'12.00 EUR');
    assert.equal(await refreshed.getByTestId('comparison-provider').count(),0);
    await shot(refreshed,'updated-pair');
    const after = await ask(refreshed,'Trail Flask');
    await readPair(refreshed,'12.00 EUR');
    await shot(refreshed,'refreshed-evidence');
    proof = {before,after,oldPrice:'27.50 EUR',newPrice:'12.00 EUR',duplicateRejected:true};
    console.log('Verified the live Catalog pair, two hosted specialist runs, and the changed price comparison.');
  } finally {
    await Promise.all([shopperContext.close(),operatorContext.close()]);
    if (capture) {
      for (const [page,name] of [[shopper,'shopper'],[operator,'operator'],[refreshed,'shopper-updated']].filter(([page])=>page))
        await fs.rename(await page.video().path(),path.join(capture,name+'.webm'));
    }
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'comparison-proof.json'),JSON.stringify(proof,null,2));
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

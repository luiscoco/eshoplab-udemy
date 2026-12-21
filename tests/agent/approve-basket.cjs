const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const provider = process.env.ESHOP_EXPECTED_AGENT_PROVIDER || 'OpenAI Agents SDK';
const viewport = { width: 1600, height: 900 };
const signInUrl = new URL('/assistant/sign-in', origin).href;
const basketUrl = new URL('/basket', origin).href;

async function shot(page, name) {
  if (capture) {
    await page.screenshot({path: path.join(capture, name + '.png'), animations: 'disabled'});
    await page.waitForTimeout(1200);
  }
}

async function review(page, name) {
  await page.getByRole('button', {name:'Try a mug and notebook under €30'}).click();
  await page.getByRole('button', {name:'Find products',exact:true}).click();
  await page.getByRole('heading', {name:'Under your budget'}).waitFor({timeout:60_000});
  const active = await page.getByTestId('assistant-provider').innerText();
  assert.ok(active.startsWith(provider+' · '),active);
  assert.equal(await page.getByTestId('assistant-pick').count(),2);
  await page.locator('.assistant-picks img').evaluateAll(imgs=>Promise.allSettled(imgs.map(img=>img.decode())));
  await shot(page, name+'-recommendation');
  await page.getByRole('button', {name:'Review basket draft',exact:true}).click();
  await page.getByRole('heading', {name:'Review basket draft',exact:true}).waitFor();
  await page.getByText('Your basket has not changed.', {exact:true}).waitFor();
  const names = await page.getByRole('list', {name:'Proposed items'}).getByRole('listitem').allTextContents();
  const total = await page.locator('p').filter({hasText:'Proposed addition'}).locator('strong').innerText();
  assert.equal(names.length,2);
  await shot(page,name+'-draft');
  return {active,names:names.map(line=>line.split(' · ')[0].trim()).sort(),total};
}

async function basketLines(page, expected) {
  await page.getByRole('heading', {name:'Your basket',exact:true}).waitFor();
  const names = await page.locator('.shop-line h2').allTextContents();
  const quantities = await page.locator('.shop-line input[name="quantity"]').evaluateAll(inputs=>inputs.map(input=>Number(input.value)));
  assert.deepEqual(names.map(name=>name.trim()).sort(),expected.names);
  assert.deepEqual(quantities,[1,1]);
  assert.equal(await page.locator('.shop-summary-total strong').innerText(),expected.total);
}

async function main() {
  const password = process.env.ESHOP_SHOPPER_PASSWORD;
  assert.ok(password,'Set the isolated development shopper password.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({ channel:'chrome',headless:true });
  const context = await browser.newContext({viewport,locale:'en-US',...(capture ? {recordVideo:{dir:capture,size:viewport}} : {})});
  const recordings = new Map();
  try {
    const first = await context.newPage();
    recordings.set('first',first.video());
    await first.goto(signInUrl);
    await first.locator('#username').fill('student');
    await first.locator('#password').fill(password);
    await first.locator('#kc-login').click();
    await first.getByRole('heading', {name:'Shopping Assistant',exact:true}).waitFor({timeout:60_000});
    const second = await context.newPage();
    recordings.set('second',second.video());
    await second.goto(new URL('/assistant',origin).href);
    const expected = await review(first,'first');
    const other = await review(second,'second');
    assert.deepEqual(other,expected);

    const basket = await context.newPage();
    recordings.set('basket',basket.video());
    await basket.goto(basketUrl);
    await basket.getByText('Your basket is empty.', {exact:true}).waitFor();
    await shot(basket,'basket-empty');

    await first.getByRole('button', {name:'Approve and add to basket',exact:true}).click();
    await basketLines(first,expected);
    await shot(first,'first-approved');

    const staleResponse = second.waitForResponse(response=>response.url().endsWith('/assistant/basket-approve') &&
                                                          response.request().method()==='POST');
    await second.getByRole('button', {name:'Approve and add to basket',exact:true}).click();
    assert.equal((await staleResponse).status(),409);
    await second.getByRole('heading', {name:'Basket changed after review',exact:true}).waitFor();
    await shot(second,'second-stale');
    await second.getByRole('link',{name:'View current basket',exact:true}).click();
    await basketLines(second,expected);
    await shot(second,'second-retained');
    if (capture) {
      await fs.writeFile(path.join(capture,'approval-proof.json'),
        JSON.stringify({provider:expected.active,names:expected.names,total:expected.total,emptyBefore:true,
                        staleStatus:409,retainedQuantities:[1,1]},null,2));
    }
    console.log('Verified empty basket before approval, a single approved addition, and a 409 for the earlier review.');
  } finally {
    await context.close();
    for (const [name,video] of recordings) {
      if (video) {
        const source = await video.path();
        await fs.copyFile(source,path.join(capture,name+'.webm'));
        await fs.unlink(source);
      }
    }
    await browser.close();
  }
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

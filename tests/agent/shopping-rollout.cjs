const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const shop = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const control = process.env.ESHOP_ROLLOUT_CONTROL;
const capture = process.env.ESHOP_AGENT_CAPTURE;
const viewport = {width:1600,height:900};

async function setControl(value) {
  const pending = control + '.pending';
  await fs.writeFile(pending,value+'\n','utf8');
  await fs.rename(pending,control);
}

async function shot(page, name) {
  if (!capture) return;
  await page.screenshot({path:path.join(capture,name+'.png'),animations:'disabled'});
  await page.waitForTimeout(2100);
}

async function ask(page) {
  const example = page.getByRole('button',{name:/Try a mug and notebook/});
  await example.click({timeout:25_000});
  await page.waitForFunction(()=>document.querySelector('#assistant-question')?.value.includes('mug and a notebook'));
  await page.getByRole('button',{name:'Find products',exact:true}).click();
}

async function verifyMatch(page) {
  await page.getByRole('heading',{name:'Under your budget'}).waitFor({timeout:60_000});
  const provider = await page.getByTestId('assistant-provider').innerText();
  assert.match(provider,/^OpenAI Agents SDK · \S/);
  assert.deepEqual((await page.getByTestId('assistant-pick').getByRole('link').allInnerTexts()).sort(),
    ['Canyon Mug','Grid Notebook']);
  assert.equal(await page.getByTestId('assistant-total').innerText(),'25.80 EUR');
  return provider;
}

async function main() {
  assert.ok(control && process.env.ESHOP_SHOPPER_PASSWORD,'Set the isolated rollout control file and shopper password.');
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const options = {viewport,locale:'en-US',...(capture ? {recordVideo:{dir:capture,size:viewport}} : {})};
  const anonymous = await browser.newContext(options);
  const signedIn = await browser.newContext(options);
  const visitor = await anonymous.newPage();
  const shopper = await signedIn.newPage();
  try {
    await setControl('running');
    await visitor.goto(shop+'/assistant');
    await ask(visitor);
    await visitor.getByRole('alert').filter({hasText:'outside your current preview'}).waitFor();
    assert.equal(await visitor.getByTestId('assistant-provider').count(),0);
    await shot(visitor,'rollout-excluded');

    await shopper.goto(shop+'/assistant/sign-in');
    await shopper.locator('#username').fill('student');
    await shopper.locator('#password').fill(process.env.ESHOP_SHOPPER_PASSWORD);
    await shopper.locator('#kc-login').click();
    await shopper.waitForURL(/\/assistant$/);
    await ask(shopper);
    const provider = await verifyMatch(shopper);
    await shot(shopper,'rollout-hosted');

    await shopper.reload();
    await setControl('paused');
    await ask(shopper);
    await shopper.getByRole('alert').filter({hasText:'Shopping Assistant is paused'}).waitFor();
    assert.equal(await shopper.getByTestId('assistant-provider').count(),0);
    await shot(shopper,'rollout-paused');
    await shopper.getByRole('link',{name:'Browse the catalog',exact:true}).click();
    await shopper.getByRole('link',{name:'Canyon Mug',exact:true}).first().click();
    await shopper.getByRole('heading',{name:'Canyon Mug',exact:true}).waitFor();
    await shot(shopper,'rollout-catalog');

    await shopper.goto(shop+'/assistant/follow-up');
    await shopper.getByRole('checkbox',{name:'Mug',exact:true}).check();
    await shopper.getByRole('button',{name:'Save shopping goal'}).click();
    await shopper.getByRole('button',{name:'Search current goal'}).click();
    await shopper.getByRole('alert').filter({hasText:'Shopping Assistant is paused'}).waitFor();
    await shopper.getByLabel('Follow-up request').fill('Raise the budget to 40 euros.');
    await shopper.getByRole('button',{name:'Review follow-up'}).click();
    await shopper.getByRole('alert').filter({hasText:'Shopping Assistant is paused'}).waitFor();
    assert.equal(await shopper.getByTestId('follow-up-provider').count(),0);

    await shopper.goto(shop+'/assistant');
    await setControl('running');
    await ask(shopper);
    assert.equal(await verifyMatch(shopper),provider);
    await shot(shopper,'rollout-resumed');

    if (capture) await fs.writeFile(path.join(capture,'rollout-browser.json'),JSON.stringify({
      provider, price:'25.80 EUR', excluded:true, pausedExistingTab:true,
      catalogAvailable:true, followedSameCohort:true, pausedGoalChange:true
    }));
    console.log('Verified the canary, rollback in an open tab, plain Catalog, both follow-up gates and hosted recovery.');
  } finally {
    await anonymous.close();
    await signedIn.close();
    await browser.close();
    if (capture) {
      await fs.rename(await visitor.video().path(),path.join(capture,'anonymous.webm'));
      await fs.rename(await shopper.video().path(),path.join(capture,'shopper.webm'));
    }
  }
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

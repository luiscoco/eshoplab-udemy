const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const shopperPassword = process.env.ESHOP_SHOPPER_PASSWORD;
const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
const provider = 'OpenAI Agents SDK';
const fallback = process.argv.includes('--fallback');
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
  await page.waitForTimeout(1400);
}

async function openPaidOrder(page) {
  await page.goto(origin+'/assistant');
  await page.getByRole('button',{name:'Try a mug and notebook under €30'}).click();
  await page.getByRole('button',{name:'Find products',exact:true}).click();
  await page.getByRole('heading',{name:'Under your budget',exact:true}).waitFor({timeout:60_000});
  assert.ok((await page.getByTestId('assistant-provider').innerText()).startsWith(provider+' · '));
  await page.getByRole('button',{name:'Review basket draft',exact:true}).click();
  await page.getByRole('button',{name:'Approve and add to basket',exact:true}).click();
  await page.getByRole('heading',{name:'Your basket',exact:true}).waitFor();
  await page.getByRole('link',{name:'Checkout',exact:true}).click();
  await page.getByRole('heading',{name:'Checkout review',exact:true}).waitFor();
  await page.getByLabel('Name',{exact:true}).fill('Demo Shopper');
  await page.getByLabel('Street address',{exact:true}).fill('1 Demo Lane');
  await page.getByLabel('City',{exact:true}).fill('Madrid');
  await page.getByLabel('Postal code',{exact:true}).fill('28001');
  await page.getByRole('button',{name:'Place demo order',exact:true}).click();
  await page.getByRole('heading',{name:'Order Paid',exact:true}).waitFor({timeout:65_000});
  const orderPath = new URL(page.url()).pathname;
  assert.match(orderPath,/^\/orders\/[a-f0-9-]{36}$/);
  await shot(page,'order-timeline');
  return orderPath;
}

async function main() {
  assert.ok(shopperPassword && (fallback || operatorPassword),'Set the isolated development shopper and operator passwords.');
  if (fallback) assert.ok(capture,'The fallback check uses the successful recording’s order.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const context = await browser.newContext({viewport,locale:'en-US',...(capture ? {recordVideo:{dir:capture,size:viewport}} : {})});
  const page = await context.newPage();
  const video = page.video();
  try {
    await signIn(page,'student',shopperPassword);
    if (fallback) {
      const proofFile = path.join(capture,'order-support-proof.json');
      const proof = JSON.parse(await fs.readFile(proofFile,'utf8'));
      await page.goto(origin+proof.orderPath+'/support');
      await page.getByRole('button',{name:'Show the next step',exact:true}).click();
      await page.getByText('Hosted guidance is unavailable. Use the verified status and order timeline.',{exact:true}).waitFor();
      assert.equal(await page.getByTestId('order-support-status').innerText(),proof.status);
      assert.equal(await page.getByTestId('order-support-provider').count(),0);
      await shot(page,'fallback');
      proof.fallbackStatus = await page.getByTestId('order-support-status').innerText();
      proof.workerUnavailable = true;
      await fs.writeFile(proofFile,JSON.stringify(proof,null,2));
      console.log('The owner’s paid status remained visible with the SDK worker unavailable.');
      return;
    }

    const orderPath = await openPaidOrder(page);
    await page.getByRole('link',{name:'Get order help',exact:true}).click();
    assert.equal(await page.getByTestId('order-support-status').innerText(),'Paid');
    await shot(page,'owned-status');
    await page.getByRole('button',{name:'Show the next step',exact:true}).click();
    await page.getByRole('heading',{name:'Suggested next step',exact:true}).waitFor({timeout:42_000});
    assert.equal(await page.getByTestId('order-support-status').innerText(),'Paid');
    const active = await page.getByTestId('order-support-provider').innerText();
    assert.ok(active.startsWith(provider+' · '),active);
    const trace = await page.getByTestId('order-support-trace').innerText();
    assert.match(trace,/get_verified_order_status · 1 tool call · [23] model turns/);
    await shot(page,'hosted-guidance');

    const otherContext = await browser.newContext({viewport,locale:'en-US'});
    let otherStatus;
    try {
      const other = await otherContext.newPage();
      await signIn(other,'operator',operatorPassword);
      const response = await other.goto(origin+orderPath+'/support');
      otherStatus = response.status();
      assert.equal(otherStatus,404);
      assert.equal(await other.getByTestId('order-support-status').count(),0);
      assert.equal(await other.getByRole('button',{name:'Show the next step',exact:true}).count(),0);
      await shot(other,'other-account');
    } finally {
      await otherContext.close();
    }
    if (capture) {
      await fs.writeFile(path.join(capture,'order-support-proof.json'),
        JSON.stringify({orderPath,status:'Paid',provider:active,trace,otherStatus},null,2));
    }
    console.log('Verified the shopper’s paid order, one grounded status tool call, and HTTP 404 for the other account.');
  } finally {
    await context.close();
    if (video) {
      const original = await video.path();
      await fs.copyFile(original,path.join(capture,(fallback ? 'fallback' : 'primary')+'.webm'));
      await fs.unlink(original);
    }
    await browser.close();
  }
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

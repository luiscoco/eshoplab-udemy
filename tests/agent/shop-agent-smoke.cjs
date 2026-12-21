const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const store = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const catalog = process.env.ESHOP_CATALOG_URL || 'http://localhost:5181';
const agent = process.env.ESHOP_AGENT_URL || 'http://localhost:5194';
const provider = process.env.ESHOP_EXPECTED_AGENT_PROVIDER || 'OpenAI Agents SDK';
const destination = process.env.ESHOP_AGENT_CAPTURE;

async function main() {
  if (destination) await fs.mkdir(destination, {recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  try {
    const viewport = {width:1600,height:900};
    const context = await browser.newContext({viewport,locale:'en-US',
      ...(destination ? {recordVideo:{dir:destination,size:viewport}} : {})});
    const page = await context.newPage();
    page.on('pageerror', error => console.error(`Storefront page error: ${error.message}`));
    page.on('console', message => { if (message.type()==='error') console.error(`Storefront console: ${message.text()}`); });
    const started = Date.now();
    const markers = {};
    const mark = name => {markers[name]=(Date.now()-started)/1000;};
    const pause = async millis => { if (destination) await page.waitForTimeout(millis); };
    const shot = async name => {
      if (destination) await page.screenshot({path:path.join(destination,`${name}.png`),animations:'disabled'});
    };

    await page.goto(store,{waitUntil:'domcontentloaded'});
    await page.getByRole('link',{name:'Shopping Assistant'}).waitFor();
    if (destination) {
      await page.locator('img:visible').evaluateAll(imgs=>Promise.allSettled(imgs.map(img=>img.decode())));
      mark('storefront');
      await shot('live-storefront');
      await pause(1200);
    }
    await page.getByRole('link',{name:'Shopping Assistant'}).click();
    await page.getByRole('heading',{name:'Shopping Assistant',exact:true}).waitFor();
    mark('assistant');
    await page.getByRole('button',{name:'Try a mug and notebook under €30'}).click();
    await page.getByLabel('What are you looking for?').waitFor();
    await page.waitForFunction(()=>document.querySelector('#assistant-question')?.value.includes('notebook'));
    await shot('live-request');
    await pause(1500);
    mark('submit');
    await page.getByRole('button',{name:'Find products',exact:true}).click();
    await page.getByTestId('assistant-provider').or(page.locator('.assistant-results [role="alert"]')).first().waitFor({timeout:58_000});
    const alert = page.locator('.assistant-results [role="alert"]');
    assert.equal(await alert.count(),0,`Live model failed: ${(await alert.allTextContents()).join(' ')}`);
    await page.getByRole('heading',{name:'Under your budget'}).waitFor();
    mark('result');
    const providerText = await page.getByTestId('assistant-provider').innerText();
    assert.ok(providerText.startsWith(`${provider} · `),`Unexpected provider: ${providerText}`);
    const toolLines = await page.getByTestId('assistant-tool').allTextContents();
    assert.ok(toolLines.filter(text=>text.includes('search_products')).length>=2);
    assert.ok(toolLines.filter(text=>text.includes('get_product_details')).length>=2);
    const links = await page.getByTestId('assistant-pick').getByRole('link').evaluateAll(items=>
      items.map(item=>({name:item.textContent.trim(),id:item.getAttribute('href').split('/').at(-1)})));
    assert.equal(links.length,2);
    assert.ok(links.some(product=>/mug/i.test(product.name)) && links.some(product=>/notebook/i.test(product.name)),JSON.stringify(links));
    let total = 0;
    for (const product of links) {
      const current = await fetch(`${catalog}/api/v1/products/${product.id}`).then(response=>response.json());
      assert.equal(current.name,product.name);
      assert.equal(current.currency,'EUR');
      assert.ok(current.availableQuantity>0);
      total += current.priceMinor;
    }
    assert.ok(total<3000);
    assert.equal(await page.getByTestId('assistant-total').innerText(),`${(total/100).toFixed(2)} EUR`);
    const modelTurns = Number((await page.locator('.assistant-trace summary').innerText()).match(/(\d+) model turns/)?.[1]);
    assert.ok(modelTurns>=3,`Expected a tool-calling loop, observed ${modelTurns} model turns.`);
    await page.locator('.assistant-picks img').evaluateAll(imgs=>Promise.allSettled(imgs.map(img=>img.decode())));
    await shot('live-result');
    await pause(2300);
    await page.locator('.assistant-trace').scrollIntoViewIfNeeded();
    mark('trace');
    await shot('live-trace');
    await pause(2500);
    await page.getByLabel('Budget limit (EUR)').fill('1');
    await page.getByRole('button',{name:'Find products',exact:true}).scrollIntoViewIfNeeded();
    await shot('live-low-request');
    await pause(900);
    mark('lowSubmit');
    await page.getByRole('button',{name:'Find products',exact:true}).click();
    await page.getByRole('heading',{name:'No verified match'}).waitFor({timeout:58_000});
    assert.equal(await page.getByTestId('assistant-pick').count(),0);
    assert.ok((await page.getByTestId('assistant-provider').innerText()).startsWith(`${provider} · `));
    mark('lowResult');
    await shot('live-low-result');
    await pause(2600);
    const bad = await fetch(`${agent}/api/v1/recommendations`,{method:'POST',headers:{'Content-Type':'application/json'},
      body:JSON.stringify({question:'Test input validation',budgetMinor:0})});
    assert.equal(bad.status,400);
    const video = page.video();
    await context.close();
    if (destination) {
      const file = await video.path();
      await fs.copyFile(file,path.join(destination,'live-shop.webm'));
      await fs.unlink(file);
      await fs.writeFile(path.join(destination,'live-proof.json'), JSON.stringify({provider:providerText,products:links,totalMinor:total,
        toolLines,modelTurns,markers,lowBudgetStatus:'no_match',invalidBudgetStatus:bad.status,capturedAt:new Date().toISOString()},null,2));
    }
    console.log(`Verified ${providerText} | ${links.map(item=>item.name).join(' + ')} | ${(total/100).toFixed(2)} EUR | ${toolLines.length} tool calls.`);
    console.log('Verified Catalog prices and stock, tool trace, no match at €1, and HTTP 400 for a zero budget.');
  } finally { await browser.close(); }
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

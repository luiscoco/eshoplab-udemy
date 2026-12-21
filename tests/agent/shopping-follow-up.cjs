const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const viewport = {width:1600,height:900};

async function shot(page, name) {
  if (!capture) return;
  await page.screenshot({path:path.join(capture,name+'.png'),animations:'disabled'});
  await page.waitForTimeout(1700);
}

async function goal(page, budget) {
  await page.getByTestId('follow-up-active-budget').filter({hasText:`Budget: ${budget} EUR`}).waitFor();
  assert.equal(await page.getByTestId('follow-up-products').innerText(),'Products: mug, notebook');
  assert.equal(await page.getByTestId('follow-up-active-budget').innerText(),`Budget: ${budget} EUR`);
}

async function review(page, message, original, proposed) {
  await page.getByLabel('Follow-up request').fill(message);
  await page.getByRole('button',{name:'Review follow-up'}).click();
  await page.getByRole('heading',{name:'Proposed goal change'}).waitFor({timeout:32_000});
  await goal(page,original);
  assert.equal(await page.getByTestId('follow-up-preview-products').innerText(),'Products: mug, notebook');
  assert.equal(await page.getByTestId('follow-up-preview-budget').innerText(),`Budget: ${proposed} EUR`);
  const provider = await page.getByTestId('follow-up-provider').innerText();
  assert.match(provider,/^OpenAI Agents SDK · \S/);
  return provider;
}

async function search(page, expectMatch) {
  await page.getByRole('button',{name:'Search current goal'}).click();
  await page.getByRole('heading',{name:expectMatch ? 'Verified products under budget' : 'No verified match for this goal'}).waitFor({timeout:60_000});
  const provider = await page.getByTestId('follow-up-search-provider').innerText();
  const trace = await page.getByTestId('follow-up-search-trace').innerText();
  assert.match(provider,/^OpenAI Agents SDK · \S/);
  if (expectMatch) {
    assert.match(trace,/^[2-9] Catalog detail reads · \d+ model turns$/);
    const links = page.getByTestId('follow-up-pick').getByRole('link');
    assert.deepEqual((await links.allInnerTexts()).sort(),['Canyon Mug','Grid Notebook']);
    assert.equal(await page.getByTestId('follow-up-total').innerText(),'Verified total: 25.80 EUR');
  } else {
    assert.equal(await page.getByTestId('follow-up-pick').count(),0);
  }
  return {provider,trace,matched:expectMatch};
}

async function main() {
  if (capture) await fs.mkdir(capture,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const context = await browser.newContext({viewport,locale:'en-US',...(capture ? {recordVideo:{dir:capture,size:viewport}} : {})});
  const page = await context.newPage();
  let proof;
  try {
    await page.goto(origin+'/assistant');
    await page.getByRole('link',{name:'Build and revise a shopping goal'}).click();
    await page.waitForFunction(()=>{
      const save = [...document.querySelectorAll('button')].find(button=>button.textContent.includes('Save shopping goal'));
      return save && !save.disabled;
    });
    await shot(page,'goal-form');
    await page.getByRole('button',{name:'Save shopping goal'}).click();
    await goal(page,'30.00');
    await shot(page,'goal-created');
    const initial = await search(page,true);

    const lower = await review(page,'Lower my budget to sixteen euros.','30.00','16.00');
    await shot(page,'review-change');
    assert.ok(await page.getByRole('button',{name:'Search current goal'}).isDisabled());
    await page.getByRole('button',{name:'Apply goal change'}).click();
    await goal(page,'16.00');
    assert.equal(await page.getByTestId('follow-up-pick').count(),0);
    await shot(page,'applied-goal');
    const low = await search(page,false);
    await shot(page,'no-match');

    const restore = await review(page,'Set my budget back to thirty euros.','16.00','30.00');
    await page.getByRole('button',{name:'Apply goal change'}).click();
    await goal(page,'30.00');
    const restored = await search(page,true);
    await shot(page,'restored-match');
    proof = {initial,lower,restore,low,restored,budgets:[3000,1600,3000],keptProducts:true,total:'25.80 EUR'};
    console.log('Verified typed goal, hosted proposals, explicit application, and complete current Catalog results.');
  } finally {
    await context.close();
    if (capture) await fs.rename(await page.video().path(),path.join(capture,'follow-up.webm'));
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'follow-up-proof.json'),JSON.stringify(proof,null,2));
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');
const { signIn, shot, checkout, formRequest } = require('./shipment-support-case.cjs');

const origin = process.env.ESHOP_STOREFRONT_URL || 'http://localhost:5180';
const capture = process.env.ESHOP_AGENT_CAPTURE;
const restartDemo = process.env.ESHOP_ANALYSIS_RESTART_DEMO === '1';
const viewport = {width:1600,height:900};

async function waitForAnalysis(page, row, state) {
  const deadline = Date.now()+100_000;
  const marker = row.getByTestId('analysis-state').filter({hasText:new RegExp(`^${state}$`)});
  do {
    await page.goto(origin+'/operator/support');
    if (await marker.count()) return;
    await page.waitForTimeout(500);
  } while (Date.now()<deadline);
  assert.fail(`The operator inbox did not reach ${state}.`);
}

async function main() {
  const shopperPassword = process.env.ESHOP_SHOPPER_PASSWORD;
  const operatorPassword = process.env.ESHOP_OPERATOR_PASSWORD;
  assert.ok(shopperPassword && operatorPassword,'Set the sample local credentials.');
  if (capture) await fs.mkdir(capture,{recursive:true});
  if (restartDemo) assert.ok(capture,'The restart check requires a recording control directory.');
  const browser = await chromium.launch({channel:'chrome',headless:true});
  const ownerContext = await browser.newContext({viewport,locale:'en-US'});
  const operatorContext = await browser.newContext({viewport,locale:'en-US',
    ...(capture ? {recordVideo:{dir:capture,size:viewport}} : {})});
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
    await owner.getByRole('link',{name:'Get order help'}).click();
    await owner.getByRole('link',{name:'Report a missing shipment'}).click();
    const caseUrl = owner.url();
    await owner.getByRole('button',{name:'Draft support case'}).click();
    await owner.getByRole('heading',{name:'Review support case draft'}).waitFor({timeout:42_000});
    assert.match(await owner.getByTestId('case-provider').innerText(),/^OpenAI Agents SDK · /);
    const submit = owner.getByRole('button',{name:'Submit support case'});
    const retry = await formRequest(submit);
    await submit.click();
    await owner.getByTestId('case-state').filter({hasText:'Open'}).waitFor();
    const caseId = await owner.getByTestId('case-id').innerText();
    assert.equal((await owner.request.post(retry.url,{form:retry.form,maxRedirects:0})).status(),302);
    await owner.reload();
    assert.equal(await owner.getByTestId('case-id').innerText(),caseId);
    const row = operator.locator(`[data-case="${caseId}"]`);
    if (restartDemo) {
      await waitForAnalysis(operator,row,'Queued');
      assert.equal(await row.getByTestId('analysis-attempts').innerText(),'Attempts: 0');
      await shot(operator,'analysis-queued');
      await fs.writeFile(path.join(capture,'start-worker'),'queued');
      await waitForAnalysis(operator,row,'Running');
      assert.equal(await row.getByTestId('analysis-attempts').innerText(),'Attempts: 1');
      await shot(operator,'analysis-running');
      await fs.writeFile(path.join(capture,'restart-worker'),'running');
    }

    await waitForAnalysis(operator,row,'Completed');
    const attempts = await row.getByTestId('analysis-attempts').innerText();
    if (restartDemo) assert.equal(attempts,'Attempts: 2');
    const provider = await row.getByTestId('analysis-provider').innerText();
    assert.match(provider,/^OpenAI Agents SDK · \S/);
    assert.equal(await row.getByTestId('analysis-tool-count').innerText(),'1 verified status tool call');
    assert.equal(await row.getByTestId('analysis-guidance').count(),1);
    assert.equal(await operator.locator('[data-case]').count(),1);
    await shot(operator,'analysis-completed');
    await owner.goto(caseUrl);
    assert.equal(await owner.getByTestId('case-state').innerText(),'Open');
    assert.equal(await owner.getByTestId('case-id').innerText(),caseId);
    assert.equal(await owner.getByTestId('analysis-provider').count(),0);
    proof = {states:restartDemo ? ['Queued','Running','Completed'] : ['Completed'],
             attempts,provider,toolCalls:1,caseCount:1,stillOpen:true,restartDemo};
    console.log('Verified the background result, one case, and the unchanged human resolution workflow.');
  } finally {
    await Promise.all([ownerContext.close(),operatorContext.close()]);
    if (capture) await fs.rename(await operator.video().path(),path.join(capture,'operator.webm'));
    await browser.close();
  }
  if (capture) await fs.writeFile(path.join(capture,'support-analysis-proof.json'),JSON.stringify(proof,null,2));
}

main().catch(error=>{console.error(error.message);process.exitCode=1;});

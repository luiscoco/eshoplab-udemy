const assert = require('node:assert/strict');
const cases = require('./recommendation-cases.json');

async function evaluate({ agent, catalog, provider }) {
  const outcomes = [];
  for (const test of cases) {
    try {
      const { status, totalMinor } = await checkCase(test, { agent, catalog, provider });
      outcomes.push({ name: test.name, passed: true, status, totalMinor });
    } catch (error) {
      outcomes.push({ name: test.name, passed: false, error: error.message });
    }
  }
  return outcomes;
}

async function checkCase(test, { agent, catalog, provider }) {
  const response = await fetch(new URL('/api/v1/recommendations', agent), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ question: test.question, budgetMinor: test.budgetMinor }),
    signal: AbortSignal.timeout(58_000),
  });
  assert.equal(response.status, test.httpStatus, 'recommendation HTTP status');
  if (response.status === 400) return { status: 'invalid_budget' };

  const reply = await response.json();
  assert.equal(reply.provider, provider, 'active provider');
  assert.equal(reply.status, test.status, 'recommendation status');
  assert.equal(reply.budgetMinor, test.budgetMinor, 'returned budget');
  assert.equal(reply.products.length, test.productTerms.length, 'product count');
  assert.equal(new Set(reply.products.map(item => item.id)).size, reply.products.length, 'distinct product IDs');
  assert.ok(test.productTerms.every(term => reply.products.some(item => item.name.toLowerCase().includes(term))),
    'one matching product for each requested type');

  let total = 0;
  for (const product of reply.products) {
    const detail = await fetch(new URL(`/api/v1/products/${encodeURIComponent(product.id)}`, catalog), {
      signal: AbortSignal.timeout(8_000),
    });
    assert.ok(detail.ok, 'Catalog details available');
    const current = await detail.json();
    assert.equal(current.name, product.name, 'Catalog name');
    assert.equal(current.currency, 'EUR', 'Catalog currency');
    assert.equal(product.currency, current.currency, 'displayed currency');
    assert.ok(current.availableQuantity > 0, 'Catalog stock available');
    assert.ok(Number.isInteger(current.priceMinor) && current.priceMinor >= 0, 'Catalog price in cents');
    assert.equal(current.priceMinor, product.priceMinor, 'displayed price');
    assert.ok(reply.trace.some(call => call.tool === 'get_product_details' && call.input === current.name && call.matches === 1),
      'verified details call');
    total += current.priceMinor;
  }
  assert.equal(reply.totalMinor, total, 'verified total');
  assert.ok(total < test.budgetMinor, 'strict budget');
  return { status: reply.status, totalMinor: total };
}

if (require.main === module) {
  evaluate({
    agent: process.env.ESHOP_AGENT_URL || 'http://localhost:5194',
    catalog: process.env.ESHOP_CATALOG_URL || 'http://localhost:5181',
    provider: process.env.ESHOP_EXPECTED_AGENT_PROVIDER || 'Local fixture',
  }).then(outcomes => {
    for (const result of outcomes) {
      console.log(`${result.passed ? 'PASS' : 'FAIL'} ${result.name} | ${result.status || result.error}`);
    }
    if (outcomes.some(item => !item.passed)) process.exitCode = 1;
  }).catch(error => {
    console.error(error.message);
    process.exitCode = 1;
  });
}

module.exports = { evaluate };

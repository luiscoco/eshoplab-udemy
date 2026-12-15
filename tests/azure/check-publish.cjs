const assert = require('node:assert/strict');
const { readdir, readFile } = require('node:fs/promises');
const path = require('node:path');

async function main() {
  const root = path.resolve(process.argv[2] || 'artifacts/azure-full');
  const entries = await readdir(root, { recursive: true, withFileTypes: true });
  const descriptors = entries.filter(entry => entry.isFile() && /\.(bicep|json|ya?ml)$/i.test(entry.name));
  assert.ok(descriptors.length > 0, 'Generate the full Azure model before checking it.');
  const text = (await Promise.all(descriptors.map(entry => readFile(path.join(entry.parentPath, entry.name), 'utf8')))).join('\n');
  const resources = ['identity', 'catalog', 'basket', 'orders', 'payment-processor', 'webhooks',
    'webhook-receiver', 'webhook-secondary', 'storefront', 'mobile-gateway'];
  for (const resource of resources) {
    assert.ok(new RegExp(`(?:^|[^\\w-])${resource}(?:$|[^\\w-])`, 'im').test(text), `Missing ${resource}`);
  }
  assert.match(text, /["']?external["']?\s*:\s*true/i, 'Public ingress is missing.');
  assert.match(text, /["']?external["']?\s*:\s*false/i, 'Private ingress is missing.');
  assert.match(text, /["']?transport["']?\s*:\s*["']?http2/i, 'HTTP/2 ingress is missing.');
  assert.match(text, /secretRef/i, 'Secret references are missing.');
  console.log(`Read ${descriptors.length} generated Azure descriptors`);
  console.log('Resources: ' + resources.join(', '));
  console.log('Verified public and private ingress, HTTP/2 transport, and secret references.');
}

main().catch(error => { console.error(error.message); process.exitCode = 1; });

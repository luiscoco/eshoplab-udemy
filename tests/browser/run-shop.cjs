const { spawn, spawnSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const fs = require('node:fs/promises');
const path = require('node:path');
const { setTimeout: delay } = require('node:timers/promises');

const root = path.resolve(__dirname, '../..');
const storeOrigin = 'http://localhost:5180';
const identityDiscovery = 'http://localhost:5184/realms/shop/.well-known/openid-configuration';

async function waitFor(uri, app) {
  const deadline = Date.now() + Number(process.env.ESHOP_STARTUP_TIMEOUT_MS || 240_000);
  while (Date.now() < deadline) {
    if (app.exitCode !== null || app.signalCode !== null) throw new Error('Aspire exited before the shop became ready.');
    try {
      if ((await fetch(uri, { signal: AbortSignal.timeout(2500) })).ok) return;
    } catch (error) {
      if (!(error instanceof TypeError || error.name === 'TimeoutError')) throw error;
    }
    await delay(800);
  }
  throw new Error(`The app did not become ready at ${uri}.`);
}

function runBrowser(env) {
  const browser = spawn(process.execPath, [path.join(__dirname, 'shop-smoke.cjs')], { cwd: root, env, stdio: 'inherit' });
  return new Promise((resolve, reject) => {
    browser.once('error', reject);
    browser.once('exit', code => code === 0 ? resolve() : reject(new Error(`Browser checks exited with ${code}.`)));
  });
}

async function stop(app) {
  if (!app.pid || app.exitCode !== null || app.signalCode !== null) return;
  const closed = new Promise(resolve => app.once('close', resolve));
  if (process.platform === 'win32') {
    spawnSync('taskkill.exe', ['/pid', String(app.pid), '/t', '/f'], { windowsHide: true });
  } else {
    process.kill(-app.pid, 'SIGINT');
  }
  await Promise.race([closed, delay(8000)]);
  if (process.platform !== 'win32' && app.exitCode === null && app.signalCode === null) {
    process.kill(-app.pid, 'SIGTERM');
    await Promise.race([closed, delay(3000)]);
  }
}

async function main() {
  // Avoid accidentally running a test against a separately launched local shop.
  const alreadyRunning = await fetch(`${storeOrigin}/health`, { signal: AbortSignal.timeout(2000) }).then(
    () => true, () => false
  );
  if (alreadyRunning) throw new Error('Stop the shop already listening at localhost:5180 before running isolated browser checks.');
  const output = path.join(root, 'artifacts');
  await fs.mkdir(output, { recursive: true });
  const log = await fs.open(path.join(output, 'aspire-browser.log'), 'w');
  const password = randomUUID();
  const operatorPassword = randomUUID();
  const env = {
    ...process.env,
    Parameters__callbackKey: randomUUID(),
    Parameters__storefrontSecret: randomUUID(),
    Parameters__shopperPassword: password,
    Parameters__operatorPassword: operatorPassword,
    CatalogSeed__Enabled: 'true',
    ReferenceDemo__FailSecondary: 'true',
    ESHOP_TEST_SECONDARY_FAILURE: '1',
    ShopLab__EphemeralData: 'true',
    OrderWorkflow__GraceSeconds: '12',
    ESHOP_STOREFRONT_URL: storeOrigin,
    ESHOP_SHOPPER_PASSWORD: password,
    ESHOP_OPERATOR_PASSWORD: operatorPassword,
    ESHOP_TEST_CANCELLATION: '1',
  };
  const cli = process.env.ESHOP_ASPIRE_CLI || 'aspire';
  const appHost = 'src/Shop.AppHost/Shop.AppHost.csproj';
  const app = spawn(cli, ['run', '--non-interactive', '--apphost', appHost], {
      cwd: root, env, stdio: ['ignore', log.fd, log.fd], detached: process.platform !== 'win32', windowsHide: true,
    });
  const started = new Promise((resolve, reject) => {
    app.once('spawn', resolve);
    app.once('error', reject);
  });
  try {
    await started;
    await waitFor(`${storeOrigin}/health`, app);
    await waitFor(identityDiscovery, app);
    await runBrowser(env);
  } catch (error) {
    if (app.exitCode === null && app.signalCode === null) {
      for (const command of [['describe'], ['logs', 'postgres'], ['logs', 'catalog'], ['logs', 'storefront'], ['logs', 'identity']]) {
        spawnSync(cli, [...command, '--apphost', appHost, '--non-interactive'],
          { cwd: root, env, stdio: ['ignore', log.fd, log.fd], timeout: 20_000, windowsHide: true });
      }
    }
    throw error;
  } finally {
    await stop(app);
    await log.close();
  }
}

main().catch(error => {
  console.error(`${error.message} See artifacts/aspire-browser.log for startup output.`);
  process.exitCode = 1;
});

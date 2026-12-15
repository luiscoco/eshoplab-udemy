const { spawnSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const path = require('node:path');

const root = path.resolve(__dirname, '../..');
const testName = `eshop-recovery-${randomUUID().slice(0, 8)}`;
const password = randomUUID();
const env = { ...process.env, RECOVERY_PASSWORD: password };

function run(file, args, settings = {}) {
  const result = spawnSync(file, args, { cwd: root, env, encoding: 'utf8', stdio: 'inherit', ...settings });
  if (result.error) throw result.error;
  if (result.status !== 0) throw new Error(`${path.basename(file)} ${args[0]} exited with ${result.status}.`);
  return result.stdout?.trim();
}

function compose(args, settings) {
  return run('docker', ['compose', '-p', testName, '-f', 'tests/recovery/compose.yml', ...args], settings);
}

function mappedPort(service, port) {
  const binding = compose(['port', service, String(port)], { stdio: ['ignore', 'pipe', 'inherit'] });
  const localPort = binding.match(/^127\.0\.0\.1:(\d+)$/)?.[1];
  if (!localPort) throw new Error(`Expected a loopback port for ${service}.`);
  return localPort;
}

try {
  compose(['up', '-d', '--wait', '--wait-timeout', '120']);
  const postgres = mappedPort('postgres', 5432);
  const redis = mappedPort('redis', 6379);
  const rabbit = mappedPort('rabbitmq', 5672);
  run(process.env.ESHOP_DOTNET || 'dotnet', ['run', '--project', 'tests/recovery/Shop.Recovery.csproj'], {
    env: {
      ...env,
      ESHOP_RECOVERY_POSTGRES: `Host=127.0.0.1;Port=${postgres};Database=recovery;Username=postgres;Password=${password}`,
      ESHOP_RECOVERY_REDIS: `127.0.0.1:${redis}`,
      ESHOP_RECOVERY_RABBIT: `amqp://checkout:${password}@127.0.0.1:${rabbit}/`,
    },
  });
} catch (error) {
  console.error(error.message);
  try {
    compose(['logs', '--no-color', '--tail', '30']);
  } catch (logError) {
    console.error(`Could not collect container logs: ${logError.message}`);
  }
  process.exitCode = 1;
} finally {
  try {
    // The randomized project name limits cleanup to this test's containers and volumes.
    compose(['down', '-v']);
  } catch (error) {
    console.error(`Recovery test cleanup failed: ${error.message}`);
    process.exitCode = 1;
  }
}

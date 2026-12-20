const { spawnSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const path = require('node:path');
const manifest = require('./workshops.json');

const code = process.argv[2];
const selected = code === '--all' ? Object.keys(manifest) : [code];
if (selected.some(id => !Object.hasOwn(manifest, id))) {
  console.error(`Choose a workshop: ${Object.keys(manifest).join(', ')} or --all.`);
  process.exit(2);
}

const services = [...new Set(selected.flatMap(id => manifest[id]))];
const projectName = `eshop-architecture-${randomUUID().slice(0, 8)}`;
const password = randomUUID();
const root = path.resolve(__dirname, '../..');
const env = { ...process.env, ARCH_WORKSHOP_PASSWORD: password };
delete env.ARCH_WORKSHOP_POSTGRES;
delete env.ARCH_WORKSHOP_RABBIT;

function run(file, args, settings = {}) {
  const result = spawnSync(file, args, { cwd: root, env, encoding:'utf8', stdio:'inherit', ...settings });
  if (result.error) throw result.error;
  if (result.status !== 0) throw new Error(`${path.basename(file)} ${args[0]} exited with ${result.status}.`);
  return result.stdout?.trim();
}

function compose(args, settings) {
  return run('docker', ['compose', '-p', projectName, '-f', 'tests/architecture/compose.yml', ...args], settings);
}

function mappedPort(service, port) {
  const binding = compose(['port', service, String(port)], {stdio:['ignore','pipe','inherit']});
  const localPort = binding.match(/^127\.0\.0\.1:(\d+)$/)?.[1];
  if (!localPort) throw new Error(`Expected a loopback port for ${service}.`);
  return localPort;
}

try {
  if (services.length) compose(['up', '-d', '--wait', '--wait-timeout', '180', ...services]);
  if (services.includes('postgres')) {
    env.ARCH_WORKSHOP_POSTGRES = `Host=127.0.0.1;Port=${mappedPort('postgres',5432)};Database=workshop;Username=postgres;Password=${password}`;
  }
  if (services.includes('rabbitmq')) {
    env.ARCH_WORKSHOP_RABBIT = `amqp://workshop:${password}@127.0.0.1:${mappedPort('rabbitmq',5672)}/`;
  }
  run(process.env.ESHOP_DOTNET || 'dotnet', ['run', '--project', 'tests/architecture/Shop.Architecture.csproj', '--', ...selected]);
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
  if (services.length) {
    try { compose(['logs', '--no-color', '--tail', '25']); }
    catch (logError) { console.error(`Unable to read workshop container logs: ${logError.message}`); }
  }
} finally {
  if (services.length) {
    try { compose(['down', '-v']); }
    catch (error) { console.error(`Workshop cleanup failed: ${error.message}`); process.exitCode = 1; }
  }
}

import { fileURLToPath } from 'node:url';
import { readEnvironment, validateEnvironment } from './environment.mjs';

const [role, config, option] = process.argv.slice(2);
let starting = false;
try {
  if (!['api', 'allocator', 'migrate'].includes(role) || (option && option !== '--check')) throw new Error('Usage: node Deployment/service.mjs api|allocator|migrate /absolute/config.env [--check]');
  const env = await readEnvironment(config);
  await validateEnvironment(role, env);
  if (option === '--check') {
    console.log(`TC_CONFIG_OK ${role} (configuration only; external connectivity not tested)`);
  } else {
    starting = true;
    Object.assign(process.env, env);
    process.chdir(fileURLToPath(new URL('../Backend/', import.meta.url)));
    const entry = new URL(`../Backend/dist/${role === 'api' ? 'main' : role}.js`, import.meta.url);
    // migrate.ts uses argv[1] to distinguish CLI execution from an imported helper.
    process.argv[1] = fileURLToPath(entry);
    await import(entry.href);
  }
} catch (error) {
  // Never echo file contents, connection strings, tokens or environment values.
  console.error(starting ? 'TC_SERVICE_FAILED startup (inspect service logs locally)' : error?.code ? `TC_SERVICE_FAILED ${error.code}` : `TC_SERVICE_FAILED ${error.message}`);
  process.exitCode = 1;
}

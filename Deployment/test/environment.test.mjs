import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, writeFile, chmod, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { readEnvironment, validateEnvironment } from '../environment.mjs';

const api = () => ({ DATABASE_URL: 'postgresql://test:password@127.0.0.1/test', HOST: '127.0.0.1', PORT: '59435', SIGNING_KEY: 'a'.repeat(40), TICKET_SIGNING_KEY: 'b'.repeat(40), GAME_SERVER_KEYS: JSON.stringify({ beta_mac: 'c'.repeat(40) }) });
const allocator = () => ({ TC_API_URL: 'http://127.0.0.1:59435', TC_SERVER_KEY: 'c'.repeat(40), TC_SERVER_CAPACITY: '2', TC_SERVER_FIRST_PORT: '57770', TC_SERVER_BIND: '0.0.0.0', TC_SERVER_HOST: '70.49.32.47', TC_SERVER_BINARY: process.execPath, TC_SERVER_LOG_DIR: '/var/log/tumble/matches' });

test('API and public allocator configuration validate independently', async () => {
  await validateEnvironment('api', api());
  await validateEnvironment('allocator', allocator());
});
test('rejects placeholder secrets, shared signing keys and non-loopback API bind', async () => {
  for (const update of [{ SIGNING_KEY: 'REPLACE_WITH_NEW_RANDOM_SIGNING_KEY_123456' }, { TICKET_SIGNING_KEY: 'a'.repeat(40) }, { HOST: '0.0.0.0' }, { GAME_SERVER_KEYS: '{}' }]) {
    await assert.rejects(validateEnvironment('api', { ...api(), ...update }));
  }
});
test('rejects unroutable advertised hosts, insecure remote API, missing binary and bad ports', async () => {
  for (const update of [{ TC_SERVER_HOST: 'localhost' }, { TC_SERVER_HOST: '127.0.0.1' }, { TC_SERVER_HOST: '192.168.2.21' }, { TC_SERVER_HOST: '100.64.1.1' }, { TC_API_URL: 'http://api.example.com' }, { TC_SERVER_BINARY: '/definitely/missing' }, { TC_SERVER_CAPACITY: '9' }, { TC_SERVER_FIRST_PORT: '65535' }]) {
    await assert.rejects(validateEnvironment('allocator', { ...allocator(), ...update }));
  }
});
test('external env preserves JSON and spaces without shell evaluation and requires private permissions', async () => {
  const dir = await mkdtemp(join(tmpdir(), 'tumble-env-'));
  try {
    const path = join(dir, 'api.env');
    await writeFile(path, 'GAME_SERVER_KEYS=\'{"beta_mac":"literal$value"}\'\nTC_SERVER_BINARY="/path with spaces/game"\n', { mode: 0o600 });
    const env = await readEnvironment(path);
    assert.equal(JSON.parse(env.GAME_SERVER_KEYS).beta_mac, 'literal$value');
    assert.equal(env.TC_SERVER_BINARY, '/path with spaces/game');
    await chmod(path, 0o644);
    await assert.rejects(readEnvironment(path), /mode 600 or 400/);
    await assert.rejects(readEnvironment('relative.env'), /absolute/);
  } finally { await rm(dir, { recursive: true, force: true }); }
});

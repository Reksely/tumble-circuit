import { readFile, stat, access } from 'node:fs/promises';
import { constants } from 'node:fs';
import { parseEnv } from 'node:util';
import { isIP } from 'node:net';
import { isAbsolute } from 'node:path';

const fail = message => { throw new Error(message); };
const secret = value => typeof value === 'string' && value.length >= 32 && !value.includes('REPLACE');
export async function readEnvironment(path) {
  if (!path || !isAbsolute(path)) fail('An absolute external environment file path is required');
  const info = await stat(path);
  if (!info.isFile() || (info.mode & 0o077)) fail('Environment file must be a regular file with mode 600 or 400');
  return parseEnv(await readFile(path, 'utf8'));
}
export async function validateEnvironment(role, env, { checkBinary = true } = {}) {
  if (role === 'api' || role === 'migrate' || role === 'backup') {
    let db;
    try { db = new URL(env.DATABASE_URL); } catch { fail('DATABASE_URL is invalid'); }
    if (!['postgres:', 'postgresql:'].includes(db.protocol) || !db.pathname.slice(1) || env.DATABASE_URL.includes('REPLACE')) fail('DATABASE_URL requires a configured PostgreSQL database');
    if (role !== 'api') return;
    if (env.HOST !== '127.0.0.1') fail('API HOST must remain 127.0.0.1 behind HTTPS ingress');
    const port = Number(env.PORT);
    if (!Number.isInteger(port) || port < 1024 || port > 65535) fail('API PORT must be 1024–65535');
    if (!secret(env.SIGNING_KEY) || !secret(env.TICKET_SIGNING_KEY) || env.SIGNING_KEY === env.TICKET_SIGNING_KEY) fail('API signing keys must be configured, independent secrets of at least 32 characters');
    let keys;
    try { keys = JSON.parse(env.GAME_SERVER_KEYS); } catch { fail('GAME_SERVER_KEYS must be a JSON object'); }
    if (!keys || Array.isArray(keys) || typeof keys !== 'object' || !Object.keys(keys).length || Object.entries(keys).some(([id,key]) => !/^[a-z0-9_-]{1,80}$/.test(id) || !secret(key))) fail('GAME_SERVER_KEYS requires named server secrets');
    if (env.ADMIN_KEY && !secret(env.ADMIN_KEY)) fail('ADMIN_KEY must be configured or omitted');
    return;
  }
  if (role !== 'allocator') fail('Unknown service role');
  let api;
  try { api = new URL(env.TC_API_URL); } catch { fail('TC_API_URL is invalid'); }
  if (api.username || api.password || api.search || api.hash || api.pathname !== '/' || !(api.protocol === 'https:' || (api.protocol === 'http:' && api.hostname === '127.0.0.1'))) fail('TC_API_URL requires an HTTPS origin or local loopback HTTP');
  if (!secret(env.TC_SERVER_KEY)) fail('TC_SERVER_KEY must be a configured server secret');
  const capacity = Number(env.TC_SERVER_CAPACITY), first = Number(env.TC_SERVER_FIRST_PORT);
  if (!Number.isInteger(capacity) || capacity < 1 || capacity > 8 || !Number.isInteger(first) || first < 1024 || first + capacity > 65535) fail('Allocator capacity or contiguous port range is invalid');
  if (isIP(env.TC_SERVER_BIND ?? '') !== 4) fail('TC_SERVER_BIND must be numeric IPv4 (normally 0.0.0.0)');
  const host = env.TC_SERVER_HOST ?? '';
  if (isIP(host) !== 4 || /^(0|10|127)\./.test(host) || /^192\.168\./.test(host) || /^169\.254\./.test(host) || /^172\.(1[6-9]|2\d|3[01])\./.test(host) || /^100\.(6[4-9]|[7-9]\d|1[01]\d|12[0-7])\./.test(host) || Number(host.split('.')[0]) >= 224) fail('TC_SERVER_HOST must be a public numeric IPv4, not a local address or hostname');
  if (!env.TC_SERVER_BINARY || !isAbsolute(env.TC_SERVER_BINARY) || !env.TC_SERVER_LOG_DIR || !isAbsolute(env.TC_SERVER_LOG_DIR)) fail('Server binary and log directory must be absolute paths');
  if (process.platform === 'linux' && env.TC_SERVER_BINARY.includes('.app/')) fail('Linux requires a Linux Unity server export');
  if (checkBinary) {
    try { await access(env.TC_SERVER_BINARY, constants.X_OK); } catch { fail('Configured Unity server binary is missing or not executable'); }
  }
}

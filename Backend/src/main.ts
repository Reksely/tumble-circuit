import { Pool } from './db.js';
import { createApp } from './app.js';
import { z } from 'zod';

const env = z.object({ DATABASE_URL: z.string().min(1), SIGNING_KEY: z.string().min(32),
  TICKET_SIGNING_KEY: z.string().min(32),
  GAME_SERVER_KEYS: z.string().default('{}'), ADMIN_KEY: z.string().min(32).optional(),
  HOST: z.string().default('127.0.0.1'), PORT: z.coerce.number().int().min(1).max(65535).default(8787) }).parse(process.env);
const servers = z.record(z.string().regex(/^[a-z0-9_-]{1,80}$/),z.string().min(32)).parse(JSON.parse(env.GAME_SERVER_KEYS));
const pool = new Pool({ connectionString: env.DATABASE_URL, max: 15, connectionTimeoutMillis: 5000, statement_timeout: 10000 });
const { app, matches, lobbies } = await createApp({ pool, signingKey: env.SIGNING_KEY, ticketKey: env.TICKET_SIGNING_KEY, servers, adminKey: env.ADMIN_KEY, logger: true });
let maintaining = false;
const cleanup = setInterval(async () => {
  if (maintaining) return; maintaining = true;
  try { await matches.expireAllocations(); await lobbies.maintain(); }
  catch (error) { app.log.error({ err: error }, 'Session maintenance failed'); }
  finally { maintaining = false; }
}, 10000);
cleanup.unref();
let stopping = false;
async function shutdown() { if (stopping) return; stopping = true; clearInterval(cleanup); await app.close(); await pool.end(); }
process.on('SIGTERM', () => { void shutdown(); }); process.on('SIGINT', () => { void shutdown(); });
await app.listen({ host: env.HOST, port: env.PORT });

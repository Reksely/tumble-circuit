import { mkdir, rename, rm } from 'node:fs/promises';
import { spawn } from 'node:child_process';
import { resolve, isAbsolute } from 'node:path';
import { readEnvironment, validateEnvironment } from './environment.mjs';

let temporary;
try {
  const [config, directory] = process.argv.slice(2);
  if (!directory || !isAbsolute(directory)) throw new Error('Usage: node Deployment/backup.mjs /absolute/api.env /absolute/backup-directory');
  const env = await readEnvironment(config);
  await validateEnvironment('backup', env);
  await mkdir(directory, { recursive: true, mode: 0o700 });
  const destination = resolve(directory, `tumble-${new Date().toISOString().replace(/[:.]/g, '-')}.dump`);
  temporary = destination + '.partial';
  process.umask(0o077);
  // PGDATABASE is a database name, not a portable connection-URI interface.
  // Split into libpq environment fields so credentials never enter argv.
  const db = new URL(env.DATABASE_URL);
  const connection = { PGHOST: db.hostname.replace(/^\[|\]$/g, ''), PGPORT: db.port || '5432', PGDATABASE: decodeURIComponent(db.pathname.slice(1)), PGUSER: decodeURIComponent(db.username), PGPASSWORD: decodeURIComponent(db.password) };
  const queryNames = { sslmode: 'PGSSLMODE', sslrootcert: 'PGSSLROOTCERT', sslcert: 'PGSSLCERT', sslkey: 'PGSSLKEY', connect_timeout: 'PGCONNECT_TIMEOUT' };
  for (const [key, value] of db.searchParams) {
    if (!queryNames[key]) throw new Error('Unsupported backup DATABASE_URL option; configure a standard libpq SSL/timeout option');
    connection[queryNames[key]] = value;
  }
  const inherited = Object.fromEntries(Object.entries(process.env).filter(([key]) => !key.startsWith('PG')));
  const child = spawn(process.env.TC_PG_DUMP ?? 'pg_dump', ['--format=custom', '--no-owner', '--no-acl', '--file', temporary], {
    env: { ...inherited, ...connection }, stdio: ['ignore', 'ignore', 'ignore']
  });
  await new Promise((resolve, reject) => {
    child.once('error', () => reject(new Error('pg_dump could not start')));
    child.once('exit', code => code === 0 ? resolve() : reject(new Error('pg_dump failed; verify PostgreSQL availability, credentials and client version')));
  });
  await rename(temporary, destination);
  temporary = undefined;
  console.log(`TC_BACKUP_OK ${destination}`);
} catch (error) {
  if (temporary) await rm(temporary, { force: true });
  console.error(error?.code ? `TC_BACKUP_FAILED ${error.code}` : `TC_BACKUP_FAILED ${error.message}`);
  process.exitCode = 1;
}

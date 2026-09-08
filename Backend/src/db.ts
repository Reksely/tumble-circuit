import pg from 'pg';
export const { Pool } = pg;
export type DB = pg.Pool | pg.PoolClient;
export class Fault extends Error {
  constructor(public status: number, public code: string) { super(code); }
}
export function ensure(value: unknown, status: number, code: string): asserts value {
  if (!value) throw new Fault(status, code);
}
export async function transaction<T>(pool: pg.Pool, action: (db: pg.PoolClient) => Promise<T>): Promise<T> {
  for (let attempt = 0; ; attempt++) {
    const db = await pool.connect();
    try { await db.query('BEGIN'); const result = await action(db); await db.query('COMMIT'); return result; }
    catch (error) {
      await db.query('ROLLBACK');
      if (attempt < 2 && error && typeof error === 'object' && 'code' in error && ['40P01','40001'].includes(String(error.code))) continue;
      throw error;
    } finally { db.release(); }
  }
}

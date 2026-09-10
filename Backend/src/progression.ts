import { randomUUID } from 'node:crypto';
import type pg from 'pg';
import { ensure, transaction, type DB } from './db.js';
import { materializeDailyEvents } from './events.js';

export async function credit(db: DB, player: string, reason: string, bolts: number, xp = 0) {
  const result = await db.query(`INSERT INTO wallet_ledger(id,player_id,reason,bolts,xp) VALUES($1,$2,$3,$4,$5)
    ON CONFLICT(player_id,reason) DO NOTHING RETURNING id`, [randomUUID(), player, reason, bolts, xp]);
  if (result.rowCount) await db.query('UPDATE players SET bolts=bolts+$2,xp=xp+$3 WHERE id=$1', [player, bolts, xp]);
  return !!result.rowCount;
}
export class Progression {
  constructor(readonly pool: pg.Pool) {}
  async profile(id: string) {
    const { rows } = await this.pool.query('SELECT id,name,bolts,xp,wins,matches FROM players WHERE id=$1', [id]);
    ensure(rows[0], 404, 'PLAYER_NOT_FOUND');
    const inventory = await this.pool.query('SELECT cosmetic_id FROM inventory WHERE player_id=$1 ORDER BY cosmetic_id', [id]);
    const equipment = await this.pool.query('SELECT slot,cosmetic_id FROM equipment WHERE player_id=$1 ORDER BY slot', [id]);
    return { ...rows[0], inventory: inventory.rows.map(x => x.cosmetic_id), equipment: equipment.rows };
  }
  async buy(player: string, cosmetic: string) {
    return transaction(this.pool, async db => {
      const { rows: users } = await db.query('SELECT bolts,xp,matches,wins FROM players WHERE id=$1 FOR UPDATE', [player]);
      const { rows } = await db.query('SELECT * FROM cosmetics WHERE id=$1 AND available', [cosmetic]);
      ensure(rows[0], 404, 'COSMETIC_NOT_AVAILABLE');
      if ((await db.query('SELECT 1 FROM inventory WHERE player_id=$1 AND cosmetic_id=$2', [player, cosmetic])).rowCount)
        return { owned: true, purchased: false };
      if (rows[0].unlock_metric) {
        const progress = rows[0].unlock_metric === 'matches' ? users[0].matches : rows[0].unlock_metric === 'wins' ? users[0].wins : users[0].xp;
        ensure(progress >= rows[0].unlock_target, 409, 'SKIN_LOCKED');
        await db.query('INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,$2)', [player, cosmetic]);
        return { owned: true, purchased: false, unlocked: true };
      }
      ensure(users[0].bolts >= rows[0].price, 409, 'INSUFFICIENT_BOLTS');
      await credit(db, player, 'purchase:' + cosmetic, -rows[0].price);
      await db.query('INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,$2)', [player, cosmetic]);
      return { owned: true, purchased: true };
    });
  }
  async equip(player: string, cosmetic: string) {
    const result = await this.pool.query(`INSERT INTO equipment(player_id,slot,cosmetic_id)
      SELECT i.player_id,c.slot,c.id FROM inventory i JOIN cosmetics c ON c.id=i.cosmetic_id
      WHERE i.player_id=$1 AND c.id=$2 ON CONFLICT(player_id,slot) DO UPDATE SET cosmetic_id=EXCLUDED.cosmetic_id
      RETURNING slot,cosmetic_id`, [player, cosmetic]);
    ensure(result.rowCount, 403, 'COSMETIC_NOT_OWNED'); return result.rows[0];
  }
  async events(player: string) {
    const clock = await materializeDailyEvents(this.pool);
    // Today's set leads; anything longer still running follows, soonest ending first.
    const result = await this.pool.query(`SELECT e.*,starts_with(e.id,'daily_') AS daily,coalesce(p.progress,0) AS progress,p.claimed_at FROM events e
      LEFT JOIN event_progress p ON p.event_id=e.id AND p.player_id=$1
      WHERE e.ends_at>now() ORDER BY daily DESC,e.ends_at,e.id LIMIT 30`, [player]);
    return { ...clock, events: result.rows };
  }
  async claim(player: string, event: string) {
    return transaction(this.pool, async db => {
      // Same lock order as purchase and match settlement, preventing wallet deadlocks.
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE', [player]);
      const { rows } = await db.query(`SELECT e.*,p.progress,p.claimed_at FROM events e JOIN event_progress p ON p.event_id=e.id
        WHERE p.player_id=$1 AND e.id=$2 AND e.starts_at<=now() AND e.ends_at>now() FOR UPDATE OF p`, [player, event]);
      ensure(rows[0], 409, 'EVENT_NOT_CLAIMABLE');
      if (rows[0].claimed_at) return { claimed: true, awarded: false };
      ensure(rows[0].progress >= rows[0].target, 409, 'EVENT_INCOMPLETE');
      await credit(db, player, 'event:' + event, rows[0].reward_bolts);
      if (rows[0].reward_cosmetic) await db.query('INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,$2) ON CONFLICT DO NOTHING', [player, rows[0].reward_cosmetic]);
      await db.query('UPDATE event_progress SET claimed_at=now() WHERE player_id=$1 AND event_id=$2', [player, event]);
      return { claimed: true, awarded: true };
    });
  }
}

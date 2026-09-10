import type { FastifyInstance, FastifyRequest } from 'fastify';
import { z } from 'zod';
import type pg from 'pg';
import { ensure, transaction } from './db.js';

// Sign in with Apple is offered, so Apple requires an in-app deletion path.
// Shared match rows are kept because they also belong to the other couriers in
// that match; the account itself is stripped of every personal field, unlinked
// from Apple so the same Apple ID can start a fresh account, and its sessions
// are destroyed so no issued access or refresh token survives.
export class Account {
  constructor(readonly pool: pg.Pool) {}
  async remove(player: string) {
    return transaction(this.pool, async db => {
      const row = (await db.query('SELECT id, deleted_at FROM players WHERE id=$1 FOR UPDATE', [player])).rows[0];
      ensure(row, 404, 'PLAYER_NOT_FOUND');
      ensure(!row.deleted_at, 409, 'ACCOUNT_ALREADY_DELETED');
      // A live match must not lose a courier mid-round; leaving is required first.
      const live = await db.query(
        `SELECT 1 FROM lobby_members m JOIN lobbies l ON l.id=m.lobby_id
          WHERE m.player_id=$1 AND l.state IN ('allocating','playing')`, [player]);
      ensure(!live.rowCount, 409, 'LEAVE_MATCH_FIRST');
      // Hand the clan on exactly like an ordinary leave, so no clan is orphaned
      // with a dangling leader and no clan silently loses its remaining members.
      const clan = (await db.query(
        `SELECT c.* FROM clans c JOIN clan_members m ON m.clan_id=c.id WHERE m.player_id=$1 FOR UPDATE OF c`, [player])).rows[0];
      if (clan) {
        await db.query('DELETE FROM clan_members WHERE player_id=$1', [player]);
        const next = (await db.query(
          'SELECT player_id FROM clan_members WHERE clan_id=$1 ORDER BY joined_at,player_id LIMIT 1', [clan.id])).rows[0];
        if (!next) await db.query('DELETE FROM clans WHERE id=$1', [clan.id]);
        else if (clan.leader_id === player) await db.query('UPDATE clans SET leader_id=$2 WHERE id=$1', [clan.id, next.player_id]);
      }
      // Close any waiting room this player still hosts; lobbies keep a host FK.
      await db.query("UPDATE lobbies SET state='closed',updated_at=now() WHERE host_id=$1 AND state='waiting'", [player]);
      // equipment references inventory(player_id,cosmetic_id), so it must go first.
      for (const table of ['sessions', 'apple_accounts', 'apple_auth_challenges', 'lobby_members',
        'equipment', 'inventory', 'event_progress', 'wallet_ledger', 'social_profiles'])
        await db.query(`DELETE FROM ${table} WHERE player_id=$1`, [player]);
      // Social rows name the two sides rather than a single owner.
      await db.query('DELETE FROM party_invites WHERE sender_id=$1 OR recipient_id=$1', [player]);
      await db.query('DELETE FROM friendships WHERE low_id=$1 OR high_id=$1', [player]);
      await db.query('DELETE FROM player_blocks WHERE blocker_id=$1 OR blocked_id=$1', [player]);
      await db.query(
        "UPDATE players SET name='Deleted courier', bolts=0, xp=0, deleted_at=now() WHERE id=$1", [player]);
      return { deleted: true };
    });
  }
}
export function registerAccount(app: FastifyInstance, account: Account, actor: (r: FastifyRequest) => Promise<string>) {
  // The typed confirmation is the server-side record that a human agreed to this.
  app.delete('/v1/account', async r => {
    const player = await actor(r);
    z.object({ confirm: z.literal('DELETE') }).strict().parse(r.body ?? {});
    return account.remove(player);
  });
}

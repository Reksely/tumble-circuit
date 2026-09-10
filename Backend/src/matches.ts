import type pg from 'pg';
import { ensure, transaction } from './db.js';
import { Auth, digest } from './auth.js';
import { playlistCapacity } from './playlists.js';
import { credit } from './progression.js';

export interface Placement { playerId: string; place: number; finished: boolean }
export class Matches {
  constructor(readonly pool: pg.Pool, readonly auth: Auth) {}
  async allocate(id: string, serverId: string, endpoint: string) {
    return transaction(this.pool, async db => {
      const { rows } = await db.query(`SELECT m.*,l.mode,l.playlist,l.bot_fill,l.abilities,l.max_players,l.team_count
        FROM matches m JOIN lobbies l ON l.id=m.lobby_id WHERE m.id=$1 FOR UPDATE OF m,l`, [id]);
      ensure(rows[0], 404, 'MATCH_NOT_FOUND'); const match = rows[0];
      ensure(match.max_players<=playlistCapacity(match.mode,match.playlist),409,'MAP_CAPACITY_EXCEEDED');
      ensure(match.state === 'allocating' || (match.state === 'playing' && match.server_id === serverId && match.endpoint === endpoint), 409, 'MATCH_ALREADY_ALLOCATED');
      ensure(new Date(match.created_at).getTime() > Date.now() - 120000, 409, 'ALLOCATION_EXPIRED');
      await db.query("UPDATE matches SET state='playing',server_id=$2,endpoint=$3,started_at=coalesce(started_at,now()) WHERE id=$1", [id, serverId, endpoint]);
      await db.query("UPDATE lobbies SET state='playing',revision=revision+1,updated_at=now() WHERE id=$1", [match.lobby_id]);
      const players = await db.query(`SELECT p.id,p.name,m.team_id AS team,coalesce(jsonb_object_agg(e.slot,e.cosmetic_id)
        FILTER(WHERE e.slot IS NOT NULL),'{}') AS equipment FROM match_players m JOIN players p ON p.id=m.player_id
        LEFT JOIN equipment e ON e.player_id=p.id WHERE m.match_id=$1 GROUP BY p.id,m.team_id ORDER BY p.id`, [id]);
      return { matchId: id, mode: match.mode, playlist: match.playlist, botFill: match.bot_fill, abilities: match.abilities,
        maxPlayers: match.max_players,teamCount:match.team_count, players: players.rows };
    });
  }
  async verifyTicket(id: string, server: string, ticket: string) {
    const identity = await this.auth.verifyTicket(ticket, id, server);
    const result = await this.pool.query(`SELECT 1 FROM matches m JOIN match_players p ON p.match_id=m.id
      WHERE m.id=$1 AND m.server_id=$2 AND m.state='playing' AND p.player_id=$3
      AND EXISTS(SELECT 1 FROM lobby_members lm WHERE lm.lobby_id=m.lobby_id AND lm.player_id=p.player_id)`, [id,server,identity.playerId]);
    ensure(result.rowCount, 403, 'MATCH_ENTRY_DENIED');
    return identity;
  }
  async get(player: string, id: string) {
    const { rows } = await this.pool.query(`SELECT m.id,m.state,m.endpoint,m.server_id,m.finished_at,p.place,p.finished,l.visibility,
      coalesce(w.bolts,0) AS reward_bolts,coalesce(w.xp,0) AS reward_xp,(w.id IS NOT NULL) AS awarded,
      EXISTS(SELECT 1 FROM lobby_members lm WHERE lm.lobby_id=m.lobby_id AND lm.player_id=p.player_id) AS can_rejoin
      FROM matches m JOIN match_players p ON p.match_id=m.id JOIN lobbies l ON l.id=m.lobby_id
      LEFT JOIN wallet_ledger w ON w.player_id=p.player_id AND w.reason='match:'||m.id::text
      WHERE m.id=$1 AND p.player_id=$2`, [id, player]);
    ensure(rows[0], 404, 'MATCH_NOT_FOUND'); const m = rows[0];
    return { ...m, ticket: m.state === 'playing' && m.can_rejoin ? await this.auth.ticket(player, id, m.server_id) : null };
  }
  async settle(id: string, server: string, placements: Placement[]) {
    const ordered = [...placements].sort((a,b) => a.playerId.localeCompare(b.playerId));
    const resultHash = digest(JSON.stringify(ordered));
    return transaction(this.pool, async db => {
      const { rows } = await db.query(`SELECT m.*,l.visibility,l.playlist,l.mode,l.created_at AS lobby_created FROM matches m
        JOIN lobbies l ON l.id=m.lobby_id WHERE m.id=$1 FOR UPDATE OF m,l`, [id]);
      ensure(rows[0], 404, 'MATCH_NOT_FOUND'); const match = rows[0];
      ensure(match.server_id === server, 403, 'WRONG_MATCH_SERVER');
      if (match.state === 'finished') { ensure(match.result_hash === resultHash, 409, 'RESULT_CONFLICT'); return { settled: true, awarded: false }; }
      ensure(match.state === 'playing', 409, 'MATCH_NOT_PLAYING');
      const roster = (await db.query('SELECT player_id FROM match_players WHERE match_id=$1 ORDER BY player_id', [id])).rows.map(x => x.player_id);
      ensure(roster.length === ordered.length && roster.every((x,i) => x === ordered[i].playerId), 400, 'RESULT_ROSTER_MISMATCH');
      if(match.mode==='teams') {
        const teams=(await db.query('SELECT player_id,team_id FROM match_players WHERE match_id=$1',[id])).rows;
        const ranks=new Map<number,number>();const owners=new Map<number,number>();
        for(const result of ordered) {
          const team=teams.find(t=>t.player_id===result.playerId)!.team_id;
          ensure(!ranks.has(team)||ranks.get(team)===result.place,400,'TEAM_RESULT_MISMATCH');
          ensure(!owners.has(result.place)||owners.get(result.place)===team,400,'DUPLICATE_PLACEMENT');
          ranks.set(team,result.place);owners.set(result.place,team);
        }
      } else ensure(new Set(ordered.map(x => x.place)).size === ordered.length, 400, 'DUPLICATE_PLACEMENT');
      // Individual modes use unique places; team places must agree with the immutable match roster.
      await db.query('SELECT id FROM players WHERE id=ANY($1::uuid[]) ORDER BY id FOR UPDATE', [roster]);
      for (const p of ordered) {
        await db.query('UPDATE match_players SET place=$3,finished=$4 WHERE match_id=$1 AND player_id=$2', [id, p.playerId, p.place, p.finished]);
        if (match.visibility !== 'public') continue;
        await credit(db, p.playerId, 'match:' + id, 20 + (p.finished ? 25 : 0) + (p.place === 1 && p.finished ? 80 : 0),
          50 + (p.finished ? 60 : 0) + (p.place === 1 && p.finished ? 120 : 0));
        await db.query('UPDATE players SET matches=matches+1,wins=wins+$2 WHERE id=$1', [p.playerId, p.place === 1 && p.finished ? 1 : 0]);
        // Complete skins used to be granted only when the wardrobe was opened, so a player
        // who qualified for one and never looked never actually owned it. Award them here,
        // against the totals this match just wrote. The inventory primary key makes the
        // insert idempotent, so a replayed settlement cannot double-grant.
        await db.query(`INSERT INTO inventory(player_id,cosmetic_id)
          SELECT $1,c.id FROM cosmetics c, players p
           WHERE p.id=$1 AND c.unlock_metric IS NOT NULL
             AND CASE c.unlock_metric WHEN 'matches' THEN p.matches WHEN 'wins' THEN p.wins ELSE p.xp END >= c.unlock_target
          ON CONFLICT DO NOTHING`, [p.playerId]);
        await db.query(`INSERT INTO event_progress(player_id,event_id,progress)
          SELECT $1,e.id,CASE e.metric WHEN 'matches' THEN 1 WHEN 'finishes' THEN $2 ELSE $3 END FROM events e
          WHERE e.starts_at<=$4 AND e.ends_at>now() AND e.playlist=$5::jsonb
          ON CONFLICT(player_id,event_id) DO UPDATE SET progress=event_progress.progress+EXCLUDED.progress`,
          [p.playerId, p.finished ? 1 : 0, p.place === 1 && p.finished ? 1 : 0, match.started_at, JSON.stringify(match.playlist)]);
      }
      await db.query("UPDATE matches SET state='finished',finished_at=now(),result_hash=$2 WHERE id=$1", [id, resultHash]);
      await db.query("UPDATE lobbies SET state=CASE WHEN EXISTS(SELECT 1 FROM lobby_members WHERE lobby_id=$1) THEN 'finished' ELSE 'closed' END,revision=revision+1,updated_at=now() WHERE id=$1", [match.lobby_id]);
      return { settled: true, awarded: match.visibility === 'public' };
    });
  }
  async expireAllocations() {
    return transaction(this.pool, async db => {
      const { rows } = await db.query("UPDATE matches SET state='cancelled' WHERE state='allocating' AND created_at<now()-interval '2 minutes' RETURNING lobby_id");
      for (const row of rows) await db.query("UPDATE lobbies SET state='waiting',revision=revision+1,updated_at=now() WHERE id=$1 AND state='allocating'", [row.lobby_id]);
      // A worker can vanish mid-match (crash, host restart, operator action) without
      // ever submitting results. Without this the match stays 'playing' forever and its
      // players sit on a rejoin screen for a server that no longer exists, and the
      // lobby's live-match index blocks them from being placed again.
      const stranded = await db.query("UPDATE matches SET state='cancelled',finished_at=now() WHERE state='playing' AND coalesce(started_at,created_at)<now()-interval '20 minutes' RETURNING lobby_id");
      for (const row of stranded.rows)
        await db.query(`UPDATE lobbies SET state=CASE WHEN EXISTS(SELECT 1 FROM lobby_members WHERE lobby_id=$1) THEN 'finished' ELSE 'closed' END,
          revision=revision+1,updated_at=now() WHERE id=$1 AND state='playing'`, [row.lobby_id]);
      return rows.length + stranded.rows.length;
    });
  }
}

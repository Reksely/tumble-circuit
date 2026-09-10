import { randomInt, randomUUID } from 'node:crypto';
import type pg from 'pg';
import { ensure, transaction, type DB } from './db.js';
import { publicPlaylist, publicWaitMs, playlistCapacity, fitPlaylist, type PublicMode, poolCapacity, drawPools, releasedMap, rotationView } from './playlists.js';

export interface LobbyOptions {
  mode: 'knockout' | 'grand_prix' | 'teams' | 'endless'; maxPlayers: number;
  playlist: number[]; mapPools?: {maps:number[]}[]; botFill: boolean; abilities: boolean; teamCount?: number;
}
const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const roomCode = () => Array.from({ length: 6 }, () => alphabet[randomInt(alphabet.length)]).join('');
// These are roster slots, including bots reserved for the imminent launch.
// A real arrival replaces a reserved bot; this never claims another human joined.
const sameRoute=(a:number[],b:number[])=>a.length===b.length&&a.every((id,i)=>id===b[i]);
export function queuedSlots(room: {visibility:string;bot_fill:boolean;state:string;max_players:number;created_at:string|Date}, humans:number, now=Date.now()) {
  if(room.visibility!=='public'||!room.bot_fill)return humans;
  const progress=room.state==='waiting'?Math.max(0,Math.min(1,(now-new Date(room.created_at).getTime())/publicWaitMs)):1;
  return Math.min(room.max_players,humans+Math.floor(Math.max(0,room.max_players-humans)*progress));
}
export class Lobbies {
  private maintenanceAfter: string | null = null;
  // queueAnyMode lets a fixture exercise every public mode on any date; production
  // leaves it off so Solo Play only admits the day's rotation.
  constructor(readonly pool: pg.Pool, readonly queueAnyMode = false) {}
  async view(db: DB, id: string, player: string) {
    ensure((await db.query('SELECT 1 FROM lobby_members WHERE lobby_id=$1 AND player_id=$2', [id, player])).rowCount, 403, 'NOT_IN_PARTY');
    const { rows } = await db.query('SELECT * FROM lobbies WHERE id=$1', [id]);
    ensure(rows[0], 404, 'PARTY_NOT_FOUND');
    const members = await db.query(`SELECT p.id,p.name,m.ready,m.joined_at,m.team_id,coalesce(jsonb_object_agg(e.slot,e.cosmetic_id)
      FILTER(WHERE e.slot IS NOT NULL),'{}') AS equipment FROM lobby_members m JOIN players p ON p.id=m.player_id
      LEFT JOIN equipment e ON e.player_id=p.id WHERE m.lobby_id=$1 GROUP BY p.id,m.ready,m.joined_at,m.team_id ORDER BY m.joined_at,p.id`, [id]);
    const matches = await db.query('SELECT id,state FROM matches WHERE lobby_id=$1 ORDER BY created_at DESC LIMIT 1', [id]);
    return { ...rows[0], queued_slots:queuedSlots(rows[0],members.rows.length), members: members.rows, match: matches.rows[0] ?? null };
  }
  async available(db: DB, player: string) {
    // Serialize this player's joins even when two requests target different rooms.
    await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE', [player]);
    ensure(!(await db.query('SELECT 1 FROM lobby_members WHERE player_id=$1', [player])).rowCount, 409, 'ALREADY_IN_PARTY');
  }
  validateTeams(o: LobbyOptions) {
    const pools=o.mapPools?.length?o.mapPools:o.playlist.map(id=>({maps:[id]}));
    ensure(pools.length===o.playlist.length&&pools.every((p,i)=>p.maps.length>0&&p.maps.includes(o.playlist[i])&&new Set(p.maps).size===p.maps.length&&p.maps.every(releasedMap)),400,'INVALID_MAP_POOL');
    const allMaps=pools.flatMap(p=>p.maps);
    if(allMaps.includes(8))ensure(o.mode==='teams'&&o.maxPlayers===8&&(o.teamCount??2)===2,400,'BATTLE_SETUP_INVALID');
    if(o.mode==='endless')ensure(pools.length===1&&allMaps.length===1&&allMaps[0]===4,400,'ENDLESS_SETUP_INVALID');
    ensure(o.maxPlayers<=poolCapacity(o.mode,pools),400,'MAP_CAPACITY_EXCEEDED');
    if(o.mode==='teams')ensure(o.maxPlayers>=(o.teamCount??2)&&allMaps.every(i=>[0,1,2,4,5,6,8,11,12].includes(i)),400,'TEAM_SETUP_INVALID');
  }
  teamCapacity(max: number, teams: number, team: number) { return Math.floor(max/teams)+(team<max%teams?1:0); }
  async assignTeams(db: DB,id: string,max: number,teams: number) {
    const members=(await db.query('SELECT player_id FROM lobby_members WHERE lobby_id=$1 ORDER BY joined_at,player_id',[id])).rows;
    let team=0,used=0;
    for(const m of members) {
      while(used>=this.teamCapacity(max,teams,team)){team++;used=0;}
      await db.query('UPDATE lobby_members SET team_id=$2 WHERE player_id=$1',[m.player_id,team]);used++;
    }
  }
  async selectTeam(player: string,id: string,target: string,team: number,revision: number) {
    return transaction(this.pool,async db=>{
      const room=await this.lock(db,id,player);
      ensure(room.mode==='teams'&&room.state==='waiting'&&room.visibility==='private',409,'PARTY_LOCKED');
      ensure(room.revision===revision,409,'PARTY_CHANGED');
      ensure(player===target||player===room.host_id,403,'HOST_REQUIRED');
      ensure(team<room.team_count,400,'TEAM_SETUP_INVALID');
      const member=(await db.query('SELECT team_id FROM lobby_members WHERE lobby_id=$1 AND player_id=$2',[id,target])).rows[0];ensure(member,404,'MEMBER_NOT_FOUND');
      const count=(await db.query('SELECT count(*)::int AS n FROM lobby_members WHERE lobby_id=$1 AND team_id=$2 AND player_id<>$3',[id,team,target])).rows[0].n;
      if(count>=this.teamCapacity(room.max_players,room.team_count,team)) {
        ensure(player===room.host_id,409,'TEAM_FULL');
        const swap=(await db.query('SELECT player_id FROM lobby_members WHERE lobby_id=$1 AND team_id=$2 AND player_id<>$3 ORDER BY joined_at,player_id LIMIT 1',[id,team,target])).rows[0];
        ensure(swap,409,'TEAM_FULL');
        await db.query('UPDATE lobby_members SET team_id=$2 WHERE player_id=$1',[swap.player_id,member.team_id]);
      }
      await db.query('UPDATE lobby_members SET team_id=$2 WHERE player_id=$1',[target,team]);
      await db.query('UPDATE lobby_members SET ready=false WHERE lobby_id=$1',[id]);
      await this.bump(db,id);return this.view(db,id,player);
    });
  }
  async createRow(db: DB, player: string, options: LobbyOptions, visibility: 'public' | 'private') {
    this.validateTeams(options);const id = randomUUID();
    for (let tries = 0; tries < 10; tries++) {
      const result = await db.query(`INSERT INTO lobbies(id,code,host_id,visibility,mode,max_players,playlist,bot_fill,abilities,team_count)
        VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10) ON CONFLICT(code) DO NOTHING RETURNING id`,
        [id, roomCode(), player, visibility, options.mode, options.maxPlayers, JSON.stringify(options.playlist), options.botFill, options.abilities,options.teamCount??2]);
      if (!result.rowCount) continue;
      await db.query('UPDATE lobbies SET map_pools=$2 WHERE id=$1',[id,JSON.stringify(options.mapPools??[])]);
      await db.query('INSERT INTO lobby_members(player_id,lobby_id,ready) VALUES($1,$2,$3)', [player, id, visibility === 'public']);
      return id;
    }
    throw new Error('Could not allocate a unique party code');
  }
  async create(player: string, options: LobbyOptions) {
    return transaction(this.pool, async db => { await this.available(db, player); const id = await this.createRow(db, player, options, 'private'); return this.view(db, id, player); });
  }
  async join(player: string, code: string) {
    return transaction(this.pool, async db => {
      await this.available(db, player);
      const { rows } = await db.query("SELECT * FROM lobbies WHERE code=$1 AND visibility='private' AND state='waiting' FOR UPDATE", [code]);
      ensure(rows[0], 404, 'PARTY_NOT_FOUND'); const room = rows[0];
      return this.joinRoom(db,player,room);
    });
  }
  // Caller holds the player's availability lock and the room row lock in one transaction.
  async joinRoom(db: DB, player: string, room: pg.QueryResultRow) {
    ensure(room.visibility==='private'&&room.state==='waiting',409,'PARTY_LOCKED');
      const count = await db.query('SELECT count(*)::int AS count FROM lobby_members WHERE lobby_id=$1', [room.id]);
      ensure(count.rows[0].count < room.max_players, 409, 'PARTY_FULL');
      await db.query('INSERT INTO lobby_members(player_id,lobby_id,ready) VALUES($1,$2,$3)', [player, room.id, room.visibility === 'public']);
      if(room.mode==='teams') {
        const counts=(await db.query('SELECT team_id,count(*)::int AS n FROM lobby_members WHERE lobby_id=$1 AND player_id<>$2 GROUP BY team_id',[room.id,player])).rows;
        const team=Array.from({length:room.team_count},(_,i)=>i).find(i=>(counts.find(x=>x.team_id===i)?.n??0)<this.teamCapacity(room.max_players,room.team_count,i));
        ensure(team!==undefined,409,'TEAM_FULL');await db.query('UPDATE lobby_members SET team_id=$2 WHERE player_id=$1',[player,team]);
      }
      await this.bump(db, room.id); return this.view(db, room.id, player);
  }
  async balancePublicTeams(db: DB, id: string, teams: number) {
    const members=(await db.query('SELECT player_id FROM lobby_members WHERE lobby_id=$1 ORDER BY joined_at,player_id',[id])).rows;
    for(let i=0;i<members.length;i++)await db.query('UPDATE lobby_members SET team_id=$2 WHERE player_id=$1',[members[i].player_id,i%teams]);
  }
  async queue(player: string, mode: PublicMode | 'event' = 'knockout', eventId?: string) {
    return transaction(this.pool, async db => {
      // Solo Play enters the requested public queue. Only a retry of that same
      // pending queue resumes membership; private parties use their own routes.
      const queueKey=mode==='event'?'event:'+eventId:mode;
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE', [player]);
      const existing=(await db.query(`SELECT l.* FROM lobbies l JOIN lobby_members m ON m.lobby_id=l.id
        WHERE m.player_id=$1 FOR UPDATE OF l`,[player])).rows[0];
      if(existing) {
        if(existing.visibility==='public'&&existing.queue_key===queueKey&&['waiting','allocating'].includes(existing.state)) {
          await db.query('UPDATE lobby_members SET last_seen=now() WHERE player_id=$1',[player]);
          return this.view(db,existing.id,player);
        }
        await this.removeMember(db,player,existing);
      }
      // A pending queue above resumes even after midnight; only a fresh entry is held to
      // today's lineup, and the room it opens plays that lineup's fixed route.
      const rotated=mode==='event'?undefined:(await rotationView(db)).modes.find(m=>m.key===mode);
      ensure(rotated||mode==='event'||this.queueAnyMode,409,'MODE_NOT_IN_ROTATION');
      let eventOptions: LobbyOptions | undefined;
      if(mode==='event') {
        const event=(await db.query('SELECT playlist FROM events WHERE id=$1 AND starts_at<=now() AND ends_at>now()',[eventId])).rows[0];
        ensure(event,409,'EVENT_NOT_AVAILABLE');
        const battle=event.playlist.includes(8);
        eventOptions=fitPlaylist({mode:battle?'teams':'knockout',maxPlayers:battle?8:16,teamCount:2,playlist:event.playlist,botFill:true,abilities:true});
      }
      // A transaction advisory lock avoids splitting concurrent entrants into duplicate empty queues.
      await db.query('SELECT pg_advisory_xact_lock(714100,hashtext($1))',[queueKey]);
      const { rows } = await db.query(`SELECT l.id,l.mode,l.team_count,l.max_players,l.playlist FROM lobbies l WHERE visibility='public' AND state='waiting'
        AND queue_key=$1 AND (SELECT count(*) FROM lobby_members m WHERE m.lobby_id=l.id)<l.max_players ORDER BY l.created_at FOR UPDATE`,[queueKey]);
      // Older waiting rooms may predate the map limits; do not add players to them.
      // A waiting room also outlives the day it opened, and queue_key carries no date, so a room
      // seeded before midnight would otherwise keep collecting today's entrants into yesterday's
      // route. A fresh join therefore only reuses a room already playing today's lineup; a player
      // already queued resumes their own room above, even across midnight.
      const room=rows.find(r=>r.max_players<=playlistCapacity(r.mode,r.playlist)
        &&(!rotated||sameRoute(r.playlist,rotated.playlist)));
      if (!room) {
        const options=eventOptions??rotated??publicPlaylist(mode as PublicMode);
        const id = await this.createRow(db, player, options, 'public');
        await db.query('UPDATE lobbies SET queue_key=$2 WHERE id=$1',[id,queueKey]);
        return this.view(db, id, player);
      }
      await db.query('INSERT INTO lobby_members(player_id,lobby_id,ready) VALUES($1,$2,true)', [player, room.id]);
      if(room.mode==='teams')await this.balancePublicTeams(db,room.id,room.team_count);
      await this.bump(db, room.id); return this.view(db, room.id, player);
    });
  }
  async lock(db: DB, roomId: string, player: string, host = false) {
    const { rows } = await db.query('SELECT * FROM lobbies WHERE id=$1 FOR UPDATE', [roomId]);
    ensure(rows[0], 404, 'PARTY_NOT_FOUND');
    ensure((await db.query('SELECT 1 FROM lobby_members WHERE lobby_id=$1 AND player_id=$2', [roomId, player])).rowCount, 403, 'NOT_IN_PARTY');
    if (host) ensure(rows[0].host_id === player, 403, 'HOST_REQUIRED');
    return rows[0];
  }
  async bump(db: DB, id: string) { await db.query('UPDATE lobbies SET revision=revision+1,updated_at=now() WHERE id=$1', [id]); }
  async edit(player: string, id: string, revision: number, o: LobbyOptions) {
    return transaction(this.pool, async db => {
      this.validateTeams(o);const room = await this.lock(db, id, player, true);
      ensure(room.visibility === 'private' && room.state === 'waiting', 409, 'PARTY_LOCKED');
      ensure(room.revision === revision, 409, 'PARTY_CHANGED');
      const count = (await db.query('SELECT count(*)::int AS count FROM lobby_members WHERE lobby_id=$1', [id])).rows[0].count;
      ensure(o.maxPlayers >= count, 409, 'CAPACITY_BELOW_ROSTER');
      await db.query('UPDATE lobbies SET mode=$2,max_players=$3,playlist=$4,bot_fill=$5,abilities=$6,team_count=$7 WHERE id=$1',
        [id, o.mode, o.maxPlayers, JSON.stringify(o.playlist), o.botFill, o.abilities,o.teamCount??2]);
      await db.query('UPDATE lobbies SET map_pools=$2 WHERE id=$1',[id,JSON.stringify(o.mapPools??[])]);
      if(o.mode==='teams'&&(room.mode!==o.mode||room.team_count!==(o.teamCount??2)||room.max_players!==o.maxPlayers))await this.assignTeams(db,id,o.maxPlayers,o.teamCount??2);
      await db.query('UPDATE lobby_members SET ready=false WHERE lobby_id=$1', [id]);
      await this.bump(db, id); return this.view(db, id, player);
    });
  }
  async ready(player: string, id: string, value: boolean) {
    return transaction(this.pool, async db => {
      const room = await this.lock(db, id, player);
      ensure(room.visibility === 'private', 403, 'PUBLIC_QUEUE_MANAGED');
      ensure(room.state === 'waiting', 409, 'PARTY_LOCKED');
      await db.query('UPDATE lobby_members SET ready=$3,last_seen=now() WHERE lobby_id=$1 AND player_id=$2', [id, player, value]);
      await this.bump(db, id); return this.view(db, id, player);
    });
  }
  async leave(player: string, id: string) {
    return transaction(this.pool, async db => {
      const room = await this.lock(db, id, player);
      ensure(room.visibility==='public'||!['allocating','playing'].includes(room.state), 409, 'MATCH_IN_PROGRESS');
      await this.removeMember(db,player,room); return { left: true };
    });
  }
  // Caller holds the room lock, so host transfer and closing share the same transaction.
  private async removeMember(db: DB, player: string, room: pg.QueryResultRow) {
    await db.query('DELETE FROM lobby_members WHERE player_id=$1 AND lobby_id=$2',[player,room.id]);
    const next=(await db.query('SELECT player_id FROM lobby_members WHERE lobby_id=$1 ORDER BY joined_at,player_id LIMIT 1',[room.id])).rows[0];
    if(!next&&!['allocating','playing'].includes(room.state))await db.query("UPDATE lobbies SET state='closed' WHERE id=$1",[room.id]);
    else if(next&&room.host_id===player)await db.query('UPDATE lobbies SET host_id=$2 WHERE id=$1',[room.id,next.player_id]);
    await this.bump(db,room.id);
  }
  async start(player: string, id: string, automatic = false) {
    return transaction(this.pool, async db => {
      const room = await this.lock(db, id, player, true);
      ensure(room.state === 'waiting', 409, 'PARTY_LOCKED');
      this.validateTeams({mode:room.mode,maxPlayers:room.max_players,playlist:room.playlist,mapPools:room.map_pools,teamCount:room.team_count,botFill:room.bot_fill,abilities:room.abilities});
      const { rows } = await db.query('SELECT player_id,ready,team_id FROM lobby_members WHERE lobby_id=$1', [id]);
      if (room.visibility === 'public') {
        ensure(automatic, 403, 'PUBLIC_QUEUE_MANAGED');
        ensure(rows.length >= (room.bot_fill?1:2) && (rows.length === room.max_players || Date.now()-new Date(room.created_at).getTime() >= publicWaitMs), 409, 'QUEUE_NOT_READY');
        // Departures can unbalance a waiting roster. Freeze balanced human assignments
        // into match_players; the dedicated server fills the remaining slots with bots.
        if(room.mode==='teams')await this.balancePublicTeams(db,id,room.team_count);
      }
      ensure(rows.every(x => x.ready), 409, 'PLAYERS_NOT_READY');
      ensure(rows.length > 1 || room.bot_fill || room.mode==='endless', 409, 'MORE_PLAYERS_REQUIRED');
      if(room.mode==='teams'){ensure(room.playlist.every((i:number)=>[0,1,2,4,5,6,8,11,12].includes(i)),400,'TEAM_SETUP_INVALID');ensure(room.bot_fill||new Set(rows.map(x=>x.team_id)).size>=2,409,'MORE_TEAMS_REQUIRED');}
      // Freeze one authoritative draw for allocation; replay draws again from the saved pools.
      if(room.map_pools?.length) {
        const playlist=drawPools(room.map_pools);
        await db.query('UPDATE lobbies SET playlist=$2 WHERE id=$1',[id,JSON.stringify(playlist)]);
      }
      const match = randomUUID();
      await db.query("INSERT INTO matches(id,lobby_id,state) VALUES($1,$2,'allocating')", [match, id]);
      await db.query('INSERT INTO match_players(match_id,player_id,team_id) SELECT $1,player_id,team_id FROM lobby_members WHERE lobby_id=$2', [match, id]);
      await db.query("UPDATE lobbies SET state='allocating' WHERE id=$1", [id]);
      await this.bump(db, id); return { matchId: match, state: 'allocating' };
    });
  }
  async reopen(player: string, id: string) {
    return transaction(this.pool, async db => {
      const room = await this.lock(db, id, player, true);
      ensure(room.visibility === 'private', 403, 'PUBLIC_QUEUE_MANAGED');
      ensure(room.state === 'finished', 409, 'MATCH_NOT_FINISHED');
      await db.query("UPDATE lobbies SET state='waiting' WHERE id=$1", [id]);
      await db.query('UPDATE lobby_members SET ready=false WHERE lobby_id=$1', [id]);
      await this.bump(db, id); return this.view(db, id, player);
    });
  }
  // Finished rooms keep their roster so everyone can read the results and replay,
  // but a roster that has stopped heartbeating must not pin the row open forever.
  // Only 'waiting' rooms were ever aged out, so settled rooms accumulated members.
  async sweepSettled() {
    await transaction(this.pool, async db => {
      const { rows } = await db.query(
        `SELECT id FROM lobbies WHERE state='finished' AND updated_at<now()-interval '5 minutes'
          ORDER BY updated_at LIMIT 50 FOR UPDATE SKIP LOCKED`);
      for (const room of rows) {
        await db.query("DELETE FROM lobby_members WHERE lobby_id=$1 AND last_seen<now()-interval '45 seconds'", [room.id]);
        const left = await db.query('SELECT 1 FROM lobby_members WHERE lobby_id=$1 LIMIT 1', [room.id]);
        if (!left.rowCount)
          await db.query("UPDATE lobbies SET state='closed',revision=revision+1,updated_at=now() WHERE id=$1", [room.id]);
      }
    });
  }
  async maintain() {
    await this.sweepSettled();
    const candidates = await this.pool.query("SELECT id FROM lobbies WHERE state='waiting' AND ($1::uuid IS NULL OR id>$1::uuid) ORDER BY id LIMIT 200", [this.maintenanceAfter]);
    if (!candidates.rowCount) { this.maintenanceAfter = null; return; }
    this.maintenanceAfter = candidates.rows[candidates.rows.length-1].id;
    for (const candidate of candidates.rows) {
      const automatic = await transaction(this.pool, async db => {
        const { rows } = await db.query("SELECT * FROM lobbies WHERE id=$1 AND state='waiting' FOR UPDATE SKIP LOCKED", [candidate.id]);
        if (!rows[0]) return null; const room = rows[0];
        const removed = await db.query("DELETE FROM lobby_members WHERE lobby_id=$1 AND last_seen<now()-interval '45 seconds' RETURNING player_id", [room.id]);
        const members = await db.query('SELECT player_id,ready,team_id FROM lobby_members WHERE lobby_id=$1 ORDER BY joined_at,player_id', [room.id]);
        if (!members.rowCount) {
          await db.query("UPDATE lobbies SET state='closed',revision=revision+1,updated_at=now() WHERE id=$1", [room.id]); return null;
        }
        if(room.visibility==='public') {
          const limit=playlistCapacity(room.mode,room.playlist);
          // Update old queues only when every real member still fits. Never evict a
          // signed-in player or let one oversized room block maintenance of others.
          if(room.max_players>limit&&members.rows.length<=limit) {
            await db.query('UPDATE lobbies SET max_players=$2,revision=revision+1,updated_at=now() WHERE id=$1',[room.id,limit]);
            room.max_players=limit;
          }
        }
        let host = room.host_id;
        if (!members.rows.some(x => x.player_id === host)) {
          host = members.rows[0].player_id; await db.query('UPDATE lobbies SET host_id=$2 WHERE id=$1', [room.id, host]);
        }
        if (removed.rowCount) await this.bump(db, room.id);
        if (room.visibility === 'public' && members.rows.every(x => x.ready) &&
          (members.rowCount === room.max_players || (members.rowCount >= (room.bot_fill?1:2) && Date.now()-new Date(room.created_at).getTime() >= publicWaitMs)))
          return { id: room.id, host };
        return null;
      });
      if (automatic) {
        try { await this.start(automatic.host, automatic.id, true); }
        catch (error) {
          // Membership can change between the maintenance and start transactions.
          if (!(error instanceof Error && ['PARTY_LOCKED','HOST_REQUIRED','NOT_IN_PARTY','PLAYERS_NOT_READY','MORE_PLAYERS_REQUIRED','QUEUE_NOT_READY','MAP_CAPACITY_EXCEEDED'].includes(error.message))) throw error;
        }
      }
    }
  }
}

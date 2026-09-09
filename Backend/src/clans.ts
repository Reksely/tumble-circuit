import { randomUUID } from 'node:crypto';
import type pg from 'pg';
import type { FastifyInstance, FastifyRequest } from 'fastify';
import { z } from 'zod';
import { ensure, transaction, type DB } from './db.js';

export class Clans {
  constructor(readonly pool:pg.Pool) {}
  async view(db:DB,player:string) {
    const clan=(await db.query(`SELECT c.id,c.code,c.name,c.emblem,c.leader_id FROM clans c
      JOIN clan_members m ON m.clan_id=c.id WHERE m.player_id=$1`,[player])).rows[0];
    if(!clan)return {clan:null};
    const members=(await db.query(`SELECT p.id,p.name,p.xp,p.wins,
      coalesce(sp.last_seen>now()-interval '60 seconds',false) AS online,
      coalesce((SELECT jsonb_object_agg(e.slot,e.cosmetic_id) FROM equipment e WHERE e.player_id=p.id),'{}') AS equipment
      FROM clan_members m JOIN players p ON p.id=m.player_id LEFT JOIN social_profiles sp ON sp.player_id=p.id
      WHERE m.clan_id=$1 ORDER BY (p.id=$2) DESC,m.joined_at,p.id`,[clan.id,clan.leader_id])).rows;
    const party=(await db.query(`SELECT l.id,l.code,l.max_players,count(lm.player_id)::int AS players FROM clans c
      JOIN lobbies l ON l.id=c.lobby_id JOIN clan_members host ON host.player_id=l.host_id AND host.clan_id=c.id
      LEFT JOIN lobby_members lm ON lm.lobby_id=l.id
      WHERE c.id=$1 AND l.visibility='private' AND l.state='waiting' GROUP BY l.id`,[clan.id])).rows[0]??null;
    return {clan:{...clan,limit:30,members,party}};
  }
  current(player:string){return this.view(this.pool,player);}
  async discover(query:string) {
    return {clans:(await this.pool.query(`SELECT c.id,c.code,c.name,c.emblem,count(m.player_id)::int AS members
      FROM clans c JOIN clan_members m ON m.clan_id=c.id
      WHERE $1='' OR c.code=upper($1) OR strpos(lower(c.name),lower($1))>0
      GROUP BY c.id HAVING count(m.player_id)<30 ORDER BY (c.code=upper($1)) DESC,count(m.player_id) DESC,c.created_at LIMIT 12`,[query])).rows};
  }
  async create(player:string,name:string,emblem:number) {
    return transaction(this.pool,async db=>{
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
      ensure(!(await db.query('SELECT 1 FROM clan_members WHERE player_id=$1',[player])).rowCount,409,'ALREADY_IN_CLAN');
      const id=randomUUID(),code=randomUUID().replaceAll('-','').slice(0,8).toUpperCase();
      await db.query('INSERT INTO clans(id,code,name,emblem,leader_id) VALUES($1,$2,$3,$4,$5)',[id,code,name,emblem,player]);
      await db.query('INSERT INTO clan_members(player_id,clan_id) VALUES($1,$2)',[player,id]);
      return this.view(db,player);
    });
  }
  async join(player:string,code:string) {
    return transaction(this.pool,async db=>{
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
      ensure(!(await db.query('SELECT 1 FROM clan_members WHERE player_id=$1',[player])).rowCount,409,'ALREADY_IN_CLAN');
      const clan=(await db.query('SELECT * FROM clans WHERE code=$1 FOR UPDATE',[code])).rows[0];ensure(clan,404,'CLAN_NOT_FOUND');
      ensure(!(await db.query('SELECT 1 FROM player_blocks WHERE (blocker_id=$1 AND blocked_id=$2) OR (blocker_id=$2 AND blocked_id=$1)',[player,clan.leader_id])).rowCount,403,'CLAN_UNAVAILABLE');
      ensure((await db.query('SELECT count(*)::int AS n FROM clan_members WHERE clan_id=$1',[clan.id])).rows[0].n<30,409,'CLAN_FULL');
      await db.query('INSERT INTO clan_members(player_id,clan_id) VALUES($1,$2)',[player,clan.id]);return this.view(db,player);
    });
  }
  async locked(db:DB,player:string,leader=false) {
    const clan=(await db.query(`SELECT c.* FROM clans c JOIN clan_members m ON m.clan_id=c.id WHERE m.player_id=$1 FOR UPDATE OF c`,[player])).rows[0];
    ensure(clan,404,'NOT_IN_CLAN');if(leader)ensure(clan.leader_id===player,403,'CLAN_LEADER_REQUIRED');return clan;
  }
  async leave(player:string) {
    return transaction(this.pool,async db=>{
      const clan=await this.locked(db,player);
      await db.query('DELETE FROM clan_members WHERE player_id=$1 AND clan_id=$2',[player,clan.id]);
      const next=(await db.query('SELECT player_id FROM clan_members WHERE clan_id=$1 ORDER BY joined_at,player_id LIMIT 1',[clan.id])).rows[0];
      if(!next)await db.query('DELETE FROM clans WHERE id=$1',[clan.id]);
      else if(clan.leader_id===player)await db.query('UPDATE clans SET leader_id=$2 WHERE id=$1',[clan.id,next.player_id]);
      return {left:true};
    });
  }
  async member(player:string,target:string,transfer:boolean) {
    return transaction(this.pool,async db=>{
      const clan=await this.locked(db,player,true);ensure(target!==player,400,'CLAN_SELF_ACTION');
      ensure((await db.query('SELECT 1 FROM clan_members WHERE player_id=$1 AND clan_id=$2',[target,clan.id])).rowCount,404,'CLAN_MEMBER_NOT_FOUND');
      if(transfer)await db.query('UPDATE clans SET leader_id=$2 WHERE id=$1',[clan.id,target]);
      else await db.query('DELETE FROM clan_members WHERE player_id=$1 AND clan_id=$2',[target,clan.id]);
      return this.view(db,player);
    });
  }
  async shareParty(player:string,lobby:string) {
    return transaction(this.pool,async db=>{
      const clan=await this.locked(db,player);
      ensure((await db.query(`SELECT 1 FROM lobbies l JOIN lobby_members m ON m.lobby_id=l.id AND m.player_id=$1
        WHERE l.id=$2 AND l.host_id=$1 AND l.visibility='private' AND l.state='waiting'`,[player,lobby])).rowCount,409,'CLAN_PARTY_NOT_READY');
      await db.query('UPDATE clans SET lobby_id=$2 WHERE id=$1',[clan.id,lobby]);return this.view(db,player);
    });
  }
}
export function registerClans(app:FastifyInstance,clans:Clans,actor:(r:FastifyRequest)=>Promise<string>) {
  const code=z.string().trim().toUpperCase().regex(/^[A-Z0-9]{8}$/);
  const target=(r:FastifyRequest)=>z.object({id:z.string().uuid()}).parse(r.params).id;
  app.get('/v1/clan',async r=>clans.current(await actor(r)));
  app.get('/v1/clans',async r=>{await actor(r);return clans.discover(z.object({q:z.string().trim().max(24).default('')}).strict().parse(r.query).q);});
  app.post('/v1/clans',{config:{rateLimit:{max:10,timeWindow:'1 minute'}}},async r=>{
    const player=await actor(r),b=z.object({name:z.string().trim().min(3).max(24).regex(/^[\p{L}\p{N} _-]+$/u),emblem:z.number().int().min(0).max(5)}).strict().parse(r.body);
    return clans.create(player,b.name,b.emblem);
  });
  app.post('/v1/clans/join',async r=>clans.join(await actor(r),z.object({code}).strict().parse(r.body).code));
  app.delete('/v1/clan/membership',async r=>clans.leave(await actor(r)));
  app.delete('/v1/clan/members/:id',async r=>clans.member(await actor(r),target(r),false));
  app.post('/v1/clan/leader/:id',async r=>clans.member(await actor(r),target(r),true));
  app.post('/v1/clan/party',async r=>clans.shareParty(await actor(r),z.object({lobbyId:z.string().uuid()}).strict().parse(r.body).lobbyId));
}

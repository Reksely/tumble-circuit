import { randomUUID } from 'node:crypto';
import type pg from 'pg';
import { ensure, transaction, type DB } from './db.js';
import { Lobbies } from './lobbies.js';

// Public social identities deliberately exclude currencies, sessions, inventory and room codes.
const identityColumns = `p.id,p.name,p.xp,p.wins,
  coalesce((SELECT jsonb_object_agg(e.slot,e.cosmetic_id) FROM equipment e WHERE e.player_id=p.id),'{}') AS equipment`;
const unblocked = `NOT EXISTS(SELECT 1 FROM player_blocks b WHERE
  (b.blocker_id=$1 AND b.blocked_id=p.id) OR (b.blocked_id=$1 AND b.blocker_id=p.id))`;
export class Social {
  constructor(readonly pool: pg.Pool, readonly lobbies: Lobbies) {}
  async profile(player: string) {
    return transaction(this.pool,async db=>{
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
      const existing=(await db.query('SELECT friend_code FROM social_profiles WHERE player_id=$1',[player])).rows[0];
      if(existing)return existing.friend_code as string;
      for(let i=0;i<10;i++) {
        const code=randomUUID().replaceAll('-','').slice(0,12).toUpperCase();
        if((await db.query('INSERT INTO social_profiles(player_id,friend_code) VALUES($1,$2) ON CONFLICT DO NOTHING',[player,code])).rowCount)return code;
      }
      throw new Error('Could not allocate a friend code');
    });
  }
  async presence(player: string) {
    await this.profile(player);
    await this.pool.query('UPDATE social_profiles SET last_seen=now() WHERE player_id=$1',[player]);
    return { alive:true };
  }
  async pair(db: DB,player: string,target: string) {
    ensure(player!==target,400,'CANNOT_ADD_SELF');
    const ids=[player,target].sort();
    ensure((await db.query('SELECT id FROM players WHERE id=ANY($1::uuid[]) ORDER BY id FOR UPDATE',[ids])).rowCount===2,404,'PLAYER_NOT_FOUND');
    return ids;
  }
  async allowed(db: DB,player: string,target: string) {
    ensure(!(await db.query(`SELECT 1 FROM player_blocks WHERE (blocker_id=$1 AND blocked_id=$2)
      OR (blocker_id=$2 AND blocked_id=$1)`,[player,target])).rowCount,404,'PLAYER_NOT_FOUND');
  }
  async friends(db: DB,player: string,target: string) {
    await this.allowed(db,player,target);
    ensure((await db.query('SELECT 1 FROM friendships WHERE low_id=LEAST($1::uuid,$2::uuid) AND high_id=GREATEST($1::uuid,$2::uuid) AND accepted',[player,target])).rowCount,409,'FRIEND_REQUIRED');
  }
  async snapshot(player: string) {
    const code=await this.profile(player);
    await this.pool.query('DELETE FROM party_invites WHERE (recipient_id=$1 OR sender_id=$1) AND expires_at<=now()',[player]);
    const [relations,invites,blocks]=await Promise.all([
      this.pool.query(`SELECT ${identityColumns},CASE WHEN f.accepted THEN 'friend' WHEN f.requested_by=$1 THEN 'outgoing' ELSE 'incoming' END AS relationship,
        CASE WHEN NOT f.accepted OR sp.last_seen IS NULL OR sp.last_seen<now()-interval '60 seconds' THEN 'offline'
        WHEN l.state IN ('allocating','playing') THEN 'in_match' WHEN l.state='waiting' THEN 'in_party' ELSE 'online' END AS presence
        FROM friendships f JOIN players p ON p.id=CASE WHEN f.low_id=$1 THEN f.high_id ELSE f.low_id END
        LEFT JOIN social_profiles sp ON sp.player_id=p.id LEFT JOIN lobby_members m ON m.player_id=p.id LEFT JOIN lobbies l ON l.id=m.lobby_id
        WHERE (f.low_id=$1 OR f.high_id=$1) AND ${unblocked} ORDER BY f.accepted DESC,p.name,p.id`,[player]),
      this.pool.query(`SELECT i.id,i.lobby_id,i.expires_at,p.id AS sender_id,p.name AS sender_name,l.mode,
        (SELECT count(*)::int FROM lobby_members WHERE lobby_id=l.id) AS players,l.max_players
        FROM party_invites i JOIN players p ON p.id=i.sender_id JOIN lobbies l ON l.id=i.lobby_id
        JOIN lobby_members m ON m.player_id=i.sender_id AND m.lobby_id=l.id
        JOIN friendships f ON f.low_id=LEAST(i.sender_id,i.recipient_id) AND f.high_id=GREATEST(i.sender_id,i.recipient_id) AND f.accepted
        WHERE i.recipient_id=$1 AND i.expires_at>now() AND l.visibility='private' AND l.state='waiting' AND ${unblocked}
        ORDER BY i.created_at DESC LIMIT 100`,[player]),
      this.pool.query(`SELECT p.id,p.name FROM player_blocks b JOIN players p ON p.id=b.blocked_id WHERE b.blocker_id=$1 ORDER BY p.name,p.id`,[player])
    ]);
    return { friend_code:code,limit:500,friends:relations.rows.filter(r=>r.relationship==='friend'),
      incoming:relations.rows.filter(r=>r.relationship==='incoming'),outgoing:relations.rows.filter(r=>r.relationship==='outgoing'),invites:invites.rows,blocked:blocks.rows };
  }
  async search(player: string,query: string) {
    return { players:(await this.pool.query(`SELECT ${identityColumns},
      CASE WHEN f.accepted THEN 'friend' WHEN f.requested_by=$1 THEN 'outgoing' WHEN f.requested_by IS NOT NULL THEN 'incoming' ELSE 'none' END AS relationship
      FROM players p LEFT JOIN social_profiles sp ON sp.player_id=p.id
      LEFT JOIN friendships f ON f.low_id=LEAST(p.id,$1::uuid) AND f.high_id=GREATEST(p.id,$1::uuid)
      WHERE p.id<>$1 AND ${unblocked} AND (sp.friend_code=upper($2) OR strpos(lower(p.name),lower($2))>0)
      ORDER BY (sp.friend_code=upper($2)) DESC NULLS LAST,p.name,p.id LIMIT 20`,[player,query])).rows };
  }
  async request(player: string,target: string) {
    return transaction(this.pool,async db=>{
      const ids=await this.pair(db,player,target);await this.allowed(db,player,target);
      const current=(await db.query('SELECT accepted FROM friendships WHERE low_id=$1 AND high_id=$2',ids)).rows[0];
      if(current)return { changed:false };
      for(const id of ids) {
        const n=(await db.query('SELECT count(*) FILTER(WHERE accepted)::int AS friends,count(*) FILTER(WHERE NOT accepted)::int AS pending FROM friendships WHERE low_id=$1 OR high_id=$1',[id])).rows[0];
        ensure(n.friends<500,409,'FRIEND_LIMIT');ensure(n.pending<100,409,'REQUEST_LIMIT');
      }
      await db.query('INSERT INTO friendships(low_id,high_id,requested_by) VALUES($1,$2,$3)',[...ids,player]);
      return { changed:true };
    });
  }
  async accept(player: string,target: string) {
    return transaction(this.pool,async db=>{
      const ids=await this.pair(db,player,target);await this.allowed(db,player,target);
      const f=(await db.query('SELECT * FROM friendships WHERE low_id=$1 AND high_id=$2',ids)).rows[0];
      ensure(f,404,'REQUEST_NOT_FOUND');if(f.accepted)return { changed:false };
      ensure(f.requested_by===target,403,'REQUEST_RECIPIENT_REQUIRED');
      for(const id of ids)ensure((await db.query('SELECT count(*)::int AS n FROM friendships WHERE (low_id=$1 OR high_id=$1) AND accepted',[id])).rows[0].n<500,409,'FRIEND_LIMIT');
      await db.query('UPDATE friendships SET accepted=true WHERE low_id=$1 AND high_id=$2',ids);return { changed:true };
    });
  }
  async remove(player: string,target: string) {
    return transaction(this.pool,async db=>{
      const ids=await this.pair(db,player,target);
      await db.query('DELETE FROM friendships WHERE low_id=$1 AND high_id=$2',ids);
      await this.clearInvites(db,player,target);return { removed:true };
    });
  }
  async clearInvites(db: DB,player: string,target: string) {
    await db.query('DELETE FROM party_invites WHERE (sender_id=$1 AND recipient_id=$2) OR (sender_id=$2 AND recipient_id=$1)',[player,target]);
  }
  async block(player: string,target: string) {
    return transaction(this.pool,async db=>{
      const ids=await this.pair(db,player,target);
      const existing=(await db.query('SELECT 1 FROM player_blocks WHERE blocker_id=$1 AND blocked_id=$2',[player,target])).rowCount;
      if(!existing) {
        ensure((await db.query('SELECT count(*)::int AS n FROM player_blocks WHERE blocker_id=$1',[player])).rows[0].n<500,409,'BLOCK_LIMIT');
        await db.query('INSERT INTO player_blocks VALUES($1,$2)',[player,target]);
      }
      await db.query('DELETE FROM friendships WHERE low_id=$1 AND high_id=$2',ids);
      await this.clearInvites(db,player,target);return { blocked:true };
    });
  }
  async unblock(player: string,target: string) {
    return transaction(this.pool,async db=>{await this.pair(db,player,target);await db.query('DELETE FROM player_blocks WHERE blocker_id=$1 AND blocked_id=$2',[player,target]);return { unblocked:true };});
  }
  async invite(player: string,target: string,roomId: string) {
    return transaction(this.pool,async db=>{
      await this.pair(db,player,target);await this.friends(db,player,target);
      const room=await this.lobbies.lock(db,roomId,player);
      ensure(room.visibility==='private'&&room.state==='waiting',409,'PARTY_LOCKED');
      ensure(!(await db.query('SELECT 1 FROM lobby_members WHERE player_id=$1 AND lobby_id=$2',[target,roomId])).rowCount,409,'ALREADY_IN_PARTY');
      ensure((await db.query('SELECT count(*)::int AS n FROM lobby_members WHERE lobby_id=$1',[roomId])).rows[0].n<room.max_players,409,'PARTY_FULL');
      await db.query('DELETE FROM party_invites WHERE (sender_id=$1 OR recipient_id=$2) AND expires_at<=now()',[player,target]);
      const existing=(await db.query('SELECT id FROM party_invites WHERE sender_id=$1 AND recipient_id=$2 AND lobby_id=$3',[player,target,roomId])).rows[0];
      if(existing)return { sent:true };
      ensure((await db.query('SELECT count(*)::int AS n FROM party_invites WHERE sender_id=$1 OR recipient_id=$2',[player,target])).rows[0].n<100,409,'INVITE_LIMIT');
      await db.query('INSERT INTO party_invites(id,sender_id,recipient_id,lobby_id) VALUES($1,$2,$3,$4)',[randomUUID(),player,target,roomId]);return { sent:true };
    });
  }
  async acceptInvite(player: string,id: string) {
    return transaction(this.pool,async db=>{
      const first=(await db.query('SELECT sender_id FROM party_invites WHERE id=$1 AND recipient_id=$2',[id,player])).rows[0];
      ensure(first,404,'INVITE_NOT_FOUND');
      await this.pair(db,player,first.sender_id);await this.friends(db,player,first.sender_id);
      const invite=(await db.query('SELECT * FROM party_invites WHERE id=$1 AND recipient_id=$2 AND expires_at>now() FOR UPDATE',[id,player])).rows[0];
      ensure(invite,404,'INVITE_NOT_FOUND');await this.lobbies.available(db,player);
      const room=await this.lobbies.lock(db,invite.lobby_id,invite.sender_id);
      const result=await this.lobbies.joinRoom(db,player,room);
      await db.query('DELETE FROM party_invites WHERE recipient_id=$1',[player]);return result;
    });
  }
  async declineInvite(player: string,id: string) {
    await this.pool.query('DELETE FROM party_invites WHERE id=$1 AND recipient_id=$2',[id,player]);return { declined:true };
  }
}

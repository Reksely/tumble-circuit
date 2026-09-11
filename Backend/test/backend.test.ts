import { after, before, beforeEach, test } from 'node:test';
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';
import { jwtVerify } from 'jose';
import { Pool } from '../src/db.js';
import { migrate } from '../src/migrate.js';
import { readFileSync } from 'node:fs';
import { dailyRotation, mapPlayerLimits, playlistCapacity, publicModes, publicPlaylist, rotationSize } from '../src/playlists.js';
import { createApp } from '../src/app.js';
import { dailyEventCount, dailyEvents, showcaseSkins } from '../src/events.js';

const connectionString = process.env.TEST_DATABASE_URL;
assert.ok(connectionString, 'Set TEST_DATABASE_URL to a disposable PostgreSQL database.');
assert.equal(new URL(connectionString).pathname, '/circuit_backend_test', 'Tests only reset the explicit circuit_backend_test database.');
const pool = new Pool({ connectionString, max: 12 });
const key = () => randomBytes(32).toString('base64url');
const signingKey = key(), ticketKey = key(), serverKey = key(), secondServerKey = key(), adminKey = key();
let service: Awaited<ReturnType<typeof createApp>>;
const options = { mode: 'knockout', maxPlayers: 8, playlist: [0,1,3], botFill: true, abilities: true };
const request = async (method: string, url: string, token?: string, payload?: unknown) => {
  const response = await service.app.inject({ method: method as 'GET', url,
    headers: token ? { authorization: 'Bearer ' + token } : {}, payload });
  return { status: response.statusCode, body: response.json() };
};
const guest = (name = 'Courier') => service.auth.guest(name);
before(async () => {
  await migrate(pool);
  // The suite queues every public mode on whatever date it runs; the rotation gate has its own test.
  service = await createApp({ pool, signingKey, ticketKey, servers: { alpha: serverKey, beta: secondServerKey }, adminKey, queueAnyMode: true });
});
beforeEach(async () => {
  await pool.query('TRUNCATE players,supabase_identities,provider_identities,lobbies,matches,events CASCADE');
  await service.lobbies.maintain(); // Empty fixture also wraps the maintenance cursor.
});
after(async () => { if (service) await service.app.close(); await pool.end(); });

test('race load diagnostics require membership and bounded structured input', async () => {
  const a=await guest('Reporter'), b=await guest('Outsider');
  const room=(await request('POST','/v1/parties',a.accessToken,options)).body;
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const match=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.matchId;
  const url=`/v1/matches/${match}/load-failure`;
  const report={stage:'apply',errorType:'NullReferenceException',stack:'TumbleCircuit.MatchDirector.ApplyRace',version:'0.1.0',platform:'IPhonePlayer iOS 27.0'};
  assert.equal((await request('POST',url,undefined,report)).status,401);
  assert.equal((await request('POST',url,b.accessToken,report)).status,403);
  assert.equal((await request('POST',url,a.accessToken,{...report,stack:'x'.repeat(4097)})).status,400);
  assert.equal((await request('POST',url,a.accessToken,report)).body.received,true);
});

test('auth requires credentials, rotates refresh tokens, and logout revokes access', async () => {
  assert.equal((await request('GET','/v1/me')).status,401);
  assert.equal((await request('POST','/v1/auth/guest',undefined,{ name: '<script>' })).status,400);
  const created = await request('POST','/v1/auth/guest',undefined,{ name: 'Parcel Pilot' });
  assert.equal(created.status,200); const a = created.body;
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.name,'Parcel Pilot');
  const rotated = await request('POST','/v1/auth/refresh',undefined,{ refreshToken: a.refreshToken });
  assert.equal(rotated.status,200);
  assert.equal((await request('POST','/v1/auth/refresh',undefined,{ refreshToken: a.refreshToken })).status,401);
  await request('POST','/v1/auth/logout',rotated.body.accessToken);
  assert.equal((await request('GET','/v1/me',a.accessToken)).status,401);
  assert.equal((await request('GET','/v1/me','invalid')).status,401);
});

test('concurrent party joins enforce capacity and do not leak private rosters', async () => {
  const [a,b,c] = await Promise.all([guest('Host'),guest('Joiner'),guest('Outsider')]);
  const room = (await request('POST','/v1/parties',a.accessToken,{ ...options,maxPlayers:2 })).body;
  const joins = await Promise.all([b,c].map(p => request('POST','/v1/parties/join',p.accessToken,{code:room.code})));
  assert.deepEqual(joins.map(x=>x.status).sort(),[200,409]);
  const snapshot = (await request('GET','/v1/parties/'+room.id,a.accessToken)).body;
  assert.equal(snapshot.members.length,2);
  const loser = joins[0].status===409 ? b : c;
  assert.equal((await request('GET','/v1/parties/'+room.id,loser.accessToken)).status,403);
  assert.equal((await request('POST','/v1/parties/join',a.accessToken,{code:room.code})).body.error,'ALREADY_IN_PARTY');
});

test('party edits require host and revision, clear readiness, and host transfers on departure', async () => {
  const [a,b] = await Promise.all([guest('Host'),guest('Second')]);
  let room = (await request('POST','/v1/parties',a.accessToken,options)).body;
  room = (await request('POST','/v1/parties/join',b.accessToken,{code:room.code})).body;
  assert.equal((await request('PATCH','/v1/parties/'+room.id,b.accessToken,{...options,revision:room.revision})).status,403);
  assert.equal((await request('PATCH','/v1/parties/'+room.id,a.accessToken,{...options,revision:1})).status,409);
  room = (await request('POST',`/v1/parties/${room.id}/ready`,b.accessToken,{ready:true})).body;
  room = (await request('PATCH','/v1/parties/'+room.id,a.accessToken,{...options,playlist:[5,4],revision:room.revision})).body;
  assert.ok(room.members.every((p: { ready: boolean })=>!p.ready));
  assert.equal((await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.error,'PLAYERS_NOT_READY');
  assert.equal((await request('DELETE',`/v1/parties/${room.id}/membership`,a.accessToken)).status,200);
  assert.equal((await request('GET','/v1/parties/'+room.id,b.accessToken)).body.host_id,b.playerId);
});

test('complete skins require verified play and concurrent claims never spend bolts', async () => {
  const a=await guest();
  const catalog=(await request('GET','/v1/catalog',a.accessToken)).body.cosmetics;
  assert.equal(catalog.find((c:{id:string})=>c.id==='skin_picnic').unlock_target,3);
  await pool.query('UPDATE players SET bolts=99999 WHERE id=$1',[a.playerId]);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_picnic'})).body.error,'SKIN_LOCKED');
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_picnic',matches:3})).status,400);
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'skin_picnic'})).status,403);
  await pool.query('UPDATE players SET bolts=0,matches=3 WHERE id=$1',[a.playerId]);
  const claims=await Promise.all([1,2].map(()=>request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_picnic'})));
  assert.ok(claims.every(r=>r.status===200&&!r.body.purchased));
  assert.equal(claims.filter(r=>r.body.unlocked).length,1);
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'skin_picnic'})).status,200);
  let profile=(await request('GET','/v1/me',a.accessToken)).body;
  assert.equal(profile.bolts,0);assert.equal(profile.equipment.find((e:{slot:string})=>e.slot==='body').cosmetic_id,'skin_picnic');
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM wallet_ledger WHERE player_id=$1',[a.playerId])).rows[0].n,0);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_bubble'})).body.error,'SKIN_LOCKED');
  await pool.query('UPDATE players SET xp=450 WHERE id=$1',[a.playerId]);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_bubble'})).status,200);
  profile=(await request('GET','/v1/me',a.accessToken)).body;
  assert.equal(profile.xp,450);assert.ok(profile.inventory.includes('skin_bubble'));
});

test('whole-look reward shop spends earned bolts once and preserves ownership', async () => {
  const a=await guest();
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_mintpost'})).status,409);
  await pool.query('UPDATE players SET bolts=600 WHERE id=$1',[a.playerId]);
  const claims=await Promise.all([1,2].map(()=>request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'skin_mintpost'})));
  assert.ok(claims.every(r=>r.status===200));assert.equal(claims.filter(r=>r.body.purchased).length,1);
  const profile=(await request('GET','/v1/me',a.accessToken)).body;
  assert.equal(profile.bolts,0);assert.ok(profile.inventory.includes('skin_mintpost'));
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'skin_mintpost'})).status,200);
});

test('cosmetic purchases charge once, reject client prices and require ownership to equip', async () => {
  const a = await guest();
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'paint_lilac'})).status,403);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'paint_lilac',price:0})).status,400);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'paint_lilac'})).status,409);
  await pool.query('UPDATE players SET bolts=150 WHERE id=$1',[a.playerId]);
  const bought = await Promise.all([1,2].map(()=>request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'paint_lilac'})));
  assert.ok(bought.every(x=>x.status===200)); assert.equal(bought.filter(x=>x.body.purchased).length,1);
  const profile = (await request('GET','/v1/me',a.accessToken)).body;
  assert.equal(profile.bolts,0); assert.ok(profile.inventory.includes('paint_lilac'));
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'paint_lilac'})).status,200);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM wallet_ledger WHERE player_id=$1',[a.playerId])).rows[0].n,1);
});

async function event(id='delivery_day') {
  const response = await request('PUT','/internal/events',adminKey,{id,title:'Delivery Day',description:'Complete a featured route.',
    startsAt:new Date(Date.now()-60000).toISOString(),endsAt:new Date(Date.now()+3600000).toISOString(),
    metric:'finishes',target:1,rewardBolts:100,rewardCosmetic:null,playlist:[0,1,3]});
  assert.equal(response.status,200); return id;
}
async function publicMatch(eventId?: string) {
  const [a,b] = await Promise.all([guest('First'),guest('Second')]);
  const r = await Promise.all([a,b].map(p=>request('POST','/v1/queue',p.accessToken,eventId?{mode:'event',eventId}:undefined)));
  assert.equal(r[0].body.id,r[1].body.id);
  const room = (await request('GET','/v1/parties/'+r[0].body.id,a.accessToken)).body;
  const host = room.host_id===a.playerId ? a:b;
  assert.equal((await request('POST',`/v1/parties/${room.id}/start`,host.accessToken)).status,403);
  await pool.query("UPDATE lobbies SET created_at=now()-interval '40 seconds' WHERE id=$1",[room.id]);
  await service.lobbies.maintain();
  const started=(await request('GET','/v1/parties/'+room.id,host.accessToken)).body;
  assert.equal(started.state,'allocating'); return {a,b,room,match:started.match.id};
}

test('trusted result settlement and event claims are atomic, authenticated and idempotent', async () => {
  const e = await event(); const {a,b,room,match} = await publicMatch(e);
  const placements = [{playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:true}];
  assert.equal((await request('POST',`/internal/matches/${match}/results`,a.accessToken,{placements})).status,401);
  assert.equal((await request('GET',`/v1/matches/${match}`,a.accessToken)).body.ticket,null);
  assert.equal((await request('POST',`/internal/matches/${match}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'})).status,200);
  const ticket = (await request('GET',`/v1/matches/${match}`,a.accessToken)).body.ticket;
  const decoded = await jwtVerify(ticket,new TextEncoder().encode(ticketKey),{issuer:'tumble-circuit',audience:'game-server:alpha'});
  assert.equal(decoded.payload.sub,a.playerId); assert.equal(decoded.payload.matchId,match);
  await assert.rejects(jwtVerify(ticket,new TextEncoder().encode(ticketKey),{audience:'game-server:beta'}));
  assert.equal((await request('POST',`/internal/matches/${match}/results`,secondServerKey,{placements})).status,403);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:placements.slice(0,1)})).status,400);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:placements.map(p=>({...p,place:1}))})).status,400);
  const settled = await Promise.all([1,2].map(()=>request('POST',`/internal/matches/${match}/results`,serverKey,{placements})));
  assert.ok(settled.every(x=>x.status===200)); assert.equal(settled.filter(x=>x.body.awarded).length,1);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,125);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.matches,1);
  assert.equal((await request('GET','/v1/me',b.accessToken)).body.bolts,45);
  assert.equal((await request('GET','/v1/events',a.accessToken)).body.events.find((x:any)=>x.id===e).progress,1);
  const claims = await Promise.all([1,2].map(()=>request('POST','/v1/events/claim',a.accessToken,{eventId:e})));
  assert.ok(claims.every(x=>x.status===200)); assert.equal(claims.filter(x=>x.body.awarded).length,1);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,225);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:placements.map(p=>({...p,finished:false}))})).status,409);
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'finished');
});

test('a match whose worker vanishes without results releases its players instead of stranding them', async () => {
  const a=await guest();
  let room=(await request('POST','/v1/parties',a.accessToken,options)).body;
  room=(await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true})).body;
  const match=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.matchId;
  assert.equal((await request('POST',`/internal/matches/${match}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'})).status,200);
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'playing');
  // A live match must survive maintenance; only an abandoned one is reaped.
  await service.matches.expireAllocations();
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'playing');
  await pool.query("UPDATE matches SET started_at=now()-interval '25 minutes' WHERE id=$1",[match]);
  await service.matches.expireAllocations();
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'finished');
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:[{playerId:a.playerId,place:1,finished:true}]})).status,409);
});

test('private matches never mint progression and allocation expiration releases the lobby', async () => {
  await event(); const a=await guest();
  let room=(await request('POST','/v1/parties',a.accessToken,options)).body;
  room=(await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true})).body;
  let match=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.matchId;
  await pool.query("UPDATE matches SET created_at=now()-interval '3 minutes' WHERE id=$1",[match]);
  await service.matches.expireAllocations();
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'waiting');
  assert.equal((await request('POST',`/internal/matches/${match}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'})).status,409);
  match=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.matchId;
  await request('POST',`/internal/matches/${match}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'});
  const settled=await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:[{playerId:a.playerId,place:1,finished:true}]});
  assert.equal(settled.status,200); assert.equal(settled.body.awarded,false);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,0);
  const receipt=(await request('GET',`/v1/matches/${match}`,a.accessToken)).body;
  assert.equal(receipt.state,'finished');assert.equal(receipt.visibility,'private');
  assert.equal(receipt.awarded,false);assert.equal(receipt.reward_bolts,0);assert.equal(receipt.reward_xp,0);
  assert.equal((await request('POST','/v1/events/claim',a.accessToken,{eventId:'delivery_day'})).status,409);
});

test('match receipts expose only the participant reward and stay fixed after other wallet changes', async () => {
  const {a,b,match}=await publicMatch();const outsider=await guest('Receipt Outsider');
  assert.equal((await request('GET',`/v1/matches/${match}`)).status,401);
  assert.equal((await request('GET',`/v1/matches/${match}`,outsider.accessToken)).status,404);
  await service.matches.allocate(match,'alpha','udp://127.0.0.1:7777');
  const waiting=(await request('GET',`/v1/matches/${match}`,a.accessToken)).body;
  assert.equal(waiting.state,'playing');assert.equal(waiting.awarded,false);assert.equal(waiting.reward_bolts,0);
  const placements=[{playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:false}];
  await service.matches.settle(match,'alpha',placements);await service.matches.settle(match,'alpha',placements);
  await pool.query('UPDATE players SET bolts=bolts+200,xp=xp+500 WHERE id=$1',[a.playerId]);
  const first=(await request('GET',`/v1/matches/${match}`,a.accessToken)).body;
  const second=(await request('GET',`/v1/matches/${match}`,b.accessToken)).body;
  assert.equal(first.state,'finished');assert.equal(first.visibility,'public');assert.equal(first.place,1);assert.equal(first.ticket,null);
  assert.equal(first.awarded,true);assert.equal(first.reward_bolts,125);assert.equal(first.reward_xp,230);
  assert.equal(second.place,2);assert.equal(second.reward_bolts,20);assert.equal(second.reward_xp,50);
});

test('maintenance removes stale party members and starts a populated public queue', async () => {
  const [a,b] = await Promise.all([guest('First'),guest('Second')]);
  let room=(await request('POST','/v1/parties',a.accessToken,options)).body;
  await request('POST','/v1/parties/join',b.accessToken,{code:room.code});
  await pool.query("UPDATE lobby_members SET last_seen=now()-interval '1 minute' WHERE player_id=$1",[a.playerId]);
  await service.lobbies.maintain();
  room=(await request('GET','/v1/parties/'+room.id,b.accessToken)).body;
  assert.equal(room.host_id,b.playerId); assert.equal(room.members.length,1);
  await request('DELETE',`/v1/parties/${room.id}/membership`,b.accessToken);
  room=(await request('POST','/v1/queue',a.accessToken)).body;
  await request('POST','/v1/queue',b.accessToken);
  await pool.query("UPDATE lobbies SET created_at=now()-interval '40 seconds' WHERE id=$1",[room.id]);
  for (let i=0;i<3;i++) await service.lobbies.maintain();
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'allocating');
});

test('events reject untrusted publication and cannot be claimed outside their window', async () => {
  const a=await guest();
  assert.equal((await request('PUT','/internal/events',a.accessToken,{})).status,401);
  await event();
  await pool.query('INSERT INTO event_progress(player_id,event_id,progress) VALUES($1,$2,1)',[a.playerId,'delivery_day']);
  await pool.query("UPDATE events SET starts_at=now()-interval '2 hours',ends_at=now()-interval '1 hour'");
  assert.equal((await request('POST','/v1/events/claim',a.accessToken,{eventId:'delivery_day'})).status,409);
  assert.equal((await request('PATCH','/v1/me',a.accessToken,{name:"Robert'); DROP TABLE players;--"})).status,400);
  assert.equal((await request('GET','/v1/me',a.accessToken)).status,200);
});

test('32-player party capacity remains correct under concurrent joins', async () => {
  const host=await guest('Host');
  const room=(await request('POST','/v1/parties',host.accessToken,{...options,maxPlayers:32})).body;
  const users=await Promise.all(Array.from({length:32},(_,i)=>guest('Courier '+i)));
  const joins=await Promise.all(users.map(p=>request('POST','/v1/parties/join',p.accessToken,{code:room.code})));
  assert.equal(joins.filter(x=>x.status===200).length,31);
  assert.equal(joins.filter(x=>x.status===409 && x.body.error==='PARTY_FULL').length,1);
  const snapshot=(await request('GET','/v1/parties/'+room.id,host.accessToken)).body;
  assert.equal(snapshot.members.length,32); assert.equal(new Set(snapshot.members.map((x:{id:string})=>x.id)).size,32);
});

test('HTTP listener and a second service instance read persistent accounts from PostgreSQL', async () => {
  const credentials=await guest('Persistent Courier');
  const second=await createApp({pool,signingKey,ticketKey,servers:{alpha:serverKey}});
  try {
    const address=await second.app.listen({host:'127.0.0.1',port:0});
    const health=await fetch(address+'/health'); assert.equal(health.status,200);
    const profile=await fetch(address+'/v1/me',{headers:{authorization:'Bearer '+credentials.accessToken}});
    assert.equal(profile.status,200); assert.equal((await profile.json() as {name:string}).name,'Persistent Courier');
  } finally { await second.app.close(); }
});

test('public queues reject private controls and cannot start before the search threshold', async () => {
  const [a,b]=await Promise.all([guest('Host'),guest('Second')]);
  const room=(await request('POST','/v1/queue',a.accessToken)).body;
  assert.equal((await request('POST','/v1/parties/join',b.accessToken,{code:room.code})).status,404);
  assert.equal((await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:false})).status,403);
  assert.equal((await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).status,403);
  await assert.rejects(service.lobbies.start(a.playerId,room.id,true),{message:'QUEUE_NOT_READY'});
  await request('POST','/v1/queue',b.accessToken);
  await assert.rejects(service.lobbies.start(a.playerId,room.id,true),{message:'QUEUE_NOT_READY'});
  await pool.query("UPDATE lobbies SET state='finished' WHERE id=$1",[room.id]);
  assert.equal((await request('POST',`/v1/parties/${room.id}/reopen`,a.accessToken)).status,403);
});

test('32 authenticated players behind one IP each retain their own request allowance', async () => {
  const users=await Promise.all(Array.from({length:32},()=>guest()));
  const responses=await Promise.all(users.flatMap(p=>Array.from({length:6},()=>request('GET','/v1/me',p.accessToken))));
  assert.equal(responses.length,192); assert.ok(responses.every(x=>x.status===200));
});

test('maintenance reaches room 201 while earlier rooms remain active', async () => {
  const ids:string[]=[];
  for (let i=0;i<201;i++) {
    const player=await guest(); const room=await service.lobbies.create(player.playerId,options as Parameters<typeof service.lobbies.create>[1]); ids.push(room.id);
  }
  ids.sort(); const target=ids[200];
  // Make this both the last UUID and newest creation, exposing the old oldest-200 starvation.
  await pool.query("UPDATE lobbies SET created_at=now()+interval '1 second' WHERE id=$1",[target]);
  await pool.query("UPDATE lobby_members SET last_seen=now()-interval '1 minute' WHERE lobby_id=$1",[target]);
  await service.lobbies.maintain();
  assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[target])).rows[0].state,'waiting');
  await service.lobbies.maintain();
  assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[target])).rows[0].state,'closed');
  assert.equal((await pool.query("SELECT count(*)::int AS n FROM lobbies WHERE state='waiting'")).rows[0].n,200);
});


test('match entry binds tickets to the assigned server, match and original roster', async () => {
  const [a,b,outside] = await Promise.all([guest('Host'),guest('Guest'),guest('Outside')]);
  const room=await service.lobbies.create(a.playerId,options);
  await service.lobbies.join(b.playerId,room.code);
  await service.lobbies.ready(a.playerId,room.id,true);await service.lobbies.ready(b.playerId,room.id,true);
  await service.lobbies.start(a.playerId,room.id);
  const matchId=(await service.lobbies.view(pool,room.id,a.playerId)).match.id;
  await service.matches.allocate(matchId,'alpha','udp://127.0.0.1:7777');
  const route=`/internal/matches/${matchId}/verify-ticket`;
  const connection=await service.matches.get(a.playerId,matchId);
  const accepted=await request('POST',route,serverKey,{ticket:connection.ticket});
  assert.equal(accepted.status,200);assert.equal(accepted.body.playerId,a.playerId);assert.ok(accepted.body.ticketId);
  assert.equal((await request('POST',route,a.accessToken,{ticket:connection.ticket})).status,401);
  assert.equal((await request('POST',route,secondServerKey,{ticket:connection.ticket})).status,401);
  assert.equal((await request('POST',route,serverKey,{ticket:a.accessToken})).status,401);
  assert.equal((await request('POST',route,serverKey,{ticket:await service.auth.ticket(outside.playerId,matchId,'alpha')})).status,403);
  assert.equal((await request('POST',route,serverKey,{ticket:await service.auth.ticket(a.playerId,room.id,'alpha')})).status,401);
  await service.matches.settle(matchId,'alpha',[{playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:false}]);
  assert.equal((await request('POST',route,serverKey,{ticket:connection.ticket})).status,403);
});

test('wearable catalog uses owned slot equipment and snapshots it into the race allocation', async () => {
  const [a,b]=await Promise.all([guest('Captain'),guest('Crew')]);
  const catalog=(await request('GET','/v1/catalog',a.accessToken)).body.cosmetics;
  assert.equal(catalog.find((c:{id:string})=>c.id==='head_none')?.name,'No headwear');
  assert.equal(catalog.find((c:{id:string})=>c.id==='back_none')?.name,'No backpack');
  assert.ok(catalog.some((c:{id:string;slot:string})=>c.id==='head_captain'&&c.slot==='head'));
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'head_captain'})).status,403);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'head_captain'})).status,200);
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'head_captain'})).status,200);
  assert.equal((await request('POST','/v1/cosmetics/buy',a.accessToken,{cosmeticId:'back_jets'})).status,409);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,0);
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,maxPlayers:2})).body;
  await request('POST','/v1/parties/join',b.accessToken,{code:room.code});
  for(const p of [a,b])await request('POST',`/v1/parties/${room.id}/ready`,p.accessToken,{ready:true});
  const started=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body;
  const allocation=(await request('POST',`/internal/matches/${started.matchId}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'}));
  assert.equal(allocation.status,200);
  assert.equal(allocation.body.players.find((p:{id:string})=>p.id===a.playerId).equipment.head,'head_captain');
});

test('team selection is authorized, capacity-bound and snapshots shared placements at match start', async()=>{
  const players=await Promise.all(['Host','Birch','Clover','Daisy','Outsider'].map(n=>guest(n)));
  const [a,b,c,d,outsider]=players;
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',playlist:[3]})).status,400);
  let room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',playlist:[4],maxPlayers:8,teamCount:2})).body;
  for(const member of [b,c,d])room=(await request('POST','/v1/parties/join',member.accessToken,{code:room.code})).body;
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,outsider.accessToken,{playerId:a.playerId,team:1,revision:room.revision})).status,403);
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,b.accessToken,{playerId:a.playerId,team:1,revision:room.revision})).status,403);
  for(const member of [c,d])room=(await request('POST',`/v1/parties/${room.id}/team`,a.accessToken,{playerId:member.playerId,team:1,revision:room.revision})).body;
  assert.equal(room.members.filter((m:{team_id:number})=>m.team_id===1).length,2);
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,a.accessToken,{playerId:a.playerId,team:5,revision:room.revision})).status,400);
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,a.accessToken,{playerId:a.playerId,team:1,revision:1})).status,409);
  for(const member of [a,b,c,d])room=(await request('POST',`/v1/parties/${room.id}/ready`,member.accessToken,{ready:true})).body;
  const match=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body.matchId;
  const allocation=(await request('POST',`/internal/matches/${match}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'})).body;
  assert.equal(allocation.teamCount,2);assert.equal(allocation.mode,'teams');
  assert.equal(allocation.players.find((p:{id:string})=>p.id===c.playerId).team,1);
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,a.accessToken,{playerId:a.playerId,team:1,revision:room.revision})).status,409);
  const placements=[a,b,c,d].map((p,i)=>({playerId:p.playerId,place:i<2?1:2,finished:i<2}));
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:placements.map((p,i)=>i===1?{...p,place:3}:p)})).status,400);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:placements.map(p=>({...p,place:1}))})).status,400);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements})).status,200);
  assert.equal((await request('POST',`/internal/matches/${match}/results`,serverKey,{placements})).status,200);
  for(const member of [a,b])assert.equal((await request('GET',`/v1/matches/${match}`,member.accessToken)).body.place,1);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,0);
});

test('concurrent team transfers cannot overfill a team and edits reset readiness',async()=>{
  const [a,b,c,d]=await Promise.all(['Alpha','Beta','Gamma','Delta'].map(n=>guest(n)));
  let room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',playlist:[4],maxPlayers:4,teamCount:2,botFill:false})).body;
  for(const member of [b,c,d])room=(await request('POST','/v1/parties/join',member.accessToken,{code:room.code})).body;
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,b.accessToken,{playerId:b.playerId,team:1,revision:room.revision})).body.error,'TEAM_FULL');
  for(const member of [a,b,c,d])room=(await request('POST',`/v1/parties/${room.id}/ready`,member.accessToken,{ready:true})).body;
  room=(await request('PATCH',`/v1/parties/${room.id}`,a.accessToken,{...options,mode:'teams',playlist:[4],maxPlayers:4,teamCount:3,revision:room.revision})).body;
  assert.ok(room.members.every((m:{ready:boolean})=>!m.ready));
  const results=await Promise.all([b,c].map(p=>request('POST',`/v1/parties/${room.id}/team`,p.accessToken,{playerId:p.playerId,team:2,revision:room.revision})));
  assert.ok(results.every(r=>r.status===409),'The single-slot target team is already full.');
  room=(await request('POST',`/v1/parties/${room.id}/team`,a.accessToken,{playerId:a.playerId,team:2,revision:room.revision})).body;
  assert.equal(room.members.find((m:{id:string})=>m.id===a.playerId).team_id,2);
  assert.equal(room.members.filter((m:{team_id:number})=>m.team_id===2).length,1,'Host swaps must preserve team capacity.');
});

test('Petal Rush is selectable in private playlists and unknown course IDs are rejected', async () => {
  const a = await guest('Rush Host');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,playlist:[8]})).status,400);
  const room = await request('POST','/v1/parties',a.accessToken,{...options,playlist:[6]});
  assert.equal(room.status,200); assert.deepEqual(room.body.playlist,[6]);
  assert.equal((await request('PATCH','/v1/parties/'+room.body.id,a.accessToken,{...options,playlist:[6,4,6],revision:room.body.revision})).status,200);
});

test('starter characters persist independently of paint and reach party and race equipment', async () => {
  const [a,b]=await Promise.all([guest('Mallow'),guest('Cloud')]);
  let profile=(await request('GET','/v1/me',a.accessToken)).body;
  assert.ok(profile.inventory.includes('body_cloud'));assert.ok(profile.inventory.includes('body_mallow'));
  assert.equal(profile.equipment.find((e:{slot:string})=>e.slot==='body').cosmetic_id,'body_cloud');
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'body_unknown'})).status,403);
  assert.equal((await request('POST','/v1/cosmetics/equip',a.accessToken,{cosmeticId:'body_mallow'})).status,200);
  profile=(await request('GET','/v1/me',a.accessToken)).body;
  assert.equal(profile.bolts,0);assert.equal(profile.equipment.find((e:{slot:string})=>e.slot==='paint').cosmetic_id,'paint_tangerine');
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,maxPlayers:2,playlist:[6]})).body;
  assert.equal(room.members.find((p:{id:string})=>p.id===a.playerId).equipment.body,'body_mallow');
  await request('POST','/v1/parties/join',b.accessToken,{code:room.code});
  for(const p of [a,b])await request('POST',`/v1/parties/${room.id}/ready`,p.accessToken,{ready:true});
  const started=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body;
  const allocation=await request('POST',`/internal/matches/${started.matchId}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'});
  assert.equal(allocation.status,200);
  assert.equal(allocation.body.players.find((p:{id:string})=>p.id===a.playerId).equipment.body,'body_mallow');
  assert.equal(allocation.body.players.find((p:{id:string})=>p.id===b.playerId).equipment.body,'body_cloud');
});

test('team playlists preserve race and survival rounds through editing and allocation', async () => {
  const a=await guest('Team routes');
  let room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',teamCount:2,playlist:[0,4,6]})).body;
  const edited=await request('PATCH',`/v1/parties/${room.id}`,a.accessToken,{...options,mode:'teams',teamCount:2,playlist:[5,4,2],revision:room.revision});
  assert.equal(edited.status,200);room=edited.body;assert.deepEqual(room.playlist,[5,4,2]);
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const started=await request('POST',`/v1/parties/${room.id}/start`,a.accessToken);assert.equal(started.status,200);
  const allocation=await request('POST',`/internal/matches/${started.body.matchId}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'});
  assert.equal(allocation.status,200);assert.deepEqual(allocation.body.playlist,[5,4,2]);assert.equal(allocation.body.mode,'teams');
});

test('endless parties require a single block arena and can start with one human without bots', async () => {
  const a=await guest('Endless Solo');
  for(const playlist of [[0],[4,4]]) {
    const invalid=await request('POST','/v1/parties',a.accessToken,{...options,mode:'endless',playlist,botFill:false});
    assert.equal(invalid.status,400);assert.equal(invalid.body.error,'ENDLESS_SETUP_INVALID');
  }
  let room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'endless',playlist:[4],botFill:false})).body;
  const badEdit=await request('PATCH',`/v1/parties/${room.id}`,a.accessToken,{...options,mode:'endless',playlist:[4,4],botFill:false,revision:room.revision});
  assert.equal(badEdit.status,400);
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const start=await request('POST',`/v1/parties/${room.id}/start`,a.accessToken);assert.equal(start.status,200);
  const allocated=await service.matches.allocate(start.body.matchId,'alpha','udp://127.0.0.1:7777');
  assert.equal(allocated.mode,'endless');assert.deepEqual(allocated.playlist,[4]);assert.equal(allocated.players.length,1);assert.equal(allocated.botFill,false);
  const settled=await service.matches.settle(start.body.matchId,'alpha',[{playerId:a.playerId,place:1,finished:true}]);
  assert.equal(settled.awarded,false);assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,0);
});

test('public mode selection is validated and concurrent Classic and Teams entrants stay separate',async()=>{
  const players=await Promise.all(Array.from({length:6},()=>guest()));
  assert.equal((await request('POST','/v1/queue',undefined,{mode:'teams'})).status,401);
  for(const body of [{mode:'ranked'},{mode:'teams',maxPlayers:2},{mode:'teams',playlist:[4]}])
    assert.equal((await request('POST','/v1/queue',players[0].accessToken,body)).status,400);
  const rooms=await Promise.all(players.map((p,i)=>request('POST','/v1/queue',p.accessToken,i%2?{mode:'teams'}:undefined)));
  assert.ok(rooms.every(r=>r.status===200));
  assert.equal(new Set(rooms.filter((_,i)=>i%2===0).map(r=>r.body.id)).size,1);
  assert.equal(new Set(rooms.filter((_,i)=>i%2===1).map(r=>r.body.id)).size,1);
  assert.notEqual(rooms[0].body.id,rooms[1].body.id);
  assert.equal(rooms[0].body.mode,'knockout');assert.equal(rooms[0].body.playlist.length,3);assert.equal(new Set(rooms[0].body.playlist).size,3);
  const team=rooms[1].body;
  assert.equal(team.mode,'teams');assert.equal(team.max_players,16);assert.equal(team.team_count,4);
  assert.ok([0,1,2,5,6].includes(team.playlist[0]));assert.equal(team.playlist[1],4);assert.equal(team.bot_fill,true);
  assert.equal((await request('POST','/v1/queue',players[1].accessToken,{mode:'teams'})).body.id,team.id);
  const switched=await request('POST','/v1/queue',players[1].accessToken);
  assert.equal(switched.body.queue_key,'knockout');assert.notEqual(switched.body.id,team.id);
});

test('solo Play leaves an existing private party and retries only its public queue',async()=>{
  const a=await guest(),b=await guest();
  const privateRoom=(await request('POST','/v1/parties',a.accessToken,options)).body;
  await request('POST','/v1/parties/join',b.accessToken,{code:privateRoom.code});
  const queued=await request('POST','/v1/queue',a.accessToken);
  assert.equal(queued.status,200);assert.equal(queued.body.visibility,'public');
  assert.notEqual(queued.body.id,privateRoom.id);
  assert.equal((await request('POST','/v1/queue',a.accessToken)).body.id,queued.body.id);
  const remaining=(await request('GET','/v1/parties/'+privateRoom.id,b.accessToken)).body;
  assert.equal(remaining.members.length,1);assert.equal(remaining.host_id,b.playerId);
});

test('concurrent squad queues enforce sixteen slots and four balanced human teams',async()=>{
  const players=await Promise.all(Array.from({length:18},()=>guest()));
  const rooms=await Promise.all(players.map(p=>request('POST','/v1/queue',p.accessToken,{mode:'teams'})));
  assert.ok(rooms.every(r=>r.status===200));
  const ids=[...new Set(rooms.map(r=>r.body.id))];assert.equal(ids.length,2);
  const counts=[];
  for(const id of ids){
    const groups=(await pool.query('SELECT team_id,count(*)::int AS n FROM lobby_members WHERE lobby_id=$1 GROUP BY team_id',[id])).rows;
    const total=groups.reduce((sum,g)=>sum+g.n,0);counts.push(total);
    assert.ok(groups.every(g=>g.n<=4));
    if(total===16){assert.equal(groups.length,4);assert.ok(groups.every(g=>g.n===4));}
  }
  assert.deepEqual(counts.sort((a,b)=>a-b),[2,16]);
});

test('public squad allocation rebalances departures, freezes teams and credits shared results exactly once',async()=>{
  const players=await Promise.all(Array.from({length:8},()=>guest()));
  let room;
  for(const p of players)room=(await request('POST','/v1/queue',p.accessToken,{mode:'teams'})).body;
  const originalHost=players.find(p=>p.playerId===room.host_id)!;
  assert.equal((await request('POST',`/v1/parties/${room.id}/team`,originalHost.accessToken,{playerId:originalHost.playerId,team:1,revision:room.revision})).body.error,'PARTY_LOCKED');
  assert.equal((await request('PATCH',`/v1/parties/${room.id}`,originalHost.accessToken,{...options,revision:room.revision})).body.error,'PARTY_LOCKED');
  assert.equal((await request('POST',`/v1/parties/${room.id}/start`,originalHost.accessToken)).body.error,'PUBLIC_QUEUE_MANAGED');
  for(const p of players.slice(0,3))assert.equal((await request('DELETE',`/v1/parties/${room.id}/membership`,p.accessToken)).status,200);
  await pool.query("UPDATE lobbies SET created_at=now()-interval '31 seconds' WHERE id=$1",[room.id]);
  await service.lobbies.maintain();
  room=(await request('GET',`/v1/parties/${room.id}`,players[3].accessToken)).body;
  assert.equal(room.state,'allocating');
  const allocation=(await request('POST',`/internal/matches/${room.match.id}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'})).body;
  assert.equal(allocation.players.length,5);assert.equal(allocation.teamCount,4);assert.equal(allocation.maxPlayers,16);
  const counts=Array.from({length:4},(_,t)=>allocation.players.filter((p:{team:number})=>p.team===t).length);
  assert.deepEqual(counts,[2,1,1,1]);
  const placements=allocation.players.map((p:{id:string,team:number})=>({playerId:p.id,place:p.team+1,finished:p.team===0}));
  const url=`/internal/matches/${room.match.id}/results`;
  assert.equal((await request('POST',url,players[3].accessToken,{placements})).status,401);
  const changed=placements.findIndex((p:{place:number})=>p.place===1);
  const wrong=placements.map((p:{playerId:string,place:number,finished:boolean},i:number)=>({...p,place:i===changed?6:p.place}));
  assert.equal((await request('POST',url,serverKey,{placements:wrong})).status,400);
  const settled=await Promise.all([1,2].map(()=>request('POST',url,serverKey,{placements})));
  assert.ok(settled.every(r=>r.status===200));assert.equal(settled.filter(r=>r.body.awarded).length,1);
  for(const p of players.slice(3)){
    const result=placements.find((r:{playerId:string})=>r.playerId===p.playerId);
    const profile=(await request('GET','/v1/me',p.accessToken)).body;
    assert.equal(profile.bolts,result.place===1?125:20);assert.equal(profile.matches,1);assert.equal(profile.wins,result.place===1?1:0);
  }
  const copied=(await pool.query('SELECT player_id,team_id FROM match_players WHERE match_id=$1',[room.match.id])).rows;
  assert.ok(copied.every(p=>allocation.players.find((a:{id:string})=>a.id===p.player_id).team===p.team_id));
});


test('Bloom Hunt survives private playlist editing and allocation, while unsupported team setups are rejected',async()=>{
  const a=await guest('Bloom collector');
  for(const mode of ['teams','endless'])assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,mode,playlist:[7]})).status,400);
  let created=await request('POST','/v1/parties',a.accessToken,{...options,playlist:[7]});
  assert.equal(created.status,200);let room=created.body;assert.deepEqual(room.playlist,[7]);
  const edited=await request('PATCH',`/v1/parties/${room.id}`,a.accessToken,{...options,mode:'grand_prix',playlist:[7,6,7],revision:room.revision});
  assert.equal(edited.status,200);room=edited.body;
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const started=await request('POST',`/v1/parties/${room.id}/start`,a.accessToken);assert.equal(started.status,200);
  const allocation=await request('POST',`/internal/matches/${started.body.matchId}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'});
  assert.equal(allocation.status,200);assert.deepEqual(allocation.body.playlist,[7,6,7]);assert.equal(allocation.body.mode,'grand_prix');
});

test('social search exposes only public identities and friend codes remain stable',async()=>{
  const [a,b]=await Promise.all([guest('Mallow Friend'),guest('Cloud Friend')]);
  assert.equal((await request('GET','/v1/social')).status,401);
  assert.equal((await request('GET','/v1/social/search?q=ab',a.accessToken)).status,400);
  const first=(await request('GET','/v1/social',b.accessToken)).body;
  assert.match(first.friend_code,/^[A-F0-9]{12}$/);
  assert.equal((await request('GET','/v1/social',b.accessToken)).body.friend_code,first.friend_code);
  const found=(await request('GET','/v1/social/search?q='+first.friend_code.toLowerCase(),a.accessToken)).body.players;
  assert.equal(found.length,1);assert.equal(found[0].id,b.playerId);
  assert.deepEqual(Object.keys(found[0]).sort(),['equipment','id','name','relationship','wins','xp']);
  assert.equal((await request('GET','/v1/social/search?q=friend',a.accessToken)).body.players.length,1);
  assert.equal((await request('POST','/v1/social/requests/'+a.playerId,a.accessToken)).body.error,'CANNOT_ADD_SELF');
});

async function befriend(a:Awaited<ReturnType<typeof guest>>,b:Awaited<ReturnType<typeof guest>>) {
  assert.equal((await request('POST','/v1/social/requests/'+b.playerId,a.accessToken)).status,200);
  assert.equal((await request('POST',`/v1/social/requests/${a.playerId}/accept`,b.accessToken)).status,200);
}

test('requests are mutual only after recipient acceptance and concurrent duplicates produce one relation',async()=>{
  const [a,b,c]=await Promise.all([guest('Requester'),guest('Recipient'),guest('Stranger')]);
  const attempts=await Promise.all([1,2,3].map(()=>request('POST','/v1/social/requests/'+b.playerId.toUpperCase(),a.accessToken)));
  assert.ok(attempts.every(x=>x.status===200));assert.equal(attempts.filter(x=>x.body.changed).length,1);
  assert.equal((await request('GET','/v1/social',a.accessToken)).body.outgoing[0].id,b.playerId);
  assert.equal((await request('GET','/v1/social',b.accessToken)).body.incoming[0].id,a.playerId);
  assert.equal((await request('POST',`/v1/social/requests/${b.playerId}/accept`,a.accessToken)).status,403);
  assert.equal((await request('POST',`/v1/social/requests/${a.playerId}/accept`,c.accessToken)).status,404);
  await request('POST',`/v1/social/requests/${a.playerId}/accept`,b.accessToken);
  for(const p of [a,b]) {const s=(await request('GET','/v1/social',p.accessToken)).body;assert.equal(s.friends.length,1);assert.equal(s.incoming.length+s.outgoing.length,0);}
  await request('POST','/v1/social/presence',b.accessToken);
  assert.equal((await request('GET','/v1/social',a.accessToken)).body.friends[0].presence,'online');
  await pool.query("UPDATE social_profiles SET last_seen=now()-interval '61 seconds' WHERE player_id=$1",[b.playerId]);
  assert.equal((await request('GET','/v1/social',a.accessToken)).body.friends[0].presence,'offline');
  await request('DELETE','/v1/social/friends/'+a.playerId,b.accessToken);
  assert.equal((await request('GET','/v1/social',a.accessToken)).body.friends.length,0);
});

test('blocking removes requests and invites, hides both search directions and cannot be bypassed by known ids',async()=>{
  const [a,b]=await Promise.all([guest('Blocked Mallow'),guest('Blocking Cloud')]);await befriend(a,b);
  const room=(await request('POST','/v1/parties',a.accessToken,options)).body;
  await request('POST','/v1/social/invites',a.accessToken,{playerId:b.playerId,lobbyId:room.id});
  await request('POST','/v1/social/blocks/'+a.playerId,b.accessToken);
  const s=(await request('GET','/v1/social',b.accessToken)).body;
  assert.equal(s.friends.length+s.incoming.length+s.invites.length,0);assert.equal(s.blocked[0].id,a.playerId);
  assert.equal((await request('GET','/v1/social/search?q=Mallow',b.accessToken)).body.players.length,0);
  assert.equal((await request('GET','/v1/social/search?q=Cloud',a.accessToken)).body.players.length,0);
  assert.equal((await request('POST','/v1/social/requests/'+b.playerId,a.accessToken)).status,404);
  assert.equal((await request('POST','/v1/social/invites',a.accessToken,{playerId:b.playerId,lobbyId:room.id})).status,404);
  await request('DELETE','/v1/social/blocks/'+a.playerId,b.accessToken);
  assert.equal((await request('GET','/v1/social',b.accessToken)).body.friends.length,0);
  assert.equal((await request('POST','/v1/social/requests/'+b.playerId,a.accessToken)).status,200);
});

test('party invitations need friendship, membership and explicit recipient acceptance; joins enforce capacity atomically',async()=>{
  const [a,b,c,d]=await Promise.all([guest('Host'),guest('Friend One'),guest('Friend Two'),guest('Outsider')]);
  await befriend(a,b);await befriend(a,c);
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,maxPlayers:2})).body;
  assert.equal((await request('POST','/v1/social/invites',a.accessToken,{playerId:d.playerId,lobbyId:room.id})).body.error,'FRIEND_REQUIRED');
  for(const p of [b,c])assert.equal((await request('POST','/v1/social/invites',a.accessToken,{playerId:p.playerId,lobbyId:room.id})).status,200);
  const bi=(await request('GET','/v1/social',b.accessToken)).body.invites[0];
  const ci=(await request('GET','/v1/social',c.accessToken)).body.invites[0];
  assert.equal((await request('GET','/v1/party',b.accessToken)).body.party,null);
  assert.equal((await request('POST',`/v1/social/invites/${bi.id}/accept`,d.accessToken)).status,404);
  const results=await Promise.all([[b,bi],[c,ci]].map(([p,i]:any)=>request('POST',`/v1/social/invites/${i.id}/accept`,p.accessToken)));
  assert.deepEqual(results.map(r=>r.status).sort(),[200,409]);
  assert.equal(results.find(r=>r.status===409)?.body.error,'PARTY_FULL');
  const winner=results[0].status===200?b:c,winInvite=results[0].status===200?bi:ci;
  assert.equal((await request('GET','/v1/social',winner.accessToken)).body.invites.length,0);
  assert.equal((await request('POST',`/v1/social/invites/${winInvite.id}/accept`,winner.accessToken)).status,404);
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.members.length,2);
});

test('invites expire, cannot move an existing party member, and honor team assignment and match state',async()=>{
  const [a,b]=await Promise.all([guest('Host'),guest('Friend')]);await befriend(a,b);
  let room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',maxPlayers:2,teamCount:2,playlist:[4]})).body;
  const send=()=>request('POST','/v1/social/invites',a.accessToken,{playerId:b.playerId,lobbyId:room.id});
  const incoming=async()=>(await request('GET','/v1/social',b.accessToken)).body.invites[0].id;
  await send();const expired=await incoming();
  await pool.query("UPDATE party_invites SET expires_at=now()-interval '1 second' WHERE id=$1",[expired]);
  assert.equal((await request('POST',`/v1/social/invites/${expired}/accept`,b.accessToken)).body.error,'INVITE_NOT_FOUND');
  await send();const invitation=await incoming();
  const other=(await request('POST','/v1/parties',b.accessToken,options)).body;
  assert.equal((await request('POST',`/v1/social/invites/${invitation}/accept`,b.accessToken)).body.error,'ALREADY_IN_PARTY');
  await request('DELETE',`/v1/parties/${other.id}/membership`,b.accessToken);
  room=(await request('POST',`/v1/social/invites/${invitation}/accept`,b.accessToken)).body;
  assert.deepEqual(room.members.map((p:any)=>p.team_id).sort(),[0,1]);
  assert.ok(room.members.every((p:any)=>!p.ready));
  await request('DELETE',`/v1/parties/${room.id}/membership`,b.accessToken);
  await send();const locked=await incoming();
  await pool.query("UPDATE lobbies SET state='playing' WHERE id=$1",[room.id]);
  assert.equal((await request('POST',`/v1/social/invites/${locked}/accept`,b.accessToken)).body.error,'PARTY_LOCKED');
  assert.equal((await request('GET','/v1/social',b.accessToken)).body.invites.length,0);
});

test('friendship capacity survives concurrent acceptances and removing a request allows retry',async()=>{
  const [a,b,c]=await Promise.all([guest('Almost Full'),guest('Request One'),guest('Request Two')]);
  await request('POST','/v1/social/requests/'+a.playerId,b.accessToken);
  await request('POST','/v1/social/requests/'+a.playerId,c.accessToken);
  await pool.query(`WITH created AS (INSERT INTO players(id,name) SELECT md5('social-limit-'||n)::uuid,'Fixture' FROM generate_series(1,499) n RETURNING id)
    INSERT INTO friendships(low_id,high_id,requested_by,accepted) SELECT LEAST(id,$1::uuid),GREATEST(id,$1::uuid),$1,true FROM created`,[a.playerId]);
  const results=await Promise.all([b,c].map(p=>request('POST',`/v1/social/requests/${p.playerId}/accept`,a.accessToken)));
  assert.deepEqual(results.map(x=>x.status).sort(),[200,409]);assert.equal(results.find(x=>x.status===409)?.body.error,'FRIEND_LIMIT');
  assert.equal((await request('GET','/v1/social',a.accessToken)).body.friends.length,500);
  const pending=results[0].status===409?b:c;
  assert.equal((await request('DELETE','/v1/social/friends/'+a.playerId,pending.accessToken)).status,200);
  assert.equal((await request('GET','/v1/social',pending.accessToken)).body.outgoing.length,0);
});

test('Bloom Battle is a two-team eight-slot course and its allocation keeps the playlist and team assignments',async()=>{
  const a=await guest('Battle Host');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,playlist:[8]})).body.error,'BATTLE_SETUP_INVALID');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',teamCount:4,playlist:[8]})).body.error,'BATTLE_SETUP_INVALID');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',teamCount:2,maxPlayers:16,playlist:[8]})).body.error,'BATTLE_SETUP_INVALID');
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',teamCount:2,maxPlayers:8,playlist:[8]})).body;
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const started=await request('POST',`/v1/parties/${room.id}/start`,a.accessToken);
  assert.equal(started.status,200);
  const snapshot=(await request('GET','/v1/parties/'+room.id,a.accessToken)).body;
  const allocation=(await request('POST',`/internal/matches/${snapshot.match.id}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7798'})).body;
  assert.deepEqual(allocation.playlist,[8]);assert.equal(allocation.mode,'teams');assert.equal(allocation.teamCount,2);assert.equal(allocation.maxPlayers,8);
});

test('Prism Pond is available in private individual playlists and rejects unsupported modes and course ids', async () => {
  const a=await guest('Prism Host');
  const invalid=await request('POST','/v1/parties',a.accessToken,{...options,playlist:[14]});assert.equal(invalid.status,400);
  const team=await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',playlist:[9],teamCount:2});assert.equal(team.status,400);
  const endless=await request('POST','/v1/parties',a.accessToken,{...options,mode:'endless',playlist:[9]});assert.equal(endless.status,400);
  const room=await request('POST','/v1/parties',a.accessToken,{...options,playlist:[9]});assert.equal(room.status,200);assert.deepEqual(room.body.playlist,[9]);
  const edited=await request('PATCH','/v1/parties/'+room.body.id,a.accessToken,{...options,mode:'grand_prix',playlist:[9,0,9],revision:room.body.revision});
  assert.equal(edited.status,200);assert.deepEqual(edited.body.playlist,[9,0,9]);
});


test('Petal Plunge supports private individual routes and rejects unsupported team/endless play', async () => {
  const a=await guest('Petal Host');
  for(const mode of ['teams','endless']){const denied=await request('POST','/v1/parties',a.accessToken,{...options,mode,playlist:[10]});assert.equal(denied.status,400);}
  const room=await request('POST','/v1/parties',a.accessToken,{...options,playlist:[10]});assert.equal(room.status,200);assert.deepEqual(room.body.playlist,[10]);
  const edited=await request('PATCH','/v1/parties/'+room.body.id,a.accessToken,{...options,mode:'grand_prix',playlist:[10,9,10],revision:room.body.revision});
  assert.equal(edited.status,200);assert.deepEqual(edited.body.playlist,[10,9,10]);
});


test('every public mode fills a lone player after search and keeps compatible frozen rules',async()=>{
  const keys=['knockout','teams','grand_prix','endless','survival','battle'];
  const rooms=[];
  for(const mode of keys) {
    const a=await guest(mode);
    const result=await request('POST','/v1/queue',a.accessToken,{mode});assert.equal(result.status,200);
    const room=result.body;rooms.push(room);assert.equal(room.queue_key,mode);assert.equal(room.bot_fill,true);
    await assert.rejects(service.lobbies.start(a.playerId,room.id,true),{message:'QUEUE_NOT_READY'});
    await pool.query("UPDATE lobbies SET created_at=now()-interval '21 seconds' WHERE id=$1",[room.id]);
    await service.lobbies.start(a.playerId,room.id,true);
    const started=(await request('GET','/v1/parties/'+room.id,a.accessToken)).body;
    assert.equal(started.state,'allocating');assert.deepEqual(started.playlist,room.playlist);
    const allocated=await request('POST',`/internal/matches/${started.match.id}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7777'});
    assert.equal(allocated.status,200);assert.equal(allocated.body.players.length,1);assert.equal(allocated.body.botFill,true);
  }
  assert.equal(new Set(rooms.map(r=>r.id)).size,6);
  assert.deepEqual(rooms[3].playlist,[4]);assert.equal(rooms[3].mode,'endless');
  assert.ok(rooms[4].playlist.every((i:number)=>[3,4,9,10,13].includes(i)));
  assert.deepEqual(rooms[5].playlist,[8]);assert.equal(rooms[5].team_count,2);assert.equal(rooms[5].max_players,8);
});

test('solo queue maintenance launches without a second human and expired events cannot be queued',async()=>{
  const a=await guest();const room=(await request('POST','/v1/queue',a.accessToken)).body;
  await pool.query("UPDATE lobbies SET created_at=now()-interval '21 seconds' WHERE id=$1",[room.id]);
  await service.lobbies.maintain();
  assert.equal((await request('GET','/v1/parties/'+room.id,a.accessToken)).body.state,'allocating');
  const b=await guest();const id=await event();
  for(const body of [{mode:'event'},{mode:'knockout',eventId:id}])assert.equal((await request('POST','/v1/queue',b.accessToken,body)).status,400);
  await pool.query("UPDATE events SET ends_at=now()-interval '1 second',starts_at=now()-interval '2 seconds' WHERE id=$1",[id]);
  assert.equal((await request('POST','/v1/queue',b.accessToken,{mode:'event',eventId:id})).status,409);
});

test('pass rewards use verified seasonal XP and both tracks are free without an unlock purchase',async()=>{
  const {a,b,match}=await publicMatch();
  await service.matches.allocate(match,'alpha','udp://127.0.0.1:7777');
  await request('POST',`/internal/matches/${match}/results`,serverKey,{placements:[{playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:false}]});
  let pass=(await request('GET','/v1/pass',a.accessToken)).body;
  assert.equal(pass.xp,230);assert.equal(pass.level,1);assert.equal(pass.tiers.length,12);assert.equal(pass.premium,true);assert.equal(pass.cost,0);
  const claim={season:pass.season,tier:1,track:'free'};
  assert.equal((await request('POST','/v1/pass/claim',a.accessToken,{...claim,tier:12})).body.error,'REWARD_LOCKED');
  assert.equal((await request('POST','/v1/pass/claim',a.accessToken,{...claim,tier:12,track:'premium'})).body.error,'REWARD_LOCKED');
  assert.equal((await request('POST','/v1/pass/claim',a.accessToken,{...claim,season:'2000-01'})).body.error,'SEASON_CHANGED');
  const before=(await service.progression.profile(a.playerId)).bolts;
  const claims=await Promise.all([1,2,3].map(()=>request('POST','/v1/pass/claim',a.accessToken,claim)));
  assert.equal(claims.filter(r=>r.body.awarded).length,1);assert.equal((await service.progression.profile(a.playerId)).bolts,before+40);
  await pool.query('UPDATE players SET bolts=0 WHERE id=$1',[a.playerId]);
  assert.equal((await request('POST','/v1/pass/unlock',a.accessToken,{season:'2000-01'})).body.error,'SEASON_CHANGED');
  const unlocks=await Promise.all([1,2].map(()=>request('POST','/v1/pass/unlock',a.accessToken,{season:pass.season})));
  assert.ok(unlocks.every(r=>r.status===200&&r.body.unlocked&&!r.body.purchased));
  assert.equal((await service.progression.profile(a.playerId)).bolts,0);
  const bonus=await Promise.all([1,2,3].map(()=>request('POST','/v1/pass/claim',a.accessToken,{...claim,track:'premium'})));
  assert.ok(bonus.every(r=>r.status===200));assert.equal(bonus.filter(r=>r.body.awarded).length,1);
  assert.equal((await service.progression.profile(a.playerId)).bolts,65);
  assert.equal((await pool.query("SELECT 1 FROM wallet_ledger WHERE player_id=$1 AND reason LIKE 'pass:%:unlock'",[a.playerId])).rowCount,0);
  pass=(await request('GET','/v1/pass',a.accessToken)).body;
  assert.equal(pass.xp,230,'Claiming pass currency cannot generate more pass XP.');assert.equal(pass.tiers[0].freeClaimed,true);assert.equal(pass.tiers[0].premiumClaimed,true);
});

test('mission claims count online settled matches, persist once and contribute pass XP',async()=>{
  const {a,b,match}=await publicMatch();
  await service.matches.allocate(match,'alpha','udp://127.0.0.1:7777');
  const results={placements:[{playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:false}]};
  await request('POST',`/internal/matches/${match}/results`,serverKey,results);
  await request('POST',`/internal/matches/${match}/results`,serverKey,results);
  let missions=(await request('GET','/v1/missions',a.accessToken)).body.missions;
  assert.equal(missions.length,6);assert.equal(missions.find((m:any)=>m.id==='daily_play').progress,1);
  const win=missions.find((m:any)=>m.id==='daily_win');
  const claims=await Promise.all([1,2].map(()=>request('POST','/v1/missions/claim',a.accessToken,{key:win.key})));
  assert.equal(claims.filter(r=>r.body.awarded).length,1);
  assert.equal((await request('GET','/v1/pass',a.accessToken)).body.xp,330);
  missions=(await request('GET','/v1/missions',a.accessToken)).body.missions;assert.equal(missions.find((m:any)=>m.id==='daily_win').claimed,true);
  assert.equal((await request('POST','/v1/missions/claim',a.accessToken,{key:missions[0].key})).body.error,'REWARD_LOCKED');
  assert.equal((await request('POST','/v1/missions/claim',a.accessToken,{key:'daily_win:2000-01-01'})).body.error,'MISSION_EXPIRED');
  assert.equal((await request('GET','/v1/pass')).status,401);
  assert.equal((await request('POST','/v1/pass/claim',a.accessToken,{season:'2026-09',tier:1,track:'free',xp:999})).status,400);
});


test('map capacity contract matches Unity and every random playlist fits its opening field',()=>{
  const catalog=readFileSync(new URL('../../Assets/Game/Scripts/GameData.cs',import.meta.url),'utf8');
  const limits=[...catalog.matchAll(/new CourseInfo\([^\n]+, (\d+)\)/g)].map(m=>Number(m[1]));
  assert.deepEqual(limits,[...mapPlayerLimits]);
  assert.equal(playlistCapacity('knockout',[0,9,10]),32);
  assert.equal(playlistCapacity('grand_prix',[0,9,10]),12);
  assert.equal(playlistCapacity('teams',[0,4]),16);
  for(const mode of publicModes)for(let sample=0;sample<100;sample++) {
    const options=publicPlaylist(mode);
    assert.ok(options.maxPlayers<=playlistCapacity(options.mode,options.playlist));
    let count=options.maxPlayers;
    for(let round=0;round<options.playlist.length;round++) {
      assert.ok(count<=mapPlayerLimits[options.playlist[round]]);
      if(options.mode==='knockout'&&round+1<options.playlist.length)count=Math.max(1,Math.min(Math.floor(count/2),mapPlayerLimits[options.playlist[round+1]]));
    }
  }
});

test('daily rotation is a pure function of the UTC day, leads with Classic and fits every opening field',()=>{
  const today=dailyRotation('2026-09-10');
  assert.deepEqual(dailyRotation('2026-09-10'),today);
  assert.notDeepEqual(dailyRotation('2026-09-11'),today);
  assert.equal(today.length,rotationSize);assert.equal(today[0].key,'knockout');
  const fortnight=Array.from({length:14},(_,i)=>JSON.stringify(dailyRotation(new Date(Date.UTC(2026,8,1+i)).toISOString().slice(0,10))));
  assert.equal(new Set(fortnight).size,14);
  for(let offset=0;offset<366;offset++) {
    const rotation=dailyRotation(new Date(Date.UTC(2026,0,1+offset)).toISOString().slice(0,10));
    assert.equal(new Set(rotation.map(m=>m.key)).size,rotationSize);
    for(const m of rotation) {
      assert.ok(publicModes.includes(m.key));assert.equal(m.botFill,true);
      assert.ok(m.maxPlayers<=playlistCapacity(m.mode,m.playlist));
      let count=m.maxPlayers;
      for(let round=0;round<m.playlist.length;round++) {
        assert.ok(count<=mapPlayerLimits[m.playlist[round]]);
        if(m.mode==='knockout'&&round+1<m.playlist.length)count=Math.max(1,Math.min(Math.floor(count/2),mapPlayerLimits[m.playlist[round+1]]));
      }
    }
  }
});

test('the playlist rotation resets at UTC midnight and Solo Play admits only the featured modes',async()=>{
  assert.equal((await request('GET','/v1/playlists')).status,401);
  const a=await guest('Rotation');
  const view=(await request('GET','/v1/playlists',a.accessToken)).body;
  const now=new Date(view.serverTime),ends=new Date(view.endsAt);
  assert.equal(ends.getTime(),Date.UTC(now.getUTCFullYear(),now.getUTCMonth(),now.getUTCDate()+1));
  assert.equal(view.day,view.serverTime.slice(0,10));
  assert.deepEqual(view.modes.map((m:any)=>[m.key,m.title,m.playlist,m.maxPlayers]),dailyRotation(view.day).map(m=>[m.key,m.title,m.playlist,m.maxPlayers]));
  const strict=await createApp({pool,signingKey,ticketKey,servers:{}});
  try {
    const enter=async(mode:string)=>{const r=await strict.app.inject({method:'POST',url:'/v1/queue',headers:{authorization:'Bearer '+a.accessToken},payload:{mode}});return {status:r.statusCode,body:r.json()};};
    const outside=publicModes.find(k=>!view.modes.some((m:any)=>m.key===k))!;
    const denied=await enter(outside);assert.equal(denied.status,409);assert.equal(denied.body.error,'MODE_NOT_IN_ROTATION');
    const featured=view.modes[view.modes.length-1];
    const room=(await enter(featured.key)).body;
    assert.equal(room.queue_key,featured.key);assert.deepEqual(room.playlist,featured.playlist);assert.equal(room.max_players,featured.maxPlayers);
    assert.equal((await enter(featured.key)).body.id,room.id);
    // The shared fixture opts out of the gate, and still opens rotated modes on the day's fixed route.
    assert.equal((await request('POST','/v1/queue',a.accessToken,{mode:outside})).body.queue_key,outside);
    assert.deepEqual((await request('POST','/v1/queue',a.accessToken,{mode:view.modes[0].key})).body.playlist,view.modes[0].playlist);
  } finally { await strict.app.close(); }
});

test('daily events are a pure function of the UTC day, vary across days and carry only earned rewards',async()=>{
  const today=dailyEvents('2026-09-10');
  assert.deepEqual(dailyEvents('2026-09-10'),today);
  assert.notDeepEqual(dailyEvents('2026-09-11'),today);
  assert.equal(today.length,dailyEventCount);
  const fortnight=Array.from({length:14},(_,i)=>JSON.stringify(dailyEvents(new Date(Date.UTC(2026,8,1+i)).toISOString().slice(0,10))));
  assert.equal(new Set(fortnight).size,14);
  const earnable=new Set((await pool.query('SELECT id FROM cosmetics WHERE available AND (unlock_metric IS NOT NULL OR price>0)')).rows.map(r=>r.id));
  for(const skin of showcaseSkins)assert.ok(earnable.has(skin),skin+' must already be earned through play');
  let previous: ReturnType<typeof dailyEvents>=[];
  for(let offset=0;offset<366;offset++) {
    const day=new Date(Date.UTC(2026,0,1+offset)).toISOString().slice(0,10),set=dailyEvents(day);
    assert.equal(new Set(set.map(e=>e.key)).size,dailyEventCount);
    assert.notEqual(set[0].key,previous[0]?.key,'the lead activity never repeats on consecutive days');
    assert.notDeepEqual(set.map(e=>e.key),previous.map(e=>e.key));
    // Nothing in a generated event is bought, watched, or gated behind a pass: every reward is a
    // positive Bolt grant or a skin the catalogue already hands out for play.
    assert.doesNotMatch(JSON.stringify(set),/buy|purchase|offer|premium|pass|ticket|price|sale|ad\b|\$/i);
    for(const e of set) {
      assert.match(e.id,/^daily_[a-z0-9_]{1,25}_\d{8}$/);assert.ok(e.id.endsWith(day.replace(/-/g,'')));
      assert.ok(['matches','finishes','wins'].includes(e.metric));assert.ok(e.target>=1&&e.target<=1000);
      assert.ok(e.rewardBolts>0&&e.rewardBolts<=10000);
      assert.ok(e.rewardCosmetic===null||showcaseSkins.includes(e.rewardCosmetic));
      assert.ok(playlistCapacity(e.playlist.includes(8)?'teams':'knockout',e.playlist)>=8);
    }
    previous=set;
  }
});

test('daily events materialise once per UTC day under dated ids, keep earlier claims, and never rewrite a published event',async()=>{
  const a=await guest('Daily');
  const view=(await request('GET','/v1/events',a.accessToken)).body;
  const now=new Date(view.serverTime),midnight=Date.UTC(now.getUTCFullYear(),now.getUTCMonth(),now.getUTCDate());
  assert.equal(view.day,view.serverTime.slice(0,10));assert.equal(new Date(view.resetsAt).getTime(),midnight+86400000);
  const expected=dailyEvents(view.day);
  assert.deepEqual(view.events.map((e:any)=>e.id),expected.map(e=>e.id).sort());
  for(const e of view.events) {
    const source=expected.find(x=>x.id===e.id)!;
    assert.equal(e.daily,true);assert.equal(e.progress,0);assert.equal(e.claimed_at,null);
    assert.equal(new Date(e.starts_at).getTime(),midnight);assert.equal(e.ends_at,view.resetsAt);
    assert.deepEqual([e.title,e.metric,e.target,e.reward_bolts,e.reward_cosmetic,e.playlist],[source.title,source.metric,source.target,source.rewardBolts,source.rewardCosmetic,source.playlist]);
  }
  // A longer event published by hand keeps running underneath today's set, untouched.
  const long=(await request('PUT','/internal/events',adminKey,{id:'skyport_rush',title:'Skyport Rush',description:'Five days of races.',
    startsAt:new Date(Date.now()-60000).toISOString(),endsAt:new Date(Date.now()+5*86400000).toISOString(),metric:'matches',target:10,rewardBolts:500,rewardCosmetic:null,playlist:[0]}));
  assert.equal(long.status,200);
  await pool.query('INSERT INTO event_progress(player_id,event_id,progress) VALUES($1,$2,1)',[a.playerId,expected[0].id]);
  const again=(await request('GET','/v1/events',a.accessToken)).body;
  assert.deepEqual(again.events.map((e:any)=>[e.id,e.daily]),[...expected.map(e=>e.id).sort().map(id=>[id,true]),['skyport_rush',false]]);
  assert.equal(again.events.find((e:any)=>e.id===expected[0].id).progress,1,'re-reading the day neither duplicates nor resets progress');
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM events')).rows[0].n,dailyEventCount+1);
  // Materialisation is insert-or-nothing: a row that already exists is never rewritten.
  await pool.query("UPDATE events SET title='Edited by hand' WHERE id=$1",[expected[0].id]);
  assert.equal((await request('GET','/v1/events',a.accessToken)).body.events.find((e:any)=>e.id===expected[0].id).title,'Edited by hand');
  // Yesterday's set has its own dated ids, so a reward claimed against it settles through the
  // ledger under its own reason and holds once today's set exists alongside it.
  const yesterdayDay=new Date(midnight-86400000).toISOString().slice(0,10),yesterday=dailyEvents(yesterdayDay)[0];
  assert.ok(!expected.some(e=>e.id===yesterday.id));
  await pool.query(`INSERT INTO events(id,title,description,starts_at,ends_at,metric,target,reward_bolts,reward_cosmetic,playlist)
    VALUES($1,$2,$3,$4,now()+interval '1 hour',$5,$6,$7,$8,$9)`,[yesterday.id,yesterday.title,yesterday.description,new Date(midnight-86400000).toISOString(),
    yesterday.metric,yesterday.target,yesterday.rewardBolts,yesterday.rewardCosmetic,JSON.stringify(yesterday.playlist)]);
  await pool.query('INSERT INTO event_progress(player_id,event_id,progress) VALUES($1,$2,$3)',[a.playerId,yesterday.id,yesterday.target]);
  const claim=await request('POST','/v1/events/claim',a.accessToken,{eventId:yesterday.id});
  assert.equal(claim.status,200);assert.equal(claim.body.awarded,true);
  const bolts=(await request('GET','/v1/me',a.accessToken)).body.bolts;
  assert.equal(bolts,yesterday.rewardBolts);
  await request('GET','/v1/events',a.accessToken);
  const retry=await request('POST','/v1/events/claim',a.accessToken,{eventId:yesterday.id});
  assert.equal(retry.status,200);assert.equal(retry.body.awarded,false);
  assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,bolts);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM wallet_ledger WHERE player_id=$1 AND reason=$2',[a.playerId,'event:'+yesterday.id])).rows[0].n,1);
  assert.ok((await pool.query('SELECT claimed_at FROM event_progress WHERE player_id=$1 AND event_id=$2',[a.playerId,yesterday.id])).rows[0].claimed_at);
  if(yesterday.rewardCosmetic)assert.ok((await request('GET','/v1/me',a.accessToken)).body.inventory.includes(yesterday.rewardCosmetic));
});

test('a waiting room left over from yesterday never collects today\'s entrants',async()=>{
  const host=await guest('Stale Host'),joiner=await guest('Fresh Joiner');
  const view=(await request('GET','/v1/playlists',host.accessToken)).body;
  const featured=view.modes[0];
  // Open today's room, then rewrite it to yesterday's route the way a room seeded before UTC
  // midnight would look: same queue_key, still waiting, still room to spare.
  const stale=(await request('POST','/v1/queue',host.accessToken,{mode:featured.key})).body;
  const yesterday=dailyRotation(new Date(Date.parse(view.day+'T00:00:00Z')-86400000).toISOString().slice(0,10))
    .find(m=>m.key===featured.key);
  const route=yesterday&&!yesterday.playlist.every((id,i)=>id===featured.playlist[i])?yesterday.playlist:[...featured.playlist].reverse();
  await pool.query('UPDATE lobbies SET playlist=$2 WHERE id=$1',[stale.id,JSON.stringify(route)]);

  const fresh=(await request('POST','/v1/queue',joiner.accessToken,{mode:featured.key})).body;
  assert.notEqual(fresh.id,stale.id,'A fresh entrant must not be dropped into yesterday\'s route.');
  assert.deepEqual(fresh.playlist,featured.playlist,'The new room plays today\'s lineup.');
  // The host is already a member there, so their own queue still resumes the stale room.
  const resumed=(await request('POST','/v1/queue',host.accessToken,{mode:featured.key})).body;
  assert.equal(resumed.id,stale.id,'An existing member keeps the room they are already queued in.');
  assert.deepEqual(resumed.playlist,route);
});

test('private maps reject oversized fields, preserve full-size opening races and guard allocation',async()=>{
  const a=await guest('Map Host');
  for(const setup of [{mode:'knockout',playlist:[9],maxPlayers:16},{mode:'grand_prix',playlist:[0,9],maxPlayers:32},{mode:'teams',playlist:[0,4],maxPlayers:32,teamCount:4}]) {
    const denied=await request('POST','/v1/parties',a.accessToken,{...options,...setup});
    assert.equal(denied.status,400);assert.equal(denied.body.error,'MAP_CAPACITY_EXCEEDED');
  }
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,playlist:[0,9],maxPlayers:32})).body;
  assert.equal(room.max_players,32);
  const denied=await request('PATCH','/v1/parties/'+room.id,a.accessToken,{...options,playlist:[9],maxPlayers:16,revision:room.revision});
  assert.equal(denied.body.error,'MAP_CAPACITY_EXCEEDED');
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  const started=(await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).body;
  await pool.query("UPDATE lobbies SET playlist='[9]' WHERE id=$1",[room.id]);
  assert.equal((await request('POST',`/internal/matches/${started.matchId}/allocate`,serverKey,{endpoint:'udp://127.0.0.1:7788'})).body.error,'MAP_CAPACITY_EXCEEDED');
});

test('small event queues stop at the map limit and overflow creates another room',async()=>{
  const id=await event('small_pond');await pool.query("UPDATE events SET playlist='[9,10]' WHERE id=$1",[id]);
  const people=await Promise.all(Array.from({length:13},(_,i)=>guest('Pond '+i)));
  const queued=await Promise.all(people.map(p=>request('POST','/v1/queue',p.accessToken,{mode:'event',eventId:id})));
  assert.ok(queued.every(r=>r.status===200&&r.body.max_players===12));
  const counts=new Map<string,number>();for(const r of queued)counts.set(r.body.id,(counts.get(r.body.id)??0)+1);
  assert.deepEqual([...counts.values()].sort((a,b)=>a-b),[1,12]);
});


test('maintenance safely reduces a legacy public queue before allocation',async()=>{
  const a=await guest('Legacy Queue');const room=(await request('POST','/v1/queue',a.accessToken)).body;
  await pool.query("UPDATE lobbies SET playlist='[9]',max_players=32,created_at=now()-interval '21 seconds' WHERE id=$1",[room.id]);
  await service.lobbies.maintain();
  const current=(await request('GET','/v1/parties/'+room.id,a.accessToken)).body;
  assert.equal(current.max_players,12);assert.equal(current.members.length,1);assert.equal(current.state,'allocating');
});


test('Play resumes its pending public queue and queues again after a finish',async()=>{
  const {a,b,room,match}=await publicMatch();
  const host=room.host_id===a.playerId?a:b,other=host===a?b:a;
  const resume=()=>request('POST','/v1/queue',host.accessToken,{mode:'survival'});
  assert.equal((await request('POST','/v1/queue',host.accessToken)).body.id,room.id);
  await service.matches.allocate(match,'alpha','udp://127.0.0.1:7777');
  assert.ok((await request('GET','/v1/matches/'+match,host.accessToken)).body.ticket);
  await service.matches.settle(match,'alpha',[
    {playerId:a.playerId,place:1,finished:true},{playerId:b.playerId,place:2,finished:true}]);
  const attempts=await Promise.all([resume(),resume()]);
  assert.ok(attempts.every(r=>r.status===200&&r.body.state==='waiting'&&r.body.queue_key==='survival'));
  assert.equal(attempts[0].body.id,attempts[1].body.id);
  assert.notEqual(attempts[0].body.id,room.id);
  const previous=(await request('GET','/v1/parties/'+room.id,other.accessToken)).body;
  assert.equal(previous.host_id,other.playerId);assert.equal(previous.members.length,1);
  await request('POST','/v1/queue',other.accessToken,{mode:'survival'});
  assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[room.id])).rows[0].state,'closed');
  const friend=await guest('Private Friend');
  const privateRoom=(await request('POST','/v1/parties',friend.accessToken,options)).body;
  assert.notEqual((await request('POST','/v1/queue',friend.accessToken)).body.id,privateRoom.id);
  assert.equal((await request('GET','/v1/party',friend.accessToken)).body.party.visibility,'public');
});


test('leaving a live public match releases matchmaking and preserves its eventual receipt',async()=>{
  const {a,b,room,match}=await publicMatch();
  await service.matches.allocate(match,'alpha','udp://127.0.0.1:7777');
  const ticket=(await request('GET','/v1/matches/'+match,a.accessToken)).body.ticket;
  assert.ok(ticket);
  assert.equal((await request('DELETE',`/v1/parties/${room.id}/membership`,a.accessToken)).status,200);
  assert.equal((await request('GET','/v1/party',a.accessToken)).body.party,null);
  assert.equal((await request('GET','/v1/matches/'+match,a.accessToken)).body.ticket,null);
  await assert.rejects(service.matches.verifyTicket(match,'alpha',ticket),/MATCH_ENTRY_DENIED/);
  const next=(await request('POST','/v1/queue',a.accessToken,{mode:'survival'})).body;
  assert.notEqual(next.id,room.id);assert.equal(next.state,'waiting');
  // Older installed clients only return Home. Their explicit Play request must also escape spectating.
  const other=(await request('POST','/v1/queue',b.accessToken,{mode:'survival'})).body;
  assert.equal(other.id,next.id);
  assert.equal((await request('GET','/v1/matches/'+match,b.accessToken)).body.ticket,null);
  await service.matches.settle(match,'alpha',[
    {playerId:a.playerId,place:2,finished:false},{playerId:b.playerId,place:1,finished:true}]);
  const receipt=(await request('GET','/v1/matches/'+match,a.accessToken)).body;
  assert.equal(receipt.state,'finished');assert.equal(receipt.reward_bolts,20);
  assert.equal((await request('GET','/v1/party',a.accessToken)).body.party.id,next.id);
  assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[room.id])).rows[0].state,'closed');
});

test('custom round pools validate every map, persist and freeze an authoritative draw', async () => {
  const a=await guest('Pool Host');
  const mapPools=[{maps:[0,1]},{maps:[3,4]}];
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,maxPlayers:32,playlist:[0,3],mapPools})).body.error,'MAP_CAPACITY_EXCEEDED');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,playlist:[0,3],mapPools:[{maps:[0,0]},{maps:[3]}]})).body.error,'INVALID_MAP_POOL');
  assert.equal((await request('POST','/v1/parties',a.accessToken,{...options,mode:'teams',playlist:[0],mapPools:[{maps:[0,3]}]})).body.error,'TEAM_SETUP_INVALID');
  const room=(await request('POST','/v1/parties',a.accessToken,{...options,maxPlayers:24,playlist:[0,3],mapPools})).body;
  assert.deepEqual(room.map_pools,mapPools);
  await request('POST',`/v1/parties/${room.id}/ready`,a.accessToken,{ready:true});
  assert.equal((await request('POST',`/v1/parties/${room.id}/start`,a.accessToken)).status,200);
  const started=(await request('GET',`/v1/parties/${room.id}`,a.accessToken)).body;
  assert.ok(mapPools.every((p,i)=>p.maps.includes(started.playlist[i])));
  assert.deepEqual(started.map_pools,mapPools);
  assert.deepEqual((await request('GET',`/v1/parties/${room.id}`,a.accessToken)).body.playlist,started.playlist);
});

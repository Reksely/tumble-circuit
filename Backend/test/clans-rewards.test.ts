import {before,beforeEach,after,test} from 'node:test';
import assert from 'node:assert/strict';
import {randomUUID,randomBytes} from 'node:crypto';
import {Pool} from '../src/db.js';
import {migrate} from '../src/migrate.js';
import {createApp} from '../src/app.js';
import {Clans} from '../src/clans.js';
const connectionString=process.env.TEST_DATABASE_URL;
assert.ok(connectionString);assert.equal(new URL(connectionString).pathname,'/circuit_backend_test');
const pool=new Pool({connectionString,max:12});let service:Awaited<ReturnType<typeof createApp>>;
const key=()=>randomBytes(32).toString('base64url');
const request=async(method:string,url:string,token?:string,payload?:unknown)=>{const r=await service.app.inject({method:method as 'GET',url,headers:token?{authorization:'Bearer '+token}:{},payload});return {status:r.statusCode,body:r.json()};};
before(async()=>{await migrate(pool);});
beforeEach(async()=>{if(service)await service.app.close();await pool.query('TRUNCATE players,lobbies,matches,events CASCADE');service=await createApp({pool,signingKey:key(),ticketKey:key(),servers:{}});});
after(async()=>{if(service)await service.app.close();await pool.end();});
test('clans persist membership, enforce leadership, transfer on leave, and preserve rewards',async()=>{
 const a=await service.auth.guest('Leader'),b=await service.auth.guest('Friend'),c=await service.auth.guest('Visitor');
 assert.equal((await request('GET','/v1/clan')).status,401);
 const made=await request('POST','/v1/clans',a.accessToken,{name:'Cloud Friends',emblem:2});assert.equal(made.status,200);
 const clan=made.body.clan;assert.equal(clan.members.length,1);assert.equal(clan.limit,30);
 assert.equal((await request('GET','/v1/clan',c.accessToken)).body.clan,null);
 assert.equal((await request('GET','/v1/clans?q=cloud',b.accessToken)).body.clans[0].name,'Cloud Friends');
 assert.equal((await request('POST','/v1/clans/join',b.accessToken,{code:clan.code.toLowerCase()})).status,200);
 assert.equal((await request('POST','/v1/clans',b.accessToken,{name:'Second Clan',emblem:1})).status,409);
 assert.equal((await request('DELETE','/v1/clan/members/'+a.playerId,b.accessToken)).status,403);
 assert.equal((await request('POST','/v1/clan/leader/'+b.playerId,a.accessToken)).status,200);
 assert.equal((await request('DELETE','/v1/clan/membership',b.accessToken)).status,200);
 assert.equal((await request('GET','/v1/clan',a.accessToken)).body.clan.leader_id,a.playerId);
 const before=(await request('GET','/v1/me',a.accessToken)).body;
 assert.equal((await request('DELETE','/v1/clan/membership',a.accessToken)).status,200);
 const after=(await request('GET','/v1/me',a.accessToken)).body;assert.equal(after.bolts,before.bolts);assert.deepEqual(after.inventory,before.inventory);
 assert.equal((await pool.query('SELECT count(*)::int AS n FROM clans')).rows[0].n,0);
});
test('concurrent clan joins enforce thirty members and cannot join two clans',async()=>{
 const clans=new Clans(pool);const leader=await service.auth.guest('Leader');const made=await clans.create(leader.playerId,'Full Garden',0);
 for(let i=0;i<28;i++){const guest=await service.auth.guest('Member '+i);await clans.join(guest.playerId,made.clan.code);}
 const [a,b]=await Promise.all([service.auth.guest('A'),service.auth.guest('B')]);
 const results=await Promise.allSettled([a,b].map(p=>clans.join(p.playerId,made.clan.code)));
 assert.equal(results.filter(r=>r.status==='fulfilled').length,1);assert.equal((await clans.current(leader.playerId)).clan.members.length,30);
 const other=await service.auth.guest('Other');const second=await clans.create(other.playerId,'Other Garden',1);
 const fresh=await service.auth.guest('Fresh');const leader2=await service.auth.guest('Third');const third=await clans.create(leader2.playerId,'Third Garden',2);
 const two=await Promise.allSettled([second.clan.code,third.clan.code].map(code=>clans.join(fresh.playerId,code)));
 assert.equal(two.filter(r=>r.status==='fulfilled').length,1);
});
test('clan party sharing is member and host controlled and disappears when closed',async()=>{
 const a=await service.auth.guest('Host'),b=await service.auth.guest('Member'),c=await service.auth.guest('Outside');
 const clan=(await request('POST','/v1/clans',a.accessToken,{name:'Party Garden',emblem:0})).body.clan;
 await request('POST','/v1/clans/join',b.accessToken,{code:clan.code});
 const room=(await request('POST','/v1/parties',a.accessToken,{mode:'knockout',maxPlayers:30,playlist:[0],botFill:true,abilities:true})).body;
 assert.equal((await request('POST','/v1/clan/party',c.accessToken,{lobbyId:room.id})).status,404);
 assert.equal((await request('POST','/v1/clan/party',b.accessToken,{lobbyId:room.id})).status,409);
 assert.equal((await request('POST','/v1/clan/party',a.accessToken,{lobbyId:room.id})).status,200);
 assert.equal((await request('GET','/v1/clan',b.accessToken)).body.clan.party.code,room.code);
 await request('DELETE','/v1/parties/'+room.id+'/membership',a.accessToken);
 assert.equal((await request('GET','/v1/clan',b.accessToken)).body.clan.party,null);
});
test('claim-ready pass is concurrent-safe, free, awards whole skins, and retries safely',async()=>{
 const a=await service.auth.guest('Rewards');await pool.query('INSERT INTO wallet_ledger(id,player_id,reason,bolts,xp) VALUES($1,$2,$3,0,450)',[randomUUID(),a.playerId,'match:earned-fixture']);
 const results=await Promise.all([0,1].map(()=>request('POST','/v1/pass/claim-ready',a.accessToken,{})));
 assert.ok(results.every(r=>r.status===200));assert.equal(results.reduce((n,r)=>n+r.body.claimed,0),6);
 const profile=(await request('GET','/v1/me',a.accessToken)).body;assert.ok(profile.inventory.includes('skin_bubble'));
 const pass=(await request('GET','/v1/pass',a.accessToken)).body;assert.equal(pass.cost,0);assert.ok(pass.tiers.slice(0,3).every((t:any)=>t.freeClaimed&&t.premiumClaimed));
 assert.equal((await request('POST','/v1/pass/claim-ready',a.accessToken,{})).body.claimed,0);
 assert.equal((await request('GET','/v1/me',a.accessToken)).body.bolts,profile.bolts);
});
test('claim-ready missions only awards completed public-play objectives once',async()=>{
 const a=await service.auth.guest('Mission');assert.equal((await request('POST','/v1/missions/claim-ready',a.accessToken,{})).body.claimed,0);
 const lobby=randomUUID();await pool.query("INSERT INTO lobbies(id,code,host_id,visibility,mode,max_players,playlist,state) VALUES($1,'MSSN88',$2,'public','knockout',2,'[0]','finished')",[lobby,a.playerId]);
 for(let i=0;i<3;i++){const id=randomUUID();await pool.query("INSERT INTO matches(id,lobby_id,state,finished_at) VALUES($1,$2,'finished',now())",[id,lobby]);await pool.query('INSERT INTO match_players(match_id,player_id,place,finished) VALUES($1,$2,2,false)',[id,a.playerId]);}
 const claims=await Promise.all([0,1].map(()=>request('POST','/v1/missions/claim-ready',a.accessToken,{})));
 assert.ok(claims.every(r=>r.status===200));assert.equal(claims.reduce((n,r)=>n+r.body.claimed,0),1);assert.equal((await request('GET','/v1/me',a.accessToken)).body.xp,80);
});

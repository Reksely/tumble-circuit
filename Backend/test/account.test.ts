import {before,beforeEach,after,test} from 'node:test';
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {Pool} from '../src/db.js';
import {migrate} from '../src/migrate.js';
import {createApp} from '../src/app.js';
const connectionString=process.env.TEST_DATABASE_URL;
assert.ok(connectionString);assert.equal(new URL(connectionString).pathname,'/circuit_backend_test');
const pool=new Pool({connectionString,max:12});let service:Awaited<ReturnType<typeof createApp>>;
const key=()=>randomBytes(32).toString('base64url');
const request=async(method:string,url:string,token?:string,payload?:unknown)=>{const r=await service.app.inject({method:method as 'GET',url,headers:token?{authorization:'Bearer '+token}:{},payload});return {status:r.statusCode,body:r.json()};};
before(async()=>{await migrate(pool);});
beforeEach(async()=>{if(service)await service.app.close();await pool.query('TRUNCATE players,lobbies,matches,events CASCADE');service=await createApp({pool,signingKey:key(),ticketKey:key(),servers:{}});});
after(async()=>{if(service)await service.app.close();await pool.end();});

test('deleting an account needs the typed confirmation, strips personal data and revokes every session',async()=>{
 const a=await service.auth.guest('Leaver');
 assert.equal((await request('DELETE','/v1/account')).status,401,'Deletion must require authentication.');
 assert.equal((await request('DELETE','/v1/account',a.accessToken,{})).status,400,'A missing confirmation must not delete.');
 assert.equal((await request('DELETE','/v1/account',a.accessToken,{confirm:'delete'})).status,400,'The confirmation is exact.');
 assert.equal((await request('GET','/v1/me',a.accessToken)).status,200,'The account is usable before deletion.');
 assert.equal((await pool.query('SELECT deleted_at FROM players WHERE id=$1',[a.playerId])).rows[0].deleted_at,null);
 assert.equal((await request('DELETE','/v1/account',a.accessToken,{confirm:'DELETE'})).body.deleted,true);
 // Every issued credential dies with the account, access and refresh alike.
 assert.equal((await request('GET','/v1/me',a.accessToken)).status,401,'Access tokens must stop working.');
 assert.equal((await request('POST','/v1/auth/refresh',undefined,{refreshToken:a.refreshToken})).status,401,'Refresh must stop working.');
 const row=(await pool.query('SELECT name,bolts,xp,deleted_at FROM players WHERE id=$1',[a.playerId])).rows[0];
 assert.equal(row.name,'Deleted courier');assert.equal(row.bolts,0);assert.ok(row.deleted_at);
 for(const table of ['sessions','inventory','equipment','wallet_ledger','social_profiles'])
   assert.equal((await pool.query(`SELECT count(*)::int AS n FROM ${table} WHERE player_id=$1`,[a.playerId])).rows[0].n,0,table+' must be purged');
});

test('deletion hands on a led clan, closes a hosted room and refuses to abandon a live match',async()=>{
 const a=await service.auth.guest('Leader'),b=await service.auth.guest('Member');
 const clan=(await request('POST','/v1/clans',a.accessToken,{name:'Cloud Friends',emblem:1})).body.clan;
 assert.equal((await request('POST','/v1/clans/join',b.accessToken,{code:clan.code})).status,200);
 const options={mode:'knockout',maxPlayers:8,playlist:[0],botFill:true,abilities:true};
 const room=await request('POST','/v1/parties',a.accessToken,options);assert.equal(room.status,200);
 assert.equal((await request('DELETE','/v1/account',a.accessToken,{confirm:'DELETE'})).body.deleted,true);
 // The clan survives with its remaining member promoted, never orphaned on a deleted leader.
 const after=(await request('GET','/v1/clan',b.accessToken)).body.clan;
 assert.equal(after.leader_id,b.playerId);assert.equal(after.members.length,1);
 assert.equal((await pool.query("SELECT state FROM lobbies WHERE id=$1",[room.body.id])).rows[0].state,'closed');

 const c=await service.auth.guest('Racer');
 const live=await request('POST','/v1/parties',c.accessToken,options);
 await pool.query("UPDATE lobbies SET state='playing' WHERE id=$1",[live.body.id]);
 const denied=await request('DELETE','/v1/account',c.accessToken,{confirm:'DELETE'});
 assert.equal(denied.status,409);assert.equal(denied.body.error,'LEAVE_MATCH_FIRST');
});

test('a deleted account releases its Apple identity so the same Apple ID starts fresh',async()=>{
 const a=await service.auth.guest('Linked');
 await pool.query("INSERT INTO apple_accounts(subject,player_id) VALUES('apple-subject-1',$1)",[a.playerId]);
 assert.equal((await pool.query("SELECT count(*)::int AS n FROM apple_accounts WHERE player_id=$1",[a.playerId])).rows[0].n,1);
 assert.equal((await request('DELETE','/v1/account',a.accessToken,{confirm:'DELETE'})).body.deleted,true);
 assert.equal((await pool.query("SELECT count(*)::int AS n FROM apple_accounts WHERE subject='apple-subject-1'")).rows[0].n,0,
   'The Apple subject must be free to link a new account.');
});

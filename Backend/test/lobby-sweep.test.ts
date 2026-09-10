import {before,beforeEach,after,test} from 'node:test';
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {Pool} from '../src/db.js';
import {migrate} from '../src/migrate.js';
import {createApp} from '../src/app.js';
const connectionString=process.env.TEST_DATABASE_URL;
assert.ok(connectionString);assert.equal(new URL(connectionString).pathname,'/circuit_backend_test');
const pool=new Pool({connectionString,max:8});let service:Awaited<ReturnType<typeof createApp>>;
const key=()=>randomBytes(32).toString('base64url');
const request=async(method:string,url:string,token?:string,payload?:unknown)=>{const r=await service.app.inject({method:method as 'GET',url,headers:token?{authorization:'Bearer '+token}:{},payload});return {status:r.statusCode,body:r.json()};};
before(async()=>{await migrate(pool);});
beforeEach(async()=>{if(service)await service.app.close();await pool.query('TRUNCATE players,lobbies,matches,events CASCADE');service=await createApp({pool,signingKey:key(),ticketKey:key(),servers:{}});});
after(async()=>{if(service)await service.app.close();await pool.end();});

test('a settled room releases an absent roster and closes, while a present roster keeps it',async()=>{
 const options={mode:'knockout',maxPlayers:8,playlist:[0],botFill:true,abilities:true};
 const a=await service.auth.guest('Stale');
 const stale=(await request('POST','/v1/parties',a.accessToken,options)).body;
 await pool.query("UPDATE lobbies SET state='finished',updated_at=now()-interval '6 minutes' WHERE id=$1",[stale.id]);
 await pool.query("UPDATE lobby_members SET last_seen=now()-interval '2 minutes' WHERE lobby_id=$1",[stale.id]);

 const b=await service.auth.guest('Present');
 const live=(await request('POST','/v1/parties',b.accessToken,options)).body;
 await pool.query("UPDATE lobbies SET state='finished',updated_at=now()-interval '6 minutes' WHERE id=$1",[live.id]);

 await service.lobbies.maintain();
 assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[stale.id])).rows[0].state,'closed');
 assert.equal((await pool.query('SELECT count(*)::int AS n FROM lobby_members WHERE lobby_id=$1',[stale.id])).rows[0].n,0);
 // Someone still heartbeating on the results screen must not have the room closed under them.
 assert.equal((await pool.query('SELECT state FROM lobbies WHERE id=$1',[live.id])).rows[0].state,'finished');
 assert.equal((await pool.query('SELECT count(*)::int AS n FROM lobby_members WHERE lobby_id=$1',[live.id])).rows[0].n,1);
});

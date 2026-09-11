import { after, before, beforeEach, test } from 'node:test';
import assert from 'node:assert/strict';
import { randomBytes, randomUUID } from 'node:crypto';
import { createLocalJWKSet, decodeJwt, exportJWK, generateKeyPair, SignJWT } from 'jose';
import { Pool } from '../src/db.js';
import { migrate } from '../src/migrate.js';
import { createApp } from '../src/app.js';
import { supabaseConfigFromEnv, type SupabaseConfig } from '../src/supabase-auth.js';

const connectionString=process.env.TEST_DATABASE_URL;
assert.ok(connectionString,'Set TEST_DATABASE_URL to a disposable PostgreSQL database.');
assert.equal(new URL(connectionString).pathname,'/circuit_backend_test');
const pool=new Pool({connectionString,max:12});
const key=()=>randomBytes(32).toString('base64url');
const PROJECT='https://stub.supabase.test', PUBLISHABLE='sb_publishable_local_test', SECRET='sb_secret_local_test';
let service:Awaited<ReturnType<typeof createApp>>;
let keys:Awaited<ReturnType<typeof generateKeyPair>>, rogue:Awaited<ReturnType<typeof generateKeyPair>>, jwks:ReturnType<typeof createLocalJWKSet>;
type Identity={provider:string,sub:string};
// The stub project: what GET /auth/v1/user would answer for each Supabase user id.
const users=new Map<string,{email:string,identities:Identity[]}>();
const calls:{method:string,path:string,auth?:string,apikey?:string}[]=[];
let adminFails=false;
const stubFetch:typeof fetch=async(input,init)=>{
  const url=new URL(input instanceof Request?input.url:String(input)), headers=new Headers(init?.headers), method=init?.method??'GET';
  calls.push({method,path:url.pathname+url.search,auth:headers.get('authorization')??undefined,apikey:headers.get('apikey')??undefined});
  if(url.origin!==PROJECT)return new Response('{}',{status:404});
  if(url.pathname==='/auth/v1/user'){
    if(headers.get('apikey')!==PUBLISHABLE)return new Response('{}',{status:401});
    let sub:string|undefined;try{sub=decodeJwt((headers.get('authorization')??'').replace(/^Bearer /,'')).sub;}catch{}
    const user=sub?users.get(sub):undefined;
    if(!user)return new Response('{}',{status:401});
    return Response.json({id:sub,aud:'authenticated',email:user.email,identities:user.identities.map(i=>({id:i.sub,user_id:sub,provider:i.provider,identity_data:{sub:i.sub,email:user.email}}))});
  }
  if(url.pathname==='/auth/v1/logout'&&method==='POST')return new Response(null,{status:204});
  if(url.pathname.startsWith('/auth/v1/admin/users/')&&method==='DELETE'){
    if(adminFails)return new Response('{}',{status:500});
    return headers.get('authorization')==='Bearer '+SECRET?Response.json({}):new Response('{}',{status:401});
  }
  return new Response('{}',{status:404});
};
let client='127.0.0.1';
const request=async(method:string,url:string,token?:string,payload?:unknown)=>{
  const response=await service.app.inject({method:method as 'GET',url,remoteAddress:client,headers:token?{authorization:'Bearer '+token}:{},payload});
  return {status:response.statusCode,body:response.json()};
};
const user=(provider:string,sub:string,email='courier@example.com')=>{const id=randomUUID();users.set(id,{email,identities:[{provider,sub}]});return id;};
async function mint(uid:string,claims:Record<string,unknown>={},privateKey=keys.privateKey) {
  const meta=users.get(uid);
  const jwt=new SignJWT({aud:'authenticated',role:'authenticated',email:meta?.email,session_id:randomUUID(),
    app_metadata:{provider:meta?.identities[0]?.provider,providers:meta?.identities.map(i=>i.provider)},...claims})
    .setProtectedHeader({alg:'ES256',kid:'local-supabase-test'}).setSubject(uid)
    .setIssuer(typeof claims.iss==='string'?claims.iss:PROJECT+'/auth/v1')
    .setExpirationTime(typeof claims.exp==='number'?claims.exp:'1h');
  return (typeof claims.iat==='number'?jwt.setIssuedAt(claims.iat):jwt.setIssuedAt()).sign(privateKey);
}
const signIn=(accessToken:string,bearer?:string,link?:boolean)=>request('POST','/v1/auth/supabase',bearer,link===undefined?{accessToken}:{accessToken,link});
const count=async(table:string)=>(await pool.query(`SELECT count(*)::int AS n FROM ${table}`)).rows[0].n as number;
const userCalls=()=>calls.filter(c=>c.path==='/auth/v1/user').length;
async function boot(supabase:Partial<SupabaseConfig>|null={}) {
  if(service)await service.app.close();
  service=await createApp({pool,signingKey:key(),ticketKey:key(),servers:{},
    supabase:supabase&&{url:PROJECT,publishableKey:PUBLISHABLE,keys:jwks,fetch:stubFetch,...supabase}});
}
before(async()=>{
  await migrate(pool);keys=await generateKeyPair('ES256');rogue=await generateKeyPair('ES256');
  jwks=createLocalJWKSet({keys:[{...await exportJWK(keys.publicKey),kid:'local-supabase-test',alg:'ES256'}]});
});
beforeEach(async()=>{
  await pool.query('TRUNCATE players,supabase_identities,provider_identities,lobbies,matches,events CASCADE');
  users.clear();calls.length=0;adminFails=false;client='127.0.0.1';await boot();
});
after(async()=>{if(service)await service.app.close();await pool.end();});

test('unconfigured Supabase fails closed and never falls back to a guest, while the rest of the service still works',async()=>{
  assert.equal(supabaseConfigFromEnv({}),undefined);
  assert.equal(supabaseConfigFromEnv({TC_SUPABASE_URL:'https://x.supabase.co'}),undefined,'Both URL and publishable key are required.');
  assert.deepEqual(supabaseConfigFromEnv({TC_SUPABASE_URL:'https://x.supabase.co/',TC_SUPABASE_PUBLISHABLE_KEY:'sb_publishable_x',TC_SUPABASE_SECRET_KEY:''}),
    {url:'https://x.supabase.co',publishableKey:'sb_publishable_x',secretKey:undefined});
  assert.throws(()=>supabaseConfigFromEnv({TC_SUPABASE_URL:'http://x.supabase.co',TC_SUPABASE_PUBLISHABLE_KEY:'k'}),/SUPABASE_URL_INVALID/);
  await boot(null);
  const uid=user('google','g-1');
  const denied=await signIn(await mint(uid));
  assert.equal(denied.status,503);assert.equal(denied.body.error,'SUPABASE_NOT_CONFIGURED');
  assert.equal(await count('players'),0,'Nothing may be created while sign-in is unconfigured.');
  assert.equal((await request('GET','/health')).status,200);
  const guest=await service.auth.guest('Legacy');
  assert.deepEqual((await request('GET','/v1/account',guest.accessToken)).body,{provider:'guest',providers:[],needsNickname:false,identityDeletionAvailable:false});
  assert.equal((await request('POST','/v1/auth/nickname',guest.accessToken,{name:'Renamed'})).body.error,'ALREADY_ONBOARDED');
  assert.deepEqual((await request('POST','/v1/auth/logout',guest.accessToken)).body,{loggedOut:true,identityRevoked:false});
  const leaver=await service.auth.guest('Leaver');
  const removed=await request('DELETE','/v1/account',leaver.accessToken,{confirm:'DELETE'});
  assert.equal(removed.status,200);
  assert.deepEqual(removed.body,{deleted:true,gameDataDeleted:true,identityRevoked:false,identityDeleted:false});
});

test('forged, wrong-issuer, wrong-audience, expired, stale and anonymous tokens are rejected without creating anything',async()=>{
  const uid=user('google','g-1'), now=Math.floor(Date.now()/1000);
  const attempts:[string,Promise<string>][]=[
    ['forged',mint(uid,{},rogue.privateKey)],
    ['issuer',mint(uid,{iss:'https://attacker.invalid/auth/v1'})],
    ['audience',mint(uid,{aud:'anon'})],
    ['expired',mint(uid,{iat:now-7200,exp:now-3600})],
    ['stale',mint(uid,{iat:now-15*60,exp:now+3000})],
    ['anonymous',mint(uid,{is_anonymous:true})],
  ];
  for(const [label,token] of attempts){
    const result=await signIn(await token);
    assert.equal(result.status,401,label);assert.equal(result.body.error,'SUPABASE_AUTH_FAILED',label);
  }
  const tampered=(await mint(uid)).split('.');tampered[1]=Buffer.from(JSON.stringify({...decodeJwt(await mint(uid)),sub:randomUUID()})).toString('base64url');
  assert.equal((await signIn(tampered.join('.'))).status,401,'Edited payload');
  assert.equal((await signIn('x'.repeat(31))).status,400);
  assert.equal((await signIn('x'.repeat(8193))).status,400);
  assert.equal((await request('POST','/v1/auth/supabase',undefined,{accessToken:await mint(uid),email:'me@example.com'})).status,400,'Unknown fields are refused.');
  assert.equal(calls.length,0,'An unverified token never reaches Supabase.');
  assert.equal(await count('players'),0);assert.equal(await count('supabase_identities'),0);
  // That was ten attempts from one address: the route is rate-limited like the other auth routes.
  const limited=await signIn(await mint(uid));
  assert.equal(limited.status,429);assert.equal(limited.body.error,'RATE_LIMITED');
  client='10.0.0.2';
  // A Supabase user whose only identity is not one of ours cannot get a player either.
  const emailUser=randomUUID();users.set(emailUser,{email:'mail@example.com',identities:[{provider:'email',sub:emailUser}]});
  assert.equal((await signIn(await mint(emailUser))).body.error,'PROVIDER_NOT_SUPPORTED');
  // A user Supabase does not vouch for (token signed by our key but unknown to /auth/v1/user) is refused.
  const ghost=randomUUID();
  assert.equal((await signIn(await mint(ghost))).body.error,'SUPABASE_AUTH_FAILED');
  assert.equal(await count('players'),0);
});

test('migration adopts native Apple links, and an Apple player keeps inventory, bolts and XP when arriving through Supabase',async()=>{
  // Re-run the real migration file against the pre-migration shape so the backfill itself is exercised.
  for(const sql of ['DROP TABLE supabase_identities,provider_identities','ALTER TABLE players DROP COLUMN onboarded',
    "DELETE FROM schema_migrations WHERE name='018_supabase_identities.sql'"])await pool.query(sql);
  const veteran=randomUUID();
  await pool.query("INSERT INTO players(id,name,bolts,xp) VALUES($1,'Veteran',1234,567)",[veteran]);
  await pool.query("INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,'paint_tangerine'),($1,'body_cloud'),($1,'body_mallow'),($1,'skin_picnic')",[veteran]);
  await pool.query("INSERT INTO equipment(player_id,slot,cosmetic_id) VALUES($1,'paint','paint_tangerine'),($1,'body','skin_picnic')",[veteran]);
  await pool.query("INSERT INTO apple_accounts(subject,player_id) VALUES('apple-veteran',$1)",[veteran]);
  await migrate(pool);
  assert.deepEqual((await pool.query('SELECT provider,subject,player_id FROM provider_identities')).rows,[{provider:'apple',subject:'apple-veteran',player_id:veteran}]);
  assert.equal((await pool.query('SELECT onboarded FROM players WHERE id=$1',[veteran])).rows[0].onboarded,true,'Existing players already chose a name.');

  const uid=user('apple','apple-veteran','veteran@privaterelay.appleid.com');
  const first=await signIn(await mint(uid));
  assert.equal(first.status,200);assert.equal(first.body.playerId,veteran);
  assert.equal(first.body.adopted,true);assert.equal(first.body.needsNickname,false);assert.equal(first.body.provider,'apple');
  const profile=(await request('GET','/v1/me',first.body.accessToken)).body;
  assert.equal(profile.name,'Veteran');assert.equal(profile.bolts,1234);assert.equal(profile.xp,567);
  assert.ok(profile.inventory.includes('skin_picnic')&&profile.inventory.includes('body_mallow'));
  assert.equal(profile.equipment.find((e:{slot:string})=>e.slot==='body').cosmetic_id,'skin_picnic');
  assert.deepEqual((await request('GET','/v1/account',first.body.accessToken)).body,{provider:'apple',providers:['apple'],needsNickname:false,identityDeletionAvailable:false});
  assert.equal(await count('players'),1);assert.equal(await count('supabase_identities'),1);
  // The second visit is the fast path: no identity lookup, same player.
  const again=await signIn(await mint(uid));
  assert.equal(again.body.playerId,veteran);assert.equal(again.body.adopted,false);assert.equal(userCalls(),1);

  // A native Apple link made after the migration ran has no provider_identities row yet and is adopted too.
  const late=await service.auth.guest('Late Linker');
  await pool.query('UPDATE players SET bolts=42 WHERE id=$1',[late.playerId]);
  await pool.query("INSERT INTO apple_accounts(subject,player_id) VALUES('apple-late',$1)",[late.playerId]);
  const adopted=await signIn(await mint(user('apple','apple-late')));
  assert.equal(adopted.body.playerId,late.playerId);assert.equal(adopted.body.adopted,true);
  assert.equal((await request('GET','/v1/me',adopted.body.accessToken)).body.bolts,42);
  assert.equal(await count('players'),2);
});

test('a brand-new user gets a fresh player, sets a nickname exactly once, and is recognised on return',async()=>{
  const uid=user('google','g-new');
  const first=await signIn(await mint(uid));
  assert.equal(first.status,200);
  assert.equal(first.body.needsNickname,true);assert.equal(first.body.adopted,false);assert.equal(first.body.provider,'google');
  assert.equal(typeof first.body.refreshToken,'string');assert.equal(first.body.expiresIn,900);
  assert.equal((await request('GET','/v1/me',first.body.accessToken)).body.name,'Rookie');
  const account=(await request('GET','/v1/account',first.body.accessToken)).body;
  assert.deepEqual(account,{provider:'google',providers:['google'],needsNickname:true,identityDeletionAvailable:false});
  assert.equal((await request('POST','/v1/auth/nickname',first.body.accessToken,{name:'<script>'})).status,400);
  assert.equal((await request('POST','/v1/auth/nickname',undefined,{name:'Parcel Pal'})).status,401);
  assert.deepEqual((await request('POST','/v1/auth/nickname',first.body.accessToken,{name:'Parcel Pal'})).body,{name:'Parcel Pal'});
  const second=await request('POST','/v1/auth/nickname',first.body.accessToken,{name:'Someone Else'});
  assert.equal(second.status,409);assert.equal(second.body.error,'ALREADY_ONBOARDED');
  assert.equal((await request('GET','/v1/me',first.body.accessToken)).body.name,'Parcel Pal');
  const back=await signIn(await mint(uid));
  assert.equal(back.body.playerId,first.body.playerId);assert.equal(back.body.needsNickname,false);
  assert.equal(userCalls(),1,'A known user is resolved without a lookup.');
  assert.equal(await count('players'),1);
});

test('guest link keeps progress, needs a valid bearer, and a player cannot be linked twice',async()=>{
  const guest=await service.auth.guest('Saved Courier');
  await pool.query('UPDATE players SET bolts=987,xp=654 WHERE id=$1',[guest.playerId]);
  const uid=user('google','g-link');
  assert.equal((await signIn(await mint(uid),undefined,true)).status,401,'link without a bearer is refused');
  assert.equal((await signIn(await mint(uid),'invalid',true)).status,401,'link with a bad bearer is refused');
  assert.equal(await count('players'),1,'A refused link creates nothing.');
  const linked=await signIn(await mint(uid),guest.accessToken,true);
  assert.equal(linked.status,200);assert.equal(linked.body.playerId,guest.playerId);
  assert.equal(linked.body.needsNickname,false,'A guest already chose a name.');assert.equal(linked.body.adopted,false);
  const profile=(await request('GET','/v1/me',linked.body.accessToken)).body;
  assert.equal(profile.name,'Saved Courier');assert.equal(profile.bolts,987);assert.equal(profile.xp,654);assert.ok(profile.inventory.includes('body_mallow'));
  assert.deepEqual((await request('GET','/v1/account',linked.body.accessToken)).body.providers,['google']);
  // The same guest cannot be handed to a second Supabase user, and the refused user gets no player.
  const other=user('google','g-other');
  const refused=await signIn(await mint(other),guest.accessToken,true);
  assert.equal(refused.status,409);assert.equal(refused.body.error,'ACCOUNT_ALREADY_LINKED');
  assert.equal(await count('players'),1);assert.equal(await count('supabase_identities'),1);
  // Without link, a bearer is ignored: the other user gets their own player and the guest is untouched.
  const separate=await signIn(await mint(other),guest.accessToken);
  assert.equal(separate.status,200);assert.notEqual(separate.body.playerId,guest.playerId);
  assert.equal((await pool.query('SELECT bolts FROM players WHERE id=$1',[guest.playerId])).rows[0].bolts,987);
  // A player that already holds a native Apple link is not a guest either.
  const apple=await service.auth.guest('Apple Person');
  await pool.query("INSERT INTO apple_accounts(subject,player_id) VALUES('apple-native',$1)",[apple.playerId]);
  assert.equal((await signIn(await mint(user('google','g-third')),apple.accessToken,true)).body.error,'ACCOUNT_ALREADY_LINKED');
  // An existing identity always wins over a link: the returning user loads their own record, never merges the guest.
  const fresh=await service.auth.guest('Fresh Guest');
  const returning=await signIn(await mint(uid),fresh.accessToken,true);
  assert.equal(returning.body.playerId,guest.playerId);
  assert.deepEqual((await request('GET','/v1/account',fresh.accessToken)).body.providers,[]);
});

test('concurrent first sign-ins for one Supabase user converge on a single player',async()=>{
  const uid=user('google','g-race');
  const tokens=await Promise.all([mint(uid),mint(uid),mint(uid)]);
  const answers=await Promise.all(tokens.map(t=>signIn(t)));
  assert.ok(answers.every(a=>a.status===200),JSON.stringify(answers.map(a=>a.body)));
  assert.equal(new Set(answers.map(a=>a.body.playerId)).size,1);
  assert.equal(await count('players'),1);assert.equal(await count('supabase_identities'),1);assert.equal(await count('provider_identities'),1);
  assert.equal(await count('sessions'),3,'Each sign-in still gets its own game session.');
  // Racing links of one guest by the same user also converge without a second player.
  const guest=await service.auth.guest('Racer');
  const linkUser=user('apple','apple-race');
  const links=await Promise.all([0,1].map(async()=>signIn(await mint(linkUser),guest.accessToken,true)));
  assert.ok(links.every(a=>a.status===200&&a.body.playerId===guest.playerId));
  assert.equal(await count('players'),2);
});

test('email is never an account key: two Supabase users sharing an email stay separate players',async()=>{
  const a=user('google','g-alpha','shared@example.com'), b=user('apple','apple-beta','shared@example.com');
  const first=await signIn(await mint(a)), second=await signIn(await mint(b));
  assert.equal(first.status,200);assert.equal(second.status,200);
  assert.notEqual(first.body.playerId,second.body.playerId);
  assert.equal(await count('players'),2);assert.equal(await count('supabase_identities'),2);
  // Nor does a matching email in a token ever attach to someone else's player.
  const impostor=user('google','g-impostor','shared@example.com');
  const third=await signIn(await mint(impostor,{email:'shared@example.com',user_metadata:{sub:'g-alpha',full_name:'Alpha'}}));
  assert.equal(third.status,200);assert.notEqual(third.body.playerId,first.body.playerId);
  assert.equal(await count('players'),3);
});

test('deletion revokes, purges game data, and only claims identity deletion when the secret key made it happen',async()=>{
  const uid=user('google','g-gone');
  const token=await mint(uid);
  const session=await signIn(token);
  await request('POST','/v1/auth/nickname',session.body.accessToken,{name:'Leaver'});
  assert.equal((await request('DELETE','/v1/account',session.body.accessToken,{confirm:'DELETE',supabaseAccessToken:'x'.repeat(31)})).status,400);
  const removed=await request('DELETE','/v1/account',session.body.accessToken,{confirm:'DELETE',supabaseAccessToken:token});
  assert.equal(removed.status,200);
  assert.deepEqual(removed.body,{deleted:true,gameDataDeleted:true,identityRevoked:true,identityDeleted:false});
  const logout=calls.find(c=>c.path==='/auth/v1/logout?scope=global');
  assert.ok(logout&&logout.method==='POST'&&logout.auth==='Bearer '+token&&logout.apikey===PUBLISHABLE,'Revocation uses the user\'s own token.');
  assert.ok(!calls.some(c=>c.path.startsWith('/auth/v1/admin/')),'No admin call without a secret key.');
  assert.equal((await request('GET','/v1/me',session.body.accessToken)).status,401);
  assert.equal((await request('POST','/v1/auth/refresh',undefined,{refreshToken:session.body.refreshToken})).status,401);
  for(const table of ['sessions','supabase_identities','provider_identities','inventory','equipment'])
    assert.equal((await pool.query(`SELECT count(*)::int AS n FROM ${table} WHERE player_id=$1`,[session.body.playerId])).rows[0].n,0,table+' must be purged');
  assert.equal((await pool.query('SELECT name FROM players WHERE id=$1',[session.body.playerId])).rows[0].name,'Deleted courier');
  // The identity still exists in Supabase, so the same person signing in again starts a fresh account.
  const again=await signIn(await mint(uid));
  assert.equal(again.status,200);assert.notEqual(again.body.playerId,session.body.playerId);assert.equal(again.body.needsNickname,true);

  // A token that is not this player's own is never forwarded, and a missing token is reported honestly.
  const stranger=user('google','g-stranger');
  const strangerToken=await mint(stranger);await signIn(strangerToken);
  calls.length=0;
  const partial=await request('DELETE','/v1/account',again.body.accessToken,{confirm:'DELETE',supabaseAccessToken:strangerToken});
  assert.deepEqual(partial.body,{deleted:true,gameDataDeleted:true,identityRevoked:false,identityDeleted:false});
  assert.equal(calls.length,0);

  // With the secret key the Supabase user is deleted after the game data, and the answer says so.
  await boot({secretKey:SECRET});
  const full=user('apple','apple-gone');
  const fullToken=await mint(full);
  const fullSession=await signIn(fullToken);
  assert.equal((await request('GET','/v1/account',fullSession.body.accessToken)).body.identityDeletionAvailable,true);
  calls.length=0;
  const complete=await request('DELETE','/v1/account',fullSession.body.accessToken,{confirm:'DELETE',supabaseAccessToken:fullToken});
  assert.deepEqual(complete.body,{deleted:true,gameDataDeleted:true,identityRevoked:true,identityDeleted:true});
  const admin=calls.find(c=>c.path==='/auth/v1/admin/users/'+full);
  assert.ok(admin&&admin.method==='DELETE'&&admin.auth==='Bearer '+SECRET);
  assert.ok(calls.findIndex(c=>c.path.startsWith('/auth/v1/logout'))<calls.indexOf(admin),'Revocation happens before deletion.');
  assert.equal(await count('supabase_identities'),1,'Only the deleted mapping is gone.');

  // If Supabase refuses the admin delete, the game data is still gone and the answer stays honest.
  const flaky=user('google','g-flaky');
  const flakySession=await signIn(await mint(flaky));
  adminFails=true;
  const honest=await request('DELETE','/v1/account',flakySession.body.accessToken,{confirm:'DELETE'});
  assert.deepEqual(honest.body,{deleted:true,gameDataDeleted:true,identityRevoked:false,identityDeleted:false});
  assert.equal((await request('GET','/v1/me',flakySession.body.accessToken)).status,401);
  // A legacy player with no Supabase mapping has nothing to delete upstream, even with the key.
  const legacy=await service.auth.guest('Legacy');
  assert.equal((await request('GET','/v1/account',legacy.accessToken)).body.identityDeletionAvailable,false);
  assert.equal((await request('DELETE','/v1/account',legacy.accessToken,{confirm:'DELETE'})).body.identityDeleted,false);
});

test('logout revokes the game session and the Supabase session when the token is offered',async()=>{
  const uid=user('google','g-logout');
  const token=await mint(uid);
  const session=await signIn(token);
  calls.length=0;
  const out=await request('POST','/v1/auth/logout',session.body.accessToken,{supabaseAccessToken:token});
  assert.deepEqual(out.body,{loggedOut:true,identityRevoked:true});
  assert.equal(calls[0]?.path,'/auth/v1/logout?scope=global');
  assert.equal((await request('GET','/v1/me',session.body.accessToken)).status,401);
  const next=await signIn(await mint(uid));
  assert.deepEqual((await request('POST','/v1/auth/logout',next.body.accessToken)).body,{loggedOut:true,identityRevoked:false});
  assert.equal((await request('POST','/v1/auth/logout',next.body.accessToken,{supabaseAccessToken:token})).status,401,'Logout is one-shot per session.');
});

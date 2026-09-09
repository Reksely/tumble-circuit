import { after, before, beforeEach, test } from 'node:test';
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';
import { createLocalJWKSet, exportJWK, generateKeyPair, SignJWT } from 'jose';
import { Pool } from '../src/db.js';
import { migrate } from '../src/migrate.js';
import { createApp } from '../src/app.js';
import { verifyAppleIdentity } from '../src/apple-auth.js';

const connectionString=process.env.TEST_DATABASE_URL;
assert.ok(connectionString,'Set TEST_DATABASE_URL to a disposable PostgreSQL database.');
assert.equal(new URL(connectionString).pathname,'/circuit_backend_test');
const pool=new Pool({connectionString,max:12});
const key=()=>randomBytes(32).toString('base64url');
let service:Awaited<ReturnType<typeof createApp>>;
let keys:Awaited<ReturnType<typeof generateKeyPair>>, jwks:ReturnType<typeof createLocalJWKSet>;
const request=async(method:string,url:string,token?:string,payload?:unknown)=>{
  const response=await service.app.inject({method:method as 'GET',url,headers:token?{authorization:'Bearer '+token}:{},payload});
  return {status:response.statusCode,body:response.json()};
};
const challenge=(token?:string)=>request('POST','/v1/auth/apple/challenge',token,{});
async function appleToken(nonce:string,sub='apple-person',claims:Record<string,unknown>={}) {
  return new SignJWT({nonce,...claims}).setSubject(sub).setProtectedHeader({alg:'RS256',kid:'local-apple-test'})
    .setIssuer(typeof claims.iss==='string'?claims.iss:'https://appleid.apple.com')
    .setAudience(typeof claims.aud==='string'?claims.aud:'com.courierclub.tumblecircuit')
    .setIssuedAt().setExpirationTime(typeof claims.exp==='number'?claims.exp:'5m').sign(keys.privateKey);
}
async function login(nonce:string,id:string,sub='apple-person',claims:Record<string,unknown>={}) {
  return request('POST','/v1/auth/apple',undefined,{challengeId:id,identityToken:await appleToken(nonce,sub,claims)});
}
before(async()=>{
  await migrate(pool);keys=await generateKeyPair('RS256');
  jwks=createLocalJWKSet({keys:[{...await exportJWK(keys.publicKey),kid:'local-apple-test',alg:'RS256'}]});
});
beforeEach(async()=>{
  if(service)await service.app.close();
  await pool.query('TRUNCATE players,lobbies,matches,events CASCADE');
  service=await createApp({pool,signingKey:key(),ticketKey:key(),servers:{},appleVerifier:(token,nonceHash)=>verifyAppleIdentity(token,nonceHash,jwks)});
});
after(async()=>{if(service)await service.app.close();await pool.end();});

test('Apple login links guest progress, preserves inventory, and recovers the same account',async()=>{
  const guest=await service.auth.guest('Saved Courier');
  await pool.query('UPDATE players SET bolts=987,xp=654 WHERE id=$1',[guest.playerId]);
  assert.equal((await request('GET','/v1/account',guest.accessToken)).body.provider,'guest');
  const c=(await challenge(guest.accessToken)).body;
  const first=await login(c.nonce,c.challengeId);assert.equal(first.status,200);assert.equal(first.body.playerId,guest.playerId);
  assert.equal((await request('GET','/v1/account',first.body.accessToken)).body.provider,'apple');
  const profile=(await request('GET','/v1/me',first.body.accessToken)).body;
  assert.equal(profile.name,'Saved Courier');assert.equal(profile.bolts,987);assert.equal(profile.xp,654);assert.ok(profile.inventory.includes('body_mallow'));
  const recovery=(await challenge()).body;
  const recovered=await login(recovery.nonce,recovery.challengeId);assert.equal(recovered.status,200);assert.equal(recovered.body.playerId,guest.playerId);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM players')).rows[0].n,1);
});

test('Apple challenge is one-use, expires, and malformed auth cannot create a linking challenge',async()=>{
  assert.equal((await request('POST','/v1/auth/apple/challenge','invalid',{})).status,401);
  assert.equal((await request('GET','/v1/account')).status,401);
  const c=(await challenge()).body;
  assert.equal((await login('wrong-nonce',c.challengeId)).status,401);
  assert.equal((await login(c.nonce,c.challengeId)).status,401,'Invalid-token attempt consumed the challenge');
  const expired=(await challenge()).body;
  await pool.query("UPDATE apple_auth_challenges SET expires_at=now()-interval '1 second' WHERE id=$1",[expired.challengeId]);
  assert.equal((await login(expired.nonce,expired.challengeId)).status,401);
  const replay=(await challenge()).body;
  const token=await appleToken(replay.nonce);
  const answers=await Promise.all([0,1].map(()=>request('POST','/v1/auth/apple',undefined,{challengeId:replay.challengeId,identityToken:token})));
  assert.deepEqual(answers.map(a=>a.status).sort(),[200,401]);
});

test('Apple tokens enforce audience, issuer, expiration, signature, and payload bounds',async()=>{
  for(const claims of [{aud:'another.app'},{iss:'https://attacker.invalid'},{exp:1}]) {
    const c=(await challenge()).body;const result=await login(c.nonce,c.challengeId,'apple-person',claims);
    assert.equal(result.status,401);assert.equal(result.body.error,'APPLE_AUTH_FAILED');
  }
  const c=(await challenge()).body;
  const invalid=(await appleToken(c.nonce)).split('.');invalid[2]='A'.repeat(invalid[2].length);
  assert.equal((await request('POST','/v1/auth/apple',undefined,{challengeId:c.challengeId,identityToken:invalid.join('.')})).status,401);
  assert.equal((await request('POST','/v1/auth/apple',undefined,{challengeId:c.challengeId,identityToken:'x'.repeat(8193)})).status,400);
  assert.equal((await request('POST','/v1/auth/apple/challenge',undefined,{playerId:'untrusted'})).status,400);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM players')).rows[0].n,0);
});

test('Concurrent first Apple logins create one identity and account',async()=>{
  const challenges=await Promise.all([challenge(),challenge()]);
  const answers=await Promise.all(challenges.map(c=>login(c.body.nonce,c.body.challengeId)));
  assert.ok(answers.every(a=>a.status===200));assert.equal(answers[0].body.playerId,answers[1].body.playerId);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM players')).rows[0].n,1);
  assert.equal((await pool.query('SELECT count(*)::int AS n FROM apple_accounts')).rows[0].n,1);
});

test('Guest cannot be relinked to another Apple identity; existing identity login does not merge guests',async()=>{
  const guest=await service.auth.guest('Original');
  const challenges=await Promise.all([challenge(guest.accessToken),challenge(guest.accessToken)]);
  const answers=await Promise.all(challenges.map((c,i)=>login(c.body.nonce,c.body.challengeId,'person-'+i)));
  assert.deepEqual(answers.map(a=>a.status).sort(),[200,409]);
  const linked=(await pool.query('SELECT subject FROM apple_accounts WHERE player_id=$1',[guest.playerId])).rows[0].subject;
  const other=await service.auth.guest('Other progress');
  await pool.query('UPDATE players SET bolts=777 WHERE id=$1',[other.playerId]);
  const c=(await challenge(other.accessToken)).body;
  assert.equal((await login(c.nonce,c.challengeId,linked)).body.playerId,guest.playerId);
  assert.equal((await pool.query('SELECT bolts FROM players WHERE id=$1',[other.playerId])).rows[0].bolts,777);
  assert.equal((await request('GET','/v1/account',other.accessToken)).body.provider,'guest');
});

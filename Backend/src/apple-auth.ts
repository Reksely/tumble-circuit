import { randomBytes, randomUUID } from 'node:crypto';
import { createRemoteJWKSet, jwtVerify, type JWTVerifyGetKey } from 'jose';
import type pg from 'pg';
import { Auth, digest } from './auth.js';
import { ensure, Fault, transaction } from './db.js';

const appleKeys = createRemoteJWKSet(new URL('https://appleid.apple.com/auth/keys'), { timeoutDuration: 5000 });
export type AppleVerifier = (token: string, nonceHash: string) => Promise<string>;

// A key resolver is injectable for local signed-token tests only; production uses
// Apple's fixed HTTPS JWKS URL and never trusts a key URL supplied by a token.
export async function verifyAppleIdentity(token: string, nonceHash: string, keys: JWTVerifyGetKey = appleKeys) {
  try {
    const { payload } = await jwtVerify(token, keys, {
      issuer: 'https://appleid.apple.com', audience: 'com.courierclub.tumblecircuit',
      algorithms: ['RS256'], requiredClaims: ['sub','exp','iat','nonce'], maxTokenAge: '10m'
    });
    ensure(typeof payload.sub === 'string' && payload.sub.length > 0 && payload.sub.length <= 255 &&
      typeof payload.nonce === 'string' && digest(payload.nonce) === nonceHash, 401, 'APPLE_AUTH_FAILED');
    return payload.sub;
  } catch { throw new Fault(401, 'APPLE_AUTH_FAILED'); }
}

export class AppleAuth {
  constructor(readonly pool: pg.Pool, readonly auth: Auth, readonly verify: AppleVerifier = verifyAppleIdentity) {}
  async challenge(player?: string) {
    const challengeId=randomUUID(), nonce=randomBytes(32).toString('base64url');
    await this.pool.query('DELETE FROM apple_auth_challenges WHERE expires_at<=now()');
    await this.pool.query("INSERT INTO apple_auth_challenges(id,nonce_hash,player_id,expires_at) VALUES($1,$2,$3,now()+interval '5 minutes')",
      [challengeId,digest(nonce),player??null]);
    return {challengeId,nonce};
  }
  async login(challengeId: string, identityToken: string) {
    // Consume atomically before any verification/session creation. Invalid tokens
    // also require a fresh challenge, and concurrent submissions cannot replay it.
    const {rows}=await this.pool.query('DELETE FROM apple_auth_challenges WHERE id=$1 AND expires_at>now() RETURNING nonce_hash,player_id',[challengeId]);
    ensure(rows[0],401,'APPLE_AUTH_FAILED');
    const subject=await this.verify(identityToken,rows[0].nonce_hash);
    return transaction(this.pool,async db=>{
      await db.query('SELECT pg_advisory_xact_lock(hashtextextended($1,0))',['apple:'+subject]);
      const existing=await db.query('SELECT player_id FROM apple_accounts WHERE subject=$1',[subject]);
      if(existing.rows[0])return this.auth.issue(db,existing.rows[0].player_id);
      let player=rows[0].player_id as string|null;
      if(player) {
        // Lock the guest as well: two different Apple IDs cannot both link it.
        const owner=await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
        ensure(owner.rowCount,401,'APPLE_AUTH_FAILED');
        const linked=await db.query('SELECT 1 FROM apple_accounts WHERE player_id=$1',[player]);
        ensure(!linked.rowCount,409,'APPLE_ACCOUNT_ALREADY_LINKED');
      } else player=await this.auth.createGuest(db,'Rookie');
      await db.query('INSERT INTO apple_accounts(subject,player_id) VALUES($1,$2)',[subject,player]);
      return this.auth.issue(db,player);
    });
  }
  async account(player: string) {
    const linked=await this.pool.query('SELECT 1 FROM apple_accounts WHERE player_id=$1',[player]);
    return {provider:linked.rowCount?'apple':'guest'};
  }
}

import type { FastifyInstance, FastifyRequest } from 'fastify';
import { createRemoteJWKSet, jwtVerify, type JWTVerifyGetKey } from 'jose';
import type pg from 'pg';
import { z } from 'zod';
import type { Account } from './account.js';
import type { Auth } from './auth.js';
import { ensure, Fault, transaction, type DB } from './db.js';

export type Provider = 'apple' | 'google';
const providers: readonly Provider[] = ['apple', 'google'];
const isProvider = (value: unknown): value is Provider => providers.includes(value as Provider);
export interface Identity { provider: Provider; subject: string }
export interface SupabaseConfig {
  url: string; publishableKey: string; secretKey?: string;
  // Injectable for local signed-token tests only; production always uses the project's JWKS URL
  // and the global fetch, and never trusts a key URL carried by a token.
  keys?: JWTVerifyGetKey; fetch?: typeof fetch;
}
export function supabaseConfigFromEnv(env: NodeJS.ProcessEnv = process.env): SupabaseConfig | undefined {
  const url = env.TC_SUPABASE_URL?.replace(/\/+$/, ''), publishableKey = env.TC_SUPABASE_PUBLISHABLE_KEY;
  if (!url || !publishableKey) return undefined;
  ensure(/^https:\/\/[a-z0-9.-]+$/i.test(url), 500, 'SUPABASE_URL_INVALID');
  return { url, publishableKey, secretKey: env.TC_SUPABASE_SECRET_KEY || undefined };
}

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const subject = z.string().min(1).max(255);
// Only the fields we act on; Supabase returns far more and may add fields at any time.
const userResponse = z.object({ id: z.string(), identities: z.array(z.object({
  provider: z.string(), id: subject.optional(), identity_data: z.object({ sub: subject.optional() }).optional() })).default([]) });

export class SupabaseAuth {
  private readonly keys?: JWTVerifyGetKey;
  private readonly fetch: typeof fetch;
  constructor(readonly pool: pg.Pool, readonly auth: Auth, readonly account: Account, readonly config?: SupabaseConfig) {
    this.fetch = config?.fetch ?? fetch;
    if (config) this.keys = config.keys ?? createRemoteJWKSet(new URL(config.url + '/auth/v1/.well-known/jwks.json'), { timeoutDuration: 5000 });
  }
  get configured() { return !!this.config; }
  private ready() { ensure(this.config && this.keys, 503, 'SUPABASE_NOT_CONFIGURED'); return { ...this.config, keys: this.keys }; }
  // Sign-in demands a fresh token; revocation accepts anything unexpired so a logout is honoured
  // for as long as the token itself is valid.
  async verify(token: string, maxTokenAge?: string) {
    const c = this.ready();
    try {
      const { payload } = await jwtVerify(token, c.keys, { issuer: c.url + '/auth/v1', audience: 'authenticated',
        algorithms: ['ES256', 'RS256'], requiredClaims: ['sub', 'exp', 'iat'], maxTokenAge });
      // An anonymous Supabase session is not a provider sign-in; accepting one would be a guest by another name.
      ensure(typeof payload.sub === 'string' && uuid.test(payload.sub) && payload.is_anonymous !== true, 401, 'SUPABASE_AUTH_FAILED');
      const meta = payload.app_metadata;
      const hinted = meta && typeof meta === 'object' && 'provider' in meta ? meta.provider : undefined;
      return { uid: payload.sub.toLowerCase(), provider: isProvider(hinted) ? hinted : undefined };
    } catch { throw new Fault(401, 'SUPABASE_AUTH_FAILED'); }
  }
  private async call(path: string, init: RequestInit & { headers: Record<string, string> }) {
    const c = this.ready();
    try { return await this.fetch(c.url + path, { ...init, signal: AbortSignal.timeout(5000) }); }
    catch { throw new Fault(502, 'SUPABASE_UNAVAILABLE'); }
  }
  // The provider subject is not in the JWT. Supabase answers this call to our server directly, so
  // the identities are trusted; nothing in the request body ever contributes to them.
  async identities(token: string, uid: string): Promise<Identity[]> {
    const c = this.ready();
    const response = await this.call('/auth/v1/user', { headers: { authorization: 'Bearer ' + token, apikey: c.publishableKey } });
    ensure(response.status !== 401 && response.status !== 403, 401, 'SUPABASE_AUTH_FAILED');
    ensure(response.ok, 502, 'SUPABASE_UNAVAILABLE');
    const user = userResponse.safeParse(await response.json().catch(() => null));
    ensure(user.success, 502, 'SUPABASE_UNAVAILABLE');
    ensure(user.data.id.toLowerCase() === uid, 401, 'SUPABASE_AUTH_FAILED');
    const found: Identity[] = [];
    for (const i of user.data.identities) {
      const sub = i.identity_data?.sub ?? i.id;
      if (isProvider(i.provider) && sub && !found.some(f => f.provider === i.provider)) found.push({ provider: i.provider, subject: sub });
    }
    return found;
  }
  // Native Apple links made after the migration live only in apple_accounts, so that table stays a
  // fallback source of ownership until the legacy route is retired.
  private async owner(db: DB, identity: Identity) {
    const linked = await db.query('SELECT player_id FROM provider_identities WHERE provider=$1 AND subject=$2', [identity.provider, identity.subject]);
    if (linked.rows[0]) return linked.rows[0].player_id as string;
    if (identity.provider !== 'apple') return undefined;
    const apple = await db.query('SELECT player_id FROM apple_accounts WHERE subject=$1', [identity.subject]);
    return apple.rows[0]?.player_id as string | undefined;
  }
  async providers(db: DB, player: string): Promise<Provider[]> {
    const { rows } = await db.query(`SELECT provider FROM provider_identities WHERE player_id=$1
      UNION SELECT 'apple' FROM apple_accounts WHERE player_id=$1 ORDER BY 1`, [player]);
    return rows.map(r => r.provider);
  }
  async signIn(token: string, link?: string) {
    const { uid, provider: hinted } = await this.verify(token, '10m');
    // The fast path needs no network. The identity lookup happens outside the transaction so the
    // advisory lock is never held across a network round trip.
    const known = await this.pool.query('SELECT 1 FROM supabase_identities WHERE supabase_user_id=$1', [uid]);
    const identities = known.rowCount ? [] : await this.identities(token, uid);
    if (!known.rowCount) ensure(identities.length, 403, 'PROVIDER_NOT_SUPPORTED');
    return transaction(this.pool, async db => {
      await db.query('SELECT pg_advisory_xact_lock(hashtextextended($1,0))', ['supabase:' + uid]);
      const mapped = await db.query('SELECT player_id FROM supabase_identities WHERE supabase_user_id=$1', [uid]);
      let player = mapped.rows[0]?.player_id as string | undefined, adopted = false;
      if (!player) {
        // A mapping that vanished between the fast check and the lock was a concurrent deletion;
        // fail closed rather than resolve without trusted identities.
        ensure(identities.length, 401, 'SUPABASE_AUTH_FAILED');
        for (const identity of identities) if ((player = await this.owner(db, identity))) break;
        if (player) {
          const row = await db.query('SELECT deleted_at FROM players WHERE id=$1 FOR UPDATE', [player]);
          ensure(row.rows[0] && !row.rows[0].deleted_at, 401, 'SUPABASE_AUTH_FAILED');
          ensure(!(await db.query('SELECT 1 FROM supabase_identities WHERE player_id=$1', [player])).rowCount, 409, 'ACCOUNT_ALREADY_LINKED');
          adopted = true;
        } else if (link) {
          // Lock the guest: two different Supabase users cannot both take it.
          const row = await db.query('SELECT deleted_at FROM players WHERE id=$1 FOR UPDATE', [link]);
          ensure(row.rows[0] && !row.rows[0].deleted_at, 401, 'INVALID_SESSION');
          const taken = await db.query(`SELECT 1 FROM supabase_identities WHERE player_id=$1
            UNION ALL SELECT 1 FROM provider_identities WHERE player_id=$1 UNION ALL SELECT 1 FROM apple_accounts WHERE player_id=$1`, [link]);
          ensure(!taken.rowCount, 409, 'ACCOUNT_ALREADY_LINKED');
          player = link;
        } else player = await this.auth.createPlayer(db, 'Rookie', false);
        await db.query('INSERT INTO supabase_identities(supabase_user_id,player_id) VALUES($1,$2)', [uid, player]);
        // Secondary identities that already belong to someone else stay where they are; the
        // Supabase mapping above is what this user resolves through from now on.
        for (const i of identities)
          await db.query('INSERT INTO provider_identities(provider,subject,player_id) VALUES($1,$2,$3) ON CONFLICT DO NOTHING', [i.provider, i.subject, player]);
      }
      const state = await db.query('SELECT onboarded FROM players WHERE id=$1 AND deleted_at IS NULL', [player]);
      ensure(state.rows[0], 401, 'SUPABASE_AUTH_FAILED');
      const linked = await this.providers(db, player);
      return { ...(await this.auth.issue(db, player)), provider: hinted ?? linked[0] ?? 'supabase', needsNickname: !state.rows[0].onboarded, adopted };
    });
  }
  async nickname(player: string, name: string) {
    const { rows } = await this.pool.query('UPDATE players SET name=$2,onboarded=true WHERE id=$1 AND NOT onboarded AND deleted_at IS NULL RETURNING name', [player, name]);
    ensure(rows[0], 409, 'ALREADY_ONBOARDED');
    return { name: rows[0].name as string };
  }
  async summary(player: string) {
    const state = await this.pool.query('SELECT onboarded,(SELECT supabase_user_id FROM supabase_identities WHERE player_id=id) AS uid FROM players WHERE id=$1', [player]);
    ensure(state.rows[0], 404, 'PLAYER_NOT_FOUND');
    const linked = await this.providers(this.pool, player);
    return { provider: linked[0] ?? 'guest', providers: linked, needsNickname: !state.rows[0].onboarded,
      identityDeletionAvailable: !!(this.config?.secretKey && state.rows[0].uid) };
  }
  // Best effort, never throws: a logout must succeed even when Supabase is down. Only a token that
  // belongs to this player's own Supabase user is forwarded, so the route cannot proxy for others.
  async revoke(player: string, token?: string) {
    if (!token || !this.configured) return false;
    try {
      const { uid } = await this.verify(token);
      const own = await this.pool.query('SELECT 1 FROM supabase_identities WHERE supabase_user_id=$1 AND player_id=$2', [uid, player]);
      if (!own.rowCount) return false;
      const c = this.ready();
      return (await this.call('/auth/v1/logout?scope=global', { method: 'POST', headers: { authorization: 'Bearer ' + token, apikey: c.publishableKey } })).ok;
    } catch { return false; }
  }
  private async adminDelete(uid: string) {
    const secret = this.config?.secretKey;
    if (!secret) return false;
    try {
      const response = await this.call('/auth/v1/admin/users/' + uid, { method: 'DELETE', headers: { authorization: 'Bearer ' + secret, apikey: secret } });
      return response.ok || response.status === 404;
    } catch { return false; }
  }
  // Order matters and the answer must be honest: revoke while the mapping still exists, remove the
  // game data, then delete the Supabase user only if a secret key allows it. Each flag reports only
  // what actually happened; the client must never present a partial deletion as complete.
  async deleteAccount(player: string, token?: string) {
    const mapping = await this.pool.query('SELECT supabase_user_id FROM supabase_identities WHERE player_id=$1', [player]);
    const uid = mapping.rows[0]?.supabase_user_id as string | undefined;
    const identityRevoked = await this.revoke(player, token);
    const removed = await this.account.remove(player);
    const identityDeleted = uid ? await this.adminDelete(uid) : false;
    return { ...removed, gameDataDeleted: true, identityRevoked, identityDeleted };
  }
}

const supabaseToken = z.string().min(32).max(8192);
export function registerSupabaseAuth(app: FastifyInstance, supabase: SupabaseAuth, name: z.ZodType<string>,
  identity: (r: FastifyRequest) => Promise<{ id: string; sessionId: string }>) {
  app.post('/v1/auth/supabase', { config: { rateLimit: { max: 10, timeWindow: '1 minute' } } }, async r => {
    const b = z.object({ accessToken: supabaseToken, link: z.boolean().optional() }).strict().parse(r.body);
    // A link is only honoured with a valid game bearer; a stale one is refused rather than silently
    // creating a second player and stranding the guest's progress.
    return supabase.signIn(b.accessToken, b.link ? (await identity(r)).id : undefined);
  });
  app.post('/v1/auth/nickname', { config: { rateLimit: { max: 10, timeWindow: '1 minute' } } }, async r =>
    supabase.nickname((await identity(r)).id, z.object({ name }).strict().parse(r.body).name));
  app.get('/v1/account', async r => supabase.summary((await identity(r)).id));
  app.post('/v1/auth/logout', async r => {
    const user = await identity(r), b = z.object({ supabaseAccessToken: supabaseToken.optional() }).strict().parse(r.body ?? {});
    await supabase.pool.query('UPDATE sessions SET revoked=true WHERE id=$1', [user.sessionId]);
    return { loggedOut: true, identityRevoked: await supabase.revoke(user.id, b.supabaseAccessToken) };
  });
  // The typed confirmation is the server-side record that a human agreed to this.
  app.delete('/v1/account', async r => {
    const user = await identity(r);
    const b = z.object({ confirm: z.literal('DELETE'), supabaseAccessToken: supabaseToken.optional() }).strict().parse(r.body ?? {});
    return supabase.deleteAccount(user.id, b.supabaseAccessToken);
  });
}

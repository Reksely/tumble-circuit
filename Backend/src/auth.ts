import { createHash, randomBytes, randomUUID } from 'node:crypto';
import { jwtVerify, SignJWT } from 'jose';
import type pg from 'pg';
import { ensure, Fault, transaction, type DB } from './db.js';

export const digest = (value: string) => createHash('sha256').update(value).digest('hex');
export class Auth {
  readonly key: Uint8Array;
  readonly ticketKey: Uint8Array;
  constructor(readonly pool: pg.Pool, secret: string, ticketSecret: string) {
    ensure(Buffer.byteLength(secret) >= 32, 500, 'SIGNING_KEY_TOO_SHORT');
    this.key = new TextEncoder().encode(secret);
    ensure(Buffer.byteLength(ticketSecret) >= 32 && ticketSecret !== secret, 500, 'SEPARATE_TICKET_KEY_REQUIRED');
    this.ticketKey = new TextEncoder().encode(ticketSecret);
  }
  async guest(name: string) {
    return transaction(this.pool, async db => {
      const id = await this.createGuest(db, name);
      return this.issue(db, id);
    });
  }
  async createGuest(db: DB, name: string) { return this.createPlayer(db, name, true); }
  // A provider sign-in starts un-onboarded so the client runs the nickname step exactly once.
  async createPlayer(db: DB, name: string, onboarded: boolean) {
    const id = randomUUID();
    await db.query('INSERT INTO players(id,name,onboarded) VALUES($1,$2,$3)', [id, name, onboarded]);
    await db.query("INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,'paint_tangerine'),($1,'body_cloud'),($1,'body_mallow')", [id]);
    await db.query("INSERT INTO equipment(player_id,slot,cosmetic_id) VALUES($1,'paint','paint_tangerine'),($1,'body','body_cloud')", [id]);
    return id;
  }
  async issue(db: DB, playerId: string, sessionId = randomUUID()) {
    const refreshToken = randomBytes(32).toString('base64url');
    await db.query(`INSERT INTO sessions(id,player_id,refresh_hash,expires_at) VALUES($1,$2,$3,now()+interval '30 days')
      ON CONFLICT(id) DO UPDATE SET refresh_hash=EXCLUDED.refresh_hash,expires_at=EXCLUDED.expires_at`,
      [sessionId, playerId, digest(refreshToken)]);
    const accessToken = await new SignJWT({ sid: sessionId }).setProtectedHeader({ alg: 'HS256' })
      .setSubject(playerId).setIssuer('tumble-circuit').setAudience('game-api').setIssuedAt().setExpirationTime('15m').sign(this.key);
    return { playerId, accessToken, refreshToken, expiresIn: 900 };
  }
  async refresh(refreshToken: string) {
    return transaction(this.pool, async db => {
      const { rows } = await db.query('SELECT * FROM sessions WHERE refresh_hash=$1 AND NOT revoked AND expires_at>now() FOR UPDATE', [digest(refreshToken)]);
      ensure(rows[0], 401, 'SESSION_EXPIRED');
      return this.issue(db, rows[0].player_id, rows[0].id);
    });
  }
  async verify(header?: string) {
    ensure(typeof header === 'string' && header.startsWith('Bearer '), 401, 'AUTH_REQUIRED');
    try {
      const { payload } = await jwtVerify(header.slice(7), this.key, { issuer: 'tumble-circuit', audience: 'game-api', algorithms: ['HS256'] });
      ensure(typeof payload.sub === 'string' && typeof payload.sid === 'string', 401, 'INVALID_SESSION');
      const result = await this.pool.query('SELECT 1 FROM sessions WHERE id=$1 AND player_id=$2 AND NOT revoked AND expires_at>now()', [payload.sid, payload.sub]);
      ensure(result.rowCount, 401, 'SESSION_EXPIRED');
      return { id: payload.sub, sessionId: payload.sid };
    } catch (error) {
      if (error instanceof Fault) throw error;
      // Database outages are operational failures, not invalid credentials.
      if (error && typeof error === 'object' && 'code' in error && String(error.code).startsWith('ERR_J')) throw new Fault(401, 'INVALID_TOKEN');
      throw error;
    }
  }
  async verifyTicket(token: string, matchId: string, serverId: string) {
    try {
      const { payload } = await jwtVerify(token, this.ticketKey, { issuer: 'tumble-circuit', audience: 'game-server:' + serverId, algorithms: ['HS256'] });
      ensure(payload.matchId === matchId && typeof payload.sub === 'string' && typeof payload.jti === 'string', 401, 'INVALID_MATCH_TICKET');
      return { playerId: payload.sub, ticketId: payload.jti };
    } catch { throw new Fault(401, 'INVALID_MATCH_TICKET'); }
  }
  async ticket(playerId: string, matchId: string, serverId: string) {
    return new SignJWT({ matchId }).setProtectedHeader({ alg: 'HS256' }).setSubject(playerId)
      .setIssuer('tumble-circuit').setAudience('game-server:' + serverId).setJti(randomUUID())
      .setIssuedAt().setExpirationTime('60s').sign(this.ticketKey);
  }
}

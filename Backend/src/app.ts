import Fastify, { type FastifyRequest } from 'fastify';
import rateLimit from '@fastify/rate-limit';
import { timingSafeEqual } from 'node:crypto';
import { z } from 'zod';
import type pg from 'pg';
import { Auth } from './auth.js';
import { AppleAuth, type AppleVerifier } from './apple-auth.js';
import { ensure, Fault } from './db.js';
import { Progression } from './progression.js';
import { Lobbies } from './lobbies.js';
import { Social } from './social.js';
import { Matches } from './matches.js';
import { Rewards } from './rewards.js';
import { Clans, registerClans } from './clans.js';
import { registerRewardActions } from './reward-actions.js';
import { Account } from './account.js';
import { registerSupabaseAuth, SupabaseAuth, supabaseConfigFromEnv, type SupabaseConfig } from './supabase-auth.js';
import { releasedMapCount, rotationView } from './playlists.js';

// supabase: undefined reads TC_SUPABASE_* from the environment; null is explicitly unconfigured.
export interface Config { pool: pg.Pool; signingKey: string; ticketKey: string; servers: Record<string,string>; adminKey?: string; logger?: boolean; appleVerifier?: AppleVerifier; queueAnyMode?: boolean; supabase?: SupabaseConfig|null }
const uuid = z.string().uuid().transform(value=>value.toLowerCase());
const id = z.string().regex(/^[a-z0-9_]{1,40}$/);
const lobbyOptions = z.object({ mode: z.enum(['knockout','grand_prix','teams','endless']), maxPlayers: z.number().int().min(2).max(32),
  playlist: z.array(z.number().int().min(0).max(releasedMapCount-1)).min(1).max(10), mapPools: z.array(z.object({maps:z.array(z.number().int().min(0).max(releasedMapCount-1)).min(1).max(releasedMapCount)}).strict()).max(10).optional(), botFill: z.boolean(), abilities: z.boolean(),teamCount:z.number().int().min(2).max(6).default(2) }).strict();
const name = z.string().trim().min(2).max(20).regex(/^[\p{L}\p{N} _-]+$/u);
function secretMatches(value: string, expected: string) {
  const a = Buffer.from(value), b = Buffer.from(expected); return a.length === b.length && timingSafeEqual(a,b);
}
export async function createApp(c: Config) {
  const app = Fastify({ logger: c.logger ? { redact: ['req.headers.authorization','req.body','res.headers'] } : false,
    bodyLimit: 32768, requestTimeout: 15000, trustProxy: false });
  const auth = new Auth(c.pool, c.signingKey, c.ticketKey), progression = new Progression(c.pool), lobbies = new Lobbies(c.pool,c.queueAnyMode), matches = new Matches(c.pool, auth);
  const social = new Social(c.pool,lobbies);
  const rewards = new Rewards(c.pool);
  const apple = new AppleAuth(c.pool,auth,c.appleVerifier);
  const supabase = new SupabaseAuth(c.pool,auth,new Account(c.pool),c.supabase===undefined?supabaseConfigFromEnv():c.supabase??undefined);
  const identities = new WeakMap<FastifyRequest,ReturnType<Auth['verify']>>();
  const identity = (r: FastifyRequest) => {
    let value = identities.get(r);
    if (!value) { value = auth.verify(r.headers.authorization); identities.set(r,value); }
    return value;
  };
  await app.register(rateLimit, { max: 180, timeWindow: '1 minute', keyGenerator: async r => {
    if (r.routeOptions.url?.startsWith('/v1/') && !r.routeOptions.url.startsWith('/v1/auth/')) {
      try { return 'player:' + (await identity(r)).id; }
      catch (error) { if (!(error instanceof Fault && error.status === 401)) throw error; }
    }
    return 'ip:' + r.ip;
  } });
  app.setErrorHandler((error, req, reply) => {
    if (error instanceof z.ZodError) return reply.code(400).send({ error: 'INVALID_INPUT' });
    if (error instanceof Fault) return reply.code(error.status).send({ error: error.code });
    if (error && typeof error === 'object') {
      if ('code' in error && error.code === '23505') return reply.code(409).send({ error: 'CONFLICT' });
      if ('statusCode' in error && typeof error.statusCode === 'number' && error.statusCode >= 400 && error.statusCode < 500)
        return reply.code(error.statusCode).send({ error: error.statusCode === 429 ? 'RATE_LIMITED' : 'INVALID_REQUEST' });
    }
    req.log.error({ err: error }, 'Request failed'); return reply.code(500).send({ error: 'INTERNAL_ERROR' });
  });
  const actor = async (r: FastifyRequest) => (await identity(r)).id;
  registerClans(app,new Clans(c.pool),actor);
  registerRewardActions(app,rewards,actor);
  registerSupabaseAuth(app,supabase,name,identity);
  const roomId = (r: FastifyRequest) => z.object({ id: uuid }).parse(r.params).id;
  const server = (r: FastifyRequest) => {
    const token = r.headers.authorization?.replace(/^Bearer /,'') ?? '';
    for (const [key,value] of Object.entries(c.servers)) if (value.length >= 32 && secretMatches(token,value)) return key;
    throw new Fault(401, 'SERVER_AUTH_REQUIRED');
  };
  app.get('/health', async () => { await c.pool.query('SELECT 1'); return { status: 'ok', protocol: 1 }; });
  app.post('/v1/auth/guest', { config: { rateLimit: { max: 5, timeWindow: '1 minute' } } }, async r => auth.guest(z.object({ name }).strict().parse(r.body).name));
  app.post('/v1/auth/refresh', { config: { rateLimit: { max: 30, timeWindow: '1 minute' } } }, async r =>
    auth.refresh(z.object({ refreshToken: z.string().min(40).max(100) }).strict().parse(r.body).refreshToken));
  app.post('/v1/auth/apple/challenge',{config:{rateLimit:{max:10,timeWindow:'1 minute'}}},async r=>{
    z.object({}).strict().parse(r.body??{});
    return apple.challenge(r.headers.authorization?(await identity(r)).id:undefined);
  });
  app.post('/v1/auth/apple',{config:{rateLimit:{max:10,timeWindow:'1 minute'}}},async r=>{
    const b=z.object({challengeId:uuid,identityToken:z.string().min(32).max(8192)}).strict().parse(r.body);
    return apple.login(b.challengeId,b.identityToken);
  });
  app.get('/v1/me', async r => progression.profile(await actor(r)));
  app.patch('/v1/me', async r => {
    const player = await actor(r), b = z.object({ name }).strict().parse(r.body);
    await c.pool.query('UPDATE players SET name=$2 WHERE id=$1', [player, b.name]); return progression.profile(player);
  });
  app.get('/v1/catalog', async r => { await actor(r); return { cosmetics: (await c.pool.query('SELECT * FROM cosmetics WHERE available ORDER BY price,id')).rows }; });
  app.post('/v1/cosmetics/buy', async r => progression.buy(await actor(r), z.object({ cosmeticId: id }).strict().parse(r.body).cosmeticId));
  app.post('/v1/cosmetics/equip', async r => progression.equip(await actor(r), z.object({ cosmeticId: id }).strict().parse(r.body).cosmeticId));
  app.get('/v1/events', async r => progression.events(await actor(r)));
  app.get('/v1/playlists', async r => {
    await actor(r); const view=await rotationView(c.pool);
    return {...view,modes:view.modes.map(m=>({key:m.key,title:m.title,subtitle:m.subtitle,mode:m.mode,playlist:m.playlist,maxPlayers:m.maxPlayers,teamCount:m.teamCount??1}))};
  });
  app.get('/v1/pass',async r=>rewards.pass(await actor(r)));
  app.get('/v1/missions',async r=>rewards.missions(await actor(r)));
  app.post('/v1/missions/claim',async r=>rewards.claimMission(await actor(r),z.object({key:z.string().regex(/^(daily|weekly)_(play|finish|win):\d{4}-\d{2}-\d{2}$/)}).strict().parse(r.body).key));
  app.post('/v1/pass/unlock',async r=>rewards.unlock(await actor(r),z.object({season:z.string().regex(/^\d{4}-\d{2}$/)}).strict().parse(r.body).season));
  app.post('/v1/pass/claim',async r=>{
    const player=await actor(r),b=z.object({season:z.string().regex(/^\d{4}-\d{2}$/),tier:z.number().int().min(1).max(12),track:z.enum(['free','premium'])}).strict().parse(r.body);
    return rewards.claimPass(player,b.season,b.tier,b.track);
  });
  app.post('/v1/events/claim', async r => progression.claim(await actor(r), z.object({ eventId: id }).strict().parse(r.body).eventId));
  app.get('/v1/social',async r=>social.snapshot(await actor(r)));
  app.post('/v1/social/presence',async r=>social.presence(await actor(r)));
  app.get('/v1/social/search',async r=>social.search(await actor(r),z.object({q:z.string().trim().min(3).max(20)}).strict().parse(r.query).q));
  app.post('/v1/social/requests/:id',async r=>social.request(await actor(r),roomId(r)));
  app.post('/v1/social/requests/:id/accept',async r=>social.accept(await actor(r),roomId(r)));
  app.delete('/v1/social/friends/:id',async r=>social.remove(await actor(r),roomId(r)));
  app.post('/v1/social/blocks/:id',async r=>social.block(await actor(r),roomId(r)));
  app.delete('/v1/social/blocks/:id',async r=>social.unblock(await actor(r),roomId(r)));
  app.post('/v1/social/invites',async r=>{const p=await actor(r),b=z.object({playerId:uuid,lobbyId:uuid}).strict().parse(r.body);return social.invite(p,b.playerId,b.lobbyId);});
  app.post('/v1/social/invites/:id/accept',async r=>social.acceptInvite(await actor(r),roomId(r)));
  app.delete('/v1/social/invites/:id',async r=>social.declineInvite(await actor(r),roomId(r)));
  app.get('/v1/party', async r => {
    const player = await actor(r), rooms = await c.pool.query('SELECT lobby_id FROM lobby_members WHERE player_id=$1', [player]);
    return { party: rooms.rows[0] ? await lobbies.view(c.pool, rooms.rows[0].lobby_id, player) : null };
  });
  app.post('/v1/parties', async r => lobbies.create(await actor(r), lobbyOptions.parse(r.body)));
  app.post('/v1/parties/join', async r => lobbies.join(await actor(r), z.object({ code: z.string().trim().toUpperCase().regex(/^[A-Z2-9]{6}$/) }).strict().parse(r.body).code));
  app.post('/v1/queue', async r => {
    const player=await actor(r);
    const options=z.object({mode:z.enum(['knockout','teams','grand_prix','endless','survival','battle','event']).default('knockout'),eventId:z.string().min(1).max(40).optional()}).strict()
      .refine(o=>o.mode==='event'?!!o.eventId:o.eventId===undefined).parse(r.body??{});
    return lobbies.queue(player,options.mode,options.eventId);
  });
  app.get('/v1/parties/:id', async r => lobbies.view(c.pool, roomId(r), await actor(r)));
  app.patch('/v1/parties/:id', async r => {
    const player = await actor(r), b = lobbyOptions.extend({ revision: z.number().int().min(1) }).parse(r.body);
    return lobbies.edit(player, roomId(r), b.revision, b);
  });
  app.post('/v1/parties/:id/ready', async r => lobbies.ready(await actor(r), roomId(r), z.object({ ready: z.boolean() }).strict().parse(r.body).ready));
  app.post('/v1/parties/:id/team',async r=>{const player=await actor(r),b=z.object({playerId:uuid,team:z.number().int().min(0).max(5),revision:z.number().int().min(1)}).strict().parse(r.body);return lobbies.selectTeam(player,roomId(r),b.playerId,b.team,b.revision);});
  app.post('/v1/parties/:id/heartbeat', async r => {
    const player = await actor(r), result = await c.pool.query('UPDATE lobby_members SET last_seen=now() WHERE player_id=$1 AND lobby_id=$2', [player, roomId(r)]);
    ensure(result.rowCount, 403, 'NOT_IN_PARTY'); return { alive: true };
  });
  app.delete('/v1/parties/:id/membership', async r => lobbies.leave(await actor(r), roomId(r)));
  app.post('/v1/parties/:id/start', async r => lobbies.start(await actor(r), roomId(r)));
  app.post('/v1/parties/:id/reopen', async r => lobbies.reopen(await actor(r), roomId(r)));
  app.get('/v1/matches/:id', async r => matches.get(await actor(r), roomId(r)));
  app.post('/v1/matches/:id/load-failure', { config: { rateLimit: { max: 4, timeWindow: '1 minute' } } }, async r => {
    const player = await actor(r), matchId = roomId(r);
    const report = z.object({ stage: z.enum(['welcome','snapshot','apply']), errorType: z.string().min(1).max(100),
      stack: z.string().max(4096), version: z.string().max(80), platform: z.string().max(160) }).strict().parse(r.body);
    const member = await c.pool.query('SELECT 1 FROM match_players WHERE match_id=$1 AND player_id=$2', [matchId,player]);
    ensure(member.rowCount,403,'MATCH_ENTRY_DENIED');
    r.log.warn({ matchId, clientFailure: report }, 'TC_CLIENT_RACE_LOAD_FAILED');
    return { received: true };
  });
  app.get('/internal/allocations', async r => {
    server(r); await matches.expireAllocations();
    return { matches: (await c.pool.query("SELECT id,created_at FROM matches WHERE state='allocating' ORDER BY created_at LIMIT 20")).rows };
  });
  app.post('/internal/matches/:id/allocate', async r => {
    const serverId = server(r), b = z.object({ endpoint: z.string().max(240).refine(value => {
      try { const u = new URL(value); return u.protocol === 'udp:' && !!u.hostname && !!u.port && !u.username && !u.password && !u.search && !u.hash && !u.pathname; } catch { return false; }
    }) }).strict().parse(r.body);
    return matches.allocate(roomId(r), serverId, b.endpoint);
  });
  app.post('/internal/matches/:id/verify-ticket', async r => matches.verifyTicket(roomId(r), server(r),
    z.object({ ticket: z.string().min(20).max(2048) }).strict().parse(r.body).ticket));
  app.post('/internal/matches/:id/results', async r => matches.settle(roomId(r), server(r), z.object({
    placements: z.array(z.object({ playerId: uuid, place: z.number().int().min(1).max(32), finished: z.boolean() }).strict()).min(1).max(32)
  }).strict().parse(r.body).placements));
  app.put('/internal/events', async r => {
    ensure(c.adminKey && c.adminKey.length >= 32 && secretMatches(r.headers.authorization?.replace(/^Bearer /,'') ?? '', c.adminKey), 401, 'ADMIN_AUTH_REQUIRED');
    const b = z.object({ id, title: z.string().min(3).max(80), description: z.string().max(300),
      startsAt: z.iso.datetime(), endsAt: z.iso.datetime(), metric: z.enum(['matches','finishes','wins']),
      target: z.number().int().min(1).max(1000), rewardBolts: z.number().int().min(0).max(10000),
      rewardCosmetic: id.nullable(), playlist: z.array(z.number().int().min(0).max(releasedMapCount-1)).min(1).max(10)
    }).strict().refine(v => Date.parse(v.endsAt)>Date.parse(v.startsAt)).parse(r.body);
    // Published definitions are immutable; editing a reward after players progress would change the contract.
    await c.pool.query('INSERT INTO events(id,title,description,starts_at,ends_at,metric,target,reward_bolts,reward_cosmetic,playlist) VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10)',
      [b.id,b.title,b.description,b.startsAt,b.endsAt,b.metric,b.target,b.rewardBolts,b.rewardCosmetic,JSON.stringify(b.playlist)]);
    return { created: true };
  });
  return { app, auth, lobbies, progression, matches, social };
}

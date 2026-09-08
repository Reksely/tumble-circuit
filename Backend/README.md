# Tumble Circuit service

Persistent game services for the Unity client. TypeScript/Fastify, PostgreSQL 16+, Node 22 LTS. This service is implemented and locally tested; it is not a deployed production backend. Unity client integration, authoritative game-server allocation, identity linking, operational deployment and release validation remain required.

## Implemented behavior

- Guest accounts, 15-minute access tokens, rotating 30-day refresh tokens stored as hashes, and revocation. Access and game-ticket signing keys are separate. Account data persists across API instances.
- Real private parties with cryptographically random codes, 2–32 participant capacity, authenticated rosters, host transfer, per-player readiness, playlist/configuration revision checks, and heartbeat expiration. Editing configuration clears ready states.
- Public Classic, Teams, Grand Prix, Survival, Endless and Bloom Battle queues, plus scheduled event queues. Server-owned playlists vary between matches and are frozen before allocation. A full room starts on the next maintenance tick; otherwise one or more humans launch after a 20-second search threshold (maintenance runs every 10 seconds), with server bots filling vacancies. Team queues balance human assignments before allocation. Human identity records remain distinct from bots.
- Match allocation requests, bounded allocation timeout, authenticated server assignment, participant-scoped 60-second join tickets, and server-only result settlement. A submitted result must cover every real participant once. Duplicate results are idempotent; conflicting replays fail.
- Server-priced cosmetic catalog, persistent inventory and equipment. Concurrent purchases cannot double-charge or spend below zero. Only owned cosmetics can be equipped. Current catalog has the six implemented paints; wearable models/catalog expansion remain outstanding.
- Scheduled, immutable event definitions with matching featured playlists, server-derived progress and transactional claims. Match results and event claims credit a unique wallet ledger entry. Private matches grant no progression. Clients have no score, progress or wallet mutation endpoint.

## Run

Use Node 22 LTS and PostgreSQL. Set environment variables through the process environment or a secret manager; never store deployment secrets in Unity assets.

Required: `DATABASE_URL`, `SIGNING_KEY`, `TICKET_SIGNING_KEY`. Both keys must be independent random values of at least 32 bytes. `GAME_SERVER_KEYS` is a JSON object mapping each trusted server ID to its own random authentication key. `ADMIN_KEY` enables event publishing; leave it absent when no administrative publishing is needed. `HOST` defaults to loopback and `PORT` to 8787. Public hosting requires an HTTPS ingress, restricted database networking and operational configuration.

Run `npm ci`, `npm run migrate`, `npm run build`, then `npm start`. Migrations execute under a PostgreSQL advisory lock and run once. They are an explicit release step, not an automatic startup side effect. The container can run `node dist/migrate.js` as a migration job before starting the application. The Dockerfile has not yet been built or deployed.

For tests, point `TEST_DATABASE_URL` to a disposable database named exactly `circuit_backend_test`, then run `npm test`. The test suite resets this database. Do not use a shared production database. `npm run check` checks TypeScript; `npm run build` emits the service.

## HTTP contract, protocol 1

Every `/v1` route except auth registration/refresh requires `Authorization: Bearer <access token>`. Errors return `{ "error": "STABLE_CODE" }` with an appropriate HTTP status. Request objects reject unknown fields where a body schema is defined. UUID identities come from authenticated tokens. Party snapshots use PostgreSQL field names (`host_id`, `max_players`, `bot_fill`, etc.). `revision` increments after roster/configuration changes. Poll party snapshots while visible and send a heartbeat every 10 seconds; idle membership expires after 45 seconds.

| Method/path | Request or result |
|---|---|
| POST `/v1/auth/guest` | `{name}` → playerId, accessToken, refreshToken, expiresIn |
| POST `/v1/auth/refresh` | `{refreshToken}` → rotated credentials |
| POST `/v1/auth/logout` | Revokes the active session |
| GET/PATCH `/v1/me` | Profile, wallet, inventory, equipment / update `{name}` |
| GET `/v1/catalog` | Server cosmetic definitions/prices |
| POST `/v1/cosmetics/buy` or `/equip` | `{cosmeticId}` |
| GET `/v1/events` | Current/upcoming definitions, progress, claim state, server time |
| POST `/v1/events/claim` | `{eventId}` |
| GET `/v1/pass` | UTC monthly season, verified XP, 12 tiers, claim flags and premium price |
| POST `/v1/pass/unlock` | `{season}` spends 800 earned bolts once for that season |
| POST `/v1/pass/claim` | `{season,tier,track:"free"\|"premium"}`; server checks XP and entitlement |
| GET `/v1/missions` | Three daily and three weekly goals, server time and period keys |
| POST `/v1/missions/claim` | `{key}`; settled public results are counted and the reward is credited once |
| GET `/v1/party` | Current party or null |
| POST `/v1/parties` | `{mode,maxPlayers,playlist,botFill,abilities}` |
| POST `/v1/parties/join` | `{code}` |
| POST `/v1/queue` | `{mode}` accepts `knockout`, `teams`, `grand_prix`, `survival`, `endless`, `battle`; `{mode:"event",eventId}` joins an active scheduled playlist. Default is Classic. Client playlist/capacity overrides are rejected. |
| GET/PATCH `/v1/parties/:id` | Snapshot / same configuration plus expected `{revision}` |
| POST `/v1/parties/:id/ready` | `{ready}` |
| POST `/v1/parties/:id/heartbeat` | Keep membership alive |
| DELETE `/v1/parties/:id/membership` | Leave and transfer host if needed |
| POST `/v1/parties/:id/start` | Private host starts after ready checks; public queue starts only through maintenance |
| POST `/v1/parties/:id/reopen` | Private host reopens a completed party, clearing readiness |
| GET `/v1/matches/:id` | Participant state, endpoint/ticket while playing, and saved placement plus `visibility`, `awarded`, `reward_bolts`, `reward_xp`; reward amounts come from the match ledger row and should be displayed only when `state` is `finished` |
| GET `/internal/allocations` | Trusted game server polls pending requests |
| POST `/internal/matches/:id/allocate` | Server claims allocation using `{endpoint:"udp://host:port"}` |
| POST `/internal/matches/:id/verify-ticket` | Assigned server validates `{ticket}` and receives participant/ticket IDs |
| POST `/internal/matches/:id/results` | Allocated server sends `{placements:[{playerId,place,finished}]}` |
| PUT `/internal/events` | Admin publishes immutable schedule, metric/target, reward and playlist |

Game servers authenticate with their own key, never a player access token. The backend validates each join ticket's HS256 signature, issuer `tumble-circuit`, audience `game-server:<serverId>`, expiry, match ID and original roster through the assigned-server-only verify endpoint. The Unity server consumes ticket IDs once and preserves participant slots across a 15-second reconnect grace period. Match endpoints never expose server credentials.

## Required before production

This backend does not prove game production readiness. The Unity client, secure device credential storage and authoritative NGO server are integrated locally. Still required: deployed allocation worker; match-server heartbeat/failure recovery and device interruption QA; team/ranked rules and ratings; Apple/account linking and deletion; account recovery; anti-abuse/moderation; shared rate-limit storage and trusted ingress proxy configuration; metrics/alerts/backups/restore drills; load/latency tests; privacy and support policies. Scheduled events are published through the admin API—no fake live event data is shipped by default. The catalog includes six paints, three headwear models, two backpacks and base-look equipment entries. Wearables use the existing server-priced purchase and owned-slot equipment paths; broader outfits, trails and emotes remain unfinished.

Authenticated rate limits use verified player IDs; unauthenticated endpoints retain IP limits, so a party sharing a NAT does not share one player allowance. The local in-memory rate limiter protects one API process; a scaled deployment needs a shared limiter and verified proxy/IP configuration. The access-token session lookup enables immediate logout, at the cost of a database lookup per request. The current public queue uses a transaction advisory lock to preserve grouping; regional/sharded matchmaking is future work.


## Dedicated race worker (local integration)

`npm run build && npm run allocator` starts the allocation worker. Configure `TC_API_URL`, `TC_SERVER_KEY` (one of the backend's existing game-server credentials), and `TC_SERVER_BINARY` (the development Unity player executable). It launches one Unity process per pending match, passing credentials only in the child environment. Defaults: two processes, ports starting at 57770, loopback bind/advertised host. `TC_SERVER_CAPACITY`, `TC_SERVER_FIRST_PORT`, `TC_SERVER_BIND`, `TC_SERVER_HOST` and `TC_SERVER_LOG_DIR` override those values. Keep credentials out of client assets and command arguments.

The Unity process starts its listener, claims `/internal/matches/:id/allocate`, then validates connection tickets through `POST /internal/matches/:id/verify-ticket` with `{ticket}`. That endpoint requires the assigned server credential and checks the JWT's match, audience, expiry and original roster membership; it returns `{playerId,ticketId}`. The Unity process rejects reused ticket IDs and simultaneous connections for the same roster slot. Only that process simulates checkpoint/finish state and submits complete-roster results.

This worker is a local integration implementation, not a production deployment: durable settlement replay, worker crash recovery, public transport encryption, capacity/region management and operational monitoring remain required. Each match is attempted once per worker process; an unclaimed allocation expires through existing maintenance. Claimed-process failures require operational recovery work before production use.


The Garden Pass resets at UTC month boundaries. Each of 12 tiers requires another 150 verified XP. Match and mission XP earned during the season count; pass currency claims cannot advance themselves. Premium is an earned-bolt unlock, not an implemented real-money product. Duplicate premium cosmetics return 80 additional bolts. Daily goals reset at midnight UTC and weekly goals on Monday UTC. Claims lock the player wallet and use unique ledger reasons, including their period/season. Private matches do not advance missions or the pass.

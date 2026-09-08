# Backend verification — 2026-09-08

This is evidence for implemented service behavior. It does not establish a production game or deployed internet multiplayer.

## Environment and checks

- Node 22.23.2 LTS; PostgreSQL 16.14. Build/test data and service files are on HermesData.
- `npm run check` and `npm run build` passed.
- `npm test`: 13/13 integration tests passed against a real disposable PostgreSQL database, including an actual HTTP listener and a second API instance reading persisted account data.
- Test evidence: `Verification/backend-tests.log` (generated, excluded from git).
- Dependency install audit reported zero vulnerabilities at installation. This is not a substitute for a security review.
- Unity resolved Netcode for GameObjects 2.13.2 and Multiplayer Services 2.3.1 and completed its package import/compile. Unity registry metadata declares both compatible with 6000.0. No gameplay networking integration is implied by installation.

## Verified scenarios

Guest registration, authenticated profile retrieval, refresh rotation, logout revocation, invalid-token rejection; competing party joins and private roster authorization; host-only configuration, stale revision rejection, readiness resets, host transfer; cosmetic ownership, server prices and a single charge under simultaneous retries; public queue grouping; allocated-server identity enforcement; short-lived match tickets with audience/match/player claims; invalid/incomplete/duplicate placements; single settlement and event reward under concurrent retry; rejection of conflicting result replays; zero progression from private matches; allocation expiry and lobby recovery; heartbeat expiry; queued automatic starts; scheduled-event publication authorization and expiry; 32-player party capacity under concurrent joins.

The test fixture seeds earned currency and trusted match results directly for scenario setup. No Unity game server has yet supplied these results during a real networked race. The wallet tests prove settlement invariants, not anti-cheat in an unimplemented server.

## Local runtime

The development service uses a separate persistent PostgreSQL database from the disposable test database. It listens only on `http://127.0.0.1:59435`. Health was checked through its actual socket. The runtime configuration and random local secrets are in ignored `Verification/backend-local.json` with mode 0600. They are not part of Unity assets or git. `Verification/run-backend.py` launches the compiled service with that configuration; logs are in `Verification/backend-local.log`.

PostgreSQL uses port 58572 and an isolated cluster at `Verification/backend-db`. Its trust authentication is confined to this local development cluster and must not be reused in a hosted deployment. No remote service or paid tier has been enabled.

## Still required

The Unity client still uses its earlier local profile/menus. It must be wired to this service, with secure credential storage, a proper roster/party interface, backend cosmetics/events screens, and failure/reconnect handling. The allocation worker and authoritative Unity gameplay server do not exist yet. Deployment, real multi-client play, expanded cosmetics, team/ranked systems, live operations, visual overhaul and release requirements remain incomplete. See `Backend/README.md` for the service contract and operational gaps.

## Focused review and corrections

One independent backend review identified three concrete defects. Public queues exposed private-party control endpoints; those endpoints now enforce private visibility, while public starts are maintenance-only and check participant/time thresholds within the transaction. The original global IP quota was insufficient for 32 players sharing a NAT; authenticated limits now use verified player IDs and cache identity verification per request. The oldest-200 maintenance query could starve later rooms; a bounded UUID cursor now rotates through all waiting rooms.

Regression tests cover the forbidden public controls, early/solo public start attempts, 192 authenticated requests from 32 players sharing one IP, and maintenance reaching room 201 while the earlier 200 stay active. All 13 tests pass. No additional review cycle was run. The container build could not be exercised because no local Docker daemon is running; the compiled Node service was tested directly.

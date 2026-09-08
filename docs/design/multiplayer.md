# Multiplayer implementation requirements

Status: PostgreSQL/Fastify service implemented and locally verified; Unity lobby, inventory and event client integration is locally verified; authoritative dedicated gameplay is implemented and locally verified with two separate clients. Online remains part of the release boundary.

## Infrastructure choice

The game now has its own backend for identity sessions, lobby membership, queue grouping, cosmetic ownership, progression, event schedules and result settlement. PostgreSQL is the authority for persisted state. The service contract is in `Backend/README.md`.

Unity Netcode for GameObjects 2.13.2 is installed for live gameplay. Dedicated Unity server processes claim pending backend allocations, authenticate joining participants with match-scoped tickets, simulate the game, then settle results through their assigned server identity. A public client never possesses the backend access-token signing key or game-server credentials. The local Node allocator starts one Unity process per allocation. Hosted allocation, recovery and operational deployment remain required.

Multiplayer Services 2.3.1 is also installed and compatible, and the Unity project already has a cloud project association named `stumble_game`. MPS/Relay may provide connectivity where appropriate, but its session data must not become a second conflicting roster/economy authority. Hosted topology and region selection still need deployment verification. No paid service tier has been enabled.

[MPS overview](https://docs.unity.com/relay/clients), [Sessions](https://docs.unity.com/en-us/mps-sdk/sessions), [Authority](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.13/manual/terms-concepts/authority.html)

## Required player flows

- Create private party → receive actual join code → second device joins → roster/ready state → host edits course playlist, participants/bot fill, abilities and mode → synchronized start.
- Public queue → bounded search with cancel/timeout → server allocation → all clients load the same course and countdown → results → replay or return.
- Spectator after qualification/elimination can cycle actual remaining entrants.
- App interruption/disconnect → visible reconnect state and bounded grace period → resume if possible, otherwise a clear match result/return action.
- Explicit version compatibility and region selection; no fake online player counters or generated room codes without a corresponding session.

## Authority and simulation

RunnerMotor now uses a command-driven 30 Hz authoritative simulation step. Inputs contain bounded movement vector, jump/dash transitions and a monotonic sequence number; identity comes from the authenticated connection. Clients cannot submit score, finish, currency, checkpoint or rank mutations. The authority advances collisions, hazard clock, checkpoints, cooldowns, elimination and results. The server sends 20 Hz snapshots; clients interpolate replicated couriers. Local prediction and reconciliation are still required for responsive play over internet latency. Test this with latency/loss before selecting final tick rates; initial tuning target is 30 Hz authority and 15–30 Hz snapshots.

Match lifecycle must have one transition authority. Results have an immutable match ID and settle once. A disconnected participant cannot block round completion. Ties, zero finishers, and zero survivors must terminate consistently across clients. Private practice rewards stay disabled; ranked economy/rating is server persisted. Cosmetics remain stat-neutral.

## Session data

Room version, mode, max players (up to 32), explicit bot flag, playlist (up to 10 rounds where appropriate), abilities toggle, roster with connection-derived participant IDs, ready flags and chosen appearance. Private room metadata and join codes should not be logged unnecessarily. Server secrets never enter Unity client assets.

## Evidence required before calling multiplayer complete

Two independently running clients create/join and play the same match; movement, collisions, hazard timing, checkpoint order, qualification, spectators, results and replay agree. Also test invalid inputs, unauthorized actions, duplicate finish/result requests, full/invalid/expired rooms, host departure, application backgrounding, reconnect, mismatch, latency/loss and closed-server 32-participant load. Validate deployed service behavior rather than treating localhost or mocked sessions as production proof.

Local bot tests remain shared-rule regression coverage. Separate-process network evidence is recorded in `docs/release/network-verification-2026-09-08.md`; localhost results do not establish deployed production behavior.

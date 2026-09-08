# Multiplayer implementation requirements

Status: design, not implemented. Online remains part of the release boundary.

## Infrastructure choice

Unity's Multiplayer Services SDK combines session/lobby/matchmaker/relay workflows; sessions are not the gameplay simulation. Unity Netcode for GameObjects supports server authority. Use the installed Unity project with MPS/NGO after verifying package compatibility. Casual private sessions may use a host through Relay. Competitive public/ranked rewards require trusted server authority rather than accepting a participant's result claim. No paid service tier should be enabled without the owner's specific spending authorization.

[MPS overview](https://docs.unity.com/relay/clients), [Sessions](https://docs.unity.com/en-us/mps-sdk/sessions), [Authority](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.13/manual/terms-concepts/authority.html)

## Required player flows

- Create private party → receive actual join code → second device joins → roster/ready state → host edits course playlist, participants/bot fill, abilities and mode → synchronized start.
- Public queue → bounded search with cancel/timeout → server allocation → all clients load the same course and countdown → results → replay or return.
- Spectator after qualification/elimination can cycle actual remaining entrants.
- App interruption/disconnect → visible reconnect state and bounded grace period → resume if possible, otherwise a clear match result/return action.
- Explicit version compatibility and region selection; no fake online player counters or generated room codes without a corresponding session.

## Authority and simulation

Refactor RunnerMotor's update into a command-driven simulation step before replication. Inputs contain bounded movement vector, jump/dash transitions and a monotonic sequence number; identity comes from the authenticated connection. Clients cannot submit score, finish, currency, checkpoint or rank mutations. The authority advances collisions, hazard clock, checkpoints, cooldowns, elimination and results. Server sends timestamped snapshots; remote entities interpolate, local input prediction reconciles to confirmed state. Test this with latency/loss before selecting final tick rates; initial tuning target is 30 Hz authority and 15–30 Hz snapshots.

Match lifecycle must have one transition authority. Results have an immutable match ID and settle once. A disconnected participant cannot block round completion. Ties, zero finishers, and zero survivors must terminate consistently across clients. Private practice rewards stay disabled; ranked economy/rating is server persisted. Cosmetics remain stat-neutral.

## Session data

Room version, mode, max players (up to 32), explicit bot flag, playlist (up to 10 rounds where appropriate), abilities toggle, roster with connection-derived participant IDs, ready flags and chosen appearance. Private room metadata and join codes should not be logged unnecessarily. Server secrets never enter Unity client assets.

## Evidence required before calling multiplayer complete

Two independently running clients create/join and play the same match; movement, collisions, hazard timing, checkpoint order, qualification, spectators, results and replay agree. Also test invalid inputs, unauthorized actions, duplicate finish/result requests, full/invalid/expired rooms, host departure, application backgrounding, reconnect, mismatch, latency/loss and closed-server 32-participant load. Validate deployed service behavior rather than treating localhost or mocked sessions as production proof.

The current local bot tests prove none of these network requirements. They remain useful regression coverage for shared gameplay rules.

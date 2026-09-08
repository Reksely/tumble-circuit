# Dedicated race integration — 8 September 2026

This is local integration evidence, not production or App Store approval.

## Implemented

- A Node allocation worker launches a dedicated Unity process for each backend match. Server credentials remain in its environment; ticket signing stays in the backend.
- The assigned server validates short-lived participant tickets against the original roster. Duplicate active slots and reused tickets are rejected. Reconnecting clients keep their participant slot and receive a fresh input gate.
- Fixed 30 Hz server simulation controls movement, hazards, checkpoints, abilities, qualification, elimination, round transitions and standings. Clients send bounded, sequenced movement/button commands and receive compact 20 Hz snapshots. Clients cannot submit a finish or economy mutation.
- The service receives complete human-roster results through the assigned server credential. Settlement is idempotent. Private races cannot grant online rewards.
- Club UI provides public queue, private start after all players ready, join/rejoin and reopening a finished private party. Runtime snapshots drive round and podium screens.

## Focused verification

- Unity PlayMode: **17/17 passed**, no failures/skips, 04:26:28–32 UTC. Covers existing traversal/terminal-state regressions, 32-runner snapshot encoding, malformed/replayed input, client authority denial and disabled abilities.
- Backend: **14/14 passed** against disposable PostgreSQL test database, with TypeScript check and build successful. Added ticket verification authorization and lifecycle coverage.
- macOS development build: succeeded at **04:40:40 UTC** (including the final post-podium message fix), zero errors, one known Unity Services association warning. No current iOS build claim: previous export/native build predates this integration.
- One independent review completed after the connection-approval, reconnect-input and forfeited-winner fixes. No additional actionable findings. The production gaps below remain open.

## Separate-process playthroughs

Each playthrough uses a dedicated Unity server and two independently launched Unity clients. The development fixture sends ordinary movement/jump inputs through the actual transport. It cannot set position, checkpoint, finish or result state.

1. Cloud Hop knockout, no bots or abilities: match `a71a606c-cf74-4780-9c6f-57cb4c53685e`, 29.61 seconds. Both clients agreed on winner slot 1. One courier physically completed the route; backend placements were 1/2 and both wallets stayed zero.
2. Two-round Cloud Hop Grand Prix, no bots or abilities: match `11747004-9f9d-4c38-bb87-f4ee0db7160f`, 69.07 seconds. Client 0 was terminated after 15 seconds, obtained a fresh ticket and relaunched into the same race. It resumed at its server position, moved beyond the next checkpoint, and completed both rounds. Both clients agreed on winner slot 0; both final finish flags were true, placements 1/2 and private wallets zero.

3. Public queue, 32 entrant configuration (two independent clients plus 30 bots), playlist Skyport Scramble → Punchline Pier → Orbital Sweep: match `64e831bb-f13a-4a79-8e50-1e8f1680dcc3`, 159.45 seconds after allocation polling began. Both clients received all three round transitions, continued as spectators after elimination and agreed on bot winner slot 10. Backend placements were 17/16, finish flags false and public participation rewards 20 bolts each. This is not a 32-real-client load test.

The initial run exposed a missing replicated grounded flag: fixture clients never jumped and timed out. That failed run is retained separately and is not counted as a passing course traversal.

## Visible macOS flow

Using the signed development app through macOS UI: created a private party, changed its playlist to Cloud Hop, disabled bots/abilities, joined a separate client, readied the host and started through the enabled button. Match `26f7f478-780f-45ab-b1cc-dc556c974118` displayed the online podium naming the actual finishing peer; the server settled its first-place finish. Home → club → finished party → Play Again returned to waiting and cleared readiness. The test did not evaluate human input feel or physical mobile controls. The final source also suppresses a connection-loss toast on normal post-podium server shutdown and removes the indefinitely displayed “being saved” claim.

## Reproduce locally

Start the backend and its database using `Backend/README.md`, build the development player with `TumbleCircuit.Editor.GameBuild.BuildMac`, then start `npm run allocator` with the documented server environment. Run `python3 Tools/network-smoke.py` from this project.

Optional fixture settings: `TC_SMOKE_MODE=grand_prix`, `TC_SMOKE_PLAYLIST='[5,5]'`, `TC_SMOKE_RECONNECT=1`, `TC_SMOKE_PUBLIC=1`, and `TC_SMOKE_OUTPUT` for an independent artifact directory. The fixture uses the loopback API at port 59435, creates disposable guest participants, writes ticket files with mode 0600 under ignored `Verification/`, checks podium agreement and private wallet invariants, and stops its own clients. Do not point it at a production economy.

## Still required

Transport currently uses local UDP without encryption. Production requires an authenticated encrypted transport or an appropriate Relay topology, actual hosting, version compatibility, region/capacity management, server liveness and crash recovery, durable settlement replay, operational monitoring and backup/restore evidence. Clients currently interpolate; prediction/reconciliation and measured latency/loss behavior remain unfinished. Process-restart reconnect is narrower than physical iOS background/interruption QA. Two real clients plus bot fill does not prove 32 simultaneous real-client capacity.

Teams/ranked/tournaments/workshop, expanded cosmetic art and progression, live event operations, substantial visual/audio/UI polish, account linking/deletion/recovery, physical device performance, signing and store materials remain part of the overall release goal.

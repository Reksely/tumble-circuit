# Bloom Battle verification — 8 September 2026

The ninth course adds two garden courts with four slots per team, independent block destruction, team-only charge flowers and revival orbs, and six attacks: Petal Shower, Garden Twister, Pollen Bombs, Sidewind, Ribbon Ring and Firefly Beam. Charge collection, attack selection, impact, elimination, revival and results run on the simulation authority. The design and reference sources are in `docs/design/bloom-battle-2026-09-08.md` and `docs/research/stumble-guys.md`.

Access is local Team Practice and private Teams parties with exactly two teams and eight slots. The local course browser now has two pages. Selecting Battle fixes the local setup to seven bots/one round and constrains private party team/player settings. Unsupported non-team modes do not offer it. Public queues and event definitions do not yet include Battle. Protocol 8 carries both courts' wave masks, orbs, flower cycles, charge, attack type, serial, position and timeline; clients and dedicated servers must use matching builds.

## Automated checks

- All 32 backend tests, TypeScript check and build passed in `Verification/battle-backend-final-check.log`. The new allocation test rejects invalid mode/team/slot combinations and verifies the valid Battle playlist and capacity. No database migration was needed.
- The full 83-test Unity PlayMode suite passed in `Verification/battle-all-tests.xml`. A later course-browser test and spectator regression bring the total to 85 distinct passing tests across the full and focused runs.
- The final 15-test Battle/party run passed in `Verification/battle-spectator-tests.xml`. It covers all six physical effects, warning immunity, team targeting, charge overflow/queueing, team-only collection and revival, transfer elimination, both courts' restored state, snapshot size/invalid fields, bot attack generation and team results, local navigation, private mode limits, and teammate-first automatic spectating on authority and replica.
- The first reconnect fixture incorrectly supplied wave 4 before its spawn. Its timestamp now uses the actual wave start; the restored masks are verified on both courts. No production wave behavior was weakened for that test.

## Dedicated multiplayer evidence

Match `94c4d430-6bc5-4685-86c8-fc089ce59283` ran four real native client processes and four server bots with two teams, abilities off, and private playlist `[8]`. Ordinary movement commands generated collection and attacks; clients had no position/score authority. Client 0 disconnected and reconnected after 15 seconds. All four clients observed attack serials advance to `[2,2]`; the reconnected client received restored attacks and the podium.

The match settled in 33.71 seconds with shared placements `[1,2,1,2]`, two winning human players, and zero currency for all four humans. Server logs record Twister, Sidewind and two Ribbon Ring attacks. Backend inspection confirmed `finished`, four human result records, and zero remaining fixture lobby memberships. Evidence is in `Verification/network-battle/result.json`, client logs in that directory and `Verification/servers/94c4d430-6bc5-4685-86c8-fc089ce59283.unity.log`. Connection files contain private tickets and must not be published. This match preceded the final HUD/spectator-only corrections; those corrections were subsequently tested separately.

## Visual inspection and limits

The final macOS development build succeeded at `2026-09-08T13:33:20.7056420Z` with zero errors, one warning and 314,763,879 bytes. The existing local development identity signed it, and strict deep signature verification passed. Logs: `Verification/battle-mac-release-build.log`, `Verification/build-StandaloneOSX.txt`.

The course card was rendered by Unity at 768 × 432, inspected for readable twin courts and surrounding foliage, and installed as `Assets/Game/Resources/CourseCards/Course8.png`. It reuses existing GUI-authored garden, block, flower and orb assets. No new Blender modeling is claimed by this checkpoint.

Native computer-use inspection verified page-two selection, the fixed two-team setup, court framing, moving blocks, live Twister/Petal Shower effects, revival, and a team podium. It exposed help text overlapping touch controls; the text was moved below the charge meters and the corrected signed player was visually checked. It also exposed automatic spectating switching to the enemy court while waiting for a teammate's revival; automatic selection now prefers an active teammate. Manual spectator selection remains available.

The final signed player was reopened after the spectator correction. With the local Sky player eliminated and three Sky teammates still active, the camera stayed on the Sky court while the HUD displayed the wait-for-revival instruction. Live Firefly Beam, Twister, Petal Shower and later wave formations were visible. The final player is left open; this inspection did not establish a successful native touch-jump assertion or physical iOS behavior.

This completes this mode implementation and local verification, not the entire game. Additional mode families, public/event Battle integration, final character/world/effect quality, production hosting and account services, transport/release hardening, physical iOS performance and interruption testing, store metadata and a distributable App Store archive remain unfinished.

# Petal Rush verification — 8 September 2026

Implemented course 6: three moving-wall sections, two crumbling bridges, lateral low lasers, checkpoint respawns and finish qualification. Practice/Grand Prix selection and backend private/event playlists accept the course. Uses the existing Blender garden set and rounded block mesh. Design/reference details: `docs/design/petal-rush-2026-09-08.md`.

## Verification

- Backend TypeScript build passed; 18/18 PostgreSQL-backed tests passed (`Verification/backend-rush-tests.log`), including valid course 6 and rejection of unknown course IDs. The local API was restarted with the compiled change.
- Final full gameplay suite passed 40/40 with no skips (`Verification/playmode-rush-release.xml`, 08:57:17–08:57:30 UTC). All eight couriers crossed both checkpoints and finished Petal Rush through actual controller/trigger simulation. Includes a regression assertion that remote block-survival arenas retain their fixed dimensions.
- Follow-up fixes consume danger contact after respawn, ensure walls cover the deck edges, and fit rotated FBX meshes using an identity wrapper. Final focused checks passed 14/14 (`Verification/playmode-rush-visual.xml`, 08:52:18–08:52:21 UTC), including block survival regression, bridge rendering/collision bounds, collapse/recovery, laser/checkpoint respawn, late-client bridge state, maximum-size packet serialization and full course traversal. All eight couriers again finished.
- Final Mac build succeeded at 08:58:26.429770 UTC, 306,164,459 bytes, zero errors and one existing Unity Services project-association warning (`Verification/build-petal-rush-release.log`). Apple Development signing and strict/deep signature verification passed.
- `Verification/petal-rush-release.png` was rendered by the final signed player and visually inspected. Bridges are flat, wall cells match collision proportions, and the course retains its garden presentation. This is a staged countdown overview, not evidence of a completed match.
- Native GUI verified Home → mode chooser → Practice → seven-course selector → Petal Rush → Practice. All seven routes fit without overlap. All fifteen bots finished and the round reached its podium with Rivet first; the idle human remained at the start. Returned to Home. The player log is `Verification/petal-rush-final-native.log`.

## Dedicated race

Two real clients connected to the dedicated allocator/server using private playlist `[6]`, no bots and abilities disabled. One client was terminated and reconnected during the race. Match `243dfddf-6155-4106-8e74-cad7fb85c63b` finished and settled in 27.47 seconds with places 1 and 2, one finisher (the final knockout round qualifies one), and zero private currency for both accounts. Both party memberships were left cleanly. Evidence: `Verification/network-rush-release.log`, `Verification/network-rush-release/result.json` and client/server logs. This online run used the final signed build, including the mesh-fit and survival snapshot corrections. The same build was left open at Home (`Verification/petal-rush-release-native.log`).

Protocol version 4 requires matching clients and servers. Existing snapshot size remains 1,200 bytes, including six possible active waves and fourteen bridge timers at the maximum roster size.

## Remaining release scope

This adds one race family; Battle, Endless/Legendary variants, further team/sports/collection modes, ranked/tournaments and complete seasonal/social systems remain incomplete. This course reuses earlier garden art and needs further bespoke environment/effect/audio polish. Production hosting, 32-real-client load testing, physical iOS performance/QA, a current signed iOS archive, and App Store materials remain outstanding. The full goal is active.

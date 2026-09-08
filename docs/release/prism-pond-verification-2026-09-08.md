# Prism Pond — laser survival checkpoint

Prism Pond is the tenth course: a fixed slate court in a pond garden, surrounded by eight original crystal emitters. Low light ribbons, tall walls with a safe opening, and expanding pulse rings use an accelerating deterministic schedule and harmless warning periods. It is reachable through Practice, local Grand Prix and private Knockout/Grand Prix playlists. Teams and Endless are explicitly unavailable for this course; the existing public queue playlists are unchanged.

## Asset and presentation work

`ArtSource/prism_emitter.blend` was modeled, saved and exported through Blender GUI computer use. The FBX contains a rounded base and three asymmetric faceted crystals. The imported prefab has four mesh filters; eight instances surround the court. The existing authored pond landscape supplies the surroundings.

The first native render showed a washed-out floor. It now uses blue-green slate variation and darker foundation stone through the existing Garden Surface shader. The visual court surface aligns with its physical floor. A separate transparent light shader renders the hazards. Native inspection then exposed transparent outer lines hiding their white centers; the core now draws after the outer line. The course card is an actual in-engine render, not generated concept art.

## Gameplay and automated checks

Only the simulation authority applies swept runner/hazard contacts. Replica clients rebuild current hazards from elapsed match time, including after reconnect. Expired visuals are removed and the arena never shrinks. Protocol version 9 requires matching clients and servers.

- `Verification/prism-all-tests.xml`: 97/97 PlayMode checks passed, 15:21:56–15:22:27 UTC. This includes the initial six course checks and the existing game suite.
- `Verification/prism-tests-final2.xml`: 8/8 focused checks passed, 15:28:05–15:28:07 UTC, including two additional regressions. A motor-driven courier survives the complete 90-second sequence using normal commands; stale grounded snapshots cannot repeat a jump as an airborne dive. Together these runs cover 99 distinct checks.
- `Verification/prism-card-test.xml`: the selection/import/terminal check passed again after adding the actual course texture, 15:29:50 UTC.
- Backend TypeScript check/build and all 34 backend tests passed. `Verification/prism-backend-checks-final.log` includes rejection of unsupported course IDs, Teams and Endless, plus saved private Knockout/Grand Prix playlists.

The initial test fixture incorrectly expected movement through a zero-duration interval; it was corrected to exercise a real short tick. A later full-duration test exposed early ring jumps landing into the trailing contact band. The assisted lead is now 0.39 seconds, and each wave produces at most one assisted jump per runner. No hit tolerance or player movement was relaxed to make the tests pass.

## Real dedicated match

The first two-client match, `234394df-f4d1-48f5-ba5a-c03d9764f6fd`, settled in 16.18 seconds before reconnect was exercised. It is not counted as reconnect evidence.

After the input corrections, match `ba57d7a1-aa0f-48a2-8895-79550c0022c0` ran with two real client processes against the local dedicated server and database. One client was terminated and restarted with a fresh connection ticket. Both clients reached the same final podium with slot 1 winning; placements were 2 and 1. The run settled in 101.16 wall-clock seconds, including allocation, countdown, gameplay and result polling. Both accounts retained zero bolts. The fixture completed with exit 0 and removed the test memberships.

Evidence: `Verification/prism-network-final-run.log`, `Verification/network-prism-final/result.json`, both client logs and the match server log under `Verification/servers/`. Connection-ticket files in the verification directory are private and are not committed. These checks establish local process/network behavior, not internet latency or deployment capacity.

## Native inspection and remaining scope

The signed Mac player was inspected through computer use for lobby entry, the second course-selection page and rendered card, launch into Prism Pond, visible ribbons and rings, bot survival, spectator state, final results and replay preserving the same course. An unattended human was correctly eliminated by the opening ribbon while bots continued. These observations do not claim a manually timed successful ribbon jump; that is covered by the actual-motor automated check.

Remaining game scope includes additional modes and content, further character/world/UI/audio polish, production hosting and operations, account recovery, physical-device performance/interruption testing and the App Store submission package. This checkpoint does not establish App Store readiness.

## Final package

The final Mac development build succeeded at **2026-09-08T15:35:40.9460180Z**, with 0 errors, 1 existing Unity Services association warning, and 315,269,331 bytes. Signing and strict signature verification completed successfully (`Verification/prism-sign-release-checkpoint.log`). The final native capture exited 0 with `TC_ART_CAPTURE_COMPLETE`; `Verification/prism-wall-final.png` was visually inspected for the tall wall, safe opening, white beam cores, slate floor and crystal meshes. This is a deliberately posed in-engine art capture, with the countdown UI still present, not evidence of playing at that instant. The later draw-order correction changes rendering only; the real network match above used the same final gameplay implementation.

The final packaged player was then opened normally. Computer use verified a touch-button jump immediately after countdown: the local courier visibly rose above its ground shadow. Leaving the match and reopening course selection worked. The app is left open on page 2 with Prism Pond selected and Practice ready. Log: `Verification/prism-native-final.log`.

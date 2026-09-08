# Petal Plunge — disappearing-floor survival

The eleventh course adds three layers of 37 flower tiles above the pond garden. A grounded contact starts a 0.7-second coral warning and slight visual sink; the physical floor stays level until it disappears permanently. Falling through all three layers eliminates the runner. A 90-second limit resolves surviving runners by tier, horizontal distance to the center, then slot order. The normal jump/dive controls remain available.

Access is Practice, local Grand Prix and private individual Knockout/Grand Prix playlists. Teams and Endless remain unavailable for this course; public queue playlists are unchanged. The broad game and App Store objective remains active.

## Original asset and presentation

`ArtSource/petal_tile.blend` and `Assets/Game/Art/Models/PetalTile.fbx` were modeled, saved and exported through Blender GUI computer use. The source contains a beveled six-sided base and a joined six-petal flower motif, with no studio camera/light meshes in the exported asset. Runtime placement rotates the authored flat-top hex by 30 degrees to align with the point-up axial collision grid. The imported mesh vertices were checked against the physical footprint.

Lavender, pink and mint identify the layers. The camera changes height with its target and hides upper-layer visuals, including couriers above the viewed tier, while leaving authoritative collision active. `Assets/Game/Resources/CourseCards/Course10.png` is an actual 768×432 in-engine render, with its import dimensions preserved. The countdown HUD explains that movement consumes tiles.

## Authority and checks

The server owns contact and collapse. All 111 tile states use a 56-byte packed snapshot tail, including untouched, warning and permanently gone states. Replica clients reconstruct warning time and have no enabled tile colliders. Protocol 10 requires matching clients and servers.

- `Verification/petal-all-tests.xml`: all 106 PlayMode checks passed at 16:07:56–16:08:33 UTC. Coverage includes landing versus flyover, an idle runner falling through all three floors, an 18-second ordinary moving route, 32 distinct countdown-safe spawns, mesh/collider alignment, replica visibility and 32-runner packet bounds.
- `Verification/petal-tests-final.xml`: all eight focused checks passed at 16:20:05–16:20:08 UTC, including the added 32-runner crowded-round regression and the final preview import. Together these runs cover 107 distinct checks.
- `Verification/petal-backend-checks.log`: TypeScript check/build and all 35 backend tests passed. Petal Plunge persists through private playlist editing/allocation, with unsupported team/endless setups and out-of-range IDs rejected.

The first test run exposed a Unity native allocation in a component field initializer; allocation now occurs during initialization. Geometry inspection then caught the 30-degree visual/collider mismatch. Native crowded play exposed reuse of an invalid bot destination after no safe tile remained; the route planner now checks that sentinel before indexing tile state. The full-crowd test verifies the round reaches a podium through elimination before timeout. No movement or collision tolerances were relaxed to pass these checks.

## Dedicated process evidence

The initial two-client match `6485f1a1-bac2-45fb-9116-fb36624d1cdd` settled in 29.47 wall-clock seconds including allocation/countdown. Client 0 was terminated and restarted with a fresh ticket. Its first restored state had 12 missing tiles on tier 1; later it reached tier 2 with 74 missing tiles. Both clients reported slot 1 as winner, placements 2 and 1, and both wallets stayed at zero. The fixture exited 0 and removed test memberships. This run preceded the crowded-bot correction; final package evidence follows below.

Connection-ticket files and private service configuration remain outside Git. Local process checks do not establish internet latency, 32 real-client load, deployment capacity or physical-device performance.

## Final package and native verification

The final Mac development build succeeded at **2026-09-08T16:21:00.2717770Z**, with zero errors, one existing Unity Services association warning, and 316,660,975 bytes. Signing plus deep/strict verification exited 0 (`Verification/petal-sign-final.log`). `Verification/petal-final.png` was captured by the packaged player and visually inspected; this is a posed course overview during countdown, not timed gameplay.

The final signed build completed dedicated match `5303f38d-0d54-4a32-8b6f-284c012799b6` in **29.52 seconds**, with a real client restart. The restored client saw 24 gone tiles at elapsed 7.10 on tier 1, then 54 and 87 gone tiles on tier 2. Both clients reported winner slot 0; host/guest backend placements were 2 and 1. Both wallets remained zero, and the fixture exited 0 after membership cleanup. Evidence: `Verification/petal-network-final-run.log`, `Verification/network-petal-final/result.json` and its client logs. Player slot order comes from allocation and is not assumed to equal fixture launch order.

Computer use verified the final native card selection, launch, 16-courier countdown, elimination/results, and replay on the same course. After the bot correction, crowded play completed without the earlier runtime exception. A timed click of the touch jump button after countdown visibly raised the local courier while contacted tiles showed coral warnings and holes opened nearby. Earlier live inspection verified lower-tier spectator visibility. No physical touch device was used.

Native play also showed that 16 couriers consume this compact layout very quickly. Arena size, route spacing, bot tactics and match duration need a balance pass before release; the current timing is not accepted as final merely because terminal-state tests pass. The generic “Make the delivery” start toast also remains to be adapted to survival modes.

During rendering, internal-disk exhaustion prevented Unity IPC creation. The rebuildable Unity Bee cache was moved to `/Volumes/HermesData/Unity/Cache/bee-20260908` and linked from its original location, restoring IPC and successful builds. Unrelated temporary directories and user files were preserved.

## Remaining release scope

Legendary bomb/bounce/enemy variants, other mode families, public/event integration, balancing, further world/character/UI/audio polish, production hosting and operations, account recovery, device QA, store metadata and a signed App Store archive remain unfinished.

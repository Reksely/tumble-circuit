# Wardrobe and presentation checkpoint — 8 September 2026

Implemented five original modular Blender models: captain cap, signal crown, headphones, parcel pack and twin thrusters. Editable source, reproducible generation/render scripts, triangle counts and an inspected off-screen art preview are under `ArtSource/`. Headwear attaches to the Head pivot; backpacks attach to Body. Imported visuals hide replaced antenna/battery parts and do not add colliders.

The garage now separates Paint, Headwear and Backpacks, previews a selected item on the actual home character, allows rotation, and shows owned/equipped/free/price states. Unlock/equip uses the existing backend API; preview is local visual state only. Online allocation equipment flows through the same character constructor used by race replicas. Seven additive catalog entries include five wearables and two original-look restore entries. The captain cap is free; other wearables use earned bolts. The migration was applied to the local development database after tests passed.

Presentation changes include a skyport stage, distant transit structures, a gradient sky shader, directional/ambient lighting, restrained ACES/bloom/color adjustments, smoother material highlights, SMAA and rounded geometry-based UI panels. Runtime course rendering with the new sky, shadows and panels was observed in the macOS window. This is an improvement pass, not final production-quality graphics.

## Verification

- macOS development build succeeded at 04:51:32 UTC, zero errors and one known Unity Services warning. Apple Development code signing and deep/strict verification succeeded. The running `Tumble Circuit Wardrobe.app` is a copy of this build.
- PlayMode: 18/18 passed, zero skipped, 04:55:41–46 UTC. Includes traversal/authority/client regressions and a new imported wearable pivot/bounds/collider check.
- Backend: 15/15 passed. The new check rejects equipping an unowned cap, permits the free cap purchase without currency, rejects unaffordable thrusters, and verifies the cap is present in the server allocation roster.
- Blender render inspected: all five looks fit their intended head/back locations. This is art evidence; it does not replace Unity UI or device evidence.
- An initial test run skipped two service tests because its endpoint environment was missing; the subsequent correctly configured run passed all 18. The new backend fixture initially used the wrong response field (`id` instead of `matchId`); corrected fixture passed without changing the service contract.

## Pending

The owner was actively using the game window, so automated GUI actions were stopped. Garage click-through, free unlock/equip, locked-item preview, turn control, restoration on leaving preview, and relaunch persistence for these new wearable controls still need direct UI verification. No claim is made that this UI pass or mobile graphics performance is complete.

More character animation, varied outfits/emotes/trails, course art/lighting polish, production hosting and encrypted network transport, live event operations, team/ranked/tournament/workshop systems, physical iOS QA, account lifecycle and App Store packaging remain in the overall goal.

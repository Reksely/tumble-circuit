# Shared course surfaces and previews — 8 September 2026

This continues the owner's approved cute graphics direction. The previous goal turn made verified progress (deployed graphics/pacing changes); the full game and App Store objective remain active.

A fresh runtime capture of all eleven courses showed that the older race sets still used flat standard-lit palette materials, while moving gates and sweepers remained sharp cubes. Orbital had an oversized floating instruction sign. Its circular collision repair was already correct and must be preserved.

Changes:

- Apply the garden surface shader to the existing Blender-authored GardenRaceSet, CloudHopSet and MeadowLobby palette. Turf receives soft color variation, timber receives grain, and the remaining materials retain restrained texture and soft shading. Import preparation reapplies the same palette consistently.
- Fit the retained Blender SoftBlock mesh to sliding gates and both heights of sweep arms. Original obstacle dimensions and contact envelopes are retained with a single BoxCollider, and character movement/hazard speeds are unchanged from the previous pacing pass.
- Give Orbital a warm circular court with inset ring markings, a stone foundation, and separate colors for the upper and lower bars. Remove the floating instruction sentence; the existing round introduction supplies the objective.
- Refresh all eleven generated course preview images from the updated game so course selection and matchmaking show the current art.

Five focused Unity checks passed (`Verification/course-surface-tests.xml`): rounded obstacle bounds across five courses, pond decorative collision separation, retained arch coordinates, authored race deck/fall-gap alignment, and Orbital's shrinking physical floor. No full gameplay suite was rerun for this visual change.

Before images: `Verification/course-audit-current`. Editor art review: `Verification/course-art-refined`. Shipping images: `Verification/course-cards-release` and `Assets/Game/Resources/CourseCards`. All eleven 768×432 runtime captures were inspected and existing Unity asset GUIDs were retained. Evidence hashes and test names are in `docs/release/evidence/course-surfaces.json`.

Final build: `Verification/course-surfaces-final-build.log`, succeeded at 2026-09-08T21:33:05Z with zero errors and one existing Unity Services association warning. Deep/strict code-signature verification passed. Signed client/server bundles are under `Builds/releases/20260908-course-surfaces` and `Builds/servers/20260908-course-surfaces`. The two-slot local allocator now starts this server version, preserving protocol 12 and the slower timing settings.

The prior client was closed from its idle lobby after confirming no active public room members. The installed build visibly restored the owner's level 2 profile, captain cap, 120 bolts and 280 pass XP. The native mode chooser displayed the updated previews; the app was returned to the connected lobby.

This is verified progress toward the full goal, not production completion. Dedicated new scene composition, animation/VFX polish, mobile performance/device verification, hosted multiplayer and App Store release work remain open.

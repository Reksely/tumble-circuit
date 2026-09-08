# Local gameplay verification — 2026-09-07

Unity 6000.0.83f1 on Apple Silicon. This evidence covers the local gameplay foundation, not online multiplayer or App Store readiness.

## Automated checks

- EditMode: 4/4 passed. Entrant identity, duplicate finish, capacity, elimination, cosmetic transaction and daily-claim invariants.
- PlayMode: 9/9 passed after fixes (2026-09-08 00:50 UTC). Four original race courses completed through actual CharacterController movement and trigger checkpoints by all eight deterministic test couriers. Both survival courses reach a terminal outcome with one winning place. Jump/dive generate their expected impulses; skipped checkpoints do not qualify; race falls reset to the saved checkpoint. All 32 starting positions have floor beneath them. The camera has a clear ray to the followed courier when passing the departure gate.
- Evidence: `Verification/editmode.xml`, `Verification/playmode.xml`, and corresponding Unity logs (generated artifacts, excluded from git).
- PlayMode tests use a fixed simulated frame duration and the real Unity physics engine; they are accelerated in headless execution. They do not establish device frame rate, touch usability, subjective fun or networking quality.

## Bugs found and corrected

1. Qualified couriers remained collidable and blocked the narrow Cloud Hop finish lane. Qualification now disables that courier's controller collision; the same traversal test then passed with all eight finishers.
2. End-of-round losers were marked on their actors but not in the standings. EndRound now records the elimination in both places, keeping the survivor counter and terminal result consistent.
3. Full 32-player grids extended behind the initial platform. Departure decks now cover every spawn position.
4. Canvas fitting used stale dimensions after a Game panel resize. It now checks the actual safe-area canvas dimensions as well as the screen safe-area rect. Standalone resize verification remains necessary.
5. Standalone visual testing showed robots lying flat during races: runtime animation replaced the FBX's -90-degree import rotation. Animation now composes with the imported rest rotation and preserves limb rest rotations. A model-bounds assertion verifies the upright idle pose. World-space sign text was also mirrored and has been corrected.

## Visual evidence

Unity rendered the original Blender courier with materials on the home stage. Source asset preview was inspected. The macOS standalone build, including the camera fix, succeeded with zero errors/warnings (about 110 MiB); its home UI fit the standalone window. A live race launched, exposed the model orientation issue above, and triggered the subsequent fix/test/rebuild. The rebuilt macOS app then showed upright couriers and readable signs in a live knockout race. The home, tutorial and solo practice flows opened; jump/dive and dash buttons responded, including the dash cooldown. The departure sign could obscure the player, prompting a camera collision fix and a new regression test, which passed. No shader/compile errors remained in the passing test run. Computer-use access later timed out, so post-fix camera framing still needs a visual check in addition to the passing obstruction test. Touch and controller hardware verification are separate checks.

## Release toolchain

Xcode selection points at `/Volumes/HermesData/Applications/Xcode-26.6.0.app/Contents/Developer`. An Apple Development signing identity is installed; no connected physical iOS devices were reported. Platform modules are in the editor's sibling `PlaybackEngines` directory, including iOSSupport. Unity iOS export succeeded with zero errors/warnings. Xcode Release compilation for generic iOS succeeded with signing disabled and iOS 26.5 SDK; evidence is `Verification/xcode-ios-build.log` and `Builds/XcodeDerived/Build/Products/Release-iphoneos/TumbleCircuit.app`. This export predates the latest follow-camera change. A signed archive and physical-device run remain unverified.

Apple currently requires Xcode 26 and iOS/iPadOS 26 SDK or later for uploads. Using that SDK does not itself establish submission readiness. [Current SDK requirements](https://developer.apple.com/news/upcoming-requirements/)

## Next required work

Further standalone visual QA, current-revision iOS export and device validation; real server-authoritative multiplayer and private parties; ranked/team/live-service systems; expanded art/audio/feedback; content balance; original branding/icon; complete privacy/support/store materials; production deployment and release archive. The user goal remains active.

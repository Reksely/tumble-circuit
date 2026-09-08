# Gameplay HUD and Orbital framing

The native audit preceded implementation (`4566e31`). This checkpoint replaces the oversized live instructions with compact counters and a brief course/countdown intro, original vector touch controls, a dash recharge ring, a small player marker and explicit spectator switching. Desktop hides touch controls by default; Settings has a temporary touch preview. Battle charge/attack indicators now share a compact top row. Repeated Prism/blocks/Bloom replenishment announcements and the incorrect survival delivery start message are removed. Settings uses the lobby components and fixes the overlapping help/back actions. Orbital uses a fixed arena camera instead of following jump height.

The approved character, bot policy, game rules, inventory and network protocol are unchanged. Gates obstructing race views, inactive characters still visible on the arena, elimination effects, bot formations, Petal balance, other pages/results and environment art remain outstanding.

Verification:

- 43 PlayMode checks passed: new HUD state/camera tests plus existing CoursePlay, PrismPond, BloomHunt and BloomBattle suites (`Verification/hud-tests.xml`, `hud-tests.log`). An initial test-only namespace error was corrected before this passing run.
- macOS development build succeeded at 2026-09-08T17:41:21Z, zero errors and one existing Unity Services association warning (`Verification/hud-build.log`). Existing Apple Development signing and strict/deep signature verification passed.
- Native captures in `Verification/hud-native-20260908/`: `settings.png`, `prism-intro.png`, `prism-live.png`, `prism-spectator-switch.png`, `skyport-touch.png`, `touch-jump.png`, `touch-dash-cooldown.png`, `touch-recharge-ring.png`, `battle-compact-meters.png`. Actual mouse presses triggered jump/dash and changed the spectator target. Orbital's full arena remains visible after elimination (`orbital-touch-live.png`, despite that filename being a spectator frame).
- No exception/error matches in the captured native log at verification time. This was desktop native QA with touch preview, not physical phone/controller/performance or a new online settlement test.

This is a verified improvement checkpoint. The overall game remains unfinished and not store ready.

# Computer Use handoff — for Codex

Claude does the ordinary coding; Codex owns Blender authoring and normal-Mac visual
review. Everything below needs eyes on a running game or a Blender GUI, which is why
it is not done in code. Nothing here is urgent enough to justify a build of its own —
fold it into the next normal Mac candidate.

Written 2026-09-09 after the code batch described in `docs/release/` and the ledger in
this session. Backend is 66/66 on the isolated test database. No publish, no deploy.

## 1. Blender — head cosmetics on both bodies (only if the visual check below fails)

`WardrobeTests.WearablesFollowNativePivotsAndKeepGameplayCollisionUnchanged` was one of
the 13 recorded PlayMode failures. It fails at `WardrobeTests.cs:20`, meaning no
transform whose parent is named `Head` matched a cap/crown/headphones child.

`CourierWardrobe.Attach` (`Assets/Game/Scripts/CourierWardrobe.cs:29`) looks up a
transform named exactly `Head`. The current `Assets/Game/Resources/CourierBuddy.prefab`
**does** contain both `Head` and `Cloud_Head`, so this may already be resolved by your
character pass — the failure was recorded before it.

Please check in the normal Mac game, on **both** `body_cloud` and `body_mallow`:
- `head_captain` (CaptainCap), `head_crown` (SignalCrown), `head_orbit` (OrbitHeadphones)
- Does each sit on the crown of the head, not floating, not sunk, not clipped by the
  9% shorter `Cloud_Head` or the wider mittens?
- `back_jets` (TwinJetPack) should sit behind the body, centre roughly z −0.2 to −1.

If any of them float, clip or attach to the wrong pivot, that is Blender pivot work on
`ArtSource/courier_buddy.blend` / `courier_mallow_round.blend`. Keep the named animation
pivots intact. If they all look right, say so and I will re-point the test instead.

## 2. Visual review — two new screens (no Blender work expected)

New account-deletion flow, reachable from Settings → YOUR ACCOUNT:
- `DELETE ACCOUNT` button at the bottom of the account screen.
- `DELETE YOUR ACCOUNT?` confirmation screen with `KEEP MY ACCOUNT` / `DELETE FOREVER`.

Please confirm the body copy fits its box at the normal Mac window size and that the
warning text is not clipped. The copy is deliberately blunt because the action is
irreversible. Do **not** actually confirm a deletion on any account you care about; it
erases skins, bolts, pass progress and clan membership and cannot be undone.

## 3. Visual review — the two props you just authored, in a real round

Both are baked and verified to carry **zero colliders**, with the palette mapping the
existing `GardenArtImport` rules already produce:
- `SeedCannon`: `CannonMouth`→493752, all five `CannonRim*` (including your new
  `FrontBand`/`RearBand`/`PivotLeft`/`PivotRight`)→FFD0DB pink rim, `CannonBase`→A6DCC8,
  `CannonShell*` (including `SupportLeft`/`SupportRight`)→EBA6B7 shell.
- `TippingPlank`: all five `_Cream*` parts→FFF0D6 trim, `_Surface`→EBA6B7.

Please look at them in play rather than in a clean-camera render:
- Snowball Summit (course 12) — the cannons sit at the ice-sheet sides. Do the new bands
  and pivot caps read at gameplay distance, or do they disappear into the barrel?
- Tilt Top Garden (course 11) — the plank tips around its long axis. Does the inset pink
  surface still read as the walking surface against the cream trim while tilted, and does
  the trim stay inside the original outer bounds at full tilt?

## 4. Pacing check — Bloom Hunt is 75s again, not 90s

`MatchDirector.RoundDuration` had no branch for Collection, so Bloom Hunt silently ran
90s after `92337c9` slowed survival pacing through the shared non-race branch. It is back
to its designed `BloomHunt.RoundSeconds=75`. Please play one Bloom Hunt round and say
whether 75s feels right or whether the longer round was actually better; the two tests
that encode 75 can be changed if the answer is "90 played better".

## 5. Emote after respawn

`RunnerMotor.Teleport` now clears the playing emote. Previously an emote kept performing
across a respawn while the courier stood at the new spawn point. Please emote, fall, and
confirm the courier arrives at the respawn idle rather than mid-performance.

## 6. Camera batch — exact controls to verify on the normal Mac candidate

Candidate: `/Volumes/HermesData/Unity/Projects/stumble_game/Builds/candidate/Tumble Circuit.app`
(built and strict-signature verified 2026-09-10; iPhone build number restored to 7).

Free look is new. An untouched view reproduces the previous camera exactly, so anything
that looks different at rest is a bug, not the feature.

**Gameplay**
- **Touch**: drag anywhere that is not a control to orbit. Yaw is unbounded, pitch clamps
  to −18°..64°. Hold the stick with one finger and drag with another — both must work at
  once. A drag that *starts* on the stick, jump, dash, emote or any panel must move only
  that control and never the camera.
- **Desktop**: hold **right mouse** and drag to orbit; **scroll wheel** dollies within
  0.62×–1.35× of the authored distance.
- **Controller**: **right stick** looks, with the same limits. A resting stick must not creep.
- **Recenter**: a marker button appears left of Pause *only once the view has been moved*;
  it returns to the authored angle exactly. Nothing snaps back on its own while you look.
- Movement is camera-relative: after orbiting 180°, pushing the stick "up" must run the
  courier toward the top of the screen, not back down the course.
- Each new round starts recentred. Pausing mid-drag must not leave the camera stuck.
- **Spectating**: the same orbit follows the spectated courier.

**Race framing changed** — the chase camera pulled in about 9%, from `(0, 7.5, −11.5)` to
`(0, 6.9, −10.45)`. Survival keeps its wider `(0, 10, −13)`. Please compare against
`/Volumes/HermesData/Downloads/ScreenRecording_09-08-2026 19-12-40_1.mp4` and say whether
this is closer to the reference, too close, or not close enough — it is a proposal, not a
settled value. Watch for sky or terrain clipping at the pitch extremes.

**Lobby / skins preview**
- Drag the visible courier to spin it a full 360°; vertical travel is deliberately small.
- Wheel zoom is bounded to 0.86×–1.18× so the approved framing cannot be broken.
- Changing preview context (opening skins, picking a cosmetic, returning to the lobby)
  resets the view.
- Dragging a **card, list or button** must scroll or select as before and must never spin
  the courier.

**Spectator leave** — while eliminated, a `LEAVE MATCH` button is now on the HUD itself,
no pause detour. It runs the same cleanup as the pause menu. Please verify leave → back to
lobby → queue again → land in a *new* match, twice in a row, rather than reconnecting to
the abandoned one.

## Reserved / ownership

Claude did not touch `ArtSource/seed_cannon.blend`, `Assets/Game/Art/Models/SeedCannon.fbx`,
`ArtSource/tipping_plank.blend` or `Assets/Game/Art/Models/TippingPlank.fbx`. All other
`ArtSource/*.blend` and character FBX WIP from your dusk/model pass is preserved untouched.

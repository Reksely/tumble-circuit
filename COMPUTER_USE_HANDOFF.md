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

---

# Consolidated verification handoff — 2026-09-10

Implementation-only pass, per the owner's override: **nothing was built, run or tested in
this pass**. Everything below is source that compiles-by-inspection only and needs one
combined verification before any candidate is trusted. No TestFlight, no deployment.

## Defect I introduced and have now fixed

The camera surfaces committed in 13ba2b8 **did not work**. `GameHud.Box()` sets
`Image.raycastTarget = false`, so attaching `OrbitSurface` to a Box received no gestures at
all. Both surfaces now use a new `OrbitLayer()` helper that creates a transparent,
raycast-enabled, canvas-stretched image and calls `SetAsFirstSibling()`. Camera orbit has
therefore **never actually been exercised** — treat it as unverified, not as a regression check.

## What to verify, in one pass

1. **Compile.** Several files use C# 9 or-patterns and `??=`; confirm the project's language
   level accepts them.
2. **PlayMode suite.** Expect the previously recorded set minus Bloom Hunt. New/changed:
   - `CameraOrbitTests` (6, new)
   - `RunnerJumpTests.JumpAndDiveTravelStayInsideTheirTunedBudget` (new) — prints
     `JUMP_TRAVEL standing/running/dive`. **Report those three numbers.**
   - `RunnerJumpTests` dive assertion is `> 9` and `DiveBoost` is now `9.5`. That margin is
     thin by design; if it fails, the constant is the thing to discuss, not the test.
3. **Backend suite** on `circuit_backend_test` only. `matches.settle` now grants earned
   skins, so `backend.test.ts` settlement cases are the ones most likely to move.
4. **Then** a normal Mac candidate, and only then the internal-TestFlight decision.

## Manual checks that need eyes

- **Camera orbit** — controls listed in section 6 above. It has never run; check ownership
  first (drag on stick must not move camera; second finger must orbit while steering).
- **Celebration** — every completed level now stages a short camera-facing celebration for
  the local courier using the authored Hop/Wave/Cheer clips, cycling by round, then a brief
  `QUALIFIED` / `ELIMINATED` word that fades. Staging begins only after the outcome is
  already confirmed, so it must never interrupt live play. Confirm it reads as happy and
  short, and that the courier actually turns to face the camera.
- **Music** — three original themes (lobby / race / survival) with three phrase variations
  each, crossfaded at loop boundaries, ducked under outcome cues. Confirm it no longer feels
  like one repeating loop, and that the race and survival themes are distinguishable.
- **Volumes** — Settings now has separate MUSIC and SOUND EFFECTS steps (OFF/LOW/MEDIUM/FULL).
- **SFX** — added landing (own courier only, above a fall speed threshold), bloom pickup,
  countdown ticks, and distinct qualify/eliminate stingers. The menu click stays silent
  deliberately. Confirm nothing is annoying or spammy.
- **Jump** — dive boost cut from 12 to 9.5 with faster decay; the plain jump arc is
  deliberately **unchanged** so authored gaps stay feasible (widest is ~5.5 units, course 2
  z 118->131). Confirm gaps are still clearable and the dive still feels worth using.
- **Performance** — run with `TC_PERF=1` and report the `TC_PERF` lines. They separate
  `avg_ms`, `worst_ms`, `main_ms`, `gc_bytes_per_frame` and `net_lag_ms` so "lag" can be
  attributed instead of guessed. `net_lag_ms` is presentation lag, not ping.

## Blender / art requests

None new. Sections 1-5 above still stand. Both completed prop exports are untouched, as are
the approved C palette and narrow proportions.

## Addendum — 2026-09-10 second pass

Consolidated ledger: `docs/release/completion-ledger-2026-09-10.md`.

New since the last section, all unverified:

- **Cosmetics change WITHDRAWN — please ignore the earlier request to inspect Mallow.**
  The previous addendum claimed `CourierSkins.Resolve` wrongly treated `body_cloud` and
  `body_mallow` as complete skins. That was my error, and the change has been reverted.
  `CompleteSkinTests`, added in the same commit as `CourierSkins.cs`, proves the base bodies
  are *deliberately* complete looks that ignore modular hats, backpacks and paint. Mallow
  keeps its cream tint. Nothing in the wardrobe changed; there is no art call to make here.
- **Batch reward claims** report `claimed` / `alreadyClaimed` / `failed` / `reasons` /
  `complete`, and the rewards screen no longer says "collected!" when part of a batch failed.
  Rewards already granted are never rolled back.
- **Bot recovery** gained a straight-back fallback when both side-steps are over open air.
- Three fixtures repaired: BlockDash dive (consecutive-frame double tap), WorldFeedback
  (needs `TC_ART_EFFECTS=1` in batch mode, now self-set), garden set names.

Still needing a human, not code: the App Store Connect agreement, one combined verification
pass (now partly done — see the Google-auth addendum below), the Mallow/framing/deck-geometry
art calls, and playtest evidence before any jump-arc or bot-difficulty tuning.

## Addendum — 2026-09-09 late: signed Mac candidate is READY for GUI review

**Build:** `Builds/candidate/Tumble Circuit.app` (325 MB, development build, universal).
Signed with the existing `Apple Development: Alexandre Fomchenko (SU2956C2N7)` identity,
`codesign --verify --deep --strict` passes, `com.courierclub.tumblecircuit`, team T5AFCHT6YV.
No signing credentials were changed and no Apple agreement was accepted.

This build is the gate for TestFlight: **iOS build 8 will not be uploaded until you pass
the GUI checks below.** The archive is being prepared in parallel so it is ready the moment
you sign off.

### Verification behind this build

- **PlayMode: 169/169 pass**, zero skipped (`Verification/verify10.xml`). The ServicePlay
  pair ran against the isolated API on 127.0.0.1:59436, not the live beta.
- **Backend: 66/66** on the isolated `circuit_backend_test` database. Unchanged since, as no
  backend source was touched in this pass.
- Live beta6 was left alone throughout: API 59435 and the allocator are still up.

### What changed since your last look, and what to actually check

1. **Prism rings expand noticeably faster.** This is the one real gameplay change and the
   most important thing to eyeball. The first ring used to be *impossible to jump* while
   standing still: its contact band took .534 s to pass a courier but a jump only clears the
   beam for .543 s, leaving a 9 ms take-off window on a 20 ms tick. A ring's sweep is now
   capped at 5.1 s. **Please check the ring still reads as a fair, telegraphed hazard and
   does not feel like it snaps outward.** The 1.65 s warning is unchanged.
2. **Prism rounds may now run to the 105 s timeout.** With rings survivable, attrition drops.
   Measured across 9 seeded crowds (`Verification/bot-survival-metrics.csv`): most still
   settle by elimination between 18 s and 66 s, but one seed now reaches the full 105 s and
   ends on the administrative ranking. That is implemented, supported behaviour, not a hang —
   but **if a 105 s Prism round feels like a stall, that is a balance call for the owner**,
   and it is the kind of thing only a playtest can answer.
3. Everything from the previous addendum still applies: camera orbit, music/SFX, celebrations,
   the LEAVE button, race framing pulled in ~9%.

### Still explicitly NOT verified by any test

The camera, audio, celebrations and the LEAVE button have **never been seen running**. Tests
prove they compile, wire up and arbitrate input; they cannot prove they look or sound right.
Same for the two Blender props — please confirm `SeedCannon` and `TippingPlank` look correct
in place, since the normal `GardenArtImport` bake ran in this build and colliders were
asserted unchanged.

### One art caution for whoever touches materials next

`Assets/Game/Art/Materials/Signal_Mint.mat` loses its `_EMISSION` keyword every time Unity
runs in batchmode against the iOS target — it silently rewrites `m_ValidKeywords` to `[]`,
which would kill the emissive glow. I reverted it twice this session. **Check `git status`
for that file after any batch run and revert it rather than committing the stripped version.**

## Blender / art requests

None new. The completed `SeedCannon` and `TippingPlank` exports remain untouched, as do the
approved C warm-dusk palette and the narrow .88X proportions.

---

# Addendum — 2026-09-10: owner feedback batch (shop, run cycle, camera, nameplates, daily lineup)

Everything below is **implemented and test-verified, and none of it has been looked at**. No iOS
archive, no upload, no deploy. The live beta6 API and worker are untouched: the daily rotation and
its queue gate exist only in source and on the isolated test database.

Candidate for GUI review: `Builds/candidate/Tumble Circuit.app`, built 2026-09-10 00:26 and
signed with `Apple Development: Alexandre Fomchenko`, `codesign --verify --deep --strict` clean.

## Verification behind this build

- Unity PlayMode focused batch **41/41**: `Verification/batch-focused-tests.xml`
  (CourierAnimation, CourierEmote, CourierExpression, CameraOrbit, GameplayHud, OrbitalFloor,
  LobbyFlow, RewardsUi, CosmeticPreview, PartyUi, MapCapacity, RaceProtocol).
- Backend **69/69** plus `tsc --noEmit` clean, against `circuit_backend_test` only.
- Prepare bakes the run cycle automatically: the build log shows `COURIER_RUN_IMPORTED` directly
  after `COURIER_EMOTES_IMPORTED`.

## What changed, and what to actually look at

1. **Run cycle replaced** from `ArtSource/courier_run.blend` (frames 1-25 @24fps, four keyed
   pivots). Width pumping while running is **gone**; the body bob is now restrained (peak .065 to
   .026) and applied after the clip; playback follows ground speed (`RunTopCadence` 1.45 cycles/s,
   floor .4) instead of wall clock. **Watch the legs and arms at full sprint and at a crawl.**
2. **Camera much closer.** Race chase seat 12.52 -> 8.34 units (~33% nearer) and slightly flatter.
   Survival/Collection, which is what Orbital Sweep uses, pulled in 35% (`ArenaPullIn = .65`).
   **This is the owner's main visual priority: say whether hazards still read far enough ahead,
   especially the first obstacle after a spawn and the Orbital Sweep sweeper.** Free look at rest
   is unchanged by construction.
3. **Nameplates replace the yellow head arrow.** Every active courier is labelled; own name in
   lobby yellow, everyone else white. Plates hide behind camera and offscreen and drop rather than
   stack when they collide, nearest courier winning. **Check readability in a 32-courier start.**
4. **Bot usernames** are now 32 distinct id-derived handles (e.g. `Noodlehop`, `Zippyzoom`).
   Deterministic from the slot id, so authority and replicas agree with no wire change.
5. **Preview turning direction fixed** in lobby, skins and matchmaking: the preview is a turntable
   and now follows the finger. Gameplay movement and the gameplay camera are untouched.
6. **Matchmaking preview no longer stretches** (a 690x590 rect was showing a square 768x768 render)
   and can be spun by dragging it.
7. **Shop redesigned** to the recording's composition: left category rail, one strong featured
   hero with a live 340px portrait and an action bar, clearer 2x3 cards. All earned; no price, no
   ads, no currency purchase anywhere in the copy.
8. **Play is a curated daily lineup** driven by a server-authoritative rotation
   (`GET /v1/playlists`), a pure function of the UTC day, with a live "RESETS IN" countdown.
   Practice / Custom Party / Events sit below it as secondary. Custom keeps its full settings flow.
9. **Spectator HUD spacing**: the recenter button no longer sits on top of the match timer.

## Two defects found and fixed during this batch, worth knowing about

- The run cycle first went through an FBX export and came out with the **right leg wrong by a
  constant 16 degrees on every frame** — that pivot is the one whose object rest rotation was left
  at -6 degrees by keying, and Blender's FBX exporter folds a non-identity rest into the curves it
  writes. The left leg, resting upright, was exact. The importer now reads the evaluated curves
  from `Assets/Game/Art/Animation/CourierRun.json` and the baked values match the authored keys
  exactly. `CourierRunImport` refuses any pivot that does not rest upright, so this cannot return
  silently. **The .blend was never modified; its hash is unchanged.**
- The Play screen asked for the lineup whenever it had none while a failed fetch redrew the Play
  screen, so an unreachable service looped (synchronously, when the fetch failed before awaiting).
  The backoff is now claimed inside `RefreshRotation` before any other early return.

## Still explicitly NOT verified by anything

- **Nothing here has been seen running.** Every layout number above is a proposal until reviewed.
- Nameplate overlap thresholds and plate size are heuristics, unvalidated at a real 32-player start.
- Shop and Play screen layouts are unverified at 1600x900 and never checked at phone aspect.
- The daily rotation has never run against the live API. `Config.queueAnyMode` defaults to **off**,
  so a deployed server would start refusing modes outside the day's lineup — deliberate, but it
  means client and server must ship together.
- No Apple sign-in round trip, no physical device, no iOS build of any of this.

## Carried over from before, still open and untouched by this batch

Items 1-6 of the original handoff above remain: wardrobe head-cosmetic pivots on both bodies,
the account-deletion screens' copy fitting, SeedCannon/TippingPlank readability in a real round,
whether Bloom Hunt plays better at 75s or 90s, emote-after-respawn, and the free-look camera
control pass. The camera item now matters more, because the seat moved.

---

# Addendum — 2026-09-10: owner follow-up batch (names, emotes, result scenes, daily events, graphics, level text)

Implemented and test-verified; **none of it has been seen running**. No build was made: the Mac
candidate the owner was playing (`Builds/candidate`, 00:26) is untouched, no service was restarted,
nothing was committed, and no iOS archive or upload was produced.

## Verification

- Unity PlayMode focused batch **77/77**, zero compile errors: `Verification/followup-focused-tests.xml`.
- `WorldFeedbackTests` **2/2** run separately **with a graphics device**
  (`Verification/worldfeedback-graphics.log`) — it cannot pass under `-nographics` because
  `WorldFeedback.Available` requires a real graphics device, so a headless run proves nothing there.
- Backend **71/71** plus `tsc --noEmit` clean, against `circuit_backend_test` only.

## What changed

1. **Name labels** — the pill behind every name is gone. Bare text, outlined on all four sides so it
   reads over pale sky and dark scenery; own name in lobby yellow, everyone else white; nothing
   takes raycasts.
2. **Emotes** — a chosen emote now plays at **full weight** for its whole length (the old ease-in/out
   only shrank a clip that already starts and ends at rest, which is why they looked invisible), and
   a .05s grace stops a one-frame `isGrounded` flicker from cancelling it instantly. The performer
   pops and turns to face the camera, a star ring marks the first beat, and pooled speech bubbles
   float above whoever is performing — which is what makes a distant remote player's emote legible.
   Remote path confirmed end to end: HUD -> `tc/emote-request` -> server validation and 3s cooldown
   (unchanged) -> `tc/emote` -> `NetworkRace.PresentEmote` -> the replica's `CourierAnimation`.
   No snapshot fields added, so the 1200-byte/32-runner budget is untouched. Picker rebuilt as six
   156x152 tinted tiles with drawn stickers at 1040,288.
3. **Result / elimination / fall scenes** — staged rather than flat. A qualifier drops onto the
   podium, lands with a squash, turns square to the lens and plays a Twirl under a confetti shower;
   an eliminated courier floats down with a half-strength settle under drifting petals and then a
   Shy. Round board gets page dressing and a spotlight on the local courier's cell. Each scene has
   one clear next action behind a breathing halo. In-world elimination no longer dives the camera
   through the floor; it lifts, pulls back and clamps its look target.
4. **Daily events are real, not a reskin** — `Backend/src/events.ts` derives the day's two activities
   as a pure function of the UTC date (same seeded PRNG as the mode rotation) and MATERIALISES them
   idempotently, because progress and claims are foreign-keyed to `events(id)`. Ids are
   `daily_<key>_<YYYYMMDD>` — dated so yesterday's progress and its `event:<id>` ledger row stay
   valid, and underscore-shaped because `POST /v1/events/claim` validates `^[a-z0-9_]{1,40}$`.
   Six activities vary metric, target, route and reward; rewards are bolts and already-earnable
   catalogue skins only. **Nothing existing is ever deleted, shortened or rewritten** — the live
   Skyport Rush keeps its window and all progress against it.
5. **Graphics settings** — Auto/Low/Medium/High that move real renderer state: URP render scale,
   MSAA, HDR, post, AA, shadow distance/cascades/map size. Auto resolves from real capability
   signals through a pure, testable function with a hard mobile cap, so Auto can never hand a phone
   High. **iPhone 17 Pro Max resolves to MEDIUM** — render scale .8, 60fps, FXAA, post on,
   40m/2-cascade/1024 shadows. Explicit choice persists through `ProfileStore` and beats Auto.
   No physics or tick value is touched.
6. **In-world text is gone** — `CHECKPOINT n`, `DELIVERED!`, `DEPARTURES`, the arena name board and
   the BloomBattle `TEAM <name>` board. Triggers, checkpoint counts and finish logic are unchanged.
   The words are replaced by a visual language: orange chevrons plus ordinal pips for checkpoint
   number, an ink-on-cream checker at the finish, and a beacon that pulses on the gate *you* need
   next, turns mint once cleared and stays dull further ahead (steady under reduced motion). Glyph
   markers (arrows, snowflakes) were deliberately kept — they are markers, not copy.

## Decisions taken on the owner's behalf, worth a second opinion

- **Desktop High is pinned to 60fps, not display-paced.** The tier work originally made desktop High
  follow the display; on a 120Hz panel that doubles GPU load and heat, and it would have silently
  changed pacing for a player who never asked. Tiers now change what is drawn, never how fast.
- **Gameplay turning was NOT inverted and was left alone.** Keyboard, gamepad, touch stick and
  free-look steering all map correctly and the courier faces its direction of travel; the inversion
  was only the preview turntable, which applies yaw to the subject instead of orbiting a camera.
  `SteeringTests` now pins gameplay so a future preview fix cannot leak into it.

## Defect found and fixed while working here

`GameBuild.Prepare()` hardcoded `PlayerSettings.iOS.buildNumber = "1"`. Prepare runs before every
bake, playtest and desktop build, so the number recorded as 8 in `ec52715` was being reset to 1
whenever anyone imported an asset — and App Store Connect rejects a build number that goes
backwards. Prepare no longer sets it; `Export iOS`/`Simulator` still set it from `TC_BUILD_NUMBER`.
The file is back at 8.

## Still NOT verified by anything

- **Nothing in this batch has been seen running.** Every layout, timing and framing value is a
  proposal until reviewed on screen.
- Emote bubble placement, the picker at phone aspect, both result scenes, the Events page and the
  new gate signage have never been rendered.
- The graphics tiers have never been applied on a real device; the iPhone preset is a resolution
  rule, not a measured frame rate.
- The daily rotation and daily events have never run against the live API. `Config.queueAnyMode`
  defaults to enforced, so client and server must ship together.
- No Apple sign-in round trip, no physical device, no iOS build of any of this.

## Optional Blender clips (nothing is blocked on them)

- `Settle` (~1.4s, once): soft two-footed landing for the eliminated scene — knees-bend squash,
  small forward wobble, arms out, straighten with a sheepish head tilt. Today that settle is
  procedural followed by the generic `Shy`.
- `Tumble` (~1.5s): faceplant on elimination in world, where `Out` is currently a static tilt/roll.
- `Bow` (~1.2s) or `Slump` (~2s loop): winner flourish / eliminated idle on the results stage.

---

# Supabase auth — provider setup root must do (2026-09-10)

Branch `game/auth-supabase`, based on `6f29868` (the committed beta9 batch) in the existing
checkout `/Volumes/HermesData/Unity/Projects/stumble_game`. No remote exists and none will be
created. beta9 and iOS build number 9 are preserved untouched on `game/tumble-circuit`.

Everything below is verified against the current official guides (auth-apple, auth-google,
redirect-urls, jwts), not from memory. Values marked <ref> come from the new project.

## 1. Supabase project — dedicated, NOT "Korpi AI Main"

Create a new project (suggested name `tumble-circuit-auth`). Send back:

| What | Env var | Notes |
|---|---|---|
| Project URL `https://<ref>.supabase.co` | `TC_SUPABASE_URL` | backend + client |
| Publishable (anon) key | `TC_SUPABASE_PUBLISHABLE_KEY` | client-safe, may ship in the game |

**Do NOT send the service-role key or the JWT secret.** Neither the game nor the backend needs
one: the backend verifies tokens through the project's public JWKS at
`https://<ref>.supabase.co/auth/v1/.well-known/jwks.json` using `jose`, which is already a
backend dependency. Expected issuer `https://<ref>.supabase.co/auth/v1`.

**Please confirm the project uses asymmetric JWT signing keys** (Auth -> Signing Keys; RS256/ES256).
The JWKS endpoint only returns keys for asymmetric projects. If it is on a legacy shared secret,
rotate to an asymmetric key — otherwise the only verification path is a shared secret, which the
docs discourage and which would put a secret in the backend for no benefit.

## 2. Apple — native iOS, no secret needed

Bundle `com.courierclub.tumblecircuit`, team `T5AFCHT6YV`. The existing native bridge sends the
Apple ID token to Supabase (`signInWithIdToken`), so this is the native-only path:

- Supabase -> Authentication -> Providers -> **Apple** -> enable.
- **Client IDs** field: `com.courierclub.tumblecircuit`
- Leave the OAuth secret settings blank. Per the guide: "If you're building a native app only, you
  do not need to configure the OAuth settings."
- Nonce binding is handled in code: **hashed** nonce goes to Apple, **raw** nonce goes to Supabase.

**Open question for you:** Apple sign-in on the **macOS standalone** build. Sign in with Apple is
not available to a Unity Mac player the way it is on iOS. Either (a) Mac offers Google only, or
(b) we add Apple web OAuth for Mac, which then needs a Services ID (e.g.
`com.courierclub.tumblecircuit.web`) listed **first** in Client IDs, a .p8 secret key in Supabase,
and Return URL `https://<ref>.supabase.co/auth/v1/callback` in the Apple Services ID "Website URLs".
Tell me which and I will build to it. (a) is less setup and covers Mac testing via Google.

## 3. Google — one Web OAuth client

In Google Cloud (the project you are reauthenticating):

- OAuth consent screen: External; app name "Tumble Circuit"; scopes **`openid`, `email`, `profile`
  only** — nothing sensitive, so no verification review is triggered.
- Credentials -> Create OAuth client ID -> **Web application** (this is the client Supabase uses,
  even though the game is native).
  - **Authorized redirect URIs:** `https://<ref>.supabase.co/auth/v1/callback`
- Paste the resulting **Client ID** and **Client Secret** into Supabase -> Providers -> Google.

No iOS/Android Google client is needed: the game opens the system browser and lets Supabase run
the OAuth exchange, so Google only ever redirects to Supabase. **No Google secret goes anywhere
near Unity.**

## 4. Supabase -> Authentication -> URL Configuration

**Site URL:** `com.courierclub.tumblecircuit://auth-callback`

**Redirect URLs** allowlist (wildcards `*` and `**` are supported; separators are `.` and `/`):

```
com.courierclub.tumblecircuit://auth-callback
com.courierclub.tumblecircuit://auth-callback/**
http://127.0.0.1:*/auth/callback
http://localhost:*/auth/callback
```

The custom scheme is the iOS callback (ASWebAuthenticationSession). The loopback entries are the
macOS/desktop callback: the game opens a local listener on an ephemeral port, so the port cannot
be fixed in advance — hence the `:*`.

## 5. Native asset the build needs (I will add this in code, listed so it is not a surprise)

- iOS `Info.plist`: `CFBundleURLTypes` -> `CFBundleURLSchemes` = `com.courierclub.tumblecircuit`,
  so the OAuth callback returns to the app.
- Sign in with Apple entitlement — already present for the existing bridge; I will verify.

## 6. Until the URL arrives

All configuration is env-driven with no baked-in project. Nothing is hardcoded, and the client
refuses to start a provider flow when it is unconfigured rather than silently falling back to a
guest account.

## 7. Code verified on the branch — 2026-09-11

The batch was written 2026-09-10 01:41-02:02 EDT and then the session died twice: the Codex thread
hit its usage limit at 05:40 UTC, and the helper ran out of boot-disk space minutes later. None of
it had been compiled or run. It has since been compiled and tested on `game/auth-supabase` with no
other source changes:

- **Backend 80/80** on the isolated `circuit_backend_test` database (71 pre-existing + 9 new) and
  `npm run check` clean.
- **Unity PlayMode 22/22** for the new `SupabaseAuthTests` + `WelcomeFlowTests`, and **99/99** once
  the established 18-class combined suite is included — removing the guest path regressed nothing.
- One test defect fixed: `VerifiersAndStatesAreSpreadAcrossTheAlphabet` asserted
  `Pkce.ValidVerifier(state)`, which can never hold for the deliberate 32-character state (RFC
  7636's 43-character floor is a verifier rule, not a state rule). Added `Pkce.ValidState` for the
  state's own contract and pointed the assertion at it.
- Not done, deliberately: no Mac candidate build, no TestFlight upload, no backend restart or
  deploy, no provider or Supabase configuration touched. `/v1/auth/guest` stays in the backend for
  the beta9 clients already in the wild; the client no longer calls it.

Sections 1-4 above are now the only blocker: with no `TC_SUPABASE_URL` and
`TC_SUPABASE_PUBLISHABLE_KEY` the welcome screen comes up with both provider buttons disabled and
an honest "sign-in is not configured yet" note, so nothing can be exercised end to end yet. The
Mac app reads those variables from the environment it is launched with (export them before
opening the .app, or `launchctl setenv`), the API service reads them from `api.env` at restart.

Open decision, not a blocker: identity revocation on sign-out or deletion only happens when a
fresh Supabase token is supplied (the client keeps none at rest) or when
`TC_SUPABASE_SECRET_KEY` lets the backend use the admin delete. The result screen reports exactly
which of the two happened, so the copy is truthful either way; requiring a fresh sign-in before
deletion would make revocation the normal path instead of the exception.

---

# Addendum — 2026-09-11: candidate rebuilt and run; the Mac lane is walled by the Keychain

Supabase project **exists now** (created by a sub-agent on 2026-09-11):
`tumble-circuit-auth`, ref `jkwvwhjhnoyxiuseqimu`, `https://jkwvwhjhnoyxiuseqimu.supabase.co`,
ca-central-1, ES256 asymmetric, JWKS verified live, URL configuration applied.
Publishable key and DB password: `/Volumes/HermesData/Unity/tumble-circuit-supabase.txt`
(mode 600, outside the repo). Sections 1-4 above are satisfied except the Google provider,
which is blocked: the signed-in Google account is at its project limit.

Full runtime record: `Verification/mac-candidate-runtime-2026-09-11.md`. In short:

- Rebuilt `Builds/candidate/Tumble Circuit.app` from `game/auth-supabase` (`364c7b1`);
  build `Succeeded`, 0 errors; **signed with the Apple Development identity** (the candidate
  lane builds ad-hoc — sign it, or the Keychain cannot recognise it).
- PlayMode **214 / 211 passed / 1 failed / 2 skipped**. The single failure is
  `WorldFeedbackTests.ReplicaTransitionsEmitOnceAndRespectSnapAndReducedMotion`: the real
  gate is `SystemInfo.graphicsDeviceType != Null`, so `-nographics` can never satisfy it and
  `TC_ART_EFFECTS=1` cannot help. The fixture needs to skip, or the run needs a device.
- Backend **80/80** and `tsc` clean. `JUMP_TRAVEL standing=0.00 running=4.51 dive=4.51` —
  the dive currently measures identical to a plain running jump; the test only asserts
  `dive >= running`, so the "is the dive worth using" question is still open.
- Lobby free look **works**: drag spins the preview the correct way (the inversion is gone)
  and the wheel zooms.
- **Two Mac-lane blockers found by running it.** macOS puts a local-network consent dialog
  in front of the first launch before the window appears; and the game cannot read its saved
  sign-in — `PLAY` and `PRACTICE` both answer with `This build needs permission to access
  its saved sign-in in Keychain Access.` The same toast appears on the older repo-signed
  `Builds/macOS` build, so it is not a re-signing artifact. With no provider configured that
  makes the Mac build unable to start a match at all.
- Therefore gameplay camera orbit, celebration, music, SFX and `TC_PERF=1` are still
  **never run**.

---

## Addendum — 2026-09-11 Google auth live + verification pass

Full runtime record: `Verification/mac-candidate-runtime-2026-09-11.md` (03:20 update). The
Keychain wall in the previous addendum is bypassed by a fresh client profile and root-caused
for the `default` profile; Google sign-in works end to end in the shipped candidate.

- **Google OAuth now exists** — brand "Tumble Circuit" (External) and web client "Tumble
  Circuit Web" created in the dormant GCP project `mythic-brook-339320` ("My First Project";
  the owner account is at its 14-project cap). Client id
  `887644713597-3fh0mfn6vdb7o4iofg4q4v9knq1cann8.apps.googleusercontent.com`, redirect
  `https://jkwvwhjhnoyxiuseqimu.supabase.co/auth/v1/callback`, test users
  sashafomchenko2007@gmail.com and rekselicha@gmail.com. The client secret stays only in
  `/Volumes/HermesData/Unity/tumble-circuit-supabase.txt` (chmod 600, outside the repo).
- **Supabase** — `tumble-circuit-auth`, ref `jkwvwhjhnoyxiuseqimu`, ca-central-1, GoTrue
  v2.196.0, publishable key `sb_publishable_bQwkf313E5zWwabmui9OZw_gC_COfLp`. Google provider
  **Enabled**, confirmed by reopening the panel.
- **Backend defect fixed** — the running API served a stale `Backend/dist`, so
  `POST /v1/auth/supabase` 404'd. Rebuild (`npm run build`) plus
  `node Deployment/service.mjs migrate "<api.env>"` applied migration 018
  (`supabase_identities`, `provider_identities` in `circuit_backend_dev`); `api.env` gained
  `TC_SUPABASE_URL` + `TC_SUPABASE_PUBLISHABLE_KEY`; restarted with
  `launchctl kickstart -k gui/<uid>/ai.korpi.tumble-api`. `/health` ok; the route answers
  400 `INVALID_INPUT` on a probe instead of 404.
- **Verified end to end in the shipped candidate** (`Builds/candidate/Tumble Circuit.app`;
  `TC_CLIENT_PROFILE=freshtest`, `TC_API_URL=http://127.0.0.1:59435`): Google → Supabase →
  loopback callback → backend exchange → "NAME YOUR COURIER" (Verify2026) → signed-in lobby,
  then PLAY → matchmaking → a real round ran. Quitting and relaunching lands straight in the
  signed-in lobby — no sign-in wall for the Apple-Development-signed build.
- **Keychain blocker root-caused (verdict final)** — one stale generic-password item (service
  `com.courierclub.tumblecircuit`, account `session-5D332877…`) written 2026-09-08 by an
  ad-hoc-signed build; its decrypt ACL trusts two dead ad-hoc cdhashes, so reads and updates
  fail `-25293` and delete fails `-25244`. The app cannot repair or remove it; one owner
  delete clears the `default` profile (exact command in the runtime doc). Fresh items, and
  items written by the Apple-Development-signed build, round-trip. Workaround:
  `TC_CLIENT_PROFILE=<new-name>`. Prevention: never launch the Unity-emitted app before
  `NativeSource/sign-mac-playtest.sh` signs it.
- **PlayMode green** — 214 total / 211 passed / 0 failed / 3 skipped with the graphics-device
  skip guard at `Assets/Game/Tests/PlayMode/WorldFeedbackTests.cs:16`; the GPU-path run of
  that fixture alone passed 2/2.
- **Run live in a real round** — music and SFX step independently OFF/LOW/MEDIUM/FULL (both
  restored to MEDIUM); the match-complete page stages the courier on a podium, turns to the
  camera and runs a confetti shower; `TC_PERF=1` in-match avg ≈16.7 ms ≈60 fps,
  `gc_bytes_per_frame=0`, net lag 0–52.1 ms (worst frame was the 2520 ms lobby startup spike).
- **Apple sign-in prerequisites** are written up in `Verification/apple-signin-owner-steps.md`:
  the backend is provider-agnostic (JWKS verification; `provider_identities` allows 'apple')
  and the Mac client still hides Apple (`SupabaseAuth.cs:47`), so only a small client gate
  change plus owner-side Apple key setup remain.

---

## Addendum — 2026-09-11 Keychain self-heal + TestFlight build 11

The Keychain wall in the two addenda above is now repaired in code, not just in the
owner's login keychain. `DeviceCredentials` treated an unreadable record as a fatal
storage fault, so a sign-in left by an earlier signing identity produced a dead end with
no in-app recovery. It now reads such a record as "no session", clears it on a best-effort
basis and carries on; the same tolerance covers writing a fresh session and a local sign
out. Locked-device errors are deliberately not in that set — those are transient, and
acting on them would throw away a good session. Genuine keychain faults still raise
`SECURE_STORAGE_UNAVAILABLE`.

Evidence: `Verification/device-credentials-2026-09-11.xml` (10/10 through new test seams,
no test touches a real keychain) and `Verification/full-playmode-2026-09-11b.xml`
(226 total / 223 passed / 0 failed / 3 skipped; the skips are the two `TC_TEST_API_URL`
service tests and the graphics-device guard). The repaired strings are present in the
shipped IL2CPP metadata (`Data/Managed/Metadata/global-metadata.dat`), so the archive
carries the fix rather than the source tree alone.

**Build `0.1.0 (11)`** was exported, archived and uploaded on 2026-09-11 13:29 local
(`Verification/testflight-upload-11.log`, `Upload succeeded` / `EXPORT SUCCEEDED`).
App Store Connect reports it **Complete**, assigned to **PB / Private Beta**, expiring in
90 days. Apple sign-in stays on for this build: the entitlement is `Default` on the signed
app, the URL scheme is registered, and Supabase Apple client IDs are
`ai.korpi.tumblecircuit.web,com.courierclub.tumblecircuit`, so the native iOS audience is
accepted. Google is enabled and `In production` on its consent screen.

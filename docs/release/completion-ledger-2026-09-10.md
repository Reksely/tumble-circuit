# Tumble Circuit — consolidated completion ledger, 2026-09-10

Source state: branch `game/tumble-circuit`. Everything below is **implementation only**.
Nothing in the last two passes was built, run, tested or deployed, per the owner's override.
No TestFlight upload, no live service change, no live data touched.

## A. Implemented and verified earlier

| Item | Evidence |
|---|---|
| Survival test budget root cause (`cd90d3f` map cap + `fa6896d` 7s intro) | CoursePlay 11/11 |
| Emote capture harness + Wave defect found | `Verification/emotes/` |
| Hands-on flow against isolated API | `Verification/flow/` |
| Maps 11-13 released behind protocol 5, live | two live matches, `humans=1` |
| Stranded-match reaper live | both stranded matches `playing -> cancelled` |
| Wave clip re-authored and visible | leftHand travel 0.120 -> 0.550 |

## B. Implemented since, NOT yet verified (no build/test was permitted)

Camera: free-look orbit for gameplay, spectating, lobby and skins; camera-relative steering;
recenter; bounded pitch/zoom; per-round reset; pointer ownership released on pause/modal.
**Includes a defect I introduced and fixed**: `GameHud.Box` sets `raycastTarget=false`, so the
first implementation of both orbit surfaces received no gestures at all. Now built by a
dedicated `OrbitLayer` helper. Camera orbit has therefore **never actually run**.

Game feel: three original music themes (lobby/race/survival) with three phrase variations,
crossfaded and ducked under outcome cues; separate music and effect volumes; landing, pickup,
countdown and qualify/eliminate cues with a 12-voice/second cap; menu click still silent.

Celebration: every completed level stages a short camera-facing celebration using the authored
Hop/Wave/Cheer clips, cycling by round, then a brief QUALIFIED/ELIMINATED word. Staging starts
only after the outcome is confirmed and the courier is out of play.

Defects fixed: Bloom Hunt 90s -> designed 75s; account deletion implemented end to end; Apple
cancel no longer reported as a connection failure; Apple sign-in now confirms before it can
discard guest progress; emote survived respawn / reduced motion / stale slot cooldown; map
pools wiped on mode change; settled lobbies never aged out; background resume re-syncs;
earned skins granted at settlement instead of only on opening the wardrobe; batch reward
claims report accurate outcomes instead of under-reporting after a partial failure.

**Cosmetics bug found while triaging**: `CourierSkins.Resolve` treated the base bodies
`body_cloud` and `body_mallow` as complete skins and overwrote `head`/`back` with
`head_none`/`back_none`, and forced their paint. Every hat and backpack a player owned was
therefore invisible on a plain body, and the paint slot was inert there. Only `skin_*` entries
are complete authored looks; base bodies now keep the player's head, back and paint.
**Appearance note for review**: Mallow no longer forces its cream tint and uses the player's
selected paint. That follows from the same rule and is a visible change worth a look.

Performance: `PerformanceProbe` (`TC_PERF=1`) separates frame time, worst frame, main-thread
time, GC bytes/frame and presentation lag, which is **not** a ping. One hotspot fixed:
`FixedUpdate` ran three LINQ predicates over every runner 50x/second, now one counted pass.
Music themes are pre-rendered at startup so a round boundary never synthesises audio.

Bots: one provable recovery gap closed. `BeginRaceRecovery` could select no recovery at all
when both side-steps were over open air, leaving the courier pressed into an obstacle for
another detection interval; straight back is now a fallback because that is where it came
from. **No difficulty or speed tuning was invented** — that needs playtest evidence.

## C. Recorded failure triage — 13 originally, classified

Fixed: Bloom Hunt duration (2). Repaired fixture: garden-set names (pre-`Surround`).
Re-baselined: upright-orientation threshold, 1.6 -> 1.45, because the approved .88-width art
makes the courier 1.52 tall.

Repaired this pass:
- **Wardrobe / cosmetic preview** — real code defect, see `CourierSkins.Resolve` above.
- **BlockDash dive** — stale fixture: pressed jump on two consecutive frames, which is exactly
  the accidental double tap the takeoff grace rejects. Corrected the same way `CoursePlayTests`
  already was in `415bf3b`.
- **WorldFeedback replica transitions** — environment-dependent fixture: `WorldFeedback.Available`
  is false in batch mode unless `TC_ART_EFFECTS=1`, so it asserted against a system that could
  never emit. The fixture now sets and restores that variable itself.

Classified, deliberately **not** changed:
- **Results UI (2)** — stale fixtures encoding a superseded results screen. They expect a single
  `ResultStage` portrait plus paged `Result row` entries and `›` buttons; the current screen is a
  thumbnail lineup (`Round podium N`) with no paging. Re-specifying that UI is a design decision,
  not a defect repair.
- **Prism assist (2)** — timing-coupled fixtures. `92337c9` retimed waves from `3+id*6.5` to
  `4+id*8.5` and only partially updated them. At the test's `Elapsed=6`, wave 0 is a Ribbon with
  `ActiveStart=5.65`, roughly 4% through its sweep and nowhere near the courier at z=4.5, so the
  assist correctly returns no jump. The assist logic reads sound; the constants need one run to
  re-derive. Not evidence of a gameplay defect.
- **Authored race decks** — now fails on geometry (`0.03 +/- 0.01`, got `0.0`) rather than a null,
  so the naming repair worked. The remaining difference is art-coupled to the deck/bevel pass and
  needs a look, not a guess.
- **ServicePlay (2)** — require a running backend; environment, not source.

## D. Genuinely blocked — not implementation

1. **App Store Connect API key — NOT DONE, no config path exists.** No `.p8`, no keychain item,
   nothing to point at. Creating one requires accepting Apple's org-level API agreement, which
   binds Korpi AI Inc.; I cancelled rather than accept it for you. Needs your two clicks, or an
   explicit instruction to accept on your behalf.
2. **All verification.** Nothing in passes B and C has been compiled or run. The camera has never
   executed. This needs one combined pass: compile, PlayMode suite, backend suite on
   `circuit_backend_test`, then a normal Mac candidate.
3. **Artwork judgement** — the Mallow paint change above, race framing (pulled in ~9%, a proposal),
   and the deck geometry difference all need eyes.
4. **Balance evidence** — jump and bot difficulty. See below.

## E. Explicit outstanding balance check

The dive boost was cut from 12 to 9.5 with faster decay. **This is not a fix for ordinary jump
distance.** The plain jump arc is untouched, on purpose, so that every authored gap stays
feasible without a test run; the widest is about 5.5 units (course 2, z 118 to 131) against
about 6.4 units of running-jump travel.

If ordinary jump distance still feels too far after playtest, the arc itself is the next lever,
and changing it **requires** the traversal suite green plus a real play session. `RunnerJumpTests
.JumpAndDiveTravelStayInsideTheirTunedBudget` prints `JUMP_TRAVEL standing/running/dive` for that
conversation. Bot difficulty is in the same category: no tuning without playtest evidence.

## F. Period policy, recorded and unchanged

Pass seasons and mission periods **expire; they do not roll over**, and this pass did not change
that. A stale claim is refused with `SEASON_CHANGED` or `MISSION_EXPIRED`. Adding a grace window
or carry-over changes what players are owed and must be an explicit product decision. The rule is
now written into `Backend/src/rewards.ts` so it cannot be mistaken for an oversight later.

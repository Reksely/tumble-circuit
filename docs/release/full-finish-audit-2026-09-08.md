# Full finish scope — owner request register

This supersedes treating beta 3 as only an emote/fix release. Completion means the requested game loop, content, progression, internal iOS beta, and focused final playtest. Uploading a build alone is not completion. Keep the existing cute, round original characters; use the reference's presentation and obstacle design principles without importing its assets. No version-1 monetization, ads, paid pass or external TestFlight submission.

## Reference actually examined

Correct recording: `/Volumes/HermesData/Downloads/ScreenRecording_09-08-2026 19-12-40_1.mp4`, 9:22. Frames and transition sequences: `Verification/stumble-gameplay/`; detailed 1440px frames: `deep-review/`.

- 0:32 skins: hero preview left, collection right, clear rarity/name/equip hierarchy.
- 0:55–1:06 matching: moving character and a clear search state. No need to repeat the map roulette throughout allocation.
- 1:07–1:25: roulette, selected map reveal, forward flyover, spawn countdown. Repeat a short coherent intro each round; do not copy a forced ten-second delay.
- 1:31 / 1:52 / 2:12 Super Paint Slide: alternating obstacle sections, rotating discs and gaps, paired rollers, narrow crossings and stepping pads. Safe surfaces and hazards differ clearly in color. Our same-width three-deck races with assorted sweepers do not yet provide this variety.
- 3:02–3:10: shared qualifier lineup; eliminated podiums drop and survivors react.
- 6:20–6:31 Super Pivot Slide: pivoting blockers and changes in height, with narrow connectors. Thumbnail-only maps are not evidence that their mechanics were examined.
- 6:47–7:03: dedicated winner performance, then animated reward totals and mission bars. Our receipt is still largely static text.
- 7:28 missions: compact objective rows, progress bars, reward icons and a clear completed state; daily and season goals can be scanned together.
- 7:35 pass: a connected horizontal progression path, large reward artwork and milestone emphasis. Do not bring over paid activation, premium gating, currency purchases or upsells.
- 7:52 lobby: prominent character and Play, compact navigation, useful event/reward previews.
- 8:38–9:07 maps: category filters, visible selection, favorites and a browsable grid. Current party picker extends below the screen on its third row; it needs pagination/filtering.

## Implementation / evidence / remaining work

| Request | Current evidence | Still required |
| --- | --- | --- |
| iPhone splash black screen | Beta 2 simulator renders lobby; UberPost stripping guard, archive/upload succeeded | Recheck final build startup; physical iPhone confirmation remains owner testing |
| Internal TestFlight | Build 2 assigned Private Beta, 2 testers, including notreksely@gmail.com | Publish finished candidate internally; no external review |
| Mac multiplayer + Linux portability | Live beta-2 worker and API, router renewal and portable deployment files | Coordinate next protocol client/worker release; refresh Linux artifact |
| Stale party/spectator rejoin, slow joining | Prior leave/reconnect fixes, allocation polling/timeouts | Final leave-after-death → fresh match test and joined-state timing |
| Resume movement, spam jump | Beta-2 input clearing and focused regressions | Final touch/resume/jump playtest |
| Lag and independent, balanced bots | Cached survival decisions, route variance, lower headless work; focused tests | Actual crowded multiplayer frame/pacing checks; avoid interpreting reference opponents as confirmed bots |
| Per-map capacity and disappearing floor pacing | Catalog caps 8–32 and participant-aware Petal arena | Final small-map opening and endgame checks |
| Race difficulty and engaging special obstacles | New padded route gates, swing cushions and lifting gates; route regression passes | Substantial section/layout differentiation beyond repeated straight decks, checkpoints and readable danger |
| Cute movement, emotes, celebrations | Blender GUI-authored hop/wave/cheer/run; four baked clips; network emote validation | Final visual/multiplayer integration check, celebratory staging |
| Blue foot disc | Replaced solid disc with thin team outline | Check readability against each floor |
| Match/round presentation | Short roulette/flyover, qualification portrait grid | Better search presentation, actual visual review, reward progress animation |
| Lobby and other UI | Existing improved lobby retained | Fix stale modular-character naming; audit secondary pages and excessive copy |
| Skin collection / shop | Whole-look selection and earned milestone unlocks implemented | Verify live catalog migration and coherent use of earned currency; current looks use two base models, not eight unique sculpts |
| Missions | Working server-verified daily/weekly claims | Compact visual redesign and match-result progress feedback |
| Pass | Paid unlock removed; existing two claim ledgers hidden behind one free claim | Connected visual track and meaningful reward progression |
| Events | Existing server-backed objectives/claims/queues | Visual reward focus, verify new skin reward migration and finished/upcoming states |
| Map/mode selection | All public queues and custom route editor exist | Filtered/paged map browser, no clipped cards; review menu-only map ideas honestly |
| No monetization | No real-money purchase flow; free pass changes in working tree | Ensure every earning/spending surface is coherent, preserve earned inventory |

## Release order

1. Complete content and UI changes against this register, including actual reference comparison and candidate screenshots.
2. One focused integration pass covering touched backend rewards, movement, bots, online joining/exit, all map families, and iOS launch/resume. Fix blockers found there.
3. Back up and migrate the live service; coordinate protocol-3 worker with the new internal client. Build and publish internal TestFlight. Record concrete evidence and remaining device-only limits.

No item is marked complete merely because code exists or a unit test passes. Preserve unrelated project artwork and existing account inventory.

## Candidate inspection following the scope correction

Inspected the signed macOS candidate through Computer Use using the isolated `finish-ui-audit` account. Visited lobby, live daily/weekly missions, events, mode menu, all first-page course cards, a Pier practice round, pause, results, party rules, and the custom map browser. Left the audit party afterward. This was a visual comparison, not the final all-mode regression pass.

Findings and changes:
- The compact two-column mission page renders without clipping; both daily and weekly goals remain visible.
- Custom maps now fit six cards per page with categories, player caps and favorites. The survival filter correctly shows four maps in the candidate.
- Event cards were identical, using stale modular outfit assignments, and the live Solar reward was missing from the whole-skin migration. Updated artwork assignments, centered shorter event lists, and expanded the migration.
- Pause was still the old Arial/purple dialog, and keyboard input continued behind it. Replaced with the current UI style, a full input-blocking scrim, and explicit command clearing. This change is newer than the inspected candidate.
- Secondary FullPage screens still used the old header style; switched them to the current shared header.
- The pass now has a connected milestone line and reward preview. Receipt totals count up from the actual saved award. These changes are newer than the inspected candidate.
- Mint Post becomes a whole-look redemption for 600 earned Bolts. Other milestone skins remain free claims. This makes match/mission/pass Bolts useful without any real-money flow. Existing inventory is preserved. Migration 012 and final backend verification remain pending.
- Cached crumbling-bridge renderers instead of allocating component arrays every simulation step.
- The Pier is visually cohesive and the winner is cute. Neither observation resolves the repeated straight-corridor race layouts.

## Concrete remaining level work

These are implementation targets, not claims that the recording shows every mechanic:

| Course | Required content pass |
| --- | --- |
| Skyport Scramble | Replace the repeated straight middle deck with distinct rotating-platform / short crossing sections and a legible recovery checkpoint. Preserve generous opening space for 32. |
| Punchline Pier | Separate the gate, pendulum and finale encounters; give meaningful open-side choices and a moving low obstacle to jump. Avoid four giant route walls becoming the whole difficulty. |
| Turbo Transit | Make speed lanes a choice with a landing tradeoff, using changes in elevation and a safer longer line. It should not be Skyport with faster sweepers. |
| Cloud Hop | Different island widths/offsets, visible landing choices and lifting obstacles; preserve recoverable gaps and the 16-player cap. |
| Petal Rush | Stage moving blocks, crumbling crossings and ribbons as readable sections with warning/recovery space. Check collision and authored floor alignment. |
| Orbital Sweep | Check the shrinking edge, upper/lower bar readability and late-round pressure with the 12-player cap. |
| Parcel Panic / Endless | Check opening wave spacing, broken-block cues, pattern variety and increasing challenge without synchronized perfect bots. |
| Prism Pond | Check contrast of walls/rings/low ribbons and different bot routes; keep the objective HUD compact. |
| Petal Plunge | Check warning time, population-aware opening space, layer visibility and descent camera; avoid an immediate crowd wipe. |
| Bloom Hunt / Battle | Check objective readability, independent pursuit/defense choices, score feedback and round conclusion. |

Use the existing Blender-authored art direction, and author changed geometry/motions in Blender through Computer Use. Keep decorative and collision layouts aligned. Update course-card images after final geometry, so menus show the actual maps. Do not increase obstacle speed across the board to manufacture difficulty.

The reference's map list also suggests future mechanic families (pivot floors, conveyors, rolling obstacles, launchers, narrow rotating connectors). The recording only demonstrates the two played race layouts; map thumbnails alone do not justify calling the other mechanics studied or implemented.

## Further omissions found in mode/UI audit

- There is no ranked ladder/rating/season leaderboard or tournament system in the current client/backend. Grand Prix is a match format, not a replacement for either.
- Custom parties currently choose one specific map per round. The recording offers per-round random map pools; category filtering/favorites alone do not implement those pools.
- `ClubScreen` is a party entry screen. Do not describe it as a persistent clubs/guilds system.

## New Blender obstacle checkpoint

Authored `ArtSource/pier_roller.blend` entirely through Blender GUI: a beveled cylindrical body, two rounded collars and eight raised dots. Exported `Assets/Game/Art/Models/PierRoller.fbx` through Blender's FBX dialog. Unity import normalizes the original mesh to 5.4 units wide and applies the existing soft character shader palette; seven mesh parts, bounds 5.4 × 1.5 × 1.5. Runtime motion is deterministic on authority and replica, with a matching capsule and rolling rotation.

Pier now has a gate encounter, two pendulums and a paired roller finale instead of repeating sliding gates throughout. This is one content improvement, not completion of the larger route/layout pass. Rendered appearance: `Verification/pier-roller-course.png`. Source geometry and runtime import compiled successfully.

Focused backend check after the UI/content batch: five tests passed, covering milestone claims, earned-Bolt whole-look redemption, concurrent spending, free pass claims and mission progress. Migrations 010–012 have run only in the disposable test database. Production has not been migrated or redeployed.

Final focused checks for this checkpoint: Unity compilation and five content checks passed (whole skins, authored emotes, independent race traversal); backend TypeScript check and five reward tests passed. The first Pier route sample became too easy after removing gates (25–29 seconds for the bot field), so the alternating route gates were retained. The follow-up traversal check passed with 16/16 finishers and a 29–32 second Pier field. This confirms traversability and varied lanes, not the requested human difficulty or final all-mode/device readiness. The broader map redesigns and mode omissions above remain open. Nothing in this checkpoint has been uploaded as a new TestFlight build or deployed to the live backend.


## Continued implementation — September 9

The earlier tables above record the starting audit, not the current release state. The following work is now implemented:

- Skyport, Turbo Transit and Cloud Hop have separate landing/gap layouts, recovery checkpoints, and landing-aware bot routes. The original continuous decorative floors were removed in Blender through Computer Use and exported as separate surround assets. Cloud Crossing is a new beveled Blender mesh. All eleven map cards were regenerated from the actual courses.
- Per-round random map pools are selected once by the server at match start, retain custom selections for replay, and enforce capacity against every possible map. The map browser has paging, filters, favorites, and multi-selection.
- Missions, events, shop, pass, tutorial, pause, search, qualification and result screens use the current UI. Result receipts show actual mission progress after refreshing the awarded profile. Mint Post costs 600 earned Bolts; other whole-look milestones are earned by play. No paid pass or real-money flow.
- Backend suite: 48/48 passed. Unity integration: 12/13 initially passed; the remaining party-preview null-service bug was fixed and its focused rerun passed. New crossing route traversal passed both deterministic seeds. The original 96-second test window was shorter than the 105-second round and was corrected.
- Native local multiplayer connected with 32 participants, ran the revised Skyport, advanced through qualification into Petal Plunge, and returned to the lobby after spectator exit. A fresh search joined a new match. The abandoned worker settled and exited. A stray spectator player marker found during this pass was fixed; focused HUD verification follows.
- Simulator export/build succeeded but exposed complete stripping of the character forward pass. The device export retained its variants. The required-runtime-shader guard now covers character and garden surface shaders as well as UberPost; final simulator verification is in progress.

Release is still in progress: do not interpret these implementation checks as an uploaded build 3 or a production migration. Ranked ladders, tournaments, and persistent guilds remain absent; current Grand Prix and private parties are not those systems. The eight full looks use two character base meshes with complete fixed appearances.

## Release and iPhone join follow-up — September 9

This section supersedes the earlier release-in-progress paragraph. Build 0.1.0 (3) was uploaded successfully and auto-assigned to the existing internal TestFlight group. App Store Connect confirms the owner's iPhone installed it. Live migrations 010–013 were applied after a database backup; the API and beta-3 authoritative worker are deployed. Linux server export succeeded (ELF x86-64), but has not run on a Linux host.

The owner's screenshots subsequently exposed two distinct issues:

- Solo queue reused an existing private party. `Lobbies.queue` now preserves only a waiting/allocating public room for the same queue; other memberships are left before joining the requested public queue. This backend correction is live, with regression coverage for private membership and mode changes.
- A client race-load exception left a partial race behind the lobby and offered an automatic rejoin loop. The next client clears the partial world, suppresses automatic retry of that failed match, and offers a fresh match or home. Automatic joining is restricted to the match screen. Four focused recovery/authority tests passed.

The underlying iPhone exception is not isolated. The same eight-player private Skyport sequence with Mallow successfully entered gameplay on the iOS 26.5 simulator; the owner's device reports iOS 27.0. A bounded authenticated match-member diagnostic reports the failure stage, exception type, code stack, app version and OS, without credentials or game/profile payloads. Backend verification now passes 50/50, including authorization and payload-size checks for this report. Build 4 is being rebuilt with recovery and diagnostics and has not yet been uploaded.

The latest macOS diagnostic candidate connects to public and private matches, but exposed missing SSAO resources and invisible material surfaces. This candidate is not a replacement for the deployed worker or an approved visual release. The broader mode test batch was interrupted and must not be recorded as passing.

Parallel follow-up: the build agent found URP/Lit ForwardLit stripped from 24 variants to zero in both the latest Mac and iOS exports. Build scripts now select their target before imports; build entry points reject a mismatched active target. The bad build-4 archive was interrupted and is not uploaded. Correct-target graphics verification is pending.

The join agent also fixed a concrete delayed-response race: a match ticket returning after Back/Home or a competing queue action could still connect. Navigation and action versions now invalidate those responses; automatic join starts after the destination screen is rendered. The new delayed-ticket regression and four authority/recovery checks passed. Earlier jump/emote checks also passed.

The gameplay agent's proposed Orbital hesitation/radius changes failed their proposed pacing check and were fully reverted, including the new test. Its starting 75-second timing evidence was stale; the current source uses 90-second Orbital rounds. No new bot tuning is shipping from this follow-up, and the experiment must not be represented as a verified AI improvement.

Correct-target build confirmation: Mac retained 8 vertex/64 fragment ForwardLit variants; iOS retained 8/32. The rebuilt Mac candidate visibly restores face/feet, landing floors and shadowing; its runtime log has no missing-SSAO-resource or race-load exceptions. A live public match completed Cloud Hop → Orbital Sweep → Petal Plunge, showed a live winner performance, awarded 20 Bolts/50 XP and advanced play-mission counters. Home navigation worked after settlement.

The reference-flow follow-up is implemented in the final iOS source: map cards now move horizontally, decelerate, enlarge near the selection marker and settle on the actual map; reduced-motion mode presents the stable selection. The selection interval, flyover and countdown are unchanged. Final simulator visual verification and build-4 upload remain pending.

## Final join and hosting follow-up

Build 4 archive succeeded, but its upload was interrupted before delivery while investigating a failed simulator join. Do not count it as released. The simulator did render the character and materials correctly; a retry connected and advanced through live rounds, and a subsequent Teams queue entered Cloud Hop and Parcel Panic.

The allocator launch agent now uses ProcessType=Interactive in the installed plist and repository template. Observed allocation-to-ready time improved from 72.98 seconds to 2.94 seconds on the next match; assembly loading improved from 28.61 to 0.44 seconds. This is one measured comparison, not a latency guarantee. The previously failed match did publish playing and return connection data, so cold-start latency alone does not prove its failed handshake cause.

A further client guard correction preserves pending match tickets across a redraw of the same party page while still invalidating them on actual navigation or another queue action. Its focused PlayMode regression passed 1/1 (beta5-join-tests.xml). The first rerun exposed an incomplete fixture (missing party code), which was corrected before the passing run. The prior final focused suite passed 16/16; backend remains 50/50. Build 5 is being archived with this correction; release status remains pending.

Final simulator build 5 compiled and installed successfully, opened to a fully rendered lobby, joined a fresh public Turbo Transit match, and advanced into Orbital Sweep. The recorded first 20 seconds show search → prepare → join → actual-map carousel → flyover → countdown → gameplay (Verification/beta5-final-flow.mov). Background/resume returned to the live match, but the player was eliminated before post-resume movement could be conclusively observed; do not call that manual movement check passed. Device archive is generating symbols/signing.

Build 0.1.0 (5) archived and uploaded successfully (finish-testflight-5-upload.log: EXPORT SUCCEEDED). Apple processing/internal-group visibility still pending. Final simulator match settled through round 3, showed animated Mochi winner, granted 20 Bolts/50 XP, and mission progress. Claimed daily Play 3 Matches and confirmed 80 XP added to Garden Pass; claimed pass tier 1 and it displayed Collected. No client race-load exceptions in beta5-simulator-runtime.log.

Release confirmed: App Store Connect lists build 0.1.0 (5), upload Complete, assigned to Private Beta with one invite. No external testing submission was made. Build identifier a5a152a3-6fe3-463d-a253-22a73efd152e. Owner asked to update and retry solo Play; device-specific failure confirmation remains pending.

## Longer races and Petal layer stability — September 9 candidate

This candidate is not yet verified or deployed. Re-examined extracted recording frames at 1:31 (rotating split disc and connecting ramps), 1:52 (paired rollers), 6:20 (moving blocker approach), and 6:31 (height changes and narrow connector). These support distinct sequential encounters and landing decisions; the new conveyors are an original related mechanic, not a claim that the recording demonstrated conveyors.

All five race routes now extend from finish Z142 to Z232, with two additional recovery checkpoints and a 135-second race limit. Existing early sections and gentle obstacle speeds remain. Skyport adds rotating walkable discs; Pier adds split roller lanes and a pivoting cushion; Turbo adds opposing conveyor lanes and a landing transition; Cloud adds offset islands with lifting gates; Petal Rush adds a separate pivot/roller finale. Existing Blender-authored landing/roller/rounded-block assets are composed at runtime; no new model was generated through scripts. The turntable and conveyor move grounded runners through the ordinary motor only on the authority.

Petal Plunge previously deactivated every upper-tier tile and runner as soon as the camera selected a lower tier. It now retains the tiers and other couriers, fading a local aperture only where overhead tiles intersect the camera's sightline. Tier selection uses separate ascent/descent thresholds. Quantized snapshot countdowns no longer lengthen a running warning or restore an already collapsed tile. Gameplay collision remains independent of presentation visibility.

Required verification: Petal visibility/timer/physical-floor regressions, moving-landing carry, full route traversal, lifecycle cleanup, shader compilation and final visual capture. Collision layouts require a coordinated new worker/client protocol version; map-card captures must be regenerated before publishing this candidate.

Focused verification for this candidate: the combined batch passed 23/24 checks, including all race traversals, moving-floor carry, lifecycle cleanup and the other Petal checks. The sole failed camera fixture was still in the new course-intro phase; setting it to Playing exercises the intended follow-camera path. Its unchanged readability, tier and jump-stability assertions passed on the focused rerun (1/1). Race metrics: Pier 44–49s, Petal Rush 51–56s, Cloud 65–99s, Turbo 106–114s; Skyport 14–15 of 16 finished within 135s. This is deterministic bot traversal evidence, not a claim of physical-device human difficulty balance. Added existing authored garden overlooks beside extensions without changing playable collision. New course-card capture frames the added encounters.

## Beta 6 implementation and verification checkpoint

The owner's beta-5 device reports supplied the missing root-cause evidence: `ApplyRace: course`, `NullReferenceException`, `WorldArt.Shape → CourseFactory.Spinner`. The iOS export's `UnityClassRegistration.cpp` registered CapsuleCollider and MeshRenderer but omitted SphereCollider. Spinner caps call `CreatePrimitive(Sphere)` and then unconditionally dereferenced the collider to remove it. The next client explicitly preserves SphereCollider in `Assets/Game/link.xml` and tolerates an absent collider on decorative shapes. The next device export must be checked for native SphereCollider registration; an Editor test alone cannot verify stripping.

The incorrect lobby background had a separate construction-lifetime cause: a throwing `CourseFactory.Build` left its new root untracked because `MatchDirector.Course` is assigned only after a successful return. Failed construction now disables and destroys that root before rethrowing. Repeat spinner-course build/exit and failed-construction cleanup checks passed in the candidate batch above.

Apple account linking and recovery are implemented in the native iOS bridge, client account UI and backend. Five-minute, single-use server nonces bind a verified Apple identity token to either the authenticated guest or an anonymous recovery request. Verification enforces Apple's signing keys, issuer, app audience, expiry and nonce; identity comes from the verified subject, not email or a supplied player ID. Linking preserves guest progress; an existing Apple identity loads its existing account without merging another guest. Migration 014 and the updated backend are deployed. Apple Sign In capability is enabled in the Apple Developer portal, but an actual Apple authorization/login is still unverified. Account deletion is not implemented in this beta.

The backend suite passed **56/56**, with no failures or skips (`Verification/beta6-backend-tests.log`). Coverage includes signed-token rejection, nonce replay/expiry, progress preservation, concurrent linking and gradual queue-slot reservations. TypeScript checking passed. The requested additional tester `ngochanbao19` was added successfully; App Store Connect displayed the one-tester-added confirmation.

Device/simulator beta-6 builds and the coordinated worker are in progress. This checkpoint does **not** claim a beta-6 upload, deployed replacement worker, successful device Apple login or final multiplayer verification. Release results and the native SphereCollider registration check must be recorded after those steps complete.

Beta-6 release preparation: Mac candidate build and signed immutable worker passed; allocator now points to `Builds/servers/20260909-beta6/Tumble Circuit.app` using race protocol 4. No recently active match members were present during the restart. Existing beta-5 clients must update for the changed course geometry. The new device export registers `RegisterUnityClass<SphereCollider>("Physics")`. Apple native bridge is compiled with ARC, and the Xcode main target references `TumbleCircuit.entitlements`. Added a pre-archive gate because Unity postprocessor exceptions can otherwise leave an incomplete export with a successful process status. Device/simulator native compilation and Linux export remain in progress at this checkpoint.

Phone presentation changes: joystick 230, jump 190, dash 144, pause/emote 112 reference pixels with safe-area layout; button click effects removed and remaining effects softened/throttled. Original procedural background music adds no third-party music asset. Foreground mobile use disables idle sleep and restores the prior policy on backgrounding. The queue counter shows actual human members plus progressively reserved bot slots, not fabricated human identities. App Store Connect confirms the added tester as Invited in the three-person Private Beta group.

Final focused candidate checks: simulator native build passed and launched to the correct lobby. Solo matchmaking visibly progressed from 15/24 to 22/24 reserved couriers; Punchline Pier loaded, followed by a Skyport round transition. Leaving while spectating restored the clean lobby; a fresh queue then loaded Turbo Transit as an active player. Enlarged joystick/jump/dash/pause/emote controls were visible. Petal Plunge practice loaded and showed retained upper tiers with a local dither aperture during tier changes. No `TC_CLIENT_RACE_LOAD_FAILED` or exception appeared in this simulator runtime log. The native Apple prompt opened; the simulator has no Apple account signed in, so the prompt was closed. Actual token issuance and account linking with a real Apple account are still unverified. Cancellation leaves a misleading connection-unavailable label until the next service connection; it does not block subsequent play.

Both simulator and device build 6 completed successfully. The signed device archive contains `com.apple.developer.applesignin = [Default]`, and CFBundleVersion is 6. Linux export completed successfully and contains the x86-64 ELF dedicated executable; it has not been run on a Linux VPS. Internal TestFlight upload is in progress. No external submission was requested or made.

## Additional map-family implementation — after beta 6

The owner requested the missing major families, not more copies of the same corridor. Three original complete course candidates now expand the catalog to 14. IDs and caps: 11 Tilt Top Garden (race,16), 12 Snowball Summit (race,24), 13 Blossom Barrage (survival,12). They remain unverified until the coordinated final batch; no TestFlight upload is requested for this batch.

| Reference evidence actually inspected | Existing/new implementation | Scope limit |
| --- | --- | --- |
| Super Paint Slide played sequence, 1:31 rotating disc / 1:52 paired rollers | Skyport rotating landings; Pier split roller lanes and recovery decks | Original round landings, not an exact segmented-disc replica |
| Super Pivot Slide played sequence, 6:20–6:31 moving blockers, height changes/connectors | Existing pivot cushions plus Tilt Top Garden: tipping bridges, safe side crossings, split out-of-phase bridges, roller finale | Timed tipping motion; not player-weight-dependent simulation |
| Floor Flip thumbnail at 8:44 | Tilt Top Garden, ID11, 218-unit race with three checkpoints | Thumbnail establishes the family, not its exact rules/layout |
| Icy Heights and Jungle Roll thumbnails at 8:46 | Snowball Summit ice sections and timed snowball cannons; existing roller mesh reused in Tilt Top | Original snowball timing/routes; no claim of reproducing Icy Heights |
| Bombardment and Cannon Climb thumbnails at 9:07 | Blossom Barrage telegraphed seed impacts; Snowball Summit projectile crossings | Original target/impact mechanics, not recorded gameplay recreation |
| Honey Drop / Block Dash families visible in map list | Existing Petal Plunge, Parcel Panic, Petal Rush/endless variants | No additional empty variants added |

Snowball Summit has dry recovery decks between slippery sections, split lanes and five timed cannon crossings. Blossom Barrage starts with one warning/impact channel and introduces additional independently phased channels over the round. Seed impacts have 2.1 seconds of visual warning, apply ordinary knockback once per wave, and can be avoided by moving or jumping. All projectile/tilt/impact presentation derives from elapsed match time; only the authority applies carry or hits. New asset hooks: SeedCannon, SeedBomb, SeedImpactRing and TippingPlank; root is authoring these through Blender GUI. Existing authored assets serve as temporary fallbacks.

Focused checks added in FeatureCourseTests cover physical race completion, tipping-floor carry, ice/dry ground distinction, warning-before-projectile-hit, authority-only projectile hits, one detonation per seed wave, and survival settlement. Root coordinates the backend course registry/queues and final client/server protocol. Map cards require regeneration after the final assets arrive.

### Local race artwork pass — 2026-09-09

`RacePresentation` provides client-only composition from existing Blender library meshes. Race 0 uses mint/cream garden edging; 1 coral pier bands; 2 blue conveyor architecture; 5 lavender cloud islands; 6 rose petal surfacing; 11 warm biscuit/rose bridges; 12 icy blue with pale crowns. Landing silhouettes now have contrasting lower foundation bands, inset edges, and sparse fascia seams. Existing starts/checkpoints have planted side plinths; finishes add paired authored trophies. Five pairs of clustered garden vistas span the entire route instead of the repeated solitary extension/feature shrubs. No collider, route, timing, cap, or protocol changes.

Verification boundary: static `git diff --check` passes. No Unity process, build, publication, or screenshot capture was initiated by the artwork agent. Root should inspect normal ground-camera captures at departure, checkpoint, and finish on 0/1/5/11/12, and confirm the legacy deck surface treatment does not intersect the authored floor. Hierarchy hooks: `Race presentation`, `Foundation bands`, `Checkpoint garden landmark`, `Finish garden landmark`, `Grouped garden vista`. Dressing props disable imported colliders immediately. Existing gameplay colliders remain in their original hierarchy and moving-platform trim follows its landing transform.

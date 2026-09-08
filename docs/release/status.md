# Release evidence ledger

### Private TestFlight and temporary public host — 8 September, 22:38 UTC

Tumble Circuit `0.1.0 (1)` is signed, archived, uploaded and processed by Apple. The private external Friends Beta group contains the requested tester and the build; it now shows **Waiting for Review**, with automatic tester notification enabled. The Mac mini runs the API, allocator and HTTPS tunnel under LaunchAgents, with automatic UDP lease renewal. A Linux x86_64 dedicated server cross-build also succeeded. Seven deployment checks pass; actual cellular play and Linux runtime validation remain pending. See [private beta evidence](testflight-beta-2026-09-08.md) and [hosting/migration](../../Deployment/README.md).

### Shared course surfaces and previews — 8 September 2026

The signed `20260908-course-surfaces` client and matching local server worker are deployed. The older race sets now share soft textured materials, moving gates/sweepers use rounded Blender geometry, Orbital has a marked circular court and clearer bar colors, and all eleven course previews match the current art. Five focused geometry/collision checks passed, the final build has zero errors, and the installed mode chooser and connected profile were inspected. Details: [course surfaces and previews](course-surfaces-2026-09-08.md). The full production objective remains open.

### Graphics and obstacle pacing — 8 September 2026

The signed `20260908-garden-pace` client and matching two-slot local server allocator are deployed. Moving course hazards and block waves are 20% slower, warnings and wave spacing are longer, and standard round limits are extended while player movement stays unchanged. The visual pass adds softer shading, functional desktop SSAO in the custom shaders, more colorful sky/water, quieter paving, textured banks and grouped Blender-authored shrubs/flowers. Nine focused Unity checks pass; the final build and signature checks passed, actual renders were inspected, and the connected native lobby shows the owner's preserved profile. This remains an incremental polish pass. Details and limits: [graphics and pacing](graphics-and-pacing-2026-09-08.md).

### Bot decisions and leaving spectate — 8 September, 20:40 UTC

Public Play now leaves an existing playing public room and starts a fresh queue, correcting the owner-reported spectate loop. Explicit Leave Match releases membership; old match receipts remain available and departed entry tickets are denied. Bot destination awareness, collection reservations, tall-gate routing and floor probes are improved. Two focused Unity checks and three targeted backend checks passed; the signed combined build passed. The backend is live, a second local server slot runs on UDP 57772, and the owner's player was relaunched from `Builds/releases/20260908-bot-and-leave/Tumble Circuit.app` with the existing profile. Details and verification limits: `docs/release/bot-intent-and-leaving-2026-09-08.md`.


### Party recovery and Unity menu pass — 8 September, 20:25 UTC

The local backend now resumes existing rooms when Play is pressed and releases completed public membership before queueing again. Unity adds stale-party recovery, direct public Play Again, sharper cached character previews, larger pass rewards, clearer shop price/rarity displays, and character artwork in events. TypeScript compiled and both targeted backend checks passed. The new Mac candidate built with zero errors and one existing Unity Services association warning; it is staged at `Builds/candidate/Tumble Circuit.app`. The owner's running main player has not been replaced. This batch uses a focused build check rather than another full gameplay suite, following the owner's request. Details: `docs/release/party-resume-and-menu-pass-2026-09-08.md`.


## Map-size population pass — 8 September 2026

The installed main macOS build now uses per-map limits (8–32), rejects oversized allocations, and reduces knockout qualification before smaller maps. Practice, public/event queues and private rules follow the limits. See [map population limits](map-population-limits-2026-09-08.md) for the complete table and validation. This is a verified incremental improvement; the full production goal remains open. The previous app is backed up; the main API/allocator and migration 009 are updated. The connected game is open at its lobby with Classic Online selected. Two-client dedicated verification confirmed 32→12→6 fields, reconnect and identical settlement.


The goal is ACTIVE. This is not yet a finished or store-ready game.

Current candidate checkpoint: all main modes have public queue routes with random compatible playlists and single-human bot filling; the shop opens purchasable items; the Garden Pass and daily/weekly missions have persisted server-authoritative rewards; events have online Play routes; characters are 8% narrower and every course family now has an opponent policy separate from the traversal fixture. 39 backend and 52 distinct focused Unity checks pass, and a signed candidate is built separately from the owner's running app. Dedicated verification and deployment state: `docs/release/public-play-and-rewards-2026-09-08.md`. Native candidate playtesting, visual/world production work and release scope remain active.

Petal balance checkpoint: arena size now follows entrant count, bots conserve tiles, and a 30-round sample gives median durations of 75/56/49 seconds for 8/16/32 runners. Protocol 11 fits the expanded floor within 1,149 bytes, and a 32-slot two-client reconnect/settlement passed. Evidence, exact precision limits and the pending final close-camera native check: `docs/release/petal-balance-verification-2026-09-08.md`.

Survival opponent checkpoint: Prism and Orbital use individual spatial/hazard decisions; a native-discovered Orbital capsule-floor defect is corrected. Seeded simulations, physical floor checks and signed native full-round evidence are in `docs/release/survival-bots-verification-2026-09-08.md`. Remaining course planners and Petal balance are still active.

Courier departure checkpoint: eliminated visuals and colliders now leave play, revival and replica authority remain correct, and Petal tier changes cannot restore departed bodies. Focused tests and signed native Prism spectator captures are recorded in `docs/release/runner-participation-verification-2026-09-08.md`. Bot policy and floor balance are next.

Gameplay readability checkpoint: shared HUD, spectator/touch states, settings overlap and Orbital framing are updated; 43 focused checks and the signed native walkthrough pass. Evidence and remaining limitations: `docs/release/gameplay-hud-verification-2026-09-08.md`. Bot behavior, floor balance, world art and broader release scope remain active.

Hands-on audit completed before further implementation, 8 September: every course was entered, representative rounds and menu/session flows captured, and input/online coverage limits recorded in `docs/release/hands-on-audit-2026-09-08.md`. It confirms extreme Petal pacing, bot formations, HUD clutter, camera obstruction and inconsistent pages/results. This is evidence of outstanding work, not a production readiness pass.

Owner playtest correction, 8 September: the current character is approved as cute; preserve its design. Next work prioritizes HUD clutter, scripted bot formations, disappearing-floor density/pacing, environment presentation and consistent secondary pages before adding modes. The analysis-only checkpoint and revised work order are in `docs/superpowers/plans/2026-09-08-playtest-quality-reset.md`; no gameplay fixes are claimed by that audit.

Earlier checkpoint: Petal Plunge adds the disappearing-floor family. The signed native build, 107 distinct Unity checks, 35 backend tests and a final dedicated two-client match with reconnect pass. The new native full-crowd check exposed and resolved an invalid bot destination; crowded-round pacing still needs balancing. Evidence: `docs/release/petal-plunge-verification-2026-09-08.md`.

| Requirement | Current evidence | State |
|---|---|---|
| Reference research and written game design | docs/research/stumble-guys.md, docs/design/game-design.md | Initial pass complete |
| Unity project installed on 1 TB drive | Unity 6000.0.83f1, URP project | Verified |
| Blender installed and original editable assets | Blender 4.5.13 LTS, signature/checksum verified; original character/wearable assets plus three complete garden scene sets | Complete |
| Movement, obstacle courses, complete match loop | Local rule/traversal tests pass; macOS race and touch-button smoke test completed | Local implementation verified in tests |
| Eleven original courses | Five races, four individual survival arenas including Prism Pond and Petal Plunge, Bloom Hunt collection and Bloom Battle team survival; traversal, terminal-state and authority tests pass | Implemented; balance/polish pending |
| Mobile touch, controller, keyboard | Implemented, motor tests pass; physical touch/controller QA pending | Partial verification |
| Public online 32-player play | Local queue → dedicated server → three rounds → settlement passed with two clients and 30 bots | Local integration verified; hosting and 32 real-client load pending |
| Private code lobbies and editable playlists | PostgreSQL-backed parties, codes, ready states, revisions, host transfer; 32-player concurrent capacity test passes | Lobby and dedicated race integration verified locally; deployment pending |
| Friends and social parties | Persistent codes/search/requests, mutual friends, block lists, presence and invitation acceptance; backend, Unity and signed native flows verified | Core Friends implemented locally; recommendations/clubs/premade public groups and production hosting pending |
| Teams, Grand Prix, ranked | Grand Prix, team survival and team races verified with dedicated clients/reconnect; mixed race/survival playlists pass tests | Team race/survival and Grand Prix implemented; sports/objective teams and ranked pending; public Teams locally verified |
| Cosmetics, goals, abilities, progression | Local paints/dash plus persistent backend inventory, equipment, wallet ledger and server-priced purchases | Five original wearables and 3D garage preview implemented; ownership/allocation and attachment checks pass; new garage UI interaction QA pending |
| Events and tournament feature breadth | Backend schedules, server-derived progress and transactional event rewards; native event-board flow inspected | Two local schedules implemented; live event operations and tournaments pending. Official Workshop sunset is documented in research. |
| Original art/audio/interface | Owner-directed single round character rebuilt and proportion-corrected through Blender GUI; soft body shader; centered illustrated lobby with service data | Signed macOS build, native lobby/gameplay and focused wearable fit verified. Environment, secondary screens, animation, audio and final polish pending. |
| Privacy/support/store metadata/icon/screenshots | Original app icon and private beta metadata prepared; public listing/privacy/support assets incomplete | Pending public release work |
| iOS export and native build | Current 0.1.0 (1) export, signed Xcode 26.6 archive and upload succeeded; assigned to private beta | Waiting for Apple beta review; installable invitation pending |
| Signing and real device validation | Automatic signing and upload succeeded for Korpi AI Inc.; physical-device play not yet verified | Device validation pending |
| Production multiplayer and device performance QA | No evidence yet | Pending |

Latest character expression evidence: `docs/release/character-expression-verification-2026-09-08.md`. Both playable bodies have state-based happy, surprised and disappointed faces; Mallow has restrained ear motion. The nine focused character checks and signed native build pass. This does not establish final art quality or store readiness.

New art direction: `docs/design/cute-world-direction.md`; initial evidence: `docs/release/cute-world-verification-2026-09-08.md`. Wardrobe evidence and limits: `docs/release/wardrobe-verification-2026-09-08.md`. Network evidence and production gaps: `docs/release/network-verification-2026-09-08.md`. Client evidence and known limits: `docs/release/client-verification-2026-09-08.md`. Backend evidence and known limits: `docs/release/backend-verification-2026-09-08.md`. The user explicitly reaffirmed that proper lobby/backend, cosmetics, events and much better graphics are mandatory; the local prototype is not production-ready.

Environment: internal disk approximately 121 MiB free at initial inspection, external drive approximately 211 GiB. Chrome launch failed with no-space error. Keep build/download outputs external; do not delete unrelated owner data. No remote repository configured; all work local in branch `game/tumble-circuit`.

Blender garden integration evidence: `docs/release/blender-world-verification-2026-09-08.md`. Editable-source workflow: `docs/design/blender-scene-workflow.md`.

### Owner-directed round-character revision — 8 September, 06:18 UTC

The owner rejected the earlier pear courier and marketing-card lobby. `docs/design/cute-world-direction.md` now records actual Forgotten Land character-gallery observations and replaces that visual target. The character was rebuilt through Blender GUI as one round body with direct facial features, short side hands and feet, then imported into Unity with a soft character shader and corrected accessory offsets. All 20 PlayMode checks and the signed macOS development build pass; the final built-player close-up was visually inspected. See `docs/release/round-character-2026-09-08.md`. Lobby/environment redesign and full mode parity remain outstanding; these checks do not mean production art or App Store readiness.

### Lobby checkpoint — 8 September, 06:44 UTC

The rejected marketing-card lobby has been replaced and verified in the signed native app. Profile, Shop/Customize, real events, mode selection and direct matchmaking entry are connected; the test queue was left cleanly. Full social/seasonal/competitive systems remain incomplete. Evidence and scope: `docs/release/lobby-verification-2026-09-08.md`. Migration 004 updates the retired base cosmetic labels without changing ownership IDs; all 15 backend checks passed. The overall goal remains active.

### Block-wave survival checkpoint — 8 September, 07:13 UTC

Course 4 now has a fixed rectangular arena, escalating block-grid waves, physical dive destruction, jumpable/rideable blocks, and snapshot recovery for broken cells. The rounded block mesh was authored/exported through Blender GUI. All 27 PlayMode checks passed. The signed macOS build completed a real two-client dedicated match with reconnect and backend settlement; native menu/camera/spectator flows were also inspected. See `docs/release/block-dash-verification-2026-09-08.md`. Protocol v2 requires matching client/server builds. Team/Battle/Rush/Endless/Legendary variants and the rest of the release scope remain outstanding.

### Team survival checkpoint — 8 September, 07:37 UTC

Team Block Dash now includes persistent party assignments, host swaps, 2–6 teams, bot fill, authoritative revival orbs, team qualification and shared backend placements. Migration 005 is applied locally. All 31 Unity tests and 17 backend tests passed; a real four-client team match with reconnect settled as `[1,1,2,2]` with no private rewards. Evidence: `docs/release/team-survival-verification-2026-09-08.md`. Other team modes, public team queues and the remaining release work are still incomplete.

### Pond garden environment — 8 September, 08:27 UTC

Course 4's floating-disk backdrop is replaced by GUI-authored Blender terrain and foliage with grass, stone and animated water shaders. The revised character and obstacle silhouettes remain readable from the normal native gameplay camera. All 32 Unity checks passed during integration, followed by 3/3 final presentation checks after the orientation fix. The signed final Mac build and native practice flow were inspected. Evidence: `docs/release/pond-garden-verification-2026-09-08.md`. This is one environment pass; full world art, modes, production hosting and App Store release requirements remain incomplete.

### Moving-block race — 8 September, 08:58 UTC

Petal Rush is selectable in practice, Grand Prix and private playlists. Authoritative wall destruction, bridge collapse/recovery, low lasers, checkpoints and late-client state are implemented. The final full integration suite passed 40/40, with all eight test couriers finishing; native practice reached its podium with fifteen bots qualified. Backend tests passed 18/18. A two-client dedicated race with reconnect settled correctly. Final signed Mac rendering and native route selection were inspected. Evidence: `docs/release/petal-rush-verification-2026-09-08.md`. Remaining mode breadth, production art/hosting and App Store requirements are still outstanding.

### Second round character — 8 September, 09:21 UTC

Mallow adds a second Blender GUI-authored round silhouette, free starter ownership and a persistent Character slot independent of paint and wearables. Existing and new players receive both bodies. All 43 Unity and 19 backend checks passed; a real two-client race with reconnect carried the distinct bodies and settled correctly. The final signed Mac build was inspected for saved selection, garage placement and three headwear previews. Evidence: `docs/release/mallow-verification-2026-09-08.md`. The game is left open with Mallow equipped. Full cast, graphics, mode breadth, production hosting and App Store requirements remain unfinished.

### Team races — 8 September, 09:34 UTC

All five race courses now support team finish points, whole-team advancement, ties, elimination on falls and early completion once qualifying teams cannot be caught. Custom team playlists can mix races with Parcel Panic. All 48 Unity and 20 backend tests passed. The signed Mac build completed a four-client Petal Rush team match with reconnect in 28.78 seconds, shared placements `[2,2,1,1]` and no private rewards. Protocol v5 requires matching clients and servers. Evidence: `docs/release/team-race-verification-2026-09-08.md`. Other modes, art polish, production hosting and App Store release remain unfinished.

### Creature motion and expressions — 8 September, 09:50 UTC

Both round characters now have blinking, breathing, idle waves, movement/airborne poses, landing squash and celebration. The final 52-test Unity run passed, including visual hand/eye geometry checks, reduced motion, unchanged collision and replicated dive state. The signed Mac build, rendered motion preview and native lobby/touch jump were inspected; 15 practice bots qualified. Evidence: `docs/release/creature-animation-verification-2026-09-08.md`. Full emote/victory content, other modes, environment/interface art, production hosting and App Store release remain unfinished.

### Visual wardrobe — 8 September, 10:01 UTC

Shop and Customize now use actual model thumbnails, outfit-aware previews, rear views for backpacks and explicit ownership/equipment states. All 54 Unity tests passed and the signed native build was inspected, including free unlock/equip, thumbnail refresh, the empty collection and restoration of the front-facing lobby. Evidence: `docs/release/visual-wardrobe-verification-2026-09-08.md`. Supporting Kirby cast anatomy was rechecked in the browser and the single round mass requirement reaffirmed in `docs/design/cute-world-direction.md`. Remaining game and App Store scope is still active.

### Endless blocks — 8 September, 10:24 UTC

Parcel Panic Endless now supports solo/bot practice and private dedicated play, survival clocks, final-survivor continuation, uncapped wave scheduling, reconnect state and device bests. All 60 Unity and 21 backend checks passed. The signed build completed a two-client match with reconnect in 117.32 seconds and no private rewards; the native solo and one-human private-party flows were inspected. Protocol v6 requires matching builds. Evidence: `docs/release/endless-verification-2026-09-08.md`. Battle/Legendary and other modes, final art, production hosting and App Store release remain unfinished.

### Private party UI checkpoint — 8 September

Create/join panels, real equipped-character roster previews, ready/team states, code sharing and explicit mode/map selection now share the lobby presentation. All 61 PlayMode checks passed, followed by both focused UI checks including 32-member pagination. The signed native app verified creation, saved map selection and six-member team/readiness updates. Final visual fixes remove the background bleed and retain the host marker in teams. Evidence and limits: `docs/release/private-party-ui-verification-2026-09-08.md`. Full social features, authored map previews, remaining modes and release preparation are still outstanding.

### Course preview checkpoint — 8 September

All seven courses now have actual in-engine preview images in local selection, private map selection, and private round cards. The local selector shares the main lobby's presentation and explicitly disables unsupported team practice. Three focused UI checks and a signed native build pass; native selection-to-course launch and private route save were verified. Evidence: `docs/release/course-preview-verification-2026-09-08.md`. These previews show the current environment art; distinct race-world art, remaining mode families, production hosting and store preparation are still pending.

### Punchline Pier environment — 8 September

Punchline Pier now uses a Blender GUI-authored wooden boardwalk, lighthouse, beach huts, palms, pilings and buoys, batched into nine material groups with wood, sand and water shaders. Existing gameplay collision and obstacles are preserved. All 62 PlayMode tests pass; the signed native build verifies the updated course card, course launch and touch jump. Evidence: `docs/release/punchline-pier-verification-2026-09-08.md`. Supporting character artwork was rechecked in the browser: the single rounded mass and direct small limb attachments remain the required construction for every playable creature. Remaining worlds, modes, production services and store release work are still active.

### Public Teams matchmaking — 8 September

The lobby now offers online Teams: four squads of four, Petal Rush followed by Parcel Panic, automatic human balancing and bot fill. Classic and Teams queues remain separate; private controls are hidden and rejected for public matches. All 24 backend and 63 Unity tests pass. The signed native app verified selection, queue entry and cancellation. Four real clients completed the public playlist with reconnect in 111.53 seconds, correct placements and verified rewards (125 bolts for the winner, 20 for each other human). Evidence: `docs/release/public-teams-verification-2026-09-08.md`. Public premade groups, remaining modes, production services, final art and store preparation remain unfinished.

### Bloom Hunt collection — 8 September

The eighth course adds shared flower pickups, unlockable bonuses, replenishing stages, fall penalties and score qualification. It works in Practice and private Knockout/Grand Prix playlists. The flower was authored through Blender GUI computer use and the course card was rendered from the game. All 71 Unity and 25 backend tests pass. Four real client processes completed a dedicated match with reconnect in 85.2 seconds, unique placements and no private rewards. Protocol 7 requires matching builds. Native inspection verified selection, live collection, touch jump and results; subsequent HUD adjustments remove control overlap and show the local bloom total. Evidence: `docs/release/bloom-hunt-verification-2026-09-08.md`. Further mode families, distinct world art, production services and App Store work remain unfinished.

### Friends and party invitations — 8 September

Friends now opens its own persistent social screen with codes/search, requests, mutual lists, presence, blocking and recipient-accepted invitations. Migration 008 is applied locally. All 31 backend checks and the 71-test Unity suite pass, followed by an added focused UI check for 500-friend pagination, retained search text and the corrected input handler (72 distinct tests across two runs). The signed native app verified both invitation directions, shared roster membership, request persistence across restart and block/unblock. Test relationships and memberships were cleaned up. Evidence: `docs/release/friends-verification-2026-09-08.md`. The previous playtest session was unavailable and preserved; native verification used an isolated profile. Recommendations, clubs, premade public groups, account recovery, other game modes, production services and App Store release remain unfinished.

### Bloom Battle team attacks — 8 September

The ninth course adds two garden courts, two teams of four, independent blocks/revival, charge pickups and six server-controlled attacks. It is available through local Team Practice and private Teams parties, with matching protocol-8 clients/servers. All 32 backend checks pass; the full Unity suite and later focused navigation/spectator regressions cover 85 distinct passing tests. Four real clients plus four bots completed a dedicated match with reconnect in 33.71 seconds, restored attacks, shared team placements and no private rewards. Native inspection verified the rendered card, twin-court gameplay, live attack/revival effects and results, then drove HUD placement and automatic teammate-spectator corrections. Evidence: `docs/release/bloom-battle-verification-2026-09-08.md`. Public/event Battle integration, remaining mode families, final art/effects, production services and App Store requirements remain active work.

### Match results and saved online rewards — 8 September

Round results and final results now use live equipped characters on an original rounded podium, paged standings, mode-specific summaries, replay that preserves the starting route, and authenticated ledger-backed rewards. The backend check/build and 33 tests passed; 90 Unity tests passed, followed by seven focused results/party checks including one new regression (91 distinct checks across runs). Two real three-round public matches verified native reward amounts; the final signed build also verified standings icons, direct return to the completed lobby, and leaving it. Evidence and exact limits: `docs/release/match-results-verification-2026-09-08.md`. Remaining modes, world/art/audio polish, production services, account recovery, physical-device QA and App Store release remain active.

### Prism Pond laser survival — 8 September

The tenth course adds jumpable light ribbons, tall walls with safe openings, expanding pulse rings and warning phases on a fixed slate court. An original crystal emitter was authored/exported through Blender GUI computer use. The 97-test Unity suite passed, followed by eight focused checks including two new input/timing regressions (99 distinct checks across runs), and the rendered-card import check. Backend check/build and all 34 tests passed. Two real clients completed a 101.16-second dedicated run with reconnect, matching final results and no private rewards. The final signed Mac build and native wall render were inspected. Protocol 9 requires matching builds. Evidence: `docs/release/prism-pond-verification-2026-09-08.md`. Current entry is Practice and local/private individual playlists; public/event integration, additional mode families, final art/audio, production services and App Store release remain unfinished.

# Playtest quality reset — revised work plan

Date: 8 September 2026. Baseline: local `game/tumble-circuit`, commit `ff931ca`.

**Goal:** Make the existing game readable, enjoyable and visually consistent before expanding its feature count.

**Owner decision:** The current character is cute and approved. Preserve its body, face, proportions and identity. Earlier suggestions to remodel it are superseded.

**Boundary:** This checkpoint is analysis and a plan only. No gameplay, character or UI implementation changes were made for this audit. Execute directly in the current task when work resumes; no mandatory delegation or formal review loop.

**Resumed execution:** The owner subsequently requested continued implementation, with native play before any coding. That gate was completed and recorded in `docs/release/hands-on-audit-2026-09-08.md` (all 11 courses entered; coverage limitations retained). HUD implementation and signed native evidence are in `docs/release/gameplay-hud-verification-2026-09-08.md`; a newly discovered eliminated-body bug and its verification are in `docs/release/runner-participation-verification-2026-09-08.md`. Character design remains approved and unchanged.

**Architecture:** Keep Unity 6/URP, the existing runner motor, server authority and backend services. Replace bot decision policy without changing human movement to disguise its defects. Separate gameplay HUD presentation from its input handling; preserve current ownership, rewards and party behavior during page redesigns.

Project root: `/Volumes/HermesData/Unity/Projects/stumble_game`. File paths below are relative to that root.

## What the audit established

| Problem | Evidence and implication |
|---|---|
| Bots form a circle | `PrismPond.cs:110` gives each runner a sine/cosine target at radius 4.5. This directly explains the owner's screenshot. Wall avoidance also sends runners toward the same gap coordinate. |
| Other survival bots look mechanical | `RunnerMotor.RouteAssistCommand()` uses orbit targets and periodic jumps. Prism reads exact wave schedules. These are scripted route helpers, not believable opponents. |
| Floors disappear too quickly | `PetalPlunge.cs` has 37 tiles per layer, 3 layers and a 0.7-second warning. With 32 starters only 5 top-layer tiles are unoccupied at spawn. Its greedy bot planner continuously consumes nearby tiles and never requests a jump. |
| Density compounds speed | Adjacent tile centers are approximately 2.53 units apart. Bots move about 7.2–8.08 units/second, roughly one tile per 0.31–0.35 seconds while running straight. Enlarging the map or delaying collapse alone will not fix reckless collective consumption. |
| HUD obscures play | `GameHud.Race()` builds 550×83 and 400×83 top panels, a 260×128 jump button, a 205×90 dash button and persistent instructions in a 1600×900 design space. A native spectator view still shows movement controls. |
| Secondary screens are inconsistent | `GameHud.Service.cs` Events uses descriptive text blocks, reward strings and a technical footer; settings/daily/name screens retain older page styling. Several newer screens use different illustrated components. This needs one coherent presentation system. |
| World presentation is weak | The supplied Prism screenshot and packaged Petal capture show repeated grass/rocks, strongly saturated green terrain, dark shadows, little environmental composition and excessive scenery relative to playable space. More bloom will not author a better environment. |
| Sharpness needs measurement | PC URP declares render scale 1; Mobile declares 0.8. SMAA is already enabled by presentation code. The screenshot alone does not prove a single render-scale bug. Measure actual backbuffer/UI/font/texture sampling before changing quality settings. |
| Existing checks miss fun | The crowded Petal test checks that a round finishes before timeout; it does not reject an absurdly short round. Earlier native play already recorded rapid floor exhaustion. Passing authority and completion checks did not establish good balance. |

Audit evidence: owner's attached Prism screenshot, current native spectator screenshot, source inspection, packaged `Verification/petal-final.png`, and prior native/two-client evidence in `docs/release/petal-plunge-verification-2026-09-08.md`. The old `Verification/lobby-redesign.png` is a layout capture, not evidence that the current lobby is missing its character.

**Limit:** Fresh native click control failed to resolve the game window, including after reconnecting the tool. This audit did not complete a new hands-on sweep of all 11 courses or all pages. Existing playtests and code establish the causes above; a complete new mode sweep remains an explicit step below.

## Reference observations

- [Official Events / Let's Play Hub](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/102-what-are-events-let-s-play-hub/) and its [event-selection screenshot](https://d2duuy9yo5pldo.cloudfront.net/stumbleguys/29ba1268-6a88-4197-aea4-2d5e362a7291.png): inspected in the browser. Illustrated cards carry the experience, with short names, small badges and clear category navigation. Our event board currently reads like a form. Use this hierarchy with our own art and real event data.
- [Gameplay compilation](https://www.youtube.com/watch?v=4IbhNaQscoo): inspected actual playback, including race gameplay and Honey Drop around 1:01–1:08. Visible controls use transparent circles and jump arrows; objectives/counters occupy corners. Honey Drop communicates safe and affected floor through tile appearance. It still contains text, but does not cover the arena with multiple opaque instruction bars. Creator captions and YouTube subtitles are not game UI.
- That clip is historical, edited and includes glitches. It is useful for control shape, floor readability and camera composition, **not** a measured round-duration benchmark or proof of the current HUD. The official help screenshots are the stronger current menu reference.
- Preserve the already established original round-creature direction from [Nintendo's Forgotten Land reference](https://www.nintendo.com/us/store/products/kirby-and-the-forgotten-land-switch/). No further character redesign is scheduled.

## Work order

### 1. Remove HUD clutter and fix its states

Files: `Assets/Game/Scripts/GameHud.cs`, `GameHud.Battle.cs`, `MatchDirector.cs`; introduce `GameHud.Race.cs` only to contain the revised race presentation if needed.

- [x] Replace the large objective panels with compact qualification/elimination/score counters and a small relevant clock. Show the course objective during the intro, then fade it.
- [x] Replace Jump/Dive and Dash rectangles with original icon controls and a radial cooldown. Use transparent circular touch controls; show them for touch or an explicit touch-preview setting. Keyboard/controller hints appear during onboarding or on request.
- [x] Replace the persistent YOU plaque with a small player marker. Suppress movement/ability controls during spectating and show target switching instead.
- [x] Let world telegraphs and short sounds communicate ribbon/wall/tile danger. Remove repeated instructional toasts, bottom keyboard copy and the incorrect generic delivery start message in survival.
- [ ] Retain optional readable control labels, non-color danger cues and usable touch hit regions. Empty space in the center is reserved for play.

Acceptance: compare intro, live play, cooldown, elimination, spectating and pause at desktop and phone landscape sizes. No duplicated instructions, persistent center banner, clipped counter or spectator movement button. Gameplay remains legible without reading a paragraph. Use a focused HUD-state check plus actual screenshots, not tests for decorative coordinates.

### 2. Replace scripted bot formations

Files: `RunnerMotor.cs`, `PrismPond.cs`, `PetalPlunge.cs`; add `BotBrain.cs` for per-runner decision state and `Assets/Game/Tests/PlayMode/BotBehaviorTests.cs` for behavior scenarios.

- [ ] Separate human input and deterministic verification assistance from actual opponent policy. Existing flawless assist tests may remain route/physics fixtures; they must not force every bot to be flawless.
- [ ] Give each bot a stable skill/risk profile, reaction delay and committed short-lived destination. Evaluate visible hazards and reachable space at staggered intervals rather than recomputing identical choices every physics tick.
- [ ] Score destinations by safety, travel cost, crowding and exit options. Add short-range avoidance and stuck recovery; allow necessary crowding at chokepoints without imposing circles or uniform spacing.
- [ ] For Prism, choose multiple safe positions through each gap and time jumps individually from approaching hazards. For disappearing floors, choose between running, controlled hops and dropping toward a visible safe landing.

Acceptance: seeded 8/16/32-runner scenarios show varied paths, no persistent ornamental ring, no synchronized idle hopping and no prolonged overlap on an open arena. Bots use the same motor/collision rules as players. Record paths, jump timing, stuck time and survival distribution; inspect a full native round because aggregate metrics alone can hide unnatural motion.

### 3. Rebalance disappearing floors with the new bots

Files: `PetalPlunge.cs`, `PetalPlunge.Visuals.cs`, `NetworkRace.cs`, `Assets/Game/Tests/PlayMode/PetalPlungeTests.cs`.

- [ ] Compare 91- and 127-tile layers with 0.9- and 1.1-second warning windows as initial experiments. These are proposed tuning candidates, not copied Stumble values or final promises. Preserve a readable tile size relative to the approved character.
- [ ] Test 8, 16 and 32 runners separately. Adjust space, bot conservation tactics, landing opportunities and late-round pressure together. Do not silently reduce the intended player capacity just to hide the issue.
- [ ] Give contact a clear visual progression before collapse and a distinct disappearance sound. Keep upper-layer hiding and authoritative collision aligned during drops.
- [ ] Expand tile replication as required by the chosen playable layout; validate packet bounds, full state recovery and warning timing. Do not let the current 56-byte tile allocation dictate arena design.

Acceptance: run 10 seeded rounds at each population and record first elimination, half-eliminated time, final duration and survivors by tier. Initial design target: most ordinary rounds last roughly 45–75 seconds within the current 90-second cap, with no repeated crowd-wide collapse in the opening 10 seconds. Tune these targets from play; do not add forced survival or invulnerability to meet them. Verify a human can both run a route and conserve tiles through hopping. Recheck two-client reconnect after replication changes.

### 4. Polish the world around the approved character

Files: `PondGarden.cs`, `WorldArt.cs`, `FestivalPresentation.cs`, `PrismPond.Visuals.cs`, `PetalPlunge.Visuals.cs`, relevant environment shaders/assets and `Assets/Settings/*_RPAsset.asset` only after measurement.

- [ ] Establish one appealing gameplay camera for Prism and one for Petal: readable local character, visible incoming danger, enough landing context and less irrelevant scenery. Avoid zooming solely to make a still image attractive.
- [ ] Through Blender GUI, author a deliberate pond arena composition: grouped foliage, fewer repeated props, rounded shore forms, restrained stone details and clear focal features. Keep the playable surface visually dominant.
- [ ] Reduce neon grass and harsh dark shading; improve material separation, water edges, contact shadows and depth. Preserve the character material unless a measured integration issue requires a scoped adjustment.
- [ ] Diagnose actual render resolution and UI/font sampling. Compare native captures at equal resolution, with postprocessing on/off, before increasing effects or mobile cost.
- [ ] Add restrained landing, jump, warning and elimination effects/audio that explain action and suit the cute character.

Acceptance: an unposed 30-second gameplay capture must look coherent in motion, with clear feet/floor contact and visible danger. Capture the same camera before/after; compare with references at the same display size. Profile the selected phone quality target before declaring mobile performance acceptable.

### 5. Bring all pages to the same standard

Files: `GameHud.Lobby.cs`, `GameHud.Service.cs`, `GameHud.Courses.cs`, `GameHud.Friends.cs`, `GameHud.Party.cs`, `GameHud.Wardrobe.cs`, `GameHud.Results.cs`, and settings/daily builders in `GameHud.cs`.

- [ ] Start with Events, mode/course selection, settings and daily goals. Use an illustrated card, a short title, relevant progress/time/reward icons and one primary action. Move rules and detailed help behind a details view.
- [ ] Standardize headers, back navigation, spacing, icon treatment, text hierarchy and selected/disabled/loading states across every page. Remove repeated subtitles, filler slogans and implementation-language footers.
- [ ] Make event content accurately represent its backend behavior. Existing reward goals must not masquerade as playable special-event queues; add a valid play route only where supported.
- [ ] Preserve the current lobby character and the working social, ownership, purchase and reward flows. Inspect long names, empty lists, errors and pagination as well as populated screenshots.

Acceptance: one native walkthrough covering lobby → modes → match → results, Events, Shop/Customize, Party, Friends, Settings and Daily. No clipped text, unexplained dead action or change of visual language between pages. Re-run only the relevant existing service/UI checks for behavior that changed.

### 6. Playtest the existing catalogue before adding more

- [ ] Play a full round of each of the 11 courses, including an elimination/spectator case. Record one concise row per course: duration, crowd behavior, fairness/readability problem and priority.
- [ ] Cover the distinct rule variants: ordinary race, individual survival, blocks, Endless, Teams, Grand Prix, collection and Battle. Test unsupported combinations remain unavailable.
- [ ] Complete one focused regression pass on changed systems, a signed native build and dedicated reconnect/settlement where authority or replication changed. Judge art and enjoyment from native play, separately from test counts.

The next playable checkpoint comprises the approved character, a clean shared HUD, believable Prism opponents, a balanced Petal Plunge and coherent core pages. Remaining mode families, production hosting, ranked/tournaments, account recovery, real-device QA and App Store preparation stay in the larger backlog. New mode expansion resumes after this quality checkpoint has been playtested.


## Owner steering after the improved HUD — 2026-09-08

The owner approved the improved UI direction, asked for slightly narrower versions of the same cute characters, and prioritized online availability, random map selection, automatic bot filling without labels, independent bot behavior, purchasable shop inventory, a real pass, and separate polished missions/events. This supersedes the earlier no-proportion-change note. The owner was actively playing; preserve the running build while preparing an isolated candidate.

Implementation checkpoint and verification: `docs/release/public-play-and-rewards-2026-09-08.md`. Remaining visual work includes authored environment composition and more expressive event/key art, followed by native playtesting and release work. Menu functionality and simulation passes alone do not establish production-ready art or an App Store-ready game.

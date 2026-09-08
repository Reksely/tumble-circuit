# Native playtest before implementation

Owner requested hands-on play and captures before further code changes. This audit was performed on the existing signed macOS build (game baseline `ff931ca`, planning HEAD `40af6df`). No implementation changes preceded it. The approved round character is preserved.

Captures: `Verification/playtest-audit-20260908/`. These are actual native screenshots, including timed sequences, not rendered mockups. The isolated `friends-smoke-20260908` profile retained 40 bolts; a temporary party was created and left, both public queues were cancelled, no purchases or social messages were sent.

## Coverage and limits

All eleven courses were entered through the UI. Input used native key taps, jump/dive and on-screen controls. Sustained movement and reflex timing are limited by the GUI tool; this was not a clean human finish-line traversal of every race. A completed round below means its terminal screen was observed, sometimes after elimination or timeout. It does not mean every obstacle was traversed. Petal Rush and team-race practice were left after opening/midround observations.

| Course | Observed coverage | Evidence | Finding |
|---|---|---|---|
| Skyport Scramble | Solo tutorial round through timeout; team-race opening | `skyport-movement.png`, `skyport-results.png`, `team-race-live.png` | Start gate obstructs forward view; giant controls and hints dominate. |
| Punchline Pier | Practice through timeout; second Grand Prix round through results | `punchline-traverse-2.png`, `punchline-results.png`, `gp-pier-mid-4.png` | Repeated overhead signs obscure course; practice bots finish while the player has a long empty remainder. |
| Turbo Transit | Practice through timeout; limited movement | `turbo-focused-movement.png`, `turbo-results.png` | All 15 bots qualified by the captured 56 seconds remaining; repeats Skyport composition. Input limitations prevent a fairness conclusion. |
| Orbital Sweep | Full round, mainly spectating after early fall | `orbital-midround.png`, `orbital-final-state.png` | Fifteen bots repeatedly hop with no further elimination into late round. Camera follows jumping target vertically, leaving much empty sky and cropping the arena. |
| Parcel Panic | Full round, mainly spectating | `parcel-opening-live.png`, `parcel-jump-dive.png`, `parcel-midround.png`, `parcel-results.png` | Bots collapse into the same wall gaps. Movement controls remain after elimination. |
| Cloud Hop | Practice through timeout; opening and input attempts | `cloud-hop-opening-3.png`, `cloud-hop-movement.png` | Reuses the same gate/island composition; bot stream crowds the center. The movement capture is already the result screen, not a traversal record. |
| Petal Rush | Opening, wall/dive attempts, midround; left | `petal-rush-first-wall.png`, `petal-rush-ribbon.png`, `petal-rush-midround.png` | Camera is obstructed by signs/walls. Return toward start after a failed obstacle is visually abrupt; existing text is not sufficient feedback. |
| Bloom Hunt | Full 75-second round, active collection, 25 points | `bloom-hunt-late-state.png`, `bloom-hunt-results.png` | Replenishment reaches stage 30, repeatedly announcing it. Player disappears behind blocks; pickups are difficult to distinguish in crowds. |
| Bloom Battle | Full round and replay, mainly spectating after fall | `battle-replay-04.png`, `battle-replay-13.png`, `battle-result-or-revival.png` | Four large HUD areas compete with the court. Bots cluster. Victory can occur after early player elimination; contribution and revival state need clearer presentation, not a rule change based solely on this observation. |
| Prism Pond | Full round, mainly spectating after fall | `prism-opening-live.png`, `prism-first-hazard.png`, `prism-midround.png`, `prism-standings.png` | Reproduced ring formation and packed gap following. Results do not explain survival duration/placement. |
| Petal Plunge | Full round and immediate timed replay | `petal-replay-06.png`, `petal-replay-10.png`, `petal-replay-14.png` | From GO at 90 seconds to bottom tier at 87 with all 16 alive; results only a few seconds later. This confirms population-wide floor exhaustion. |

Variants: solo Endless completed twice (8.50 and 8.46 seconds; limited reactive input), two-round Grand Prix completed (Petal → Pier), team race opening, full Battle. Classic and Teams queue entry/cancellation worked against the local service; no second human client joined, so no new online settlement/reconnect claim is made by this audit.

Pages: lobby, settings, tutorial, Events/Missions, Shop/body/headwear, empty Customize/headwear, Friends/search, create/roster/rules/leave party, mode hub, both course pages, Endless entry, pause, intermission, results/standings, profile/progression and name editor.

## Additional confirmed presentation problems

- `settings-overlap.png`: How to Play overlaps Back.
- `missions.png`: Missions opens the same Event Board as Events. Duplicate back actions and technical copy.
- `shop-headwear.png`, `customize-empty-headwear.png`: even No Headwear appears as a free unlock; empty collection repeats shop navigation. Ownership semantics require inspection before changing data.
- `friends.png`: empty list retains redundant pagination and excessive instructions.
- `courier-road.png`, `change-name-page.png`: illustrated lobby leads to sparse old purple forms; Courier Road is currently a stats page. Name editor Back returns to home rather than its source profile.
- `grand-prix-round-one-results.png`: points-mode intermission says “1 couriers qualified” and provides no running points. Final standings do contain ranked points (`grand-prix-standings.png`).
- `endless-results.png`: an ended solo survival attempt says “Rookie wins!” and shows a winner podium. Time/best are recorded correctly.
- `teams-queue-entry.png`: unlike Classic, the queue does not clearly state it requires another human to launch.
- All gameplay: persistent instruction panels, duplicate control hints, large YOU plaque, mixed typography, touch controls on desktop and after elimination. Survival starts with “Make the delivery.”

## Exclusions from findings

CUA intermittently reported `noWindowsAvailable`; native fullscreen toggling restored mouse control. Some unfocused captures froze, and some windowed screenshots contained a white clipped strip. These are not established game bugs. Failed delayed jump inputs are not evidence of broken jump physics. The first Petal capture sequence was already at results; use the replay sequence named above. Files named `orbital-result.png` and `skyport-round-end.png` are late gameplay rather than terminal screens; use the actual final files. No phone performance, controller or audio-quality conclusion is made.

## Implementation order after this gate

1. Shared gameplay HUD: compact counters, brief intro, icon touch controls, explicit spectator state, fewer repeated toasts. Address reproduced camera obstruction and Orbital framing; fix settings overlap.
2. Per-bot decisions, crowd avoidance and varied timing; preserve deterministic physics assist fixtures separately.
3. Petal arena density, collapse warning and conservation tactics, verified at 8/16/32 runners.
4. GUI-authored Blender environment composition and scoped material/lighting polish around the approved character.
5. Coherent pages and mode-appropriate intermission/results; remove misleading navigation and filler.
6. Repeat affected native play and focused tests, then resume remaining feature/release scope. The game is still not production/store ready.

The earlier plan in `docs/superpowers/plans/2026-09-08-playtest-quality-reset.md` remains the detailed design. This audit satisfies the owner's play-before-code ordering; the stronger acceptance gate of full human course traversal and post-fix all-mode verification remains outstanding.

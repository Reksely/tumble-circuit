# Map population limits — 8 September 2026

The owner reported that smaller maps still had too many couriers. The previous queues used mode-wide limits (often 32); neither allocation nor qualification checked the next map's playable area.

| Map | Maximum couriers | Balance basis |
| --- | ---: | --- |
| Skyport Scramble | 32 | Broad departure deck and long race lanes |
| Punchline Pier | 24 | Gate bottlenecks and outside turns |
| Turbo Transit | 32 | Broad departure deck and long race lanes |
| Orbital Sweep | 12 | Small circular floor that shrinks during play |
| Parcel Panic | 16 | Eight columns on a bounded survival platform |
| Cloud Hop | 16 | Narrow floating islands and shared landing zones |
| Petal Rush | 24 | Moving-wall gaps and crumbling bridges |
| Bloom Hunt | 12 | Compact pickup field with 29 flowers |
| Bloom Battle | 8 | Two courts, four couriers per team |
| Prism Pond | 12 | Small platform shared with moving ribbon hazards |
| Petal Plunge | 16 | Three disappearing floors; fewer couriers consuming paths |

These are initial playtest limits, not a claim that every map's balance is final. Humans and bots count toward the same limit. The existing larger Petal geometry and packet capacity remain available internally, but normal play cannot exceed 16.

Public and event queues choose a compatible field before filling with bots. Private creation/editing/start and server allocation reject oversize fields. Practice clamps requested opponents to the selected map. The party editor restricts the player selector, shows a compact map limit, and prevents saving a route that cannot hold existing members.

Knockout reserves the first map's capacity, then qualifies at most half the current field and at most the next map's capacity. Example: 32 players on Skyport become 12 on Prism Pond, then six on Petal Plunge. Players earn advancement; no connected human is silently removed to make a map fit. Grand Prix reserves the smallest map's capacity because everyone returns each round. Team routes conservatively reserve room for the complete roster, including revivable teammates.

Legacy public waiting rooms can reduce their empty slots during maintenance if every human still fits. Oversized frozen allocations are rejected. An old private party must edit its rules before starting an incompatible route.

Validation: backend TypeScript build and 43 API/contract tests passed. Unity's final focused run passed 22/22 tests, including real practice spawning on all 11 maps, 32→12→6 qualification, Grand Prix roster retention, allocation rejection, Petal collision/countdown, HUD and reward screens. The earlier run also passed team race tests and 39 opponent pacing simulations (30 Petal, nine Parcel). Petal median durations at 8/12/16 couriers were 74.74/71.83/56.02 seconds. Parcel runs all resolved at 75.02 seconds with independent depth selection.

The first run had three failing test cases: two used a dedicated-server slot (-1) while rendering human result UI, and the old Petal assertion counted intentionally unavailable outer tiles. The remaining result-screen fixtures were updated for a 23-courier field that fits the GP route and for the existing public result hub. A first network attempt confirmed that the result-screen issue also occurred on the real dedicated server; it is not merely a fixture issue. Dedicated servers now skip player result screens, and the regression tests retain slot -1. The smoke client also handles spectating Petal Plunge after its player was eliminated. That first network attempt exited before settlement and is not counted as a pass. Flower batching emitted unreadable-mesh warnings from the separate pending pond art work; the flower asset now retains readable geometry and the final run is clean.

The final dedicated test passed with two human fixtures and 30 bots, including a real reconnect. Both clients observed 32 couriers / 12 qualifiers on Skyport, 12 / 6 on Prism Pond, and 6 / 1 on Petal Plunge. Both agreed on winner 24. Settlement completed in 127.74 seconds; private wallets remained zero. Evidence: `evidence/map-capacity-network-2026-09-08.json`. The final server/result-screen regression run passed 8/8.

The signed macOS build (2026-09-08T19:58:26Z, zero errors, one existing Unity Services association warning) is installed at `Builds/macOS/Tumble Circuit.app`. The previous app is preserved at `Builds/backups/20260908-pre-map-limits/Tumble Circuit.app`. With no main game process, active match or waiting party remaining, the main API and allocator were restarted and migration 009 applied transactionally. All six live local queues were checked for compatible populations and left. A verification-only queue whose first cleanup request was malformed was explicitly cancelled and cleared; no owner party or wallet was changed.

Native computer-use verification confirmed the connected existing profile, Orbital's 11-bot maximum, and Petal's 16-courier opening. The Petal observation showed 15 opponents still alive after the idle human dropped out, with the field spread over remaining tiles. This was a short native observation, not a claim of a completed human skill run. Captures are in `Verification/map-limit-orbital-native.png`, `map-limit-petal-native.png`, and `map-limit-petal-gameplay-native.png`. The game is open at its lobby with Classic Online selected. Main API health is OK; temporary QA services are stopped.

The installed build also contains the pending pond palette/planting refinement: fewer sharp grass clumps, softer greens and reused authored flowers. Broader art, menu quality and opponent improvements remain open under the full game goal.

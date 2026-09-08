# Petal Plunge balance checkpoint — 8 September 2026

The native pre-code audit showed the 16-player field reaching the bottom tier almost immediately and a round ending in roughly six seconds. The old arena had 37 tiles per tier and a 0.7-second warning; bots continuously ran across new tiles.

The revised arena preserves tile/character scale and uses 91 tiles per tier for up to 8 entrants, 127 for up to 16, and 217 for larger fields. All three tiers use a 1.6-second contact warning. Opponents conserve tiles, commit to reachable landings, avoid occupied/reserved destinations, and can aim at a lower-tier landing. Their jumps and falls still use the normal motor; no survival immunity or forced round duration was added. Human route assistance remains a separate traversal fixture.

An initial 91-tile, 1.1-second experiment was rejected: 32-runner rounds still finished in 17–18 seconds. The final 30-seed-population samples are retained in `docs/release/evidence/petal-balance-2026-09-08.csv` (10 seeds per population):

| Runners | Tiles/tier | Round duration range | Median duration | Median half-out time |
|---|---:|---:|---:|---:|
| 8 | 91 | 71.44–79.34 s | 74.74 s | 70.22 s |
| 16 | 127 | 52.06–65.40 s | 56.02 s | 51.22 s |
| 32 | 217 | 47.06–51.62 s | 48.75 s | 45.20 s |

At ten seconds, all or nearly all runners remained on the top tier; none of these runs repeated the opening crowd-wide collapse. This is bot simulation evidence, not a substitute for human enjoyment or device performance testing.

## Correctness and network changes

- Protocol 11 expands the tile array to 651 possible cells. Outside cells on smaller boards are absent from the initial state. Four-bit warning states use a 0.125-second quantum, so replicas can display collapse up to one quantum later than authority.
- Petal-only snapshot positions use centimetre precision and visual velocities use quarter-unit precision (clamped to signed-byte range). Server movement stays full precision. Full 32-runner/all-tile/all-finish-order snapshots are 1,149 bytes, within the existing 1,200-byte bound; input acknowledgements retain all 32 bits. Other course position/velocity encoding is unchanged. Client and server must both use protocol 11.
- Simultaneous last falls previously yielded no winner. Crossing time within the physics tick now resolves the final placement; exact time ties use slot order. A physical regression reverses runner iteration and retains the same winner. Final placement does not reactivate a collider.
- Untouched tiles retain shared instanced materials; repeated color/visibility updates are limited to tiles that need them. No mobile performance claim is made.

`Verification/petal-finish-tests.xml` passed 25/25 after the finish correction. `Verification/petal-final-balance-tests.xml` passed 21/21 after the larger 30-round sample and presentation update, covering Petal, participation, team survival and authority. Suites overlap and should not be added as distinct checks.

The signed native build at 18:35 UTC passed strict signature verification. A real 32-slot dedicated match with two clients and 30 bots reconnected at 15 seconds, agreed on winner slot 12, and settled in 57.78 seconds including setup/countdown. The two human placements were 32 and 28; their private wallets remained zero. Evidence: `Verification/network-petal-balanced/result.json`, client logs and server match `6b6896ab-b532-40d2-a83b-863ff9200a28`. The smoke fixture now accepts explicit private capacity/bot-fill options; existing two-human traversal defaults remain unchanged.

## Native presentation

The wide-camera 16-player round completed with Copper winning. Captures are in `Verification/petal-balanced-native-20260908`; `sixteen-wide-midround.png` shows the last-tier choices with 11 remaining at 38 seconds on the clock. The attempted opening touch jump did not prevent the stationary player from dropping, and is not claimed as a successful route traversal.

That walkthrough exposed excessive camera distance on the enlarged board. A subsequent presentation change follows the courier's X/Z tile area at a fixed height above its current tier, retaining nearby landing context without bouncing with each jump. The decorative shore is moved outward with a parent transform. Seven focused camera/replica/participation checks passed (`Verification/petal-camera-tests.xml`). The signed 18:43 UTC build contains this change; its native close-camera verification is pending while the owner may be using the game window.

The approved character is unchanged. World dressing, remaining course bots, secondary screens and the wider release scope remain active.

# Graphics and hazard pacing — 8 September 2026

Scope: a focused visual and pacing pass following the owner's feedback. Preserve the approved cute character and its movement controls; slow obstacles and round pressure. This is an incremental improvement, not a claim that the complete game is production or App Store ready.

## Reference and direction

Inspected the beach and overgrown industrial gameplay images in [Nintendo's official Kirby and the Forgotten Land gallery](https://www.nintendo.com/us/store/products/kirby-and-the-forgotten-land-switch/). The useful visual qualities are rounded silhouettes, colorful but softly shaded characters, grouped foliage, distinct water/stone/grass materials, and clear foreground/background separation. The original characters and level geometry are retained.

Reviewed Unity's official documentation for [SSAO](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing-ssao.html), [anti-aliasing](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/anti-aliasing.html), and [Bloom](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing-bloom.html). Implementation uses the project's existing URP renderer rather than adding a paid shader dependency.

## Graphics changes

- Character and garden shaders now consume the existing desktop screen-space ambient occlusion pass. Softer ambient shadow tint and revised light balance reduce dark undersides while retaining contact shading.
- Neutral tonemapping, restrained bloom, and a more saturated sky replace the washed-out exposure balance.
- Garden stone seams use pixel derivatives to soften distant line aliasing. Ground and foliage grain use different frequencies.
- Water has stronger normal variation, depth-based shore foam, shallow caustic detail, and broken highlights. An initial render exposed straight repetitive highlight stripes; that pattern was revised before delivery.
- Pond banks use more flowers and low shrub clusters assembled from an existing Blender-authored MeadowLobby crown. Unity extracts a reusable mesh and batches the scenery. No decorative colliders are added.

## Pacing changes

| System | Before | After |
| --- | --- | --- |
| General moving/spinning hazards | 100% speed | 80% speed |
| Block survival | First wave 2s, spacing 5.2→2.8s, speed 3.7→8m/s | First wave 3s, spacing 6.5→3.5s, speed 2.96→6.4m/s |
| Block race waves | 5.5s groups | 6.875s groups, 20% slower movement |
| Prism ribbons/walls/rings | 1.25s warning, 6.5s spacing | 1.65s warning, 8.5s spacing, 25% longer traversals |
| Crumbling bridge | .65s warning | .95s warning; absent duration remains 4s |
| Petal floor | 1.6s warning | 2s warning |
| Battle special attacks | 1s warning | 1.5s warning |
| Standard survival limit | 75s | 90s |
| Standard race limit | 90s | 105s |
| Prism / Petal limit | 90s | 105s |
| Shrinking survival arena | Shrink from 15s to 75s | Shrink from 22s to 90s |

Endless remains endless, with its late hazard speed cap reduced from 12 to 9.6m/s. Battle retains its 180s limit. Limits do not force rounds to run their full duration when qualification or elimination completes earlier. Runner movement, jumping, dashing, physics time scale, and real elapsed score clocks are unchanged.

Protocol 12 pairs the new deterministic schedules and floor warning representation on clients and servers. Petal snapshot warning quantization is .15625s (maximum represented warning 2.1875s), sufficient for the new 2s warning; snapshot size is unchanged.

## Verification and delivery

Nine distinct focused Unity checks now pass: bounded block/race waves, high-number endless schedule lookup, physical block pushing, a normal jump over the slower ribbon, bridge collapse/recovery, permanent Petal collapse, late-replica floor warnings, and decorative collision separation. The final two relevant checks were rerun after refining planting and correcting the jump fixture to send one press at the crossing. Evidence: `docs/release/evidence/graphics-pace-tests.json` and the two `Verification/graphics-pace*-tests.xml` files.

The final Mac candidate built successfully with zero errors and one existing Unity Services association warning (`Verification/graphics-and-pace-final-build.log`) and passed deep/strict code-signature verification. Actual before/final 1600×900 pond renders: `Verification/graphics-before-pond.png` and `Verification/graphics-final-pond.png`. The final render also confirms the shadow-bias adjustment removed square shadow artifacts on the new shrubs.

Signed client: `Builds/releases/20260908-garden-pace/Tumble Circuit.app`. Matching server: `Builds/servers/20260908-garden-pace/Tumble Circuit.app`. The old workers were stopped after confirming no active room members; the replacement allocator has two slots on UDP 57770–57771. The native client was reopened after its previous match had completed. Its connected lobby visibly restored Rookie, level 2, 120 bolts, 280 pass XP, and the captain cap.

Limits: this pass does not establish mobile performance, every map's visual quality, or full production readiness. Existing generated course-card artwork has not been regenerated. A new end-to-end multiplayer match was not played in this pass; the focused simulation/replica checks and matched client/server deployment are the verification boundary.

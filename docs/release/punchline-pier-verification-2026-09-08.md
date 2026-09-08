# Punchline Pier verification — 8 September 2026

## Source and import

`ArtSource/pier_seaside.blend` and `Assets/Game/Art/Models/PierSet.fbx` were authored/saved/exported through Blender computer use. The source retains individual geometry parts; the Unity prefab batches them into nine material groups. The importer assigns the palette and shaders without adding decorative collision.

The first full PlayMode pass recorded 61/62 passing tests. The new pier alignment assertion caught source Y importing as negative gameplay Z. The conversion was corrected specifically for PierSet, including normals, tangent handedness and winding. `Verification/playmode-pier-alignment.xml` then passed all three presentation checks. They verify the pier's visible board top at 0.03 m, extents −10…148 m, open jump gaps, original floor colliders, no collision on decorative islands, visible moving obstacles, and a maximum of nine batched renderers. Existing garden and pond checks also pass.

Initial captures exposed a separate rendering issue and were not accepted as final artwork. The corrected rendering and native build evidence follow.

## Render verification

A fresh load using `GameBuild.PlayPrepared` showed the scenery correctly, isolating the second issue to the existing in-place `CopySerialized` mesh update. PierSet now uses explicit mesh vertex/normal/tangent/UV/index setters to invalidate its loaded GPU buffers. `Verification/pier-capture-release.log` subsequently completed all course captures in the normal Prepare → Play path without shader/compile errors.

`Verification/pier-cards-release/Course1.png` was visually inspected: the complete lighthouse, beach huts, palms, boardwalk, pilings and buoys render in their intended positions and palette. The unchanged Parcel Panic capture was also inspected to check that parameterizing the water shader preserved its pond appearance. Punchline Pier's bundled course preview was replaced with the new capture.

## Final checks and signed native build

The final full PlayMode run passed 62/62 tests, with zero failures or skipped tests, in 16.5009661 seconds (`Verification/playmode-pier-release.xml` and `.log`). The Mac build completed at 2026-09-08T11:26:59.6191100Z with zero errors and one warning, reported size 313,817,147 bytes (`Verification/build-pier.log` and `build-StandaloneOSX.txt`). The local signing script and its strict signature verification completed successfully.

The signed native app was opened through computer use. Its gallery displays the new Punchline Pier preview; selecting it and starting zero-bot Practice loads the authored boardwalk, lighthouse, beach huts, buoys, arches and water. The round Mallow character stands on the deck and responds to the touch jump control. This is a native rendering/start/jump smoke check, not a new full-course completion or multiplayer test. Existing collision, gaps, finish and obstacle behavior are covered by the focused presentation assertions and full test run. Runtime log: `Verification/pier-native.log`.

Other race environments still share scenery. This pass does not establish final graphics quality, mobile performance, or App Store readiness.

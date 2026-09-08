# Editable garden scenes

The owner requested direct computer use in Blender for modeling and composition. Use Blender's interface for further art edits. Unity import/build tooling can remain scripted.

`ArtSource/garden_sets.blend` is the editable source of the race gardens, Cloud Hop islands and home meadow. Its three roots are spaced for inspection: GardenRaceSet at X 0, CloudHopSet at X 90, MeadowLobby at X -80. Export a selected root and its hierarchy at X 0, then restore its source position and save. Export FBX with selected objects only, scale 1, -Z forward and Y up. Keep all model changes in the source file.

On September 8 the three lobby arch meshes were thickened by 0.07 m along their vertex normals through Blender Edit Mode. MeadowLobby was then exported through Blender's FBX dialog. The original generation script predates these manual edits: do not regenerate over the current source or FBX files. The preserved old robot scene is `courier_assets_preserved_20260908.blend`.

Unity's Prepare Project imports these FBXs and creates identity-root static prefabs. `GardenArtImport` bakes the FBX transforms, restores the authored X axis (including winding and normals), and combines each material into one mesh. This preserves editable individual petals/branches in Blender while reducing runtime renderer count. Generated meshes live under `Assets/Game/Art/Meshes` and prefabs under `Assets/Game/Resources`.

Course indices 0, 2 and 6 use GardenRaceSet; course 5 uses CloudHopSet. Course 1 now uses the separate GUI-authored PierSet from `ArtSource/pier_seaside.blend`; see `punchline-pier-2026-09-08.md` for its source axes, palette and import workflow. The authored deck tops align to Y 0.03 m and the existing platform gaps/checkpoints. The imported assets do not introduce colliders. Existing analytic platform/gate colliders remain, with their old renderers hidden; moving hazards, triggers and localized gate labels remain active. Course 4 now uses the separate GUI-authored `pond_garden.blend` and `garden_foliage.blend` sources; see `pond-garden-2026-09-08.md`. The orbital survival arena still needs its own environment pass.

The home meadow uses the new FBX, including its edited arch. Procedural scenery is retained as a missing-resource fallback. Source-only Mallow and Sprout characters are still pending visual inspection and integration.

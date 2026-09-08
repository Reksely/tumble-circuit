# Pond garden arena setting

The owner requested the soft, detailed world treatment seen in Kirby and the Forgotten Land. The earlier browser review of Nintendo's official screenshots found varied ground materials, dense small plants, water detail, soft lighting and composed landmarks. Repeated floating disks and a few primitive trees did not meet that direction.

This pass replaces the backdrop of Parcel Panic / Team Block Dash with a pond enclosed by broad garden banks and distant hills. The fixed block floor remains readable and retains its dimensions and collision. A pale stone floor contrasts with yellow wave blocks and colored players; vegetation occupies the banks outside the playable rectangle.

## Authored assets

- `ArtSource/pond_garden.blend`: modeled in Blender through computer use. The shoreline began as a torus, was edited with vertex randomization and smoothing, subdivided, stretched into a broad oval and placed below the arena. Three differently sized background hills and a water surface were composed in the same scene. Exported selected geometry to `Assets/Game/Resources/PondGarden.fbx`.
- `ArtSource/garden_foliage.blend`: three lightweight pointed leaves shaped, rotated and arranged through Blender GUI. Exported to `Assets/Game/Resources/GardenPlant.fbx`.
- The earlier GUI-authored `SoftBlock.fbx` supplies rounded stone forms along the bank. No Blender scripts were used for this pass.

## Unity presentation

`PondGarden` applies grass and water materials to the authored scene. Plant and stone copies are placed on sampled authored triangle heights and combined into three meshes. There are no decorative colliders. Both solo and team block survival use the same environment.

The direct FBX import reverses both horizontal Blender axes. `PondGarden` rotates the scene 180 degrees around Unity's vertical axis to preserve the composition: the main left hill is at Z 33 m, beyond the wave gate, rather than behind the camera. Render-bound diagnostics in the opt-in art capture and the presentation test check this placement. The water draws before camera-space UI and fades to transparency outside the pond setting so the finite plane does not create a hard horizon edge.

`GardenSurface` supplies broad grass color variation, fine surface variation, slope-dependent stone, restrained paving seams, shaded rock layers and gentle leaf movement. It receives the existing scene lighting and shadows. `GardenWater` uses the opaque scene depth for shallow coloration and shoreline foam, with animated normals, faint ripples and restrained highlights. These shader choices are our implementation, not claims about Nintendo's renderer.

This pass does not finish all course environments or establish final art quality. Bespoke landmarks, flowers, tree canopies, richer animation/audio and physical-device performance remain part of the full release objective.

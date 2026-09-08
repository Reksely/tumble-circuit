# Punchline Pier seaside art

The course previously reused the same green garden set as Skyport and Turbo Transit. Its replacement is a wooden seaside boardwalk with coral and teal landmarks, warm sand islands, palms, rounded buoys, and turquoise water.

## Editable art

All geometry was modeled using Blender's interface through computer use, then saved as `ArtSource/pier_seaside.blend` and exported through Blender's FBX dialog to `Assets/Game/Art/Models/PierSet.fbx`. No Blender Python modeling or command-line export was used.

The source contains individual beveled boards for the three deck spans, rounded structural pilings, four checkpoint/finish arches, a striped lighthouse with lantern, two beach huts with roofs/door/window details, two palms, sand islands, five buoy markers and the sea plane. Named `Pier_<Palette>_<Part>` groups retain the editable geometry. `PierArtImport` assigns the nine-color material palette in Unity; `GardenArtImport` bakes the FBX transforms and combines static meshes by material for the shipped prefab.

Blender X is lateral, Y runs down the course, and Z is height. Deck tops are at Z 0.03 m; deck spans are Y −10…40, 43…83 and 86…148. The FBX axis convention reverses source Y relative to Unity Z, so PierSet has an explicit conversion in the importer, including normals, winding and tangent handedness. The original garden sources retain their previous convention.

## Rendering and gameplay

Wood and sand use new material kinds in the existing soft surface shader. Wood has subtle board variation and lengthwise grain; sand has finer noise. Palm leaves retain the existing gentle foliage movement. The pond-water shader now accepts its fade center/radii as a material parameter; its default pond appearance is unchanged, while the pier's water covers the full route.

The course still uses its original analytic platform and obstacle collision. Imported scenery has no colliders. Hidden legacy platforms keep the floor height, both jump gaps, gate layout, checkpoints and finish, while existing moving hazards remain visible. Landmarks sit away from the playable route and do not catch fallen runners.

This is one course's environment pass. Other courses, broader mode parity, production deployment and store readiness remain unfinished. Source palette colors are assigned in Unity by name; Blender opens the editable geometry in solid shading.

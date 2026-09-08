# Mallow — a second round playable creature

The owner specifically asked for supporting characters built around a dominant round mass rather than a humanoid head, torso and limbs. Nintendo's Forgotten Land supporting cast was inspected in the browser during the preceding reference pass; see `cute-world-direction.md`. Mallow keeps our existing orb body and face, adding short rounded ears, pink inset panels and a small tucked tail. There is no separate visible torso or neck. This replaces the direction of the rejected pear-shaped Mallow draft; the older `CourierMallow.blend`/FBX remain untouched and unused.

## Editable Blender work

All modeling, hierarchy changes, saving and FBX export were performed through Blender's GUI with Codex Computer Use. Started from the approved `courier_buddy.blend`, saved a separate `ArtSource/courier_mallow_round.blend`, and duplicated the existing body/cheek meshes to preserve their authored smooth surfaces and materials.

- Two outward-tilted ear meshes are children of the existing Head pivot. Their lower contours overlap the round body.
- Two pink inner-ear meshes use the existing blush material.
- A small round tail overlaps the rear of the body and sits above the feet.
- Existing face, tiny hands, feet and animation pivots are preserved.
- Exported only the selected character hierarchy as `Assets/Game/Art/Models/CourierMallowRound.fbx`, using -Z forward, Y up, unit scale. The initial draft export included studio objects; the export selection was corrected and the final prefab is tested to exclude floor, lights and camera.

The body and ear outer surfaces receive the same paint material. Pink insets retain their color. Backpacks hide the tail to avoid overlap; the ears remain visible with headwear. The collision controller is identical for Cloud and Mallow.

## Selection and persistence

Migration 006 adds a `body` cosmetic slot, `body_cloud` and `body_mallow`, and grants both free starter characters to existing players. New guests receive both as well, defaulting to Cloud. Character selection uses the existing ownership-checked equip endpoint, independently of paint/head/back slots. Party equipment and the dedicated race allocation carry the chosen body. The client selects the corresponding prefab for both local and remote couriers; unknown/missing choices fall back to Cloud. Bots alternate the two silhouettes.

Customize and Shop have Character, Paint, Headwear and Backpacks tabs. Previewing a character does not equip it; Equip Look persists the choice. The lobby label includes character and paint.

This is a second playable silhouette, not a claim that the whole cast, animation library or production art is finished. More distinctive expressions, animation, surface polish and characters remain part of the larger game goal.

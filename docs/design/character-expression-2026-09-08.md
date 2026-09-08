# Character expressions and Mallow ear motion

The owner wants compact creatures in the visual family of Kirby and the Forgotten Land's supporting cast. The current Cloud and Mallow meshes already have the intended single round mass, direct facial features, short hands and tucked feet. The remaining mismatch addressed here is the fixed smile through falls, impacts and wins. This pass adds facial reactions and restrained movement to the ears without introducing a torso or changing collision.

## Authored art

`ArtSource/courier_expression.blend` contains two smooth meshes, `Mouth_Open` and `Mouth_Tongue`, created, shaped, saved and exported through Blender's GUI with Codex Computer Use. The mouth is a shallow rounded oval; the small tongue sits inside its lower contour. The source contains no cameras, lights or studio geometry. Export: `Assets/Game/Art/Models/CourierExpression.fbx`, -Z forward, Y up, scale 1. The game assigns dark plum and rose materials and fits the mesh to each character's authored smile. This is original art, not an extracted Nintendo asset.

The previously open, unsaved Bloom Pickup scene was preserved separately as `ArtSource/bloom_pickup_preserved_20260908.blend`. It is not part of the expression asset or this change's committed files.

## State behavior

- Idle and running retain the small existing smile and blink animation.
- Jump and celebration use the open happy mouth and visible tongue. Celebration also slightly softens the eye shape and adds a small mouth pulse.
- Falling and stunned use a smaller surprised opening without a tongue. Existing stunned eye narrowing remains.
- Eliminated characters use the existing smile turned down around its center.
- Mallow's ears follow the run and celebration rhythm with a small phase delay; jump and dive tilt them. Insets share their ear's pivot so they remain seated.
- Reduced motion keeps the readable facial state but removes the mouth pulse and ear movement, alongside the existing body-motion reduction.

The animation uses existing motor/replica state and creates its pivots once. It does not change physics, network messages, progression, body selection or the original authored character meshes. The development-only art capture sequence includes all eight poses for visual inspection. Final verification is recorded separately after the import, focused tests and native build have run.

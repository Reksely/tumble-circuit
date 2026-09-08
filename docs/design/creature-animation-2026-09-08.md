# Soft creature animation

Cloud and Mallow retain their Blender-authored round bodies, faces and tiny attached limbs. This pass animates the existing meshes in Unity; it does not replace or generate Blender geometry.

The presentation layer provides idle breathing and occasional hand waves, short alternating running steps, upward stretch on jumps, arms-out falling, a compact forward dive, impact squash on landing, a brief wobble after hits, and a small celebration for qualified couriers. Eliminated couriers use a subdued pose. Motion rotates around the body center instead of the feet so a dive does not swing the entire body through the ground.

Eye meshes and their nearest highlights share animation pivots. Blinks compress both together; highlights disappear near full closure and return on opening. Each courier has a deterministic blink offset, independent of the random stream used by gameplay. Imported Blender axes are accounted for when scaling vertically or rotating limb joints.

`CourierAnimation` only changes visual transforms and highlight visibility. The `RunnerMotor` retains sole control of movement and collision. Reduced motion suppresses breathing, body squash, bobbing, tilt and idle waves while retaining readable limb poses and eye blinks.

Snapshots use the previously unused runner flag bit 16 for the authoritative dive pose. Packet layout and size remain unchanged; older clients ignore the optional visual bit. The existing protocol v5 remains appropriate. No pose grants movement, collision, invulnerability or other gameplay advantages.

This is one character-animation pass. A full emote library, animated victory staging, additional characters, sound and final environment/interface polish remain part of the larger goal.

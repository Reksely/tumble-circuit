# Cute world direction — revised 8 September 2026

The owner rejected the pear-bodied courier, separate head/torso, cream face plate, and marketing-card lobby. The current reference is specifically Kirby and the Forgotten Land. This supersedes the earlier petal-eared courier direction. Existing imported assets are functional prototypes, not accepted final art.

## Character reference observations

Visually inspected Nintendo's official [Forgotten Land character gallery](https://www.nintendo.com/us/store/products/kirby-and-the-forgotten-land-switch/) in the browser: Kirby, Elfilin, Bandana Waddle Dee, captured Waddle Dees, and the Beast Pack.

- Kirby: one smooth spherical mass carrying the face, little rounded side hands, large short oval feet directly beneath, tall oval eyes and readable highlights. No separate head, neck, torso, or long limbs.
- Bandana Waddle Dee and regular Waddle Dees: one compact rounded mass with a broad face area; hands attach at the sides and feet directly underneath. The bandana supplies identity without creating humanoid anatomy. A face color region works here because it follows the same continuous round body, rather than becoming a projecting mask on a separate head.
- Elfilin: oversized ears dominate a compact silhouette. There is a small lower body, so the cast is not literally all spheres, but there is no adult-human proportion or long articulated limb structure.
- Awoofy in the Beast Pack image: a compact furry puffball with a muzzle, ears, tail, and small paws. The large round mass dominates over anatomy.
- The other Beast Pack creature has animal anatomy and larger limbs. These exceptions are not the target for our playable characters.

Implementation target: a single round body, with the face directly on its surface, small side nubs and short oval feet. No visible separate head/torso, neck, belly badge, protruding cream facial plate, or human arms/legs. Keep internal animation attachment transforms only where compatibility needs them; those transforms must not dictate the visible anatomy. Character variety should come from silhouette accents, colors, surface treatment, facial expression, and accessories rather than humanoid clothing on a tall body.

Rechecked the other four official gallery entries in response to the owner's further correction: Bandana Waddle Dee, regular Waddle Dees, Elfilin, and the Beast Pack. Awoofy's ears, muzzle and tail distinguish it while the main silhouette remains a compact ball with paws. For our playable variants, retain one dominant rounded mass even when adding ears, fur, a tail, or headwear. Review the silhouette from the front and side: accessories must not introduce shoulders, a waist, or long exposed limbs. Surface finish alone cannot repair the wrong anatomy.

### Supporting-cast comparison and remaining character corrections

Reopened and visually inspected each supporting-character slide in Nintendo's browser gallery. Bandana Waddle Dee's cream face region follows the body curvature; it is not a separate head sitting above a belly. The regular Waddle Dees keep the same construction. Awoofy's face, cheek volume and rump read as a compact continuous animal mass, with paws tucked close underneath. Elfilin does have a small lower body, but oversized ears and head dominate; this is not a reason to retain a long torso in our player designs.

Compared these with `Verification/round-character-closeup.png`. Our current base has removed the separate visible torso, but the silhouette still reads as a tall egg, and the visible gap above the feet weakens the compact, grounded shape. The next character art pass should make the main mass more nearly as wide as it is tall, tuck the feet into its lower contour, and keep the hands as small direct side attachments. Verify these proportions in front, side, idle and running views. These are remaining art corrections, not changes claimed complete by this reference review. Apply the same rule to every playable variant; the old pear-bodied Mallow and Sprout work-in-progress assets are not accepted examples.

The subsequent Blender GUI pass widened the main body by 8%, lowered its face/body group by 0.1 m, and reduced both hand meshes by 10%. The feet remain on their original ground plane and now meet the body contour. Front and side views were inspected in Blender; the exported FBX and rebuilt Unity prefab preserve the animation and wearable pivots. `Verification/compact-character-built.png` shows the revised silhouette in the signed Mac build. See `docs/release/compact-character-2026-09-08.md` for verification and remaining limits.

## World and rendering observations

Also visually inspected Nintendo gallery screenshots 7, 8, 10 and 11: Wondaria plaza, beach, boss plaza, and co-op combat. Characters have clean smooth surfaces and broad soft light gradients. Environments supply material detail: grass blades and clover, varied stone paving, water ripples and foam, dense plants, trim and railings, distant landmarks, and atmospheric fading. Playable paths remain clearly readable. A few repeated primitive islands plus bloom cannot produce this result.

Our implementation should combine soft character shading and contact shadows with varied grass/stone/water materials, deliberately composed foliage, clear paths, and distinct distant landmarks. Specific shader techniques are our implementation choices, not claims about Nintendo's renderer.

## Lobby reference

Visually inspected the home and Let's Play Hub screenshots in the official [Stumble Guys Events guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/102-what-are-events-let-s-play-hub/). Use a central large character on a quiet backdrop; profile and currencies across the top; compact Shop, Customize, Friends/Clubs buttons on the left; Missions and Party on the right; event cards lower right; pass progression lower left; Events/Ranked/Tournaments along the bottom; and a prominent yellow Play button at bottom right. Replace the large cream marketing panel. Wire controls to actual game behavior.

All meshes, textures, branding, and UI artwork remain created for this game. This document records the visual target; it does not claim the redesign, mode parity, or production release is complete.

### Second playable silhouette — Mallow

`docs/design/mallow-character-2026-09-08.md` records the new GUI-authored orb creature with short soft ears and a tucked tail. The new `CourierMallowRound` prefab is distinct from the rejected pear draft, which remains unused. A separate persistent character slot selects Cloud or Mallow without changing paint or gameplay collision.

### Supporting-cast anatomy recheck — 8 September

Examined the artwork on Nintendo's [character page](https://kirby.nintendo.com/about/) and the Forgotten Land renders of [Elfilin](https://wikirby.com/wiki/Elfilin) and [Awoofy](https://wikirby.com/wiki/Awoofy) through browser screenshots. Waddle Dee is a continuous round mass with direct hand/foot attachments. Meta Knight keeps that same compact construction even under armor: his mask covers the main mass, rather than sitting above a chest. Elfilin has a tiny lower body, but ears and face dominate; Awoofy's paws tuck beneath its broad animal mass. These are visual observations, not measurements of Nintendo meshes.

For every new playable creature, preserve one dominant rounded silhouette with the face on it. Identity should come from ears, tails, markings, expressions and compact accessories. No visible neck, waist, elongated torso or exposed long limbs. Check the unclothed front and side silhouette before surface polish. The current signed-player Mallow was inspected beside these references: it has the required single round mass, direct facial features, small side hands and tucked feet. This inspection does not establish final graphics quality or accept the unused pear drafts.

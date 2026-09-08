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

## World and rendering observations

Also visually inspected Nintendo gallery screenshots 7, 8, 10 and 11: Wondaria plaza, beach, boss plaza, and co-op combat. Characters have clean smooth surfaces and broad soft light gradients. Environments supply material detail: grass blades and clover, varied stone paving, water ripples and foam, dense plants, trim and railings, distant landmarks, and atmospheric fading. Playable paths remain clearly readable. A few repeated primitive islands plus bloom cannot produce this result.

Our implementation should combine soft character shading and contact shadows with varied grass/stone/water materials, deliberately composed foliage, clear paths, and distinct distant landmarks. Specific shader techniques are our implementation choices, not claims about Nintendo's renderer.

## Lobby reference

Visually inspected the home and Let's Play Hub screenshots in the official [Stumble Guys Events guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/102-what-are-events-let-s-play-hub/). Use a central large character on a quiet backdrop; profile and currencies across the top; compact Shop, Customize, Friends/Clubs buttons on the left; Missions and Party on the right; event cards lower right; pass progression lower left; Events/Ranked/Tournaments along the bottom; and a prominent yellow Play button at bottom right. Replace the large cream marketing panel. Wire controls to actual game behavior.

All meshes, textures, branding, and UI artwork remain created for this game. This document records the visual target; it does not claim the redesign, mode parity, or production release is complete.

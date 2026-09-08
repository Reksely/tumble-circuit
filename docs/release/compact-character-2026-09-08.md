# Compact character revision — 8 September 2026

The supporting-cast reference review exposed a remaining tall silhouette and detached-feet appearance in the earlier round-character capture. The main mass is now 8% wider, the face/body group is 0.1 m lower, and both side hands are 10% smaller. The original foot ground contact and animation pivots are retained. All model editing, source saving and FBX export were performed in Blender's GUI through computer use.

Changed assets: `ArtSource/courier_buddy.blend`, `Assets/Game/Art/Models/CourierBuddy.fbx`, and the regenerated `Assets/Game/Resources/CourierBuddy.prefab`. Front and side silhouettes were inspected in Blender. The imported prefab diff confirms the intended group offset and mesh scales.

- Mac development build succeeded at 07:57:14 UTC, 0 errors, 1 existing Unity Services association warning, 305,411,067 bytes. Evidence: `Verification/build-compact-character.log`.
- Apple Development signing and strict/deep signature verification passed.
- The existing wearable fit test passed against the newly imported model: `Verification/compact-character-fit.xml` (1 passed, 0 failed). It exercises all three headwear attachments and the jet backpack, plus absence of gameplay colliders on the visual model.
- The signed player generated `Verification/compact-character-built.png`; this close-up was visually inspected. The rebuilt native lobby also shows the revised compact body and connected feet.
- Native Team Block Dash match `6066422f-4736-4d10-815c-bacdbc769617` exercised the revised character among moving bots, elimination, two server-confirmed revivals and a completed team podium. The visible characters retain their compact round silhouette in gameplay. This is a visual smoke check, not a complete animation-quality evaluation.

This is a character proportion correction. It does not establish final animation, environment quality, all cosmetic variants, physical-device performance, or App Store readiness. Old pear-bodied Mallow and Sprout work-in-progress assets remain outside the accepted art set.

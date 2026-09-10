# Local UI and material polish — 2026-09-09

No build upload, live backend change or server deployment.

Events: two larger 720-unit cards per page, larger objectives/progress/rewards/actions, one featured courier per card, aspect-cropped map art, upcoming palette. Shared menu backdrop fills the physical canvas while interactive content remains safe-area fitted. Clear disables backdrop when returning to gameplay/home.

World: warmer ambient shadows, gentler blue fill/sky/bloom/saturation, modest Lit material smoothness, pixel-footprint filtering of fine grass/wood detail. No extra passes/lights, no collision/map changes. Mobile performance has not been measured in this pass.

Verification: RewardsUiTests passed 1/1 after capture/pagination update. Captures in Verification/polish-ui, including events.png. Course detail captured at Verification/polish-course.png; no shader/compiler errors in successful capture log. Screens inspected locally; not a fresh physical-iPhone test. The temporary test-induced Signal_Mint emission-keyword removal was reverted explicitly.

Assessment: events are larger and less crowded, while graphics changes are restrained. Existing broad plain course surfaces, repeated scenery and older art composition remain; this is not a full art replacement or claim of public production readiness. The captured event data is test fixture data, not live account rewards.

Reference: https://docs.unity3d.com/6000.0/Documentation/Manual/urp/configure-for-better-performance.html

## Normal Mac inspection and character asset pass

Ran the signed existing build 7 Mac app through lobby, Skyport practice and Parcel Panic. Compared Nintendo Forgotten Land town reference and Stumble imagery. Main observed art gaps: narrower egg silhouette, obscured hands, protruding facial pieces; weak lobby grounding; broad plain decks, thin signage and repetitive isolated scenery. Shader tweaks alone cannot resolve this.

Edited ArtSource/courier_buddy.blend through Blender GUI, exported only CourierBuddy hierarchy to Assets/Game/Art/Models/CourierBuddy.fbx. Cloud_Head vertical scale reduced9%; mitten meshes enlarged28% and shifted forward/outward while leaving arm animation pivots intact; eye and blush depth reduced and seated nearer body. Removed runtime Cloud-only 8% width compression; Mallow unchanged. Imported/rebuilt prefab via GameBuild. Added lobby visible-bounds grounding on create/refresh/preview and a soft backdrop contact patch.

Built and signed Builds/candidate/Tumble Circuit.app. Ran that normal Mac application; inspected lobby, Skyport, Wave and Jump. No iOS simulator, server update or TestFlight upload. Mac build log Verification/mac-candidate-export.log completes successfully with no compiler/shader errors. Restored iPhone build number7 after generic Prepare set it1. Prior UI/shader changes are also included in candidate.

Assessment: improved Cloud silhouette and hand readability, but NOT full model/environment production polish. Mallow and richer course set dressing remain. The broader old PlayMode failures were not re-audited in this visual pass.

## Substantial artwork pass — normal Mac candidate

- Refined both Cloud and Mallow in Blender via its GUI: more visible mitten silhouettes and shallower eyes/blush, retaining animation pivots and named parts. Source `.blend` files and FBX exports are updated.
- Added a cream/rose rounded lobby display platform and fitted character feet to its surface.
- Added seven race palettes, layered landing fascias and inlaid borders, planted checkpoint landmarks, correctly scaled trophy finishes, and grouped low bushes/flowers along entire routes.
- Replaced sparse pond plants with grouped shrubs, pink flower beds, larger shoreline stones, and three garden focal points; added cream/rose arena foundation dressing.
- Decorative geometry has no collision. Race groups combine by material in local space so moving platforms retain their motion; generated meshes have lifetime cleanup. Pond vegetation and arena facades are batched.
- Normal Mac gameplay inspection caught overly tall/separate race bushes; corrected to overlapping low crowns and restored warm flower centers. Final screenshots use the candidate's own development render fixture, with clean cameras for artwork detail.
- Local candidate only. No TestFlight, App Store, or live multiplayer deployment in this pass. This artwork check is not a claim that every historical gameplay or production requirement has been retested.

Final verification: Mac candidate build and strict code-sign verification passed; six development art renders completed without exceptions or shader errors. Direct normal-game screenshots are `Verification/artwork-final/mac-lobby.jpg`, `mac-skyport.jpg`, and `mac-pond.jpg`. Clean-camera renders are supplementary artwork previews, not gameplay screenshots. Build-number side effect restored to iPhone 7.

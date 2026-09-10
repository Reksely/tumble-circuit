# Visual choices, pending owner selection

Completed corrections: compact .88 X scale for both character bases; Lilita board type with uniform bounds fitting; narrower gameplay score/timer panels. No touch-target reduction.

Three development-only looks are available through TC_LOOK_PREVIEW=clay|toon|dusk. Existing release/default appearance does not select a look. Clay uses reduced light wrap and fill; toon uses three lighting bands in character/environment shaders; dusk uses warmer key light/cooler shadows and a warmer horizon. These are custom URP shader/lighting combinations, not purchased shader packages.

Six matching-camera screenshots were captured through the normal Mac camera loop using TC_ART_SCREEN=1, including actual post-processing. The comparison page is Verification/look-options/comparison.html. Build, strict signature verification, captures, and diff checks passed. No shader/exception errors in the capture logs. No iOS simulator or publishing.

Research:
- https://docs.unity3d.com/6000.0/Documentation/Manual/urp/shaders-in-universalrp-choose.html — Lit for material realism, Simple Lit when performance matters more than photorealism.
- https://docs.unity3d.com/6000.0/Documentation/Manual/urp/configure-for-better-performance.html — keep mobile rendering costs bounded; SSAO/post effects have tradeoffs.
- https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing-tonemapping.html — tone mapping controls highlight/color response rather than adding geometric detail.

Selection is the completion boundary: the owner chooses the visual direction before broader adoption. Shader previews are not a production-readiness certification.

## Owner selected C; model refinement

C is now the normal client appearance. Imported opaque single-color props and character parts use the shared dusk material path; A/B remain explicit development previews.

Blender GUI work: new meadow_shrub_sculpt.blend and garden_islet.blend, exported as MeadowShrubSculpt.fbx and GardenIslet.fbx (2,088 imported vertices each). Bush proportions stay broad through uniform normalization; decorative islets replace cylinder bases only. Both character sources/FBXs have unclipped oval cheek patches and feet moved 0.045 source units into the body silhouette. Named animation pivots were preserved. Character width stays at the narrower .88 factor.

RoundedBlockVisual fits the original bevel strips separately from flat spans, maintaining corner radius without adding geometry. Per-scene mesh caching and existing mesh ownership dispose fitted geometry. Fully opaque character shading bypasses the dither clip to remove pinholes.

One focused independent source review found no blockers in fit bounds/normals/cache ownership or import transforms. No publishing or backend changes.

Final verification: rebuilt and signed the normal macOS candidate after the thin-platform radius correction; strict codesign verification and git diff --check passed. Captured and inspected cloud.png, mallow.png, course.png, and pond.png under Verification/dusk-models using normal on-screen rendering with no look-preview override. All four captures exited successfully. This verifies the model/lighting pass visually, not full multiplayer or release readiness. iPhone build number remains 7; no publishing performed.

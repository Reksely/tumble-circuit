# Course preview verification — 8 September 2026

## Capture and checks

`Verification/course-card-capture.log` records all seven course captures and process exit 0. All seven PNGs were visually inspected at 768×432: Skyport's sweepers, Punchline's sliding gates, Turbo's charge route, Orbital's circular arena, Parcel Panic's pond and block wall, Cloud Hop's gaps, and Petal Rush's bridge/walls are visible. No HUD or player overlays appear in the images.

`Verification/playmode-course-cards.xml`: three focused PlayMode checks passed, no failures or skips, 0.964 seconds. These cover lobby → mode hub → practice, private named-map selection and team restrictions, Endless and round-count limits, and 32-member roster pagination. Underlying simulation and backend behavior were not changed.

The final native build and visual check are recorded below. This remains progress toward the active release goal, not App Store readiness.

## Signed native result

`Verification/build-course-cards.log` / `Verification/build-StandaloneOSX.txt`: Succeeded at 2026-09-08T10:54:56.8564760Z, 0 errors, 1 warning, 310395075 bytes. Strict Mac signing verification completed successfully.

Through computer use in the signed app, inspected all seven local cards, selected Orbital Sweep and confirmed Team Practice disabled, then selected Parcel Panic and launched that actual arena with 15 bots. Left practice, created temporary private party DBM8ND, inspected the small round previews and full private picker, selected Cloud Hop for round one, and observed the saved route. Left the temporary party successfully. The app is left open on the local course gallery with Parcel Panic selected. `Verification/course-cards-native.log` has no errors or exceptions at this check.

Bundled source PNGs total 1625303 bytes. `Verification/course-card-assets.json` records their paths, sizes and SHA-256 hashes. Runtime compressed memory and physical-device presentation have not been profiled in this pass.

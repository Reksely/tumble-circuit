# Creature animation verification — 8 September 2026

Cloud and Mallow now blink, breathe, wave, run, jump, dive, react to impacts and celebrate using their existing Blender meshes. `../design/creature-animation-2026-09-08.md` defines the presentation and networking scope.

- Final Unity PlayMode run: 52/52 passed, zero failures/skips, 09:49:24–09:49:38 UTC, 13.537 seconds. Evidence: `Verification/playmode-animation-final.xml` and `.log`. Checks include eye/highlight closure and restoration on both bodies, visible raised hands, every pose preserving motor collision, reduced-motion body restoration, remote dive state and a 32-runner packet round-trip, alongside existing course and service tests.
- The initial rendered preview revealed inward hand rotation during celebration and an excessive dive angle. Hand spread was reversed and the dive reduced to 30 degrees; the added hand-silhouette test and final renders verify those corrections.
- Final Mac development build succeeded at 09:50:33 UTC: zero errors, one Unity Services association warning, 308,042,267 bytes. Apple Development signing and strict signature verification passed. Evidence: `Verification/build-animation-final.log` and `Verification/build-StandaloneOSX.txt`.
- The signed app rendered 180 frames showing idle, running, jumping, diving, falling and celebration. Selected final frames were inspected, including dive and celebration; the earlier blink frame was also inspected. `Verification/mallow-motion-final.mp4` is a six-second 1600×900 H.264 preview at 30 fps, verified with ffprobe. It is a controlled pose demonstration, not a recording of a completed race.
- Native GUI: inspected the animated Mallow lobby wave, launched Skyport practice with 15 bots, exercised jump through the touch button, and observed all 15 bots qualify. Left the practice match through its menu and returned to the lobby. `Verification/animation-native.log` records the app run.

No backend code changed in this pass; the previous 20-test backend result is not a new run. The optional dive flag uses an existing snapshot byte; the packet layout remains protocol v5. No fresh dedicated multiplayer match or physical iOS test was run for this presentation change.

The broader goal remains active. More modes, emotes, victory staging, environment/interface art, audio, production hosting, physical-device performance and App Store packaging remain unfinished.

# Mallow character verification — 8 September 2026

Mallow is a second selectable round creature authored, saved and exported through Blender's GUI. Its face sits directly on one round body, with short attached hands, feet, ears and a tucked tail. Source and design: `../design/mallow-character-2026-09-08.md`.

## Evidence

- Unity PlayMode: 43/43 passed, zero failures or skips, 09:13:57–09:14:10 UTC. `Verification/playmode-mallow.xml` and `.log` include body proportions, selected-only export contents, equal collision controllers, allocation serialization, both characters' wearable fit and existing course traversal.
- Backend: TypeScript compilation passed; 19/19 tests passed in `Verification/backend-mallow-tests.log`. Both starter bodies are owned, selection is independent of paint, unknown ownership is rejected, and party/allocation equipment carries the choice.
- Migration 006 was applied locally. A read-only check found zero existing players missing either starter body or their body equipment slot.
- A real two-client dedicated Petal Rush match (`ee242a8e-d0a6-4136-9898-6e8af76ec793`) settled in 27.52 seconds. Mallow reconnected and continued through checkpoints with `CourierMallowRound(Clone)` while the other client used `CourierBuddy(Clone)`. Private-match wallets stayed at zero. Evidence: `Verification/network-mallow.log` and the client logs under `Verification/network-mallow/`.
- The final macOS development build succeeded at 09:21:01 UTC, zero errors and one Unity Services association warning, 308,029,478 bytes. Signing and strict signature verification succeeded. Build log: `Verification/build-mallow-framing.log`.
- Native GUI: Mallow remained equipped after restarting. Character selection and separate headwear previews worked. The garage camera places the preview beside the item panel. Picnic Captain, Dewdrop Crown and Bubble Beats were visually inspected without purchasing them; returning home restored the saved outfit. The game was left open in the Mallow lobby.
- `Verification/mallow-built.png` is an inspected capture from the preceding signed build. The final build changes only garage camera framing; the online test also used the preceding build. Final camera placement was checked directly in the native app.

## Limits

This verifies the second character and persistent selection locally. It does not establish finished cast variety, animation, production hosting, physical iOS performance or App Store readiness. The broader game goal remains active. Older rejected pear-shaped drafts and unrelated Blender work were preserved and excluded from this change.

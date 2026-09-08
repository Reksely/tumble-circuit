# Character expression verification — 8 September 2026

Implemented the expression and secondary-motion scope in `docs/design/character-expression-2026-09-08.md`. The new editable mouth asset and FBX export were produced entirely through Blender GUI computer use. The original Cloud/Mallow body sources and exports were not replaced. Runtime pivots keep the expressions attached to the authored smile and keep Mallow's ear insets with their shells.

## Focused checks

- `Verification/expression-tests.xml`: **9 passed, 0 failed, 0 skipped**. Includes both body prefabs, existing blinking/glint restoration, celebration hand visibility, unchanged motor collision, replicated dive state, facial fit on a turned model with a crown, state restoration, ear/inset alignment, reduced motion and no per-frame hierarchy creation.
- The first run passed 8/9; the new hierarchy-count test incorrectly excluded inactive mouth objects from its initial count. It now counts inactive objects at both checkpoints. The rerun passed all nine checks.
- No backend or protocol changes were made. This pass did not repeat backend/network settlement testing or the complete Unity suite.

## Built-player evidence

- `Verification/expression-mac-build.log`: macOS development build succeeded at **2026-09-08T13:59:32.7231510Z**, 0 errors, 1 Unity Services association warning, 314,818,911 bytes.
- Signed with the existing Apple Development identity; `codesign --verify --deep --strict` passed.
- The signed player rendered `Verification/expression-cloud.png` and all 240 frames in `Verification/expression-mallow-frames/`, each capture process exiting successfully with `TC_ART_CAPTURE_COMPLETE`. The fixtures render the actual game meshes, materials and lighting; these files are not native desktop screenshots.
- Inspected Cloud's celebration and Mallow's running, jump/blink, dive, fall, celebration, stunned and eliminated states. The original compact silhouette remains, the mouth does not detach, the tongue is present in happy expressions and absent in surprised expressions, and the downturned smile returns for elimination.
- `Verification/expression-mallow.mp4`: an 8-second, 30 fps preview assembled from those actual built-player frames. The sequence is idle, run, jump, dive, fall, celebrate, stunned, eliminated, one second each. This is a controlled animation preview, not recorded interactive gameplay.
- Native app inspected with computer use: connected lobby, Practice selection, Petal Rush launch, 15 bots qualifying and a visible touch-button jump with the player above its ground shadow. Returned to the lobby through Leave Match. The gameplay camera showed the character from behind; the face-specific visual evidence comes from the separate built-player captures. `Verification/expression-native.log` contains no matched exception/error messages.

The native app remains open. This finishes the expression pass only. Full character/cosmetic polish, distinct worlds, secondary UI, remaining game modes, production multiplayer hosting, physical-device QA and App Store submission requirements remain active.

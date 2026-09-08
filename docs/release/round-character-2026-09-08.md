# Round character revision — 8 September 2026

The owner rejected the separate head/torso and asked for the compact character proportions seen in Kirby and the Forgotten Land, including its other characters. Nintendo's official browser gallery was visually inspected for Kirby, Bandana Waddle Dee, regular Waddle Dees, Elfilin, and the Beast Pack. Detailed observations and the superseding visual direction are in `docs/design/cute-world-direction.md`.

## Implemented

Blender GUI / computer use was used to reshape and export `ArtSource/courier_buddy.blend` and `Assets/Game/Art/Models/CourierBuddy.fbx`. The visible character now has a single rounded body, facial features directly on its surface, short side hands, and separated oval feet. The former pear torso, cream face/belly plates, nose, flower badge, ears, and integrated backpack were removed. Eyes and highlights were enlarged. The main body uses subdivision level 2; hands and feet level 1. Internal attachment transforms remain for compatibility, without separate visible human anatomy.

`CloudCharacter.shader` adds wrapped diffuse light, a subtle warm edge, real shadows, and both Forward and Forward+ additional-light support. Runtime paint uses this shader for body/hands. Tiny face parts no longer cast distracting shadows on the face. Headphones and back accessories were repositioned for the wider body. Other wearable art is still the existing set.

The development-only capture fixture accepts `TC_ART_CHARACTER=1` to frame the home character closely without UI. `Verification/round-character-closeup.png` is an actual Unity scene render, not a native screenshot or evidence of physical-device testing. The initial capture revealed body faceting and missing Forward+ fill; those were corrected before the successful close-up capture.

## Still outstanding

The environment, lobby, additional modes, animation polish, broader cosmetics, and full production/App Store work remain active. The prior marketing-card lobby is explicitly rejected and has not yet been replaced in this checkpoint. Garden arena work is paused in the source file as “Arena meadow WIP”; it is not integrated or claimed complete. The old `create_buddy.py` generates the retired character and must not be run over the manually edited source/export.

Validation results are appended after the focused test/build checks finish.

## Verified checkpoint

- PlayMode: 20/20 passed, 0 skipped, 06:16:21–06:16:27 UTC. Evidence: `Verification/playmode-round-character.xml` and `.log`. The first run caught an accessory offset unit error; offsets now account for the imported FBX root scale, and the passing run includes a bounded backpack distance check.
- macOS development build: Succeeded at 06:18:07 UTC, 0 errors, 1 existing Unity Services association warning, 298,952,577 bytes. Evidence: `Verification/build-round-character.log` and `build-StandaloneOSX.txt`.
- Signed with the existing Apple Development identity; `codesign --verify --deep --strict` passed.
- Actual signed built-player close-up: `Verification/round-character-built.png` and `.log`, exit 0 and `TC_ART_CAPTURE_COMPLETE`. Visually inspected the smooth body, eyes, short hands and feet. This includes the final subdivision exports; it does not validate production lighting across all courses or physical iOS rendering.

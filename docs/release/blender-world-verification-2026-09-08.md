# Blender garden integration — September 8, 2026

This is a verified local art integration checkpoint. The overall game is not App Store ready.

## What is now in the game

The home meadow and all four race courses load Blender-authored scene sets. GardenRaceSet serves courses 0, 1 and 2; CloudHopSet serves course 5. The sets include beveled decks, scalloped cream edging, curved flower stems, petals, branching fruit trees, floating islands and cloud foundations. Moving obstacles and course text remain separate gameplay objects. The survival arenas still use the previous scenery.

MeadowLobby includes the three arch bands thickened in Blender Edit Mode through computer use, saved in `ArtSource/garden_sets.blend` and exported through Blender's FBX dialog. The old unsaved robot scene was preserved as a separate source file. Further Blender modeling should use computer use, per the owner's instruction.

The Unity importer batches static source geometry by material and restores the authored X coordinates after FBX import. Initial inspection found the lobby arch at X -2.3 while the character was at X 2.3. The correction includes winding, normals and tangent handedness. The final fresh-editor render shows the meadow and arch centered beneath/behind the character.

## Evidence

- `Verification/playmode-blender-world.xml`: 20/20 PlayMode tests passed, zero skipped, September 8 05:35:18–05:35:23 UTC. This covers the existing physical traversal of four races, survival terminal outcomes, actual motor movement/respawn, authority/protocol behavior, wardrobe attachment and service integration, plus two new garden checks.
- The new checks verify the imported arch center relative to the character, visible deck Y 0.03, positive-Z course length, actual prefab use in races, collision-free decoration, hidden legacy slabs, preserved open jump gaps and visible hazards.
- `Verification/blender-lobby-verified.png`: final corrected lobby rendered by Unity and visually inspected.
- `Verification/blender-cloud-hop.png`: final Cloud Hop scene rendered by Unity and visually inspected; visible gaps, gates, islands and race entrants are correctly placed.
- `Verification/blender-race.png`: earlier race overview inspected before the X correction; this verifies the main deck/gate layout, not the final asymmetric scenery placement.
- Capture logs contain `TC_ART_CAPTURE_COMPLETE` with no C# compilation errors or exceptions.
- `Verification/garden-import-report.json`: imported mesh and triangle counts. Static sets use 9, 9 and 10 renderers respectively; the editable Blender source retains individual model parts.

The capture fixture renders the game's own camera in batch mode and temporarily routes Overlay Canvas UI through the camera. Text in these captures is softened by postprocessing. These are visual composition checks, not native screen captures or evidence of physical-device performance.

## Remaining work

The fresh macOS development build succeeded at 05:38:12 UTC with zero errors, one existing Unity Services association warning, and size 298,584,645 bytes (`Verification/build-StandaloneOSX.txt`, `Verification/build-blender-world.log`). The build was signed using the existing Apple Development identity and passed strict deep signature verification. The signed executable also launched in batch mode, produced `Verification/blender-built-player.png`, and exited with code 0; the resulting lobby render was visually inspected. This confirms the integrated assets ship in the local executable. It does not establish distribution signing or physical iOS performance. Backend behavior was not changed in this checkpoint. Production hosting/security/operations, broader mechanic/feature parity, arena/hazard art, richer animations/audio, additional characters and cosmetics, account lifecycle, current iOS signing/archive and real-device QA remain outstanding.

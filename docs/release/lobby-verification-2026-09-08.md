# Lobby verification — 8 September 2026

The marketing-card home screen was replaced with the reference-style central character / edge navigation layout. Design, functional scope, original icon-atlas prompt and typography provenance are in `docs/design/lobby-2026-09-08.md`.

## Evidence

- Unity PlayMode: 21/21 passed, 0 skipped, 06:43:17–06:43:23 UTC. `Verification/playmode-lobby.xml` and `.log`. The added flow test checks central character framing, required lobby entry points, mode hub → practice → countdown, and Settings → How to Play. Existing course, wardrobe, protocol, authority and service-client tests also passed.
- macOS development build: Succeeded at 06:44:34 UTC, 0 errors, 1 existing Unity Services association warning, 305,307,422 bytes. `Verification/build-lobby.log` and `build-StandaloneOSX.txt`.
- Signed using the existing Apple Development identity. Actual signed built-player capture with `TC_CLIENT_PROFILE=signed-smoke-20260908`, `TC_LOBBY_CONNECT=1` completed with exit 0 and `TC_ART_CAPTURE_COMPLETE`. `Verification/lobby-built.png` and `.log` show real service profile/event data. The single-camera offscreen capture includes scene post-processing on its UI; native GUI inspection is the evidence for actual text clarity.
- Native app inspected and operated with computer use. Confirmed the saved account loads, Shop lists the catalog and previews the captain cap correctly, Customize lists owned items only, the featured card opens the active/upcoming event goals with unavailable claims disabled, and Play opens the public queue at 1/32 participants. Left that test queue cleanly, inspected the mode hub, and returned to the lobby. No claim of a newly completed live multiplayer race is made for this UI pass.
- Native inspection exposed stale default cosmetic names. Migration `004_round_character_names.sql` changes the two display labels to “No headwear” and “No backpack”, preserving IDs/ownership/equipment. All 15 backend tests passed, including catalog-name assertions (`Verification/backend-lobby.log`), and the migration applied to the local development backend. Native Customize was re-opened and showed “NO HEADWEAR”.

## Limits and current app

The updated native app is open at `Builds/macOS/Tumble Circuit.app` on the lobby, using the existing verification guest profile. Runtime log: `Verification/lobby-native.log`. The old separately installed Wardrobe build was not terminated.

Ranked, tournaments, teams, persistent friends/clubs, a seasonal reward pass, full daily/weekly mission breadth, Block Dash mechanics, environment/secondary-screen polish, production hosting and physical iOS/release work remain open. Friends currently enters the party-code social flow; Courier Road currently shows actual level/XP statistics. These are not substitutes for the missing full systems.

# Continue Tumble Circuit — handoff to Claude, 2026-09-09

You are taking over an existing Unity game, not starting over. First read this handoff and the project instructions, inspect the working tree, then implement directly. Preserve all existing work. Do not spend tokens reconstructing the entire history or repeatedly rebuilding and publishing.

## Latest owner direction — overrides older plans

The owner stopped Codex to conserve usage and asked for this handoff. Stop map work for now. Prioritize the most important gameplay reliability and animation work, keep scope bounded, and finish efficiently. The earlier broader map/art wishlist is deferred, not permission to launch another large expansion immediately.

TestFlight build 6 was uploaded successfully. NO further TestFlight uploads or App Store submissions until the owner explicitly requests them. Do not make build 7 just to ship small changes. Finish a coherent local batch, run one focused integrated verification, then let the owner decide when to publish. No monetization in version one: rewards, skins and pass progression are earned through playing/missions. Do not claim that untested source changes are already in the beta.

## Project and tools

- Project: `/Volumes/HermesData/Unity/Projects/stumble_game` on the 1TB external drive.
- Branch: `game/tumble-circuit`; last recorded HEAD `b717499`; no Git remote. Large existing tracked and untracked WIP. Never reset, stash, overwrite, or blindly stage it.
- Unity: `/Volumes/HermesData/Unity/Editors/6000.0.83f1/Unity.app/Contents/MacOS/Unity`.
- Blender: `/Volumes/HermesData/Applications/Blender.app` (4.5.13). Owner specifically requires **Computer Use in Blender** for model/animation authoring, not bpy scripts.
- Xcode: `/Volumes/HermesData/Applications/Xcode-26.6.0.app`; set DEVELOPER_DIR to its `Contents/Developer`.
- Node 22: `/opt/homebrew/opt/node@22/bin/node`.
- Simulator: `71930AF1-0D71-46FE-B055-4293ABC02C88`, bundle `com.courierclub.tumblecircuit`.
- Owner's physical phone: iPhone 17 Pro Max, iOS 27. Simulator is iPhone 17 Pro/iOS 26.5. Never call simulator testing a physical-device test. Owner declined USB debugging.
- Use project `Builds/Temporary/` for TMPDIR. Internal disk recently filled; approximately 4.7GB was recovered by moving only verified completed Tumble upload staging to `/Volumes/HermesData/Unity/Backups/completed-upload-staging-20260909/`. Do not delete unrelated caches/projects.
- No external browser-use CLI. Use built-in Chrome/Computer Use. Do not enter account passwords yourself.

## Immediate priority and completion boundary

1. Inspect current source, especially interrupted agent files, for any incomplete edit. Agents were stopped as soon as owner asked to conserve usage.
2. Finish/verify the existing jump/dive and bot fixes, and integrate the already-authored cute emotes. Do not add maps now.
3. Finish smooth jump/landing/emote expression transitions only where missing; preserve collision/motor physics.
4. Validate existing clans and earned pass/reward work without redesigning everything.
5. Run a focused combined Unity pass and one local interactive flow. Fix direct failures. Leave publishing paused. Explain actual finished versus deferred work clearly.

## Already uploaded beta 6 — evidence and limits

- Archive: `Builds/TestFlight/TumbleCircuit-6.xcarchive`.
- `Verification/finish-testflight-6-upload.log` ends with `Upload succeeded` and `EXPORT SUCCEEDED` at Sep 9 01:41:26 local. Do NOT upload again.
- Last observed Apple state was Processing. Processing completion and Private Beta group assignment still need a read-only check if relevant; don't imply confirmed tester availability yet.
- App Store Connect app ID `6809970185`, team UUID `bfc7faf1-011a-4a47-8f0f-a0211140c3d7`, signing team `T5AFCHT6YV`.
- Private Beta group `3fb08ce2-fc1d-4beb-bd73-c2137f6da002` has three testers. `ngochanbao19@gmail.com` invitation was sent and Invited status confirmed. Other testers include `notreksely@gmail.com` and `mr.sandrikf@icloud.com`.
- No external beta submission requested. Existing old external review entries were left untouched.
- Beta6 fixed missing SphereCollider native registration/stripping causing iPhone course-load failures, plus failed-course cleanup/lobby restoration. See `Assets/Game/link.xml` and archive gating in `Deployment/prepare-testflight.py` (verify exact location).
- Enlarged mobile controls, foreground NeverSleep, quieter throttled SFX/click sounds removed, original synthesized garden background music, Apple sign-in bridge/backend, queue reserved-slot progress, Petal collapse/dither fixes, longer existing race layouts were already part of that batch.
- Verified earlier: backend 56/56; Unity combined 23/24 then the corrected camera fixture 1/1; simulator starts correctly, online match loads, leave spectating restores lobby, another fresh match loads, larger controls and Petal aperture visible. Runtime log `Verification/beta6-simulator-runtime.log`; no race-load exception observed in those flows.
- Apple native sheet opens, but a real signed-in Apple authentication round trip is NOT verified. Simulator has no Apple account. Cancellation can leave CONNECTION UNAVAILABLE label until reconnect; minor known UI issue.
- Linux beta6 export succeeded at `Builds/LinuxServer/TumbleCircuitServer` (x86_64 ELF); not actually run on Linux.

## Keep live beta6 infrastructure compatible

API `https://tumble-api.korpi.ai`, local API port 59435, Postgres 58572. Mac LAN `192.168.2.21`, last public IP `70.49.32.47`, UDP 57770–57771. Launch agents manage API/allocator/tunnel/port renewal.

Live worker: `Builds/servers/20260909-beta6/Tumble Circuit.app`, protocol 4, maps 0–10. Live API has migration 014/Apple auth and reserved queue slots, but NOT new clans migration 015/new 14-map registry.

Config files in `~/Library/Application Support/Tumble Circuit/` contain secrets: never print them. Logs in `~/Library/Logs/Tumble Circuit/`.

**Do not deploy current source backend/worker over live beta6.** Source now includes unfinished integration for maps 11–13 and clans. Use an isolated test DB/API port and matching worker for local integration, or explicitly gate the deferred map pool. Do not silently expose new map IDs to old beta clients. A future coordinated 14-map build needs protocol bump 4→5; this was NOT yet completed. Do not bump/deploy just to finish this handoff.

## New local source work — implemented, not yet Unity-verified or published

### Jump/motor/bots

`Assets/Game/Scripts/RunnerMotor.cs`, `BotBrain.cs`, `BotBrain.Routes.cs`:
- 0.12-second takeoff grace prevents a rapid second tap accidentally diving immediately.
- Landing clears dive/burst state; descending post-dive jump buffer 0.14 seconds.
- Bots retain crowd-aware landing choices instead of overwriting them with a shared preferred lane.
- Individual pace variation, brief floor-checked recovery after real no-progress, clear blocked-gate commitment.
- Focused jump regression added. Run `RunnerJumpTests` and `RaceOpponentTests`.
- Agent had just been asked to integrate new ice GroundGrip/Barrage reactions, then was interrupted before confirmed completion. These are deferred map concerns; don't expand scope now. Inspect files, do not assume implemented.

### Clans / free pass / missions

- `Backend/src/clans.ts`, migration `015_clans.sql`: persistent create/discover/join-code, 30-member cap, leadership transfer/removal/leaving, roster and privacy-checked shared private party.
- Client partials `ServiceContracts.Clans`, `GameServiceClient.Clans`, `GameHud.Clans`; Friends bottom CLANS entry, emblem/roster paging/management/shared play.
- `Backend/src/reward-actions.ts`, registered in `app.ts`: idempotent earned batch claims at `/v1/pass/claim-ready` and `/v1/missions/claim-ready`.
- Pass next reward/XP/progress/collect ready, mission daily/weekly summary and collect ready, clearer event claimed states.
- Backend focused 5/5 and TypeScript passed. Log `Verification/local-clans-rewards-tests.log`.
- Migration 015 applied ONLY to isolated `circuit_backend_test`, not live.
- `ClansUiTests` added, Unity test not run yet.

### Emotes / Blender

- `ArtSource/courier_emotes.blend` and `Assets/Game/Art/Models/CourierEmotes.fbx` updated via Blender GUI. Original frames 1–181 preserved.
- Enum IDs preserved: None0 Hop1 Wave2 Cheer3 Run4. New Twirl5 Hug6 Shy7.
- Frame ranges: Hop1–48, Wave49–108, Cheer109–168, Run169–181, Twirl182–241, Hug242–301, Shy302–361.
- Twirl is a full root spin with bounce. Hug brings hands forward to cheeks; Shy raises hands, slight forward tilt and side-to-side head/body tilt.
- `CourierEmoteLibrary.IsPlayerEmote` explicit whitelist excludes Run/unknown; UI six emotes in 3×2 tray; network validation updated. Importer expects seven clips and checks source length before baking.
- **New FBX needs Unity import and library bake. Existing `Resources/CourierEmotes.asset` may still be old.** Inspect `CourierEmoteImport` and `GameBuild.Prepare` for actual entry points.
- `CourierEmoteTests` updated for seven clips and rejecting Run/unknown/stunned requests; not run yet.
- Agent was asked to improve `CourierAnimation*.cs` visual transitions/expressions just before interruption; inspect diff, do not assume it finished. Existing procedural pose + authored sampling + Expression/Feedback partials should be extended carefully, not replaced wholesale.

## Deferred map work already in tree — preserve, don't continue now

An agent already added three unverified course candidates and import hooks before the owner said stop maps:
- ID11 Tilt Top Garden: 16-player race, ~220 length, tipping bridges/alternate crossings/rolling-log finale.
- ID12 Snowball Summit: 24-player race, ice bends/timed snowballs/dry checkpoints.
- ID13 Blossom Barrage: 12-player survival, telegraphed seed explosions/density ramp.
- New `CourseFactory*` and hazard components are deterministic from elapsed time; authority applies hits/carry; no new snapshot fields.
- `FeatureCourseTests` has five focused tests including two seeds for new races; not run.
- Backend source `playlists.ts` map limits now `[32,24,32,12,16,16,24,12,8,12,16,16,24,12]`, race pool includes11/12, survival13. `app.ts` and `lobbies.ts` validation expanded to14. Must isolate/gate these when checking the smaller local batch; avoid deleting other workers' changes.
- New course cards 11–13 NOT captured. Protocol coordination NOT finished. Ice/bot reactions NOT confirmed.
- `GardenArtImport`/`GameBuild.Prepare` hooks expect SeedCannon, SeedBomb, TippingPlank with runtime fallbacks.
- `ArtSource/seed_cannon.blend` saved: rounded base, barrel, padded rim, recessed mouth, rear cap. Previous UI export seemed to complete but **filesystem check found NO `Assets/Game/Art/Models/SeedCannon.fbx`**. Treat export as unfinished; locate/check before redoing. Names CannonBase/CannonShell/CannonRim/CannonMouth/CannonShellCap drive palette.
- `ArtSource/seed_bomb.blend` saved at handoff (confirmed Blender title): plump sphere SeedBody with rounded SeedLeaf. Not exported. Blender left open on this saved asset.
- TippingPlank model NOT started. No need to do it now.

## Reference and broader deferred requirements

Correct Stumble recording: `/Volumes/HermesData/Downloads/ScreenRecording_09-08-2026 19-12-40_1.mp4` (9m22s). The older 20-minute .mov was WRONG Korpi content.

Read `docs/release/stumble-recording-reference-2026-09-08.md` and `docs/release/full-finish-audit-2026-09-08.md`. Contact sheets `Verification/stumble-gameplay/sheet-{0000,0100,0200,0300,0400,0500}.jpg`; detailed frames under `Verification/stumble-gameplay/deep-review/`.

Owner likes current cute round nonhuman characters. Wants less text, larger usable phone controls, smooth movement and happy celebrations, varied individual bots, readable fair obstacles, proper lobby restoration/repeat matches, longer engaging races, earned distinct skins rather than editing one character, polished clans/pass/events/missions. Match search should show meaningful slot filling instead of static1/16 then instant found; do not fabricate claims of real humans online. Earlier requests to copy style mean study pacing/structure/readability and use original assets, not pretend thumbnails specify entire maps.

Do not promise every map/feature is complete. Distinguish implemented, verified, deployed, and deferred. No public production-readiness claim while real account flow and other release requirements remain unverified.

## Efficient verification and reporting

Use existing build/test helpers and inspect their options before invoking. Prefer one focused test batch covering RunnerJumpTests, RaceOpponentTests, CourierEmoteTests, ClansUiTests and touched reward/backend paths. Only include new-map tests if necessary to ensure source compilation/integration; do not restart the map expansion.

Preserve the successful beta6 build. Build a local candidate only after the smaller batch is coherent. Test repeat join/leave, jump spam/landing, emote interruption and clan/reward UI in a local compatible environment. No new upload. At finish tell the owner what actually works, what remains deferred, and where the local candidate is.

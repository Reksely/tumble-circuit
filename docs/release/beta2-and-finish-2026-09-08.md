# Beta 2 and remaining finish pass

## Owner's current boundary

Fix iOS black-screen startup, background/resume input loss, slow joining, local stalls, bot balance, and easy race routes. Publish the updated **internal** TestFlight beta before the broader animation/polish playtest. No USB phone request: use the existing iOS Simulator. Preserve the cute round character direction.

After this beta: author cute emotes and celebration/movement assets in **Blender through computer use**; replace the solid team foot disc; improve matchmaking presentation; add short map flyovers and clear transitions between rounds; make race maps more engaging through distinctive interactive obstacles and routes, rather than undoing the requested slower obstacle pacing.

Owner update: version 1 has **no monetization**. Rewards and complete character skins should be earned through matches, missions and progression. Replace the premium-pass unlock presentation with rewards open to all players. Present skins as complete characters, not body/paint/head/back editing. Preserve existing earned inventory and account progress while changing the presentation/economy.

The supplied `/Volumes/HermesData/Downloads/Screen Recording 2026-07-12 at 12.59.59 PM.mov` is 20:21 long, with no audio stream. A timeline sampled every 10 seconds throughout shows KorpiAI video generation, not Stumble Guys gameplay. The owner confirmed that was the wrong file. The corrected Google Drive video was downloaded to `/Volumes/HermesData/Downloads/ScreenRecording_09-08-2026 19-12-40_1.mp4` (1,053,582,294 bytes, 9:22). Its timeline and detailed transition frames are in `Verification/stumble-gameplay/`. Local contact sheets: `Verification/stumble-reference/`.

## Focused fixes and evidence

- Touch joystick drops stale pointer ownership and buffered actions on pause/focus changes. Returning with a new finger is covered by a regression test.
- Petal opponent route evaluation reuses precomputed tile neighbors and individual decision intervals. Bots retain per-character timing and walking/hopping choices. Block opponents avoid per-decision sort allocations; reactions are less perfect.
- Spaced alternating padded gates add route decisions to race courses; prior obstacle speed reductions remain.
- Empty online matches end after reconnect grace, freeing the two-worker temporary host instead of playing out all remaining bot rounds. Headless workers skip decorative art/lobby loading. Client allocation polling/recovery and snapshot bookkeeping reduce avoidable waits/allocations.
- Network transport protocol version 2 requires a coordinated client/worker update; the existing RaceProtocol serialization version is separate.

`Verification/beta-fixes-tests.xml`: 7 focused PlayMode checks passed, including resume, unattended match settlement, bot routes, opening survival pacing and replica authority. The race route sample finished all 16 opponents on every finish-line course. This is focused regression evidence, not a completed all-mode/device playtest.

## iOS startup diagnosis

The original simulator reproduces the splash then black screen with a per-frame NullReferenceException in URP PostProcessPass. A temporary generated-C++ probe isolated the missing material to `MaterialLibrary.uber`; all other sampled volume/material references existed. Original simulator and original TestFlight export logs both show all 960 Metal UberPost fragment variants stripped to zero.

`RequiredPostProcessVariants.cs` captures platform-filtered UberPost variants before scriptable stripping and restores them only if all are removed. Fresh simulator and device exports retain 432 fragment variants naturally; the fallback did not fire in these builds. Normal postprocessing remains enabled. Temporary native probe code was removed by the fresh export.

Fixed simulator export and native compilation succeeded. Device build 2 export succeeded (0 errors, 1 warning). The corrected simulator renders the lobby and character with no recurring PostProcessPass exception; evidence is `Verification/ios-simulator-fixed-screen.png` and `ios-simulator-fixed-launch-verified.log`. The real build 2 archive succeeded; upload succeeded at 00:11:47 UTC on September 9 (`Verification/testflight-beta2-upload.log`). App Store Connect confirms build 2 is assigned to the Private Beta internal group. A physical iPhone has not been tested here. Simulator builds require ad-hoc bundle signing before install; a linker-only signature produced OS launch errors before Unity started.

App Store Connect now shows Private Beta as an internal group with 2 testers, including `notreksely@gmail.com`, installed build 1 on iPhone 17 Pro Max / iOS 27.0. Build 2 is assigned to that existing internal group; installation of build 2 by the owner has not been confirmed. Do not submit it to Friends Beta/external review.

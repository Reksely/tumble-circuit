# Match results and reward receipt verification — 8 September 2026

The results flow now uses a live equipped round character, original rounded podium, paged qualifier/finalist rows, mode-specific results, local replay and authenticated saved reward amounts. Scope and reference observations are in `docs/design/match-results-2026-09-08.md`.

## Automated evidence

- `Verification/results-backend-check.log`: TypeScript check, all **33 backend tests**, and build passed. The receipt tests cover participant-only access, pending values, public and private settlement, idempotent settlement, and reward amounts that remain fixed after unrelated wallet changes. No database migration or reward-rule change.
- `Verification/results-all-tests.xml`: **90/90 PlayMode tests passed** before the final UI corrections.
- `Verification/results-focused-tests.xml`: **3/3 results tests passed** after the toast/capture correction.
- `Verification/results-return-tests.xml`: **7/7 results and party tests passed** after correcting the return transition and eliminated icons. Includes one new regression for an account refresh already being busy, so **91 distinct Unity tests** have passed across these runs. The last public-lobby text changes were compiled in the final build and checked in native UI.
- Coverage includes 32-qualifier pagination, portrait cleanup, local replay keeping its first route/roster/rounds, local runs showing no online rewards, shared team victory, confirmed receipt values, clearing stale amounts for private results, and final standings status icons.

## Build and visual evidence

The final macOS development build succeeded at **2026-09-08T14:44:52.9503990Z**: 0 errors, 1 Unity Services association warning, 314,835,819 bytes (`Verification/results-return-build.log`, `Verification/build-StandaloneOSX.txt`). Signing with the existing Apple Development identity and strict deep codesign verification passed.

Inspected `Verification/results-round.png`, `Verification/results-podium.png` and the final build's `Verification/results-podium-final.png`. These are controlled presentation captures from the actual built game. The fixture advances race rules to construct result states; it is not evidence of traversal or online settlement. Its first capture omitted the portrait because batch mode did not run that camera automatically. Rendering live UI cameras before the main capture fixed this. Native camera rendering was verified separately.

The visual pass also corrected a lingering race toast, checkmarks beside eliminated finalists, and a misleading claim that an eliminated spectator reached the last round. A local storage failure still shows its error after the result transition.

## Real online match

Match **`5f49d51a-106a-4497-b7c9-3e878489dfa7`** ran through Skyport Scramble, Punchline Pier and Orbital Sweep with a native interactive client, a second client using ordinary route-assist inputs, and 30 server bots. It settled in **149.07 seconds** after allocation polling began. The dedicated server, not the fixture, controlled movement, qualification, placements and rewards.

The native client displayed **REWARDS SAVED**, place **18**, **+20 bolts**, **+50 XP**. Read-only ledger inspection matched those values. The helper finished at place 17 with the same reward. Evidence: `Verification/network-results-ui/result.json`, `participant-ledger.json`, helper transport logs, and native computer-use screenshots. The native lobby subsequently showed the updated wallet and XP.

The helper script exited with a cleanup-only HTTP 400 because it sent an empty DELETE with a JSON content type. Settlement and displayed rewards had already succeeded. The helper was stopped, the test membership was removed through the existing lobby service, and the helper request headers were corrected. The native player left its membership through the UI. No reward was manually granted or changed.

Native inspection found that Return to Party could be interrupted by Home's automatic account refresh. The final code opens the retained party immediately and lets normal polling refresh it. Finished public lobbies now use completed-state labels and Leave Lobby.

The final signed build completed a second real public match, **`9f4d5fc2-7af3-4a7f-85da-f1c77aec11ed`**, in **152.02 seconds**, with the same three-round playlist and two real clients plus 30 bots. The helper exited successfully and removed its membership. The native screen again showed place 18, +20 bolts and +50 XP, matching `Verification/network-results-return/participant-ledger.json`. Native computer use verified the corrected winner/eliminated icons, Back to Results, direct Return to Party, **MATCH LOBBY / MATCH COMPLETE / PUBLIC LOBBY / LEAVE LOBBY** labels, and successful Leave Lobby. The app remains open at Home. Both native/player logs contain no matched exception/error messages. This second run was needed to verify the navigation fix discovered in the first run, not to broaden unrelated testing.

This is local integration evidence. Production hosting, account recovery, remaining mode families and content, physical-device/performance QA, final art/audio polish and App Store materials/signing/submission remain unfinished. The full game goal is active.

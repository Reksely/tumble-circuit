# Bloom Hunt verification — 8 September 2026

## Implemented course and art

Bloom Hunt is the eighth course and first collection course. Its shared pink flowers, gold and mint bonuses, stage replenishment, two-point fall penalty and score-based qualification work in local Practice and private Knockout/Grand Prix. Unsupported team/endless setups are rejected. See `docs/design/bloom-hunt-2026-09-08.md` for the precise rules and reference source.

The flower source, saving and FBX export were completed through Blender GUI computer use. Front and oblique views show six soft petals around a raised center. Unity imports two mesh renderers with roughly one-meter face dimensions and no visual colliders. The current pond garden supplies the arena surroundings. `Assets/Game/Resources/CourseCards/Course7.png` is an actual in-engine course capture, visually inspected and displayed in the native selection menu.

## Automated checks

`Verification/backend-bloom-check.log`: TypeScript check, 25/25 backend tests and backend build pass. The new test verifies private collection route creation, Grand Prix edits, preserved allocation playlists, and rejection of collection under Teams and Endless. Unknown course IDs remain rejected. No database migration is needed.

`Verification/playmode-bloom-focused.xml`: initial seven collection checks passed. `Verification/playmode-bloom-full.xml`: all 71 PlayMode tests passed, none skipped, in 22.9491627 seconds. Eight collection checks cover contested physical pickup authority, locked/unlocked bonuses, stage replenishment, fall penalty/respawn, qualification/forfeits/empty rounds, mixed Grand Prix reset, late-join pickup visibility and scores, an actual full timed bot round, imported model bounds and the 32-player packet budget. The full packet includes all 32 finishers and retains bloom totals up to 65,535 within 1,200 bytes.

Protocol 7 requires clients and servers from matching builds. Existing course payloads retain their semantics; collection packets replace irrelevant block/bridge/orb fields with shared collection state.

## Real dedicated match

`Verification/network-bloom-smoke.py` launched four real signed-player clients against the local API and dedicated allocator, with one round of course 7, no bots and no abilities. Clients sent ordinary route-assist inputs; the fixture did not grant points or set authoritative positions. One client disconnected at fifteen seconds and rejoined using a fresh ticket.

Match `6447d2ce-6c0d-4f97-a6eb-f0ddf2472f5d` completed in 85.2 seconds including allocation and connection. All four clients received increasing bloom scores; the reconnected client received ongoing stage/score updates and the podium. Saved placements were `[4,1,2,3]`, with exactly one qualifier and all private wallets zero. The fixture terminated its clients and left the party. A database read confirmed `finished`, playlist `[7]`, and zero remaining members.

Evidence: `Verification/network-bloom.log`, `Verification/network-bloom/result.json`, client logs in that directory and `Verification/servers/6447d2ce-6c0d-4f97-a6eb-f0ddf2472f5d.unity.log`. Connection/ticket files are private and excluded from git. The initial four-client harness draft joined only the second player; its ready request correctly failed for the unjoined third player. The harness was fixed to join every participant, and the successful run above followed the normal guest rate-limit window.

## Native inspection and limits

The native app showed all eight course cards, selected Bloom Hunt, and played a full round with fifteen bots. Pink/gold flowers, replenished stages, moving obstacles, score updates, countdown and the results leaderboard were visible. Touch jump moved the local courier. Inspection found that the long leaderboard overlapped the touch controls; collection information was moved beneath the objective, clear of both controls and the notification strip. Results now include the local player's bloom total and a Play Again button.

The network run used the completed gameplay/protocol build; subsequent changes only adjusted HUD presentation. The final build and presentation check are recorded below. This is local Mac validation, not physical iOS, internet latency/load, final art acceptance, all-mode parity or App Store readiness. The environment remains a reused pond arena, and collection variety/balance and broader presentation polish are unfinished.

Final Mac build: `2026-09-08T12:22:38.1285110Z`, succeeded with zero errors and one warning, 314,348,647 bytes (`Verification/build-bloom-release.log`, `Verification/build-StandaloneOSX.txt`). The existing Apple Development signing script and strict/deep signature verification passed. The prior native results inspection showed the local total of 36 blooms beneath the four leading scores without clipping. The last adjustment only moves the collection information panel below the toast strip; gameplay and protocol code are unchanged from the 71-test and four-client runs.

The final signed native build was inspected in a live fifteen-bot collection round: the two-line qualification/leader panel sits below the notification strip and clear of both touch buttons, with readable scores and stage. The local visual check was left through the in-game menu; the app remains open at home with Mallow selected. `Verification/bloom-native-release.log` has no exception/error matches from this flow.

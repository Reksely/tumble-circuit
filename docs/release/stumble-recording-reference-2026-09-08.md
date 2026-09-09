# Recording reference: finish pass

Source supplied by owner: `ScreenRecording_09-08-2026 19-12-40_1.mp4`, downloaded to the 1TB drive. Reviewed the full 9:22 timeline at 5-second intervals, with 1-second samples for the course introduction, round transition and win sequence, and 2-second samples of the map list. These observations describe visible behavior; the recording cannot establish which opponents are bots.

| Time | Observed reference | Change for Tumble Circuit |
|---|---|---|
| 0:20–0:35 | Animated central character, complete skin cards with a large preview, emote/loadout icons | Complete original character skins; stop exposing body/paint/head/back editing as the primary collection flow. Keep cute round silhouettes. |
| 0:55–1:06 | Character runs in place while player count fills; compact cancel button | Animated waiting character, honest connection phases, short transition once the worker is ready. |
| 1:07–1:17 | Horizontal map carousel slows and enlarges the selected map; circular reveal into course | A brief selected-map reveal. Do not add ten seconds of forced waiting to the joining-delay fix. |
| 1:18–1:20 | Camera travels forward along the course, showing upcoming obstacle sections; title/objective at top | Roughly 3-second course flyover before each round, synchronized with server countdown. Skip/shorten for reduced motion and late joins. |
| 1:21–1:25 | Camera cuts to spawn row; large 3/2/1/GO; small persistent objective and qualification counter | Keep touch controls icon-led; one clear countdown and compact gameplay HUD. |
| 1:25–2:22, 3:25–4:22 | Super Paint Slide combines rotating split discs, gaps, narrow connectors, moving paint rollers, stepping pads, checkpoint recovery, clear dangerous surface colors | Give existing race maps section-specific mechanics and alternate routes. Add readable movement and recovery opportunities without returning to overly fast hazards. |
| 3:02–3:10 | Round-over banner; all entrants on small platforms; eliminated platforms descend; remaining platforms turn green; survivors celebrate | Short shared qualification scene with original flower platforms and gentle departures, then next course selection. |
| 4:25–6:00 | Some opponents repeatedly fail the same roller approach, leaving a long spectating tail | Avoid copying this failure. Keep route recovery, time limits and varied decisions; do not infer perfect AI from the reference. |
| 6:15–6:40 | Super Pivot Slide uses successive moving/pivoting blockers, varied platform heights and connectors; final sprint is about 20 seconds | Different challenge identity from the disc/roller course; test actual finish difficulty and checkpoint spacing. |
| 6:47–6:53 | Dedicated winner scene with character performance and result ribbon | Cute camera-facing celebration authored in Blender; original positive emotion rather than the reference's tombstone gag. |
| 6:54–7:03 | Match rewards and mission progress animate into stars/XP; claim action | Animate earned progress and show what the match advanced. All version-1 rewards are earned; no money, ads, paid pass or currency purchase. |
| 7:28–7:36 | Compact mission rows and visible progression rewards | Make missions easy to scan; all Garden Pass tracks open through play. |
| 8:30–9:22 | Classic/team/points modes; per-round custom map pools; map thumbnails filtered by type/favorites; player count and round count | Improve current selector and map cards. Respect each map's population cap. Custom-match reward policy stays explicit. |

Map-list ideas visible: Block Dash and rush/endless variants, Bombardment, Bot Bash, Cannon Climb, Floor Flip, Honey Drop, Icy Heights, Jungle Roll, laser survival, moving traffic/platform challenges, Over & Under, Paint Splash, Pivot Push, Space Race, Spin Go Round and slide courses. The recording shows menu thumbnails for many of these, not their full mechanics. Prioritize improving existing maps and a few distinct mechanics; do not claim dozens of finished maps based on thumbnails.

## Implementation order after beta 2

1. Free progression and complete-skin collection, preserving earned items and player balances.
2. Blender GUI-authored wave, happy hop, spin/cheer and gentle consolation clips; gameplay emote selection and triggers.
3. Course flyover/countdown and qualification/win presentation; remove the solid foot disc in team modes.
4. Distinct race obstacle sections, improved route choices and matching bot navigation.
5. Focused integrated tests, then the requested broader all-mode/mobile/network playtest and fixes for observed issues.

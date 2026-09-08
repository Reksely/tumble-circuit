# Public Teams verification — 8 September 2026

## Backend and Unity

`Verification/backend-public-teams-tests.log`: TypeScript check, all 24 backend tests, and backend build pass. The new tests cover authenticated mode selection, rejection of caller-supplied queue rules, concurrent Classic/Teams separation, eighteen arrivals forming 16+2 rooms, balanced four-person squads, departure rebalance at allocation, private-control rejection, immutable team IDs, shared placements and exactly-once rewards. The first test pass caught an incorrect DELETE route in the new test fixture; the fixture now uses the actual membership endpoint.

`Verification/playmode-public-teams.xml` and `.log`: all 63 PlayMode tests pass, zero skipped, duration 17.3072956 seconds. The added squad scenario fills two humans to sixteen total couriers across four equal squads, advances eight couriers to block survival, and resolves one winning team with correct human placements. Extended UI checks cover Teams selection and hide private team/start/readiness controls in public matchmaking.

No schema or wire-protocol change is required. The new API accepts an optional queue mode and defaults older clients to Classic. The updated backend was built and restarted locally before native testing.

## Signed native app

Mac build report: 2026-09-08T11:43:00.3724270Z, succeeded with zero errors, one warning, size 313,818,211 bytes. `NativeSource/sign-mac-playtest.sh` completed signing and strict signature verification.

Computer-use inspection verified all six mode-hub cards with readable text, selecting Teams without starting a local match, the explicit Teams Online lobby label, Play reaching a 1/16 Teams queue with four squads and the [6,4] route, no manual team/start controls, and Cancel Search returning to the lobby. `Verification/public-teams-native.log` contains no exception/error matches from that flow.

## Real public network match

`Verification/network-public-teams.py` completed successfully against the updated local API, allocation worker and signed app. Four authenticated humans entered the Teams queue through the public endpoint. The backend launched automatically; the dedicated server filled twelve bot slots. One client disconnected and reconnected during the race. All four clients received round two and the final podium.

Match `c0e2bd4e-dfae-4b13-8e7a-5cb698c326ea` settled after 111.53 seconds with the actual [6,4] playlist, abilities and bot fill enabled. The four humans represented different squads and received places `[1,3,4,2]`. The winning human received 125 bolts; each other human received 20. The fixture asserted those amounts from authenticated profile reads, terminated all test clients and removed their memberships. `Verification/network-public-teams/result.json`, the client logs, `Verification/network-public-teams.log` and the matching dedicated-server log hold the evidence. Connection files remain private and must not be committed or printed.

## Scope limits

This is local backend/dedicated-server validation. Premade-group entry into public squads, skill and region matchmaking, deployed service capacity, further game modes and App Store release work remain unfinished.

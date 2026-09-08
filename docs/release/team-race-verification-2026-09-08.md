# Team-race verification — 8 September 2026

All five race courses now support team scoring and whole-team advancement. Custom team playlists can mix races with Parcel Panic. Rules, tie-breaking and reference attribution are in `../design/team-races-2026-09-08.md`.

- Unity PlayMode: 48/48 passed, zero failures/skips, 09:33:11–09:33:26 UTC. `Verification/playmode-team-race.xml` covers collective scoring, ties, no finishers, forfeits, unfinished teammates advancing, mixed race/survival rounds, replica score/qualification state, falls and mathematically secure early endings, alongside the existing course, character and online checks.
- Backend: TypeScript compilation and 20/20 tests passed. `Verification/backend-team-race-tests.log` includes preserving mixed playlists through edits and server allocation; unsupported team survival maps are rejected.
- Final Mac development build: succeeded at 09:34:26 UTC; zero errors, one Unity Services association warning; 308,035,311 bytes. Apple Development signing and strict signature verification passed. Logs: `Verification/build-team-race.log`, `Verification/build-StandaloneOSX.txt`.
- Actual four-client dedicated team Petal Rush match: `871a1c77-5d16-44c8-96ea-5362ae827f96`, 28.78 seconds, no bots, abilities off, one client reconnect. Shared results were `[2,2,1,1]`; both winning teammates were marked finished, all private wallets remained zero. All clients reached the same podium. `Verification/network-team-race.log` and `Verification/network-team-races/` contain the local evidence. Connection files contain private tickets and must not be published.
- Native GUI: selected Petal Rush and Team Practice with 15 bots; inspected objective, finish count, team markers and score HUD. It completed with Coral 60, Sky 40. Created a private party, switched to Teams while retaining race selections, confirmed the course picker skips Orbital Sweep, and saved `[Skyport Scramble, Parcel Panic, Petal Rush]`. The test party was left cleanly and the app remains open at home with Mallow selected.

Protocol version 5 requires matching client/server builds even though snapshot layout is unchanged: older clients do not accept team race allocations. The local API was rebuilt and restarted. No production deployment occurred.

The larger goal remains active. This verifies local team races, not public team queues, sports/objective team modes, final animation/art, production infrastructure, device performance or App Store readiness.

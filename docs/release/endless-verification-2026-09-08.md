# Endless blocks verification — 8 September 2026

Parcel Panic Endless is available from the lobby mode hub and private-party route settings. Solo practice, optional bots, private online play, increasing survival timers, results, reconnect and a local device best are implemented. Design and source interpretation: `docs/design/endless-blocks-2026-09-08.md`.

## Automated checks

- Final Unity PlayMode suite: 60/60 passed, zero failed/skipped, 10:23:29–10:23:46 UTC, 16.7625534 seconds. Evidence: `Verification/playmode-endless-release.xml` and `.log`.
- Six new checks cover continuation past the normal 75-second timeout, frozen eliminated clocks, final-survivor continuation, survival ranking and forfeit exclusion (including replica ranking), solo fall completion and disk persistence, bounded wave geometry through wave 70,001, high-wave reconnect masks, and complete 32-player packet round trips with day-long times.
- The first run caught a Petal Rush packet overflow when all modes used expanded wave IDs. Protocol v6 now expands wave IDs and survival scores only for Endless; the final full suite includes the existing maximum-size Rush packet check.
- Backend build and 21/21 tests passed. The new API test rejects invalid Endless playlists/edits, permits a ready one-human party without bot fill, allocates the correct mode, and verifies no private currency reward. Evidence: `Verification/backend-endless-tests.log`.
- Migration `007_endless.sql` was applied to the local development database. API process was restarted with the built backend.

## Built-player verification

macOS build succeeded at 10:24:36.065477 UTC, zero errors, one warning, 308,061,287 bytes. Evidence: `Verification/build-endless.log` and `Verification/build-StandaloneOSX.txt`. Apple Development signing and strict signature verification succeeded.

The signed player completed dedicated match `d8fbe339-8d15-4a2f-8600-4c1afa3b4cc7` with two real client processes, no bots and no abilities. One client disconnected and rejoined using a fresh ticket. Both clients reached the same podium, the backend saved unique placements `[2,1]`, both runs were marked completed, and both wallets stayed zero. Total harness duration was 117.32 seconds; the database records 112.29369 seconds between server allocation and settlement. The fixture sent ordinary route-assist input, then walked each client off after 90/105 seconds. It never changed authoritative positions or scores. Evidence: `Verification/network-endless.log`, `Verification/network-endless/result.json`, client logs in that folder and the match log under `Verification/servers/`.

Native GUI inspection verified the mode entry, setup with zero bots, countdown and upward timer, a solo fall with an 8.50-second device best, and the results screen. The native private-party flow saved Endless with bot fill off, enabled Start for one ready human, allocated a dedicated solo match, displayed an 8.97-second result and returned to a party marked Finished. The party was then left cleanly. The game is open at the lobby with Endless selected and Mallow equipped.

The two-client/server logs contained no exception or error entries. Tests and local play do not establish production hosting, long-duration device performance or App Store readiness. Shared online survival records, day/night scenery, Legendary/Battle block variants, other modes and the wider art/release work remain outstanding.

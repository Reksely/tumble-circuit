# Maps 11-13, the Wave clip, and the stranded-match reaper — 2026-09-09

Three pieces shipped together: the abandoned-match reaper reached the live API, courses
11-13 were released behind netcode protocol 5, and the Wave emote was re-authored so it
is actually visible. Client and worker shipped as one coordinated build, because the
protocol bump makes a mismatch fail closed.

## Live backend

Database backed up to `Builds/backups/tumble-2026-09-09T20-12-33-477Z.dump` before any
schema change. Migration `015_clans.sql` applied to `circuit_backend_dev` (two additive
tables and one index; live had been stuck at 014). `Backend/dist` rebuilt and the API
restarted through launchd.

Evidence that the compiled dist actually changed: `/v1/clan` answered 404 before the
restart and 401 after it, locally and through `https://tumble-api.korpi.ai`. Clans were
exercised end to end on live — create, read with member list and clan code, then leave,
which removed the clan again (live `clans` and `clan_members` are back to 0 rows). Both
`/v1/pass/claim-ready` and `/v1/missions/claim-ready` answered 200.

The reaper cleared the backlog on its first maintenance tick after the restart. Match
`979fa071` (abandoned 23h44m) and `18bcbeb8` (13h24m) both moved `playing -> cancelled`
and their lobbies were released; `closed` lobbies went 118 -> 120. No match is in
`playing` state.

## Worker and courses 11-13

`releasedMapCount` and `GameCatalog.ReleasedCourses` are both 14 and `ProtocolVersion` is
5. The Mac app was rebuilt, signed with the same Apple Development identity as beta 6
(`Apple Development: Alexandre Fomchenko`), and snapshotted immutably to
`Builds/servers/20260909-maps11-13` and `Builds/releases/20260909-maps11-13`. The
allocator was repointed and restarted only after confirming zero workers, zero active
lobby members, no non-terminal lobbies and no unfinished matches; the previous
`allocator.env` is kept alongside it as a timestamped backup.

Two live verification matches:

1. A private party created through the live API on playlist `[12, 11, 13]` — a request the
   backend would have rejected before this deploy. It allocated, spawned a worker from the
   new immutable build, logged `TC_SERVER_READY` and `TC_SERVER_RACE_STARTED`, reached
   `finished`, and the worker exited cleanly.
2. The signed client from `Builds/releases/20260909-maps11-13` connected to
   `https://tumble-api.korpi.ai`, loaded its real profile, queued, and entered a live
   match. The worker logged `TC_SERVER_RACE_STARTED ... humans=1`, which is the protocol-5
   netcode handshake succeeding between the new client and the new worker. Gameplay ran
   normally (19 blooms collected, opponents active) and the match was left cleanly.

Live is clean afterwards: no workers, no unfinished matches, no open lobbies.

## TestFlight build 7

`0.1.0 (7)`, bundle `com.courierclub.tumblecircuit`, uploaded and accepted by App Store
Connect (`Verification/finish-testflight-7-upload.log`, "Progress 100%: Upload succeeded",
`** EXPORT SUCCEEDED **`). This upload is required rather than optional: the live worker is
now protocol 5, so build 6 can no longer connect at all.

Two failures preceded the successful upload and are worth recording.

The first filled the boot disk to 129 MB free, because the standalone
`xcodebuild -exportArchive` invocation did not inherit the project's `TMPDIR` and copied
the payload to `/private/var/folders`. Clearing the abandoned `XcodeDistPipeline` temp
directories recovered it. The live API stayed up throughout.

The second failure was not disk at all, despite looking like it. `IDEDistributionCreateIPAStep`
runs `/usr/bin/rsync -8aPhhE`, which is openrsync; for a local copy openrsync execs its
server half as plain `rsync` **from PATH**, which picked up Homebrew's rsync 3.4.4 at
`/opt/homebrew/bin/rsync`. That build rejects openrsync's `--extended-attributes` and the
whole step surfaces only as `error: exportArchive Copy failed`. Exporting with
`PATH=/usr/bin:/bin:/usr/sbin:/sbin` succeeds. Any future upload from this machine needs the
same, for as long as Homebrew's rsync shadows the system one.

## The Wave clip

The clip was numerically present but invisible: its entire translation was a constant 8cm
nudge held from frame 60 to 80, the arm's height never changed, and the performance was
carried by rotation of a spherical hand. `LeftArm` now has location keys across frames
49-108; hand travel went 0.120 -> 0.550, in the range of Hug (0.720) and Shy (0.780). Every
other clip re-baked to its exact prior amplitude and all endpoints return to rest at 0.0000.

Reproducing the original export mattered more than the keyframes. The Blender FBX defaults
are wrong for this file: with **All Actions** on, Blender writes one take per action and the
importer's `FirstOrDefault` silently picks a body-only take, dropping every hand track; with
**NLA Strips** on and All Actions off, it exports per-strip takes, finds none, and emits no
animation; both off yields the single global scene take. **Simplify must be 0** or dropped
keys leave clips 1.5mm off rest and fail the returns-to-rest assertion. The correct settings
reproduce the previous export byte-for-byte in structure: 81 animation curve nodes,
1,275,500 bytes against 1,275,084.

## Verification

Backend 62/62, including the two assertions that encoded the 11-map world. Unity focused
batch 29/29 (CoursePlay, FeatureCourse, BotBehavior, RunnerJump, CourierEmote, OrbitalFloor)
plus CourierEmoteTests 5/5 after the Wave re-bake. The full PlayMode suite is 148/161; the
13 failures were confirmed identical, test for test, to the same suite run at `c204950`, so
none of them belong to this work. They remain open and pre-existing.

## Not done

The 13 pre-existing PlayMode failures above. `Signal_Mint.mat` still loses its `_EMISSION`
keyword on any PlayMode run that does not go through `GameBuild.Prepare`; it was discarded
rather than committed each time.

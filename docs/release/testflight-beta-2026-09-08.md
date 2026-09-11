# Private iOS beta

App Store Connect app: **Tumble Circuit**, ID `6809970185`, bundle ID `com.courierclub.tumblecircuit`, team `T5AFCHT6YV` (Korpi AI Inc.). The intended external tester is `notreksely@gmail.com`. Distribution is invite-only; do not enable a public link or submit the public App Store version as part of this beta.

**Owner update after this submission:** use internal TestFlight testing for future builds; do not submit subsequent builds for external beta review. The existing submission was already Waiting for Review when this preference arrived and has not been cancelled. Internal testing requires an eligible App Store Connect team account. At setup time `notreksely@gmail.com` was not an available internal tester; resolve its team access before claiming a future internal invitation has been delivered. Do not silently substitute another email or grant broad team permissions merely to avoid review.

## Build and upload

Build `0.1.0 (1)` was exported by Unity with zero errors and archived successfully by Xcode 26.6. The archive, including local debugging symbols, is `Builds/TestFlight/TumbleCircuit-1.xcarchive`. The public API origin embedded in this release is `https://tumble-api.korpi.ai`.

Upload succeeded on 2026-09-08 at 22:38 UTC. Evidence: `Verification/testflight-upload-space-retry.log` contains `Upload succeeded` and `EXPORT SUCCEEDED`. Apple reported that the uploaded package was processing. This proves upload acceptance, not beta review approval or a delivered invitation.

Earlier packaging attempts failed while the internal volume had less than 1 GB free. With 3.9 GB available, packaging and signing succeeded without rebuilding the archive. Xcode still stages export files on the internal volume despite a custom `TMPDIR`; leave several GB available there. The successful first beta omitted optional symbol upload; the full dSYMs remain in the archive. Never delete unrelated app data or system swap to make space.

For a subsequent build, use an unused increasing build number and ensure Unity is not already editing this checkout:

```sh
export DEVELOPER_DIR=/Volumes/HermesData/Applications/Xcode-26.6.0.app/Contents/Developer
TC_BUILD_NUMBER=2 sh NativeSource/build-testflight.sh
xcrun xcodebuild -exportArchive \
  -archivePath Builds/TestFlight/TumbleCircuit-2.xcarchive \
  -exportOptionsPlist NativeSource/TestFlightExport.plist \
  -exportPath Builds/TestFlight/Upload-2 -allowProvisioningUpdates
```

`prepare-testflight.py` restores app icons and encryption/local-network declarations after every Unity export. The committed export options upload symbols by default. Upload uses the owner's Xcode account and automatic signing; no Apple credentials belong in this repository.

## Distribution state

The beta description, feedback email and review contact are saved in App Store Connect. Guest access requires no reviewer credentials. An internal group named Private Beta exists but has no testers. The external **Friends Beta** group (`9a5ed0b5-08f0-4a12-b2f0-74c74c7c77e4`) contains `notreksely@gmail.com` as its only tester. No public link was created and no App Store Connect team permissions were granted.

Apple completed processing build `ab4d548d-356c-4079-9264-f9b209173454`. It was assigned to Friends Beta and submitted with **Automatically notify testers** enabled. The group now displays **1 Tester · 1 Build**, and `0.1.0 (1)` displays **Waiting for Review**. An installable invitation remains dependent on Apple's approval; email delivery and installation are not yet verified.

## Hosting and remaining checks

The API, allocator and HTTPS tunnel run as LaunchAgents on the Mac mini. UDP 57770–57771 forwards to the Mac; the renewal agent runs every four hours and its first run succeeded. See [hosting and Linux migration](../../Deployment/README.md) for configuration and operational limits.

A Linux x86_64 dedicated server export succeeded with zero errors. Linux runtime startup and migration have not been exercised on a VPS. The iOS archive has not yet been played on a physical phone. Once TestFlight is available, check cellular matchmaking, touch movement/jump, leaving after elimination, starting a fresh match and saved cosmetic purchases. The user requested this beta before extensive local gameplay testing.

After this archive was uploaded, a focused motor regression reproduced stale pre-respawn input: teleporting while a jump was queued launched the runner upward at 9.65 units/s from midair. `RunnerMotor.Teleport` now clears buffered commands, coyote time, jump buffer and velocity. The five targeted PlayMode checks pass, covering spam presses with obstacle movement, respawn, existing jump/dive behavior, feedback transitions and Orbital scale synchronization. Evidence: `Verification/runner-jump-tests-before.xml` (one reproduced failure) and `Verification/runner-jump-tests.xml` (five passed).

The updated Mac client and compatible protocol-12 worker built at 22:51 UTC with zero errors and one existing Unity Services association warning. Both are preserved in `Builds/releases/20260908-beta-feedback/` and `Builds/servers/20260908-beta-feedback/`; strict signature verification passed. The allocator was restarted only after confirming zero active match memberships and no live workers. It now points at this immutable server build. Private verification match `a761e79e-8f19-4440-b033-835326a27c89` launched worker PID 71576, logged `TC_SERVER_READY` and `TC_SERVER_RACE_STARTED`, and advertised `udp://70.49.32.47:57770`. It completed naturally and its test membership was released. This confirms worker startup, not an off-network UDP client connection. The new Mac client was launched with the owner's existing development profile.

The fix is active in online authority on the Mac host. The uploaded iOS archive and earlier Linux export predate it; offline iOS needs the next beta build, and Linux must be rebuilt before migration. The desktop build helper now selects the Player subtarget explicitly so a preceding Linux Server export cannot accidentally turn a Mac client build into a dedicated-server build.

The remaining reported jump feel needs device confirmation. Team foot marker redesign, Blender-authored emotes and celebration animations are unfinished gameplay work. Uploading this beta does not mark the full game ready for public release.

## Build 11 (2026-09-11)

Build `0.1.0 (11)` carries the sign-in repairs that build 10 could not fix in place:

- **Saved sign-in is self-healing.** A keychain record written by an earlier signing
  identity used to fail the read, the write and the delete, which surfaced as "This build
  needs permission to access its saved sign-in" with no recovery short of deleting the
  item outside the app. `Assets/Game/Scripts/DeviceCredentials.cs` now reads such a record
  as no session, clears it on a best-effort basis and continues; locked-device errors stay
  fatal so a transient lock never discards a good session.
- **Apple sign-in is on for iOS.** The native bridge and the
  `com.apple.developer.applesignin: Default` entitlement are in the signed app, the
  `com.courierclub.tumblecircuit://auth-callback` scheme is registered, and Supabase lists
  both the Services ID and the app's bundle ID as Apple client IDs. Google is enabled and
  its consent screen is `In production`.

Verification before upload: `Verification/device-credentials-2026-09-11.xml` (10/10) and
`Verification/full-playmode-2026-09-11b.xml` (226 total, 223 passed, 0 failed, 3 skipped).
Upload: `Verification/testflight-upload-11.log` — `Upload succeeded`, `EXPORT SUCCEEDED`;
archive `Builds/TestFlight/TumbleCircuit-11.xcarchive` (0.1.0, build 11). App Store
Connect reports the build Complete in **PB / Private Beta**, expiring in 90 days.

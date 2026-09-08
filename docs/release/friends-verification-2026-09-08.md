# Friends verification — 8 September 2026

## Implemented

The Friends placeholder now opens a persistent social screen with friend codes, name/code search, incoming/outgoing requests, mutual friendships, online/party/match presence, removal, blocking/unblocking and recipient-accepted party invitations. Private parties have an Invite Friends button. A lobby badge displays pending requests plus invitations. Migration 008 is applied to the local development service. Behavior, limits and reference sources are specified in `docs/design/friends-2026-09-08.md`.

## Automated evidence

`Verification/friends-backend-check.log`: TypeScript check, all 31 backend tests and backend build pass. Six new tests cover stable/public identity lookup, uppercase UUID normalization, recipient-only acceptance, duplicate requests, mutual persistence, presence expiry, blocking and search isolation, invitation ownership/capacity, expiry, existing membership, team assignment, started matches and concurrent acceptance against the 500-friend ceiling. Existing authentication, party, allocation and reward checks still pass.

`Verification/friends-unity-tests.xml`: all 71 PlayMode tests pass, zero skipped. The existing two-client integration test now additionally exercises friend-code lookup, request/accept, online presence, invitation delivery and consumption, real shared party membership, friendship/code restoration from stored credentials and block/unblock. Its party/readiness/playlist/wardrobe checks still run.

`Verification/friends-ui-tests.xml`: the additional focused UI test passes. A 500-friend fixture renders only six portraits on the first page, reaches the final two entries on page 84 and clamps the page after removals. List refresh preserves a typed search field. Invoking its end-edit handler does not call the disabled legacy input API. Together the full run and added focused check cover 72 distinct Unity tests; they were not one combined 72-test run.

## Signed native interaction

Final Mac build `2026-09-08T12:49:17.0531950Z` succeeded with zero errors, one warning and 314,383,925 bytes (`Verification/build-friends-final.log`, `Verification/build-StandaloneOSX.txt`). The existing Apple Development signing script and strict/deep signature verification passed.

The first native pass found a legacy Unity Input call in the new search end-edit handler. The actual exception and stack frame identified the handler; it was changed to `Keyboard.current` from the project's configured Input System. The signed rebuild was then inspected with keyboard Return submitting the search correctly and no native exceptions.

The old `signed-smoke-20260908` guest session reported unavailable. Its saved credentials were preserved. Native verification used a separate `friends-smoke-20260908` profile and an isolated API fixture named Petal Pal; no account passwords or tokens were printed. The new profile restored successfully after rebuilding/restarting, retaining its friend code and incoming request.

Native GUI actions verified:

- Open Friends from home; read stable code and empty state.
- Search Petal Pal and send a request; the recipient's authenticated API snapshot contained the native request.
- Reverse the test request and restart the app; home shows one pending notification.
- Open Requests and accept; the two accounts become mutual friends.
- Receive a private party invitation and select Join Party; the GUI shows two actual equipped-character roster entries. An authenticated backend read confirms both memberships.
- Let the fixture leave; native host transfer is visible. Open Invite Friends and send an invitation back; the fixture receives the correct native sender's invitation.
- Open More, block the test friend, inspect Blocked, then unblock. Friendship and invites are removed, and unblocking does not restore friendship.
- Search again using keyboard Return; the unblocked player appears as Add Friend. No legacy input error occurs.
- Leave the native test party; remove fixture memberships/relationship and verify no native party membership remains.

`Verification/friends-native-final.log` has zero exception/error matches from the corrected native flow. The first reproduction remains in `Verification/friends-native-isolated.log`. Fixture tooling and private credentials are under ignored `Verification/` and are not committed.

## Limits

This verifies local Mac client/service behavior. It does not verify production hosting, large real-user social traffic, physical iOS interaction or App Store readiness. Recommendations/recent players, clubs, public queues with premade groups, cross-device account recovery and the rest of the release scope remain unfinished. The prior unavailable guest session remains preserved for separate recovery work; it was not silently replaced.

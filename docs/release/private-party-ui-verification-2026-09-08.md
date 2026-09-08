# Private party UI verification — 8 September 2026

The private party menu, member roster, rules and map selection now use the same font and panel system as the main lobby. The create card and member tiles render actual equipped creatures. This is local UI progress; full feature parity and App Store readiness remain unproven.

## Checks

- `Verification/playmode-party-ui.xml`: all 61 PlayMode checks passed, no failures or skips, 17.923 seconds. Includes existing backend integration, match and rendering contract checks plus the new named-map/mode/round-limit UI flow.
- `Verification/playmode-party-ui-final.xml`: both focused party UI tests passed after the final visual edits. A 32-member fixture visits all four pages, checks every member name and eight portraits per page, verifies navigation bounds, and clamps back to the first page after departures. It makes no network requests. The other test covers named map selection, team-compatible filtering, capacity correction, Endless locking, and the ten-round limit.
- Signed native app: created private party `4RUPL3`, selected Cloud Hop through the picker and observed the saved route; changed to Teams with 12-player capacity and saw Orbital Sweep replaced by supported Parcel Panic.
- Five temporary API guests joined the native host's party. The UI displayed six character previews, correct names and ready states. Host reassignment moved Party Preview 1 to Team 2 and reset everyone's readiness. A sixth guest signup hit the existing five-signups-per-minute limit after five successful guest creations; the 32-member pagination verification uses the isolated UI fixture instead. The preview helper was corrected to pace registrations and send bodyless DELETE requests without a JSON content type.
- Native inspection found the world character faintly visible behind the party panels. The final revision uses an opaque background, changes the input hint to “6-CHARACTER CODE,” and retains the host marker on team stripes.

The initial Mac build succeeded with 0 errors and 1 warning, and passed strict signing verification. Final build and native follow-up are recorded below.

## Limits

Map cards are named, color-coded selectors with descriptions; authored course preview images are still pending. This pass does not add friends/invites, ranked play, more map families, production hosting or physical-device QA. Existing private-party reward and server-authority rules remain in effect.

## Final signed build

`Verification/build-party-ui-final.log` and `Verification/build-StandaloneOSX.txt`: build succeeded at 2026-09-08T10:48:13.4462890Z, 0 errors, 1 warning, 308067575 bytes. `NativeSource/sign-mac-playtest.sh` completed strict signature verification. The final app was launched and inspected through computer use: the menu background is fully opaque, the revised code hint fits, the equipped Mallow preview renders, and CREATE PARTY confirms the smoke profile left the prior room. `Verification/party-ui-native-final.log` contains no errors or exceptions at the final check. The app is left open on Play With Friends.

# Courier departure verification — 8 September 2026

The native audit showed more bodies than the live counter: eliminated couriers retained their visual and CharacterController. Eliminated bodies and team markers now leave immediately with a brief silent puff. Qualified couriers remain visible to celebrate, with collision disabled. Genuine revival restores participation; replicated runners never acquire local collision authority. Petal tier visibility cannot resurrect an eliminated body or be overridden by a later snapshot.

Validation: `Verification/participation-tests.xml` passed 38/38 focused participation, HUD, course, team, race-authority, block and Battle spectator checks. A discovered interaction with Petal visibility was then corrected; `Verification/participation-tier-tests.xml` passed 13/13 participation and Petal checks, including a new snapshot/tier regression. These suites overlap; their counts are not distinct totals.

The macOS build succeeded and passed deep strict signature verification. Native captures in `Verification/participation-native-20260908/prism-0.png` through `prism-17.png` show player departure, subsequent departures and spectator switching from Noodle to Zippy. The later native frame shows 13 remaining bodies with LEFT 13, replacing the previous ghost bodies. No exceptions or errors were found in `Verification/participation-native.log` at this checkpoint. Automated checks establish collider state; screenshots alone do not.

The character asset, rules, wire format and backend are unchanged. Bot rings/gap queues remain plainly visible and are the next work item. This is a focused correction, not a release readiness claim.

# Tumble Circuit — original obstacle-party game

Working title; project folder remains `stumble_game`. Target iPhone/iPad in landscape, with macOS development builds and input support for keyboard/controller. Full objective: a finished original game in this genre, ready for App Store submission. A prototype, simulated lobby, or unsigned export does not satisfy it.

## Chosen approach

Build in the installed Unity 6.0 LTS + URP, original Blender assets, data-driven rounds, separated movement/match/UI/profile systems, followed by authoritative online integration. This gives control over movement feel and keeps art ownership clear. Alternatives considered: a marketplace framework could accelerate networking but adds licensing/dependencies; a generic physics template would require substantial replacement to achieve a distinct mobile game. Use existing Unity infrastructure and original implementations.

## Identity

Per the owner’s 8 September steering, very cute petal-eared cloud couriers compete in a floating garden festival. Apricot, mint, lavender, cream and soft plum form the palette. Characters have one round body with facial features directly on it, rosy cheeks, tiny attached hands and oval feet. Cloud and Mallow follow this silhouette without separate human torsos or necks. Floating meadows, candy-colored trees, flowers, cloud clusters and pastel arches establish a warm storybook platformer world. See `cute-world-direction.md` for the Kirby-inspired visual qualities and original character distinctions. No Stumble Guys branding, characters, copied maps, audio, or textures.

Distinct mechanic: route charge. Clean traversal and charge pads provide a short dash/shield choice; hazard placement creates visible risk/reward routes. Race placement still depends on movement skill. Cosmetics never change movement stats.

## Match loop

Home → choose mode → lobby/queue → course reveal → countdown → race/survival/team round → qualification/results → next round → podium → earned rewards → replay/home. Races respawn at ordered checkpoints after falls. Qualified players spectate. Survival eliminates rather than respawns; final survivor wins. Timeouts resolve with explicit tie rules. Disconnects and no surviving entrants must have terminal outcomes.

Launch content requirements: six original courses across race and survival, public knockout matches up to 32, private join codes, solo bot practice, editable custom playlists, Grand Prix scoring, team competition, ranked progression, unlockable cosmetics, emotes and fair abilities, daily goals, settings and tutorial. Course editor/workshop and live event/tournament tooling are tracked separately but remain part of the user's broad feature-parity request until a scope decision is made.

## Controls

Camera-relative stick/WASD movement; jump with coyote time and buffering; second jump press in air dives; dash/ability has visible cooldown. Recover from knockback with readable squash/tilt. Mobile safe-area controls have independent touch ownership so stick + jump work together. Pause/settings never create public-match invulnerability. Camera follows at a consistent distance and avoids occluding walls. Tutorial teaches movement, jump/dive, checkpoints and qualification through play.

## Systems

- `RunnerMotor`: movement, collision, jump/dive, knockback, checkpoint reset; accepts commands from human/bot/network.
- `CourseFactory`: authored original course layout and hazard setup; shared with match authority.
- `MatchDirector`: explicit round lifecycle, entrants, ordered qualification, elimination, score and rewards.
- `GameHud`: safe-area Canvas, home/customization/practice screens, race HUD, results, touch controls.
- `PlayerProfile`: versioned local persistence now, server-authoritative competitive economy for online release.
- `PartyService`/network authority: actual session create/join/ready, validated inputs, snapshots, reconnect and result settlement. Local bots are labeled as bots.
- Art: editable `.blend` sources outside Assets, FBX exports inside Assets, original generated audio and material palette.

## Verification and release

Focused logic tests for qualification, ordered checkpoints, ties, profile/reward invariants; actual play tests for all courses, touch multitouch and controller; two real clients for networking and adverse connection cases; iPhone/iPad build and device performance/thermal/session tests. Release packaging requires real gameplay screenshots, original icon, privacy/support pages, age rating, complete metadata, compatible Xcode archive and owner signing. No fake online counts, fake purchases, or decorative buttons for unsupported features.

## Work sequence

1. Research, original design, toolchain and Blender art.
2. Complete local playable loop with bots, multiple courses, touch controls, feedback and progression.
3. Online authoritative sessions, public matchmaking, private parties, teams, rank and persistence.
4. Broader content, game balance, tutorials, customization, events/tournament/workshop scope.
5. Device verification, performance, accessibility, production service validation and App Store packaging.

This sequence is implementation order, not a reduction of the completion boundary.

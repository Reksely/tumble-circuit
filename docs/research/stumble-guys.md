# Stumble Guys: reference research

Researched 2026-09-07. Scope: game concept, presentation, movement, match structure, lobbies, meta systems, and implications for an original mobile game. Sources below are official publisher support, publisher website, and the live App Store listing. Chrome could not open because the internal disk was full; the official website and App Store screenshots were inspected with Codex's in-app browser. Grok was unavailable through that Chrome route. No game assets were downloaded or reused.

## Core proposition

Stumble Guys describes itself as an online party knockout game for up to 32 participants. Successive obstacle rounds narrow the field to a winner. The appeal is understandable goals, brief attempts, recoverable mistakes, crowds, physical comedy, and a strong finish-line payoff. The publisher's FAQ distinguishes public/normal parties from custom play, including AI filling some empty slots in normal play. Normal play can award progression; custom play is for practice and social games. [Publisher site](https://www.stumbleguys.com/)

## Presentation observed

The App Store screenshots show saturated aqua skies/water, magenta and purple obstacle surfaces, orange/yellow hazards, chunky rounded characters, economical environmental detail, and elevated third-person cameras. The race HUD puts the objective upper left and qualification count upper right, with movement and jump controls low on screen. Characters remain visually distinct from the course. These are visual observations, not measurements of its internal rendering implementation. The current listing also advertises rotating events, cosmetics, and a bumper ability. [App Store listing and screenshots](https://apps.apple.com/us/app/stumble-guys/id1541153375)

## Controls and feel

Official controls list a mobile stick plus jump button, WASD/arrows and Space on PC, and a stick plus face button on console. The publisher site calls out jump/dive as a combined action. A successful genre implementation needs quick acceleration, forgiving jump timing, air direction, a clear dive impulse, visible knockback, predictable recovery, and prompt checkpoint respawn. Those feel requirements are our design interpretation; no proprietary numeric values or physics code have been obtained. [Controls](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/200-what-are-the-controls/), [Publisher FAQ](https://www.stumbleguys.com/)

## Modes and lobby structure

The newer custom-party guide documents 2–32 players, Classic/Teams/Grand Prix, manual assignment to up to six teams, race/elimination/other map categories, favorites, Workshop maps/share codes, map pools, optional bots, abilities on/off, and editable rooms. Depending on mode, parties can use 1–10 rounds. They award no XP, crowns, or pass progress. Create and join-by-code are separate entry points. [Current custom-party guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/261-new-custom-party/)

An older general mode guide says 1–3 custom rounds; this conflicts with the newer expanded-party guide. Use the newer guide for breadth, and treat individual mode limits as version-dependent. Other supported categories include quickplay, events, ranked and tournaments; practice is available through custom setup. [Mode guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/219-what-are-the-different-game-modes/)

## Progression and social systems

Publisher ranked/ability documentation distinguishes cosmetic emotes/taunts from gameplay abilities. Four of each can be equipped. Abilities use unlock and upgrade currencies, and upgrades can affect cooldown, force, or area. Rank ladders and season rewards provide competitive progression. Our design should preserve meaningful long-term goals without introducing paid movement advantages. [Ranked and abilities](https://live.web.stumbleguys.com/news/ranked-and-abilities)

The 0.91 release announcement details editable teams, favorite maps, Grand Prix selection, category browsing and creator-specific extras. These are substantial live-service features, not merely menu screens. Equivalent claims require working matchmaking, persistent state, abuse handling and operational support. [0.91 announcement](https://live.web.stumbleguys.com/news/update91)

## Course grammar (design interpretation)

Race: start platform → readable hazard lanes → increasing pressure → checkpoint → route choice → final skill test → finish gate. Survival: compact arena → predictable repeating hazard → escalating speed or reduced safe area → last survivor. Teams: shared objective and individual feedback. Grand Prix: a stable group accumulates points over rounds. Obstacles should communicate motion and danger visually: spinning sweepers, oscillating gates, bouncing pads, moving platforms, slippery surfaces, collapsing tiles and moving walls. Build new layouts from these general mechanics; do not reproduce named reference maps.

## Originality and release implications

Apple requires original presentation rather than minor name/UI changes to an existing game. Submissions need complete functionality, accurate metadata, working support/privacy URLs, and testing on devices. This is not a guarantee of review approval. Our release gate includes original assets/maps/audio, real multiplayer verification, performance and interruption tests, privacy disclosures, signing and an archive. [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/)

## Evidence limitations

Research establishes public features and screenshot-level visual traits. It does not establish server architecture, animation timings, exact collision parameters, actual netcode, current online population, latency, or internal progression formulas. Those must be designed and measured independently. No claim is made to have played the reference game during this research pass.

### Current-status correction — browser verification, 8 September 2026

The official [Stumble Workshop notice](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/133-stumble-workshop---important-update-april-2026/?hpn=1&p=Web), titled “Important Update (April 2026),” now announces that Workshop is being sunset and removed across all platforms. Older instructions and screenshots remain below the notice on the same page. Those historical instructions must not be treated as evidence that Workshop is currently available. A level editor is therefore historical feature parity / optional expansion, rather than a blocker for parity with the current game.

### Team-race rules — browser verification, 8 September 2026

The official [0.80 update notes](https://live.web.stumbleguys.com/news/update80), dated 19 November 2024 and inspected in the in-app browser, describe Block Dash Rush Teams with finish-position points, whole-team qualification for the top half, no revival orbs and automatic round ending once opponents cannot catch the qualifying teams. This is evidence for the rule family, not exact unpublished numeric scoring values. `docs/design/team-races-2026-09-08.md` defines our explicit scoring and tie rules.

## Endless survival reference — 8 September 2026

The official [console update](https://www.stumbleguys.com/news/the-speed-of-stumbling), inspected through the browser, explains Endless Laser Tracer and Rush Hour: play continues until every player falls, including the final survivor. The [Laser Tracer announcement](https://www.stumbleguys.com/ko/news/laser-tracer-endless) adds survival timing and personal-best goals. The official [known-issues page](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/29-known-issues/?han=1&hpn=1&p=web%2F1000) confirms Block Dash Endless switched from wave numbers to a timer in version 0.73. These sources support an endurance ruleset distinct from ordinary last-player-standing qualification; they do not specify every Block Dash formation or speed. Our implementation decisions and remaining limits are in `docs/design/endless-blocks-2026-09-08.md`.

## Battle Dash Teams reference — 8 September 2026

The official [Battle Dash Teams announcement](https://www.stumbleguys.com/de/news/battle-dash-teams-is-here), dated 31 October 2024, was opened in the browser. It describes two teams of four on separate platforms, block waves, silver/gold pickups filling an attack meter, and randomized attacks against the other team. Its six attacks create slipping hazards, a lifting twister, explosive projectiles, lateral wind, a lethal moving ring, and a pursuing stun beam. The announcement's banner was visually inspected; this is not evidence of hands-on play or exact internal timing, physics, or scoring. The [0.80 update](https://www.stumbleguys.com/news/update80) identifies crossing into the opposing field as a bug.

Our corresponding original mode is Bloom Battle: garden courts, flower charge and six garden-themed attack effects. `docs/design/bloom-battle-2026-09-08.md` defines its explicit numeric rules. Current access is local team practice and private two-team/eight-slot parties. Public matchmaking and event entry for this course remain separate integration work.

## Laser survival reference — 8 September 2026

Inspected the laser section and illustration in the official [0.86 update](https://live.web.stumbleguys.com/news/update86), dated 29 April 2025, using the in-app browser. It describes large moving laser walls with a safe opening and expanding pulse rings. The illustration shows characters jumping low beams. The readable distinction between a jumpable low hazard and a tall wall requiring lateral movement is the relevant mechanic; exact timings, dimensions and collision tolerances are not published in this evidence.

Our original Prism Pond uses pastel crystal emitters around a raised slate court in a pond garden. Its warning phase, ribbon/wall/ring schedule and swept contacts are specified in `docs/design/prism-pond-2026-09-08.md`. This adds the laser-survival family without asserting that every reference map or mode variant has been implemented.

## Disappearing-floor reference — 8 September 2026

The official [MrBeast Workshop article](https://www.stumbleguys.com/news/mrbeastworkshop), dated 1 February 2024, shows beveled hexagonal tiles and describes contact-triggered disappearance like Honey Drop. The hex-tile text and illustration were inspected in the browser. This is historical mechanics evidence; the later Workshop sunset notice above still applies. The official [0.92 notes](https://live.web.stumbleguys.com/news/update092) describe a Legendary variant with layered floors, bomb tiles, single-use trampolines and bees. Its text was read; this does not establish hands-on play or exact timing.

Our Petal Plunge uses three layers of original Blender-authored flower tiles over the pond garden. Grounded contact starts a visible warning before permanent collapse. `docs/design/petal-plunge-2026-09-08.md` specifies the dimensions, timings, authority and camera behavior. Legendary special hazards remain separate content work.

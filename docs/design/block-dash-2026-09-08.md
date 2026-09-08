# Parcel Panic: block-wave survival

The owner specifically requested the Block Dash mechanics missing from the earlier prototype. This implementation replaces the three repeating gap walls and shrinking circular floor at course index 4. It is a contribution toward the full game, not completion of the requested mode breadth.

## References inspected

- [Official map guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/103-what-are-the-available-maps/?han=1): inspected in the browser, including its actual Block Dash arena screenshot. The reference has a fixed rectangular platform, grid floor, clear unguarded fall boundaries, and incoming obstacles. It is an elimination map.
- [Official ability balance article](https://www.stumbleguys.com/fr/news/ability-balance-changes-): confirms lower blocks can be broken with the kick ability. Our basic airborne dive also breaks marked fragile cells, so the core route does not require buying an ability.
- [Block Dash Rush](https://www.stumbleguys.com/news/block-dash-rush): a separate race variant combining moving blocks, breakable platforms and lasers, with increasing challenge toward the finish. That race variant is not implemented by replacing this survival arena.
- [Team Block Dash](https://www.stumbleguys.com/nl/news/team-block-dash): four-player event teams and custom duos, with respawn orbs reviving teammates in elimination order. Orbs appear within twelve seconds after collection and can be denied to opponents. Team revival remains separate outstanding work.

## Implemented rules

A fixed 16 × 18 floor supports up to 32 contestants. Eight columns and three possible block rows produce six repeating pattern families: full-height gaps, low hurdles, overhead windows, stairs, fragile walls, and marked lethal cells. Pattern positions vary with the wave number. Every pattern retains at least one two-row-clear route; low blocks are below the motor's jump apex. Incoming waves accelerate and intervals shorten over the round.

Solid cells push contestants toward the rear edge. Standing on a block carries the contestant with it. Fragile lavender cells show a cream crack; physical contact during a forward airborne dive or dash breaks them. Coral cells marked with a cross eliminate on contact. Falling off eliminates. Existing survival qualification and round timeout rules still apply.

Wave starts/positions/patterns are deterministic from elapsed round time. Destruction is owned by the simulation authority. Every snapshot includes the complete broken-cell masks of the bounded active wave set, allowing packet-loss recovery and late reconnects without a reliable per-break event stream. Protocol version 2 requires the updated client and dedicated server together. The 32-runner/full-finish-order packet-size test includes the maximum three wave masks.

The block mesh was authored through the Blender GUI: a cube with a 0.1 m four-segment bevel and Smooth by Angle, saved as `ArtSource/soft_block.blend`, then selected-only FBX export with applied modifiers and face smoothing to `Assets/Game/Resources/SoftBlock.fbx`. Runtime instancing supplies color, scale, collision boxes and markings. Existing unrelated garden and rejected character work remains untouched.

## Remaining work

This does not add Team Block Dash, Battle Dash, Rush, Endless/Legendary variants, lasers, revival orbs, or all remaining Stumble Guys modes. The arena's garden setting, effects and sound need further art direction. Production hosting, device/release verification and the other tracked release requirements remain open.

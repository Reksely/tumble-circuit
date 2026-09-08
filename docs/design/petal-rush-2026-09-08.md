# Petal Rush — moving-block race

Reference: [Block Dash Rush, official Stumble Guys announcement](https://www.stumbleguys.com/news/block-dash-rush). Read the article and opened its promotional image in the browser. The source describes a race combining moving blocks, breakable platforms and lasers, with faster challenges near the finish. Its presentation uses a dark neon setting. Petal Rush uses our existing Blender-authored garden race set and rounded SoftBlock mesh, original name, colors and course arrangement.

Course 6 has three moving-wall sections on the departure, transfer and arrivals decks. Wall speed increases from 4 to 4.9 to 5.8 metres per second across the sections. Six recurring pattern families include openings, low hurdles, windows, stairs, cracked breakable cells and marked danger cells. Safe openings stay inside the 14-metre deck. Dive or dash forward through cracked blocks. Danger contact respawns a racer at their earned checkpoint.

Two seven-tile bridges cross the existing deck gaps. Standing on a tile starts a 0.65-second wobble warning; the tile then falls and loses collision, returning 4.65 seconds after activation. Low pink ribbon lasers move laterally in the second and final sections. Jump over them or pass around their ends. Both original checkpoint triggers and the finish trigger remain required.

The authority resolves wall pushes, breaks, tile activation and laser contact. Protocol version 4 carries wall destruction plus quantized bridge recovery timers. Late clients reconstruct missing tiles and broken cells; a replica cannot authorize these changes. The maximum 32-runner packet with six active waves and fourteen bridge timers stays within the existing 1,200-byte budget.

Practice and Grand Prix can start on Petal Rush; private hosts can include it in their playlists, including repeated rounds. Team survival remains its separate course. Backend party and event playlist validation accepts course 6 and rejects unknown IDs. Route selection now fits seven courses in two rows.

This is one additional playable course, not completion of every Stumble Guys mode. It reuses the garden race environment; bespoke landmarks, final effects/audio and device performance work remain. No new Blender mesh was authored in this pass; existing GUI-authored rounded blocks supply the wall, tile and laser emitter forms.

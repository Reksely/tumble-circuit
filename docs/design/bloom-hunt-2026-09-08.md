# Bloom Hunt collection course

Bloom Hunt adds a collection course to private Knockout and Grand Prix playlists and local Practice. The publisher's [Update 0.63 collection rules](https://www.stumbleguys.com/id/news/Update63), inspected in the browser, describe shared dots, bonus unlocks partway through a stage, and replenishment after the stage is cleared. Bloom Hunt uses that gameplay family in an original garden arena with flower pickups and moving padded obstacles. Ghost catching, maze power-ups, driving and other unimplemented families remain outside this course; this addition does not establish complete Stumble Guys feature parity.

A round lasts 75 seconds. Twenty-four pink blooms each score one point. Collecting twelve unlocks four gold blooms worth three each and a mint center bloom worth eight. Consuming all common and gold blooms starts the next stage, refreshing all pickups; the mint bonus is optional. Falling costs two points, floored at zero, and respawns the player. The platform stays fixed in size.

Only the simulation authority awards pickups, using player positions. The closest active courier within pickup range wins each shared item; slot order breaks an exact distance tie. Highest round scores qualify when time expires, with slot order breaking a score tie. Zero-point and forfeited runners cannot qualify. Every scorer receives rank-based match points for Grand Prix and lower-place results. Individual bloom totals reset each round. Team playlists reject the course because it has individual qualification rules.

Protocol 7 carries per-player bloom scores, the shared consumed-item bitmask and stage. It omits unrelated block, bridge and revival payloads for this course so a 32-player snapshot stays within the existing 1,200-byte datagram limit. Reconnecting clients restore the same collected items and scores; they cannot award themselves points.

The editable flower is `ArtSource/bloom_pickup.blend`. All geometry, file saving and FBX export were performed through Blender GUI computer use. Six smooth flattened sphere petals form one mesh, with a separate convex center mesh. Selected meshes were exported as `Assets/Game/Art/Models/BloomPickup.fbx`, -Z forward, Y up, scale 1. Runtime materials distinguish common, gold and mint variants. The course reuses the authored pond garden around its playable platform.

Verification and remaining presentation limitations are recorded in the release checkpoint after tests and native inspection.

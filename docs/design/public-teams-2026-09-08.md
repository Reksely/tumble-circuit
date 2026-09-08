# Public Teams matchmaking

The existing private team race and block survival rules become available through the lobby's online Teams choice. The official [Team Block Dash announcement](https://www.stumbleguys.com/nl/news/team-block-dash) establishes public team play and revival as a reference feature. Our queue configuration is explicit: 16 total couriers, four teams, Petal Rush followed by Parcel Panic. The top two teams advance from the race; block survival determines the winning squad. Bots fill unused slots after at least two humans join and the existing 30-second queue threshold expires. A full room may start immediately.

`POST /v1/queue` accepts only `mode: knockout | teams`, with omitted mode preserving Classic behavior. The backend owns capacity, playlist, abilities and bot fill. Per-mode queue locks and selection predicates prevent cross-mode matching. Waiting humans are distributed round-robin; allocation rebalances departures before copying team IDs into the immutable match roster. The dedicated simulation fills each squad to capacity. Private manual team selection remains private.

The mode hub exposes Classic, Teams, Private Party, Practice, Grand Prix and Endless. Teams returns to the lobby with an explicit online label, then Play enters matchmaking. The public roster shows automatic launch and cancel-search controls; it exposes no team-edit, ready or host-start control. Match rewards still require authenticated, idempotent dedicated-server settlement; no client supplies results or queue rules.

This adds solo entry into public squads. Joining public matchmaking as a premade group, skill/region matching, production hosting, other objective modes and store release remain separate unfinished parts of the overall game.

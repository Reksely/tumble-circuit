# Team block survival

This extends Parcel Panic with actual team mechanics. It does not label the other unimplemented team sports, battle variants or collection maps as complete.

## Reference

The official [Team Block Dash article](https://www.stumbleguys.com/nl/news/team-block-dash) describes squads/duos, revival orbs, revival in elimination order, and collecting an orb to deny it to an opponent. The [current Custom Party guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/261-new-custom-party/) describes manual colored-team assignment, up to six teams, configurable rounds, bot fill and abilities. The guide's Workshop mention is superseded by its separate April 2026 sunset notice already recorded in research.

## Party and service behavior

Team Block Dash can be selected in the private party route editor. Hosts choose 2–6 teams and up to 32 total slots; the editor selects Parcel Panic for every team round, since other team maps are not implemented. Players can move themselves into available team slots. Hosts can move any member; if the target team is full, the host swaps with an existing member. Every reassignment resets readiness, uses a revision check, and is serialized under the party lock. Slot capacities divide the configured total across the teams, with at most one extra slot on the first teams. Bot fill completes those capacities at allocation. Team practice starts two teams of four locally.

Migration 005 stores party team count, member team assignment, and an immutable assignment on each match participant. Allocation reads the match roster. Settlement requires teammates to share a placement and different teams to have different placements. Existing individual modes retain their unique-player-placement validation. Private games award no wallet/progression rewards.

## Authoritative survival

Colored markers identify teams without changing cosmetic ownership. A floating halo orb first appears after eight seconds, then respawns 6–12 seconds after collection. The server chooses its location, checks proximity and active status, consumes it once, and revives the collecting team's oldest eligible eliminated teammate at a nearby clear position. A full team consumes the orb without reviving another team. Forfeited players cannot return. Replicas receive orb state and contestant status through protocol v3 and cannot authorize collection or revival.

A wiped-out team cannot collect an orb. Earlier knockout rounds qualify the surviving half of teams; the final round selects one team. Qualification belongs to every eligible member of the winning team, including a teammate who was eliminated while another teammate survived. Multi-round survivors retain their team assignments. If the round reaches its time limit, remaining teams are ordered by active member count, then team ID to resolve a tie. Final backend placements are shared by teammates; forfeited players remain unfinished.

The orb model is a smooth UV sphere with a tilted torus halo, authored and exported through Blender computer use. Sources: `ArtSource/revival_orb.blend` and `Assets/Game/Resources/RevivalOrb.fbx`. Runtime coloring, animation, collision/collection checks and team floor markers are implemented in Unity.

## Not completed here

Team race scoring, soccer/capture modes, Battle Dash attacks, public team matchmaking/events, production hosting, final world/UI/audio polish and App Store release work remain open. Protocol v3 requires the updated Unity client and dedicated server together.

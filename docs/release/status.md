# Release evidence ledger

The goal is ACTIVE. This is not yet a finished or store-ready game.

| Requirement | Current evidence | State |
|---|---|---|
| Reference research and written game design | docs/research/stumble-guys.md, docs/design/game-design.md | Initial pass complete |
| Unity project installed on 1 TB drive | Unity 6000.0.83f1, URP project | Verified |
| Blender installed and original editable assets | Blender 4.5.13 LTS, signature/checksum verified; original character/wearable assets plus three complete garden scene sets | Complete |
| Movement, obstacle courses, complete match loop | Local rule/traversal tests pass; macOS race and touch-button smoke test completed | Local implementation verified in tests |
| Six original courses | Four races and two survival arenas pass traversal/terminal-state tests | Implemented; balance/polish pending |
| Mobile touch, controller, keyboard | Implemented, motor tests pass; physical touch/controller QA pending | Partial verification |
| Public online 32-player play | Local queue → dedicated server → three rounds → settlement passed with two clients and 30 bots | Local integration verified; hosting and 32 real-client load pending |
| Private code lobbies and editable playlists | PostgreSQL-backed parties, codes, ready states, revisions, host transfer; 32-player concurrent capacity test passes | Lobby and dedicated race integration verified locally; deployment pending |
| Teams, Grand Prix, ranked | Local and dedicated two-client Grand Prix with reconnect verified; teams/ranked pending | Partial |
| Cosmetics, goals, abilities, progression | Local paints/dash plus persistent backend inventory, equipment, wallet ledger and server-priced purchases | Five original wearables and 3D garage preview implemented; ownership/allocation and attachment checks pass; new garage UI interaction QA pending |
| Events, tournaments, workshop feature breadth | Backend schedules, server-derived progress and transactional event rewards implemented/tested | Unity event board and two local schedules implemented; live event operations, tournaments and workshop pending |
| Original art/audio/interface | Owner-selected cute petal-eared character, five wearables, floating flower gardens, pastel arches, softer lighting and rounded Canvas UI | Blender meadow and four race courses integrated; 20/20 PlayMode checks and final Unity renders inspected; arenas/hazards, animation, audio and final polish pending |
| Privacy/support/store metadata/icon/screenshots | Not yet prepared | Pending |
| iOS export and native build | Earlier Unity export and unsigned Xcode Release build succeeded with iOS 26.5 SDK; predate current client changes | Native build verified; signed archive pending |
| Signing and real device validation | Apple Development identity exists; no connected devices | Pending |
| Production multiplayer and device performance QA | No evidence yet | Pending |

New art direction: `docs/design/cute-world-direction.md`; initial evidence: `docs/release/cute-world-verification-2026-09-08.md`. Wardrobe evidence and limits: `docs/release/wardrobe-verification-2026-09-08.md`. Network evidence and production gaps: `docs/release/network-verification-2026-09-08.md`. Client evidence and known limits: `docs/release/client-verification-2026-09-08.md`. Backend evidence and known limits: `docs/release/backend-verification-2026-09-08.md`. The user explicitly reaffirmed that proper lobby/backend, cosmetics, events and much better graphics are mandatory; the local prototype is not production-ready.

Environment: internal disk approximately 121 MiB free at initial inspection, external drive approximately 211 GiB. Chrome launch failed with no-space error. Keep build/download outputs external; do not delete unrelated owner data. No remote repository configured; all work local in branch `game/tumble-circuit`.

Blender garden integration evidence: `docs/release/blender-world-verification-2026-09-08.md`. Editable-source workflow: `docs/design/blender-scene-workflow.md`.

### Owner-directed round-character revision — 8 September, 06:18 UTC

The owner rejected the earlier pear courier and marketing-card lobby. `docs/design/cute-world-direction.md` now records actual Forgotten Land character-gallery observations and replaces that visual target. The character was rebuilt through Blender GUI as one round body with direct facial features, short side hands and feet, then imported into Unity with a soft character shader and corrected accessory offsets. All 20 PlayMode checks and the signed macOS development build pass; the final built-player close-up was visually inspected. See `docs/release/round-character-2026-09-08.md`. Lobby/environment redesign and full mode parity remain outstanding; these checks do not mean production art or App Store readiness.

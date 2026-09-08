# Release evidence ledger

The goal is ACTIVE. This is not yet a finished or store-ready game.

| Requirement | Current evidence | State |
|---|---|---|
| Reference research and written game design | docs/research/stumble-guys.md, docs/design/game-design.md | Initial pass complete |
| Unity project installed on 1 TB drive | Unity 6000.0.83f1, URP project | Verified |
| Blender installed and original editable assets | Blender 4.5.13 LTS, signature/checksum verified; four FBXs and source scene | Complete |
| Movement, obstacle courses, complete match loop | Local rule/traversal tests pass; macOS race and touch-button smoke test completed | Local implementation verified in tests |
| Six original courses | Four races and two survival arenas pass traversal/terminal-state tests | Implemented; balance/polish pending |
| Mobile touch, controller, keyboard | Implemented, motor tests pass; physical touch/controller QA pending | Partial verification |
| Public online 32-player play | No network service yet | Pending |
| Private code lobbies and editable playlists | No network service yet | Pending |
| Teams, Grand Prix, ranked | Local Grand Prix implemented; teams/ranked pending | Partial |
| Cosmetics, goals, abilities, progression | Six paint unlocks, daily goals, local save, dash implemented; full ability/meta systems pending | Partial |
| Events, tournaments, workshop feature breadth | Needs implementation/design detail | Pending |
| Original art/audio/interface | Original Blender art, procedural SFX and Canvas interface | Initial implementation; polish pending |
| Privacy/support/store metadata/icon/screenshots | Not yet prepared | Pending |
| iOS export and native build | Unity export succeeded; Xcode Release build succeeded unsigned with iOS 26.5 SDK | Native build verified; signed archive pending |
| Signing and real device validation | Apple Development identity exists; no connected devices | Pending |
| Production multiplayer and device performance QA | No evidence yet | Pending |

Environment: internal disk approximately 121 MiB free at initial inspection, external drive approximately 211 GiB. Chrome launch failed with no-space error. Keep build/download outputs external; do not delete unrelated owner data. No remote repository configured; all work local in branch `game/tumble-circuit`.

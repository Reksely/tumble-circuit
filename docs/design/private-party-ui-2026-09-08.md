# Private party presentation

The old private lobby used short text tiles and TC badges instead of characters, while tapping a round silently cycled through courses. This pass makes create/join, member readiness, room rules, and map selection explicit.

Reference: Nintendo's supporting-character gallery remains the anatomy target. For party structure, visually inspected the mode and custom-settings screenshots in the official [Stumble Guys Custom Party guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/261-new-custom-party/). Its create/join split, code sharing, explicit selection, up to 32 players, bot fill and 1–10 round setup informed the hierarchy. All art and implementation here belong to Tumble Circuit.

- Create/join cards use the lobby font, blue/purple panels and yellow actions. The create card previews the player's actual equipped creature.
- Party members display actual character, paint, headwear and backpack renders through the existing bounded thumbnail cache. Eight members fit on each page; navigation covers all 32. Own-player border, host status, team stripe and readiness are visible beside the creature.
- Code and rules occupy a separate panel. Ready, host start, leave, reopen and reconnect still call the existing service client.
- Four mode buttons expose Knockout, Grand Prix, Teams and Endless directly. Round cards open a named map picker with course descriptions. Team-incompatible courses are filtered out.
- Endless locks one Parcel Panic round; disabled round/map controls now communicate that constraint. Other modes retain the 1–10 round limit.

This is a UI pass, not completion of the broader social or map catalogue scope. Map cards currently use colors and descriptions; authored course preview images, friend invitations, additional objective modes, and production hosting remain outstanding. Private parties still grant no progression rewards.

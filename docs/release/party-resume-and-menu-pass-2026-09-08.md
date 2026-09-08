# Party recovery and menu presentation — 8 September 2026

Superseded for playing public rooms by `bot-intent-and-leaving-2026-09-08.md`: explicit Play now starts a fresh queue instead of forcing the player back into spectate.

Play previously posted a new queue request while a retained lobby membership still existed. The backend rejected this with ALREADY_IN_PARTY, and the client sent the player to an obsolete “club” destination.

Queue requests now resume waiting, allocating, playing and private rooms. Finished public membership is removed transactionally before entering the requested queue, transferring the old host where necessary. Concurrent retries return the same new room. An active queue is resumed even if another mode was selected; cancel that search before changing modes. Private parties remain intact. The Unity client also opens the actual party when a stale create/join screen receives ALREADY_IN_PARTY.

Public results now offer Play Again directly, preserving the public queue or event. The button waits for authoritative completion before starting another run. Private results retain Return to Party. Result explanations are shorter.

The Unity menu pass enlarges pass reward art, adds free/premium frame colors, gives mission rewards a coin and compact XP label, and adds original courier portraits to event cards. Shop cards have larger previews, rarity colors and a visible missing-bolts amount. Cached portraits render at 512 square and support distinct poses, with no additional live cameras per event card.

Verification follows the owner's request for a shorter development loop: TypeScript build passed; two focused backend checks passed (resuming live rooms, concurrent replay after settlement, old-host transfer, closing the empty old room, preserving private membership, and public mode separation). Unity candidate build passed with zero errors and one existing Unity Services association warning (Verification/menu-polish-build.log). No broad gameplay suite or native menu playthrough was run for this batch.

The backend fix is running locally on port 59435. Unity source changes are in the candidate build; the currently running player has not been replaced during the owner's session. This is progress toward the game, not an App Store readiness claim.

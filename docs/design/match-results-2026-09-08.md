# Round results, winner presentation and saved rewards

The former result screens placed dense text inside a large dark rectangle over the course. They did not show a character podium or the actual online match reward. This replaces that presentation with the lobby's rounded type, blue/purple gradient panels, yellow actions and a live portrait of our original round characters.

## Reference and composition

Inspected the screenshots in the official [Stumble Guys end-of-match rewards guide](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/118-what-are-end-of-match-extra-reward-s-ad/) through browser computer use. The reference places an equipped character against a clean background, with concise rewards to one side and a clear action at the bottom. Its shown ad multiplier is not implemented here. Artwork, labels and the currency system are our own.

The result view gives the character the left side and the summary/reward cards the right side. Our previously GUI-authored `SoftBlock` supplies the rounded podium geometry; the current Cloud/Mallow body and equipped wearables supply the character. A separate portrait camera renders only presentation geometry. It never repositions race runners, changes physics or consumes network simulation state. Its camera, texture and stage are destroyed when the result page is cleared.

## Behavior

- Round results show the local character's qualified/eliminated expression, actual qualifiers, paged rows of up to six names and the existing Next Round/Spectate flow. Online rounds continue automatically under the existing server timer.
- Final results show the actual winner, shared team victory where applicable, and local stats appropriate to collection, Grand Prix, Endless, race or knockout play. A match with no winner does not fabricate one. An eliminated spectator is labeled eliminated rather than being credited with reaching the currently spectated round. Old race toasts clear at the results transition; a failed local save still reports its error afterward.
- Standings page all entrants available in the relevant results: total-score rankings for Grand Prix, survival-time rankings for Endless, and a clearly labeled final-round roster for other modes. The UI does not invent missing final placement data for eliminated knockout players.
- Play Again restarts the original local course, mode, roster size and round count. Returning from a multi-round match therefore starts its first course, rather than its final course or stale menu settings. Return to Party opens the retained party directly, even when the home account refresh is busy; normal party polling updates membership. Finished public lobbies show completed-state labels and Leave Lobby.
- Online results poll the authenticated match endpoint for the immutable receipt. Reward amounts come from that player's `wallet_ledger` row for `match:<id>`, not client calculations or wallet differences. Pending, failed confirmation, cancelled, saved private and saved rewarded states are distinct. Rechecking is available after confirmation times out; navigation invalidates older callbacks.
- Reward settlement remains automatic on the dedicated server. This view never grants rewards and requires no redundant Claim action. An unavailable profile refresh cannot invalidate a receipt already confirmed by the backend.
- Local and private runs state that they do not award online XP or bolts. The existing reward rules and database schema are unchanged.

The implementation preserves the full game goal. Mode breadth, production deployment, account recovery, physical-device QA and App Store submission still require separate work and evidence.

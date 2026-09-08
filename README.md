# Tumble Circuit

Original cute cloud-courier obstacle-party game in Unity 6.0 LTS / URP. Working title; project directory `stumble_game`.

Open `Assets/Game/Scenes/Circuit.unity`, then press Play. The game bootstraps its home interface, course geometry, characters and match state at runtime. `Tumble Circuit → Prepare Project` imports/remaps the original FBX assets and configures the launch scene. `Tumble Circuit → Build macOS Playtest` creates the development app; `Export iOS` creates an Xcode project.

Controls: WASD/arrows or left stick to move, Space/controller A to jump and press again in air to dive, Shift/controller X to dash. Touch stick and jump/dash buttons are available. Race courses use ordered checkpoints and respawn; survival courses eliminate on falls. Bloom Hunt is a timed collection course with shared flower pickups, bonus stages, score qualification and a two-point fall penalty. Local play supports up to 31 labeled bots. Practice, knockout and Grand Prix have separate result behavior.

Bloom Battle is the ninth course: two courts, teams of four, block waves, charge flowers, six attacks and team revival. Select it on page two of local course selection, or in a private Teams party with eight slots and two teams. It is not yet in public/event matchmaking. Protocol 8 requires matching client and dedicated-server builds.

Current art direction: `docs/design/cute-world-direction.md`. Cloud and Mallow use a single rounded mass with direct facial features and tiny hands/feet. Original robot and pear-bodied drafts remain development history.

Original Blender project: `ArtSource/courier_assets.blend`. Reproducible asset script and installation evidence are in `ArtSource/README.md`.

Research: `docs/research/stumble-guys.md`. Design and full completion scope: `docs/design/game-design.md`. Release status: `docs/release/status.md`. This is in development and is not yet App Store ready. Local modes and a dedicated online race foundation are playable. `Backend/` contains the separately tested PostgreSQL/Fastify service for accounts, parties, cosmetics and events. The Unity client connects private lobby, garage and event screens to this service. The garage previews paints, headwear and backpacks on the 3D courier; owned appearance is carried into server allocations. Dedicated servers now authenticate match tickets, simulate races and settle results; a local allocator launches them. Production hosting, encrypted transport, latency handling and release QA remain unfinished. Local runs cannot grant online rewards.

Builds, test XML/logs and Unity caches are generated artifacts and excluded from git. No repository remote is configured; work is local on the 1 TB HermesData drive.

# Tumble Circuit

Original toy-robot obstacle-party game in Unity 6.0 LTS / URP. Working title; project directory `stumble_game`.

Open `Assets/Game/Scenes/Circuit.unity`, then press Play. The game bootstraps its home interface, course geometry, characters and match state at runtime. `Tumble Circuit → Prepare Project` imports/remaps the original FBX assets and configures the launch scene. `Tumble Circuit → Build macOS Playtest` creates the development app; `Export iOS` creates an Xcode project.

Controls: WASD/arrows or left stick to move, Space/controller A to jump and press again in air to dive, Shift/controller X to dash. Touch stick and jump/dash buttons are available. Race courses use ordered checkpoints and respawn; survival courses eliminate on falls. Local play supports up to 31 labeled bots. Practice, knockout and Grand Prix have separate result behavior.

Original Blender project: `ArtSource/courier_assets.blend`. Reproducible asset script and installation evidence are in `ArtSource/README.md`.

Research: `docs/research/stumble-guys.md`. Design and full completion scope: `docs/design/game-design.md`. Release status: `docs/release/status.md`. This is in development and is not yet App Store ready. Current playable modes are local; online multiplayer is still required. `Backend/` contains the separately tested PostgreSQL/Fastify service for accounts, parties, cosmetics and events. The Unity client now connects private lobby, garage and event screens to this service. Authoritative game-server integration and production hosting remain unfinished. Local runs cannot grant online rewards.

Builds, test XML/logs and Unity caches are generated artifacts and excluded from git. No repository remote is configured; work is local on the 1 TB HermesData drive.

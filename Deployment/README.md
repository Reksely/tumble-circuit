# Temporary Mac host and Linux migration

This deployment uses the existing Node 22.22.2+ API, PostgreSQL 16+ database and one headless Unity process per match. Two simultaneous matches use UDP 57770 and 57771. These files prepare service supervision and configuration; they do not establish that a phone can join from the internet. Complete the external-device connection check before distributing the beta.

## Network contract

| Service | Listener | Client-facing address |
| --- | --- | --- |
| API | `127.0.0.1:59435` TCP | Stable HTTPS origin, currently `https://tumble-api.korpi.ai` |
| PostgreSQL | Loopback only, currently port 58572 | Never public |
| Unity workers | `0.0.0.0:57770–57771` UDP | `TC_SERVER_HOST`, numeric public IPv4, same port numbers |

The HTTPS ingress exposes `/health` and `/v1/*`. `/internal/*` is reachable only through the local API listener by the allocator. The API and allocator use the same configured server authentication key. The mobile build contains only the public API URL; server keys, database URLs and signing keys never belong in Unity Resources or client binaries.

The current Unity transport passes the allocated host directly to `SetConnectionData`. Advertise a numeric IPv4, not a domain name. `TC_SERVER_BIND` chooses the local interface; `TC_SERVER_HOST` chooses the address sent to phones. A successful HTTPS health request does not prove UDP reachability. An ordinary HTTPS tunnel carries API requests only. Forward both UDP ports through the router to the Mac's reserved LAN address, or provide a UDP-capable route. Double NAT/CGNAT requires an actual reachable UDP relay or VPS; changing the advertised address alone cannot fix it.

Current Mac route values prepared on 2026-09-08: public IPv4 `70.49.32.47`, Mac LAN `192.168.2.21`, API tunnel config `/Users/alex/.cloudflared/tumble-circuit-beta.yml`. Router mapping, tunnel activation and phone tests are separate deployment actions. Update the external allocator env when the WAN address changes, then drain and restart workers. Reserve the Mac's LAN address in the router. Two workers mean two concurrent matches; bot fill does not add worker capacity.

The router mappings use 24-hour leases. `renew-udp.py` discovers the configured gateway's IGD control URL on each run, checks the entire requested range for conflicts, and renews only UDP ports 57770 through `57770 + capacity - 1`. It refuses another LAN client's mappings and logs `TC_UDP_PUBLIC_IP_CHANGED` without changing anything if the WAN address no longer matches the allocator. It never deletes mappings or resets the router. Example read-only check; add `--renew` to extend matching leases:

```sh
python3 Deployment/renew-udp.py --gateway 192.168.2.1 --client 192.168.2.21 --public-ip 70.49.32.47 --capacity 2
```

The optional `macos/ai.korpi.tumble-udp-renew.plist` runs renewal at login and every four hours. Install/load it only after checking its gateway/client/public-IP values and any Python external-volume permission prompt. A reboot or lost UPnP configuration can remove mappings earlier than lease expiry. Watch `udp-renew.error.log`; on a WAN change, update both allocator env and renewal agent arguments and drain/restart workers.

## Configuration and supervision

`config/*.env.example` contains placeholders only. Copy outside the checkout and set permissions 600. `service.mjs` parses the file without evaluating shell commands, validates the relevant role, then runs the existing compiled backend in the same process. Node's dotenv format supports quoted paths and JSON. [Node environment-file documentation](https://nodejs.org/download/release/latest-jod/docs/api/environment_variables.html).

Keep the API signing keys, server key and database data from the current beta when moving hosts. Generating new keys or starting with a blank database invalidates existing beta profiles/sessions. Generate independent random keys only for a new environment. Secrets must also be backed up separately in encrypted storage.

Mac files prepared outside Git:

- `/Users/alex/Library/Application Support/Tumble Circuit/api.env`
- `/Users/alex/Library/Application Support/Tumble Circuit/allocator.env`
- `/Users/alex/Library/LaunchAgents/ai.korpi.tumble-api.plist`
- `/Users/alex/Library/LaunchAgents/ai.korpi.tumble-allocator.plist`
- `/Users/alex/Library/LaunchAgents/ai.korpi.tumble-tunnel.plist`
- Logs in `/Users/alex/Library/Logs/Tumble Circuit/`, per-match logs in `matches/`.

The allocator plist sets `ProcessType` to `Interactive` because its child match workers serve players waiting to join. This avoids the default launchd CPU/I/O throttling; retain this setting when reinstalling the Mac service. Reload the allocator only after its match workers have exited, because stopping it terminates its children.

The repository `macos/` plists mirror those paths. They are LaunchAgents for the signed-in `alex` session. They restart after a crash or login; they do not run before login after a reboot. The external disk must be mounted. Keep the Mac awake while hosting. PostgreSQL requires its existing persistent service and volume; these agents do not create or replace that database service.

macOS may ask Node for permission to access the removable volume when launchd first runs it independently of Terminal/Codex. Approve that system prompt before retiring a working manual host. A process stalled in filesystem open with empty service logs can be waiting for this permission; it is not proof of a running API. Confirm `/health` after service activation. Do not change the macOS permission database directly.

Build the backend once with `npm ci` and `npm run build` in `Backend`. Check configuration without starting a service:

```sh
/opt/homebrew/opt/node@22/bin/node Deployment/service.mjs api '/Users/alex/Library/Application Support/Tumble Circuit/api.env' --check
/opt/homebrew/opt/node@22/bin/node Deployment/service.mjs allocator '/Users/alex/Library/Application Support/Tumble Circuit/allocator.env' --check
plutil -lint Deployment/macos/*.plist
```

Do not start a second API or allocator alongside the current manual processes. After active players have left and existing processes have stopped, load each agent once:

```sh
launchctl bootstrap "gui/$(id -u)" "$HOME/Library/LaunchAgents/ai.korpi.tumble-api.plist"
launchctl bootstrap "gui/$(id -u)" "$HOME/Library/LaunchAgents/ai.korpi.tumble-allocator.plist"
launchctl bootstrap "gui/$(id -u)" "$HOME/Library/LaunchAgents/ai.korpi.tumble-tunnel.plist"
```

Check each with `launchctl print gui/UID/ai.korpi.tumble-api` (substitute the actual UID). Use `bootout` before replacing an agent. Stopping the allocator stops its live match workers, so drain matches before updates. Restarting an API briefly interrupts requests but does not remove PostgreSQL profiles. Keep immutable server builds and point `TC_SERVER_BINARY` at the exact version paired with the current client protocol. Never overwrite an executable still serving a match.

## Linux VPS

Use an x86_64 Linux VPS supported by the installed Unity release and a **Linux x86_64 Dedicated Server build**, including its `_Data` directory and companion libraries. A Mac `.app` cannot run on Linux. The server build must define `UNITY_SERVER` (or be a development build); the server bootstrap is excluded from ordinary release clients. Export on the build machine, then copy the complete server output. Do not copy Mac `node_modules` to Linux.

Suggested persistent layout:

| Path | Contents |
| --- | --- |
| `/opt/tumble/releases/VERSION/` | Backend source/dist/migrations, Deployment files and immutable Linux server build |
| `/opt/tumble/current` | Symlink to active release |
| `/etc/tumble/api.env`, `/etc/tumble/allocator.env` | Secrets, owner `tumble`, mode 600 |
| `/var/lib/tumble` | Service user's home and writable Unity state |
| `/var/log/tumble/matches` | Worker logs |
| Separate persistent PostgreSQL volume | Profiles, wallets, purchases, seasons, events and sessions |

Install Node 22.22.2+, PostgreSQL and Unity server runtime dependencies for the chosen Linux distribution. Create a non-login `tumble` user with home `/var/lib/tumble`. Run `npm ci` and `npm run build` on Linux in the release's `Backend`, then optionally `npm prune --omit=dev`. Preserve `Backend/migrations`. Point the Linux allocator env at the Linux executable and `/var/log/tumble/matches`, bind `0.0.0.0` and advertise the VPS numeric public IPv4. Keep the API bound to loopback. Database port can become 5432; only `DATABASE_URL` needs to reflect it.

Install the two `linux/*.service` units into `/etc/systemd/system/` after substituting `/usr/bin/node` if needed. The API has read-only filesystem access; the allocator has writable state/log directories and systemd stops its Unity child processes with it. Validate on the VPS with:

```sh
node /opt/tumble/current/Deployment/service.mjs api /etc/tumble/api.env --check
node /opt/tumble/current/Deployment/service.mjs allocator /etc/tumble/allocator.env --check
sudo systemd-analyze verify /etc/systemd/system/tumble-api.service /etc/systemd/system/tumble-allocator.service
```

Run explicit migrations before the API starts:

```sh
sudo -u tumble node /opt/tumble/current/Deployment/service.mjs migrate /etc/tumble/api.env
sudo systemctl daemon-reload
sudo systemctl enable --now tumble-api.service tumble-allocator.service
```

For direct VPS HTTPS, adapt `config/Caddyfile.example` to the stable API domain, point its DNS to the VPS and allow TCP 80/443. Caddy obtains and renews HTTPS certificates for a correctly routed domain. If replacing a Cloudflare Tunnel CNAME, change that DNS record as part of the cutover; do not leave both targets active. [Caddy HTTPS setup](https://caddyserver.com/docs/quick-starts/https), [reverse-proxy routing](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy).

Allow UDP 57770–57771 in both the VPS provider firewall and OS firewall. Do not expose TCP 59435 or PostgreSQL. Keep SSH restricted to the administrator route. On a VPS, NAT forwarding is generally unnecessary if the public address reaches its network interface, but verify actual provider behavior. Watch services with `journalctl -u tumble-api -u tumble-allocator` and keep finite journal/log retention.

## Backups and migration cutover

`backup.mjs` creates a private, custom-format PostgreSQL dump with a `.partial` suffix until successful. It never passes credentials on the command line and does not delete older backups. Use a `pg_dump` client at least as new as the database major version. Configure `TC_PG_DUMP` to its absolute executable path if it is not on PATH:

```sh
node Deployment/backup.mjs '/absolute/private/api.env' '/absolute/private/backups'
```

Schedule this daily through the host's scheduler and keep an encrypted off-device copy. Keep database data on persistent storage and monitor disk space; these scripts do not enable a backup schedule automatically. Test restoration into a **separate empty database** with `pg_restore --no-owner --no-acl --exit-on-error`; supply credentials through a protected libpq service/pgpass file or environment, not command arguments. Check restored account/wallet counts and migration history before replacing the active database.

Migration sequence:

1. Prepare the VPS, matching Linux worker/client protocol, HTTPS ingress and firewall. Validate config and restore a rehearsal copy in an isolated database.
2. Schedule a short beta interruption. Drain active matches, stop the Mac allocator, and stop the API so there are no new writes.
3. Take a final dump and securely transfer it, along with the existing API signing keys/server key, to the VPS. Restore into the new empty database and run migrations. Do not copy transient active-match process state; old workers cannot be resumed from the database.
4. Start the VPS API and allocator. Change the existing public API domain to the VPS ingress. Keep the API origin unchanged in TestFlight builds. The allocator now advertises the VPS IPv4 for newly allocated matches.
5. From a phone on cellular, verify sign-in retains the profile, queue joins an actual live match, input works, results save, and leaving/requeueing starts a new match. A browser health check alone is insufficient.
6. Keep the old Mac database and release offline for rollback. If the VPS has accepted writes, preserve those writes before rolling back; do not simply reactivate a stale Mac database. Remove old UDP mappings/tunnel only after cutover is confirmed.

## Private beta limits

This is a small beta host, not a claim of completed operations. The allocator currently attempts each allocation once per process and lacks durable recovery for a worker crash after allocation. Stopping workers ends active games. The API uses in-memory rate limits with `trustProxy=false`; unauthenticated users behind the ingress share its IP allowance (guest creation is five per minute), while authenticated requests use player IDs. The Unity game transport currently has no configured public transport encryption. These limitations remain visible work for the wider release; neither HTTPS nor service supervision changes the game transport.

Focused local checks for these deployment files:

```sh
node --test Deployment/test/environment.test.mjs
node --check Deployment/service.mjs
node --check Deployment/backup.mjs
plutil -lint Deployment/macos/*.plist
```

Linux service boot, Caddy certificate provisioning, backup restore and off-network phone play must be verified on the actual target; local template checks do not substitute for those results.

Prepared-file checks on 2026-09-08: four environment-validation tests passed, both actual Mac role preflights passed, all three plists passed `plutil`, and script syntax checks passed. A real PostgreSQL backup was written to `/Volumes/HermesData/Unity/Backups/Tumble Circuit/tumble-2026-09-08T22-07-22-147Z.dump` with mode 600. `pg_restore --list` successfully read its 87 archive entries (93,285 bytes); restoration into a database was not performed. The preparatory step did not load or restart services.

Activation initially encountered the macOS Node removable-volume permission prompt. After the owner allowed access, the API and allocator were handed over to LaunchAgents (PIDs 30741 and 30743 at verification time); the tunnel agent remained running (22476). Public HTTPS `/health` returned `status: ok`. A new private verification match launched Unity PID 31836 from the allocator, bound `*:57770` and advertised `udp://70.49.32.47:57770`. This verifies worker startup/listening, not a cellular client's UDP connection. Cold startup exceeded the initial 45-second check window before reaching playing state. The manual fallback processes are stopped.

UDP renewal's three focused tests passed; actual IGD discovery, mapping checks and renewal succeeded. The four-hour renewal LaunchAgent is loaded and its first run exited 0 using the already-authorized `/opt/homebrew/bin/python3.11`. That run renewed the 24-hour lease through `2026-09-09T22:25:16Z`. Future lease state belongs in the runtime log, not this dated record. Xcode's separate Python initially lacked removable-volume access; the installed agent no longer uses it.

The Linux dedicated server export completed on 2026-09-08 with zero build errors at `Builds/LinuxServer/TumbleCircuitServer`. The executable is ELF x86_64; deploy its entire containing directory. This is a successful cross-build, not evidence of a Linux runtime or cellular gameplay test.

At 22:53 UTC the allocator was moved to `Builds/servers/20260908-beta-feedback/Tumble Circuit.app/Contents/MacOS/Tumble Circuit` after zero active memberships and no workers were confirmed. This compatible protocol-12 build adds the verified respawn input reset. A fresh private match spawned worker PID 71576 and reached `TC_SERVER_READY`/`TC_SERVER_RACE_STARTED`; its endpoint was `udp://70.49.32.47:57770`. The match finished and test membership was released. Rebuild Linux from this checkpoint before migration, since its earlier export predates the motor fix.

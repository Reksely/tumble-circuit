# Parcel Panic Endless

The player can start alone or add bots from the lobby mode hub. Private parties can select Endless in route settings, with one Parcel Panic arena, configurable bot fill and abilities. The final survivor continues playing until falling. Each player's survival clock freezes on elimination; the final board ranks completed runs by survival time, with stable slot order for simultaneous falls. Forfeits rank below completed runs and cannot win. Local personal bests persist on this device; private matches do not award online currency.

The fixed Blender-authored pond arena and rounded block assets remain. Waves repeat the six readable formation families, preserve an accessible route, and accelerate toward 12 units/second. The spacing ramp settles at 2.8 seconds. The schedule has no 128-wave cap and computes the active neighborhood directly, including after reconnect. Only at most three waves are retained; elapsed run length does not increase scene object count or scheduling work.

Protocol v6 carries 32-bit block identifiers and 32-bit survival centiseconds in Endless only. Other modes retain their compact wave and score encoding. Endless has no race finish-order payload; a complete 32-player snapshot with three waves stays within 1,200 bytes. Client/server builds must match. Only the authoritative simulation records falls and survival times; clients render snapshots and send ordinary movement input.

## References and interpretation

Read the official [console update](https://www.stumbleguys.com/news/the-speed-of-stumbling) in the browser. Its Endless section describes Laser Tracer and Rush Hour continuing until the last player falls, and a changing sky. The official [Laser Tracer Endless announcement](https://www.stumbleguys.com/ko/news/laser-tracer-endless) describes tracking survival time and personal bests. These establish the endurance-mode behavior used here, rather than claiming an exact specification for every Block Dash release. The [known-issues article](https://stumbleguys.helpshift.com/hc/en/4-stumble-guys/faq/29-known-issues/?han=1&hpn=1&p=web%2F1000) confirms Block Dash Endless's move from wave display to a timer in version 0.73. Our HUD displays both survival time and wave number.

Speed values, formation schedule and visual setting are our own design. This pass does not implement Legendary or Battle Dash, shared survival record leaderboards, or a changing day/night sky. Those remain part of the broader feature/art work.

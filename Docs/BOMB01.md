# BOMB01 — free-fall arcade secondary

2026-12-05 | BOMB02 playtested: user reports near-completion of M04 including the optional objective, enjoyable combat and understandable failures. BOMB03 adds another modest player-side tuning pass; local review pending. User dislikes the feel of JDAM09; test a separate fictional unguided bomb in saved M04 without changing any target HP, ship patrols, station timing, flight controls, or AAM/NURS. JDAM09 stays in code and sandbox. No physics/real ordnance model.

## Local playtest

Apply patch; open the saved M04 scene, Play/W. RMB releases a single bomb (no lock). Before Play, enable `Use Guided Bomb For Review` on the `M04ShipTrial` component to compare the original JDAM09. No scene installer. During Play, BOMB01 runtime component exposes provisional tuning in Inspector.

- Heavy placeholder shell + tail fins, no exhaust/trail, monotone falling game-animation clip. Forward visual displacement scales with current flight speed (small cruise, greater boost, smaller maneuver). Signed lateral game offset samples actual yaw change when dropped. No post-release correction or target following.
- Four thin amber arms on actual authored mesh/river surface; nominal straight-flight position calculated from same clip excluding lateral offset. Marker moves with current heading/speed but does not show side throw. Dim when reloading. Solid targets/rocks can intercept before nominal surface contact.
- Provisional game tuning: .9 s visual fall reference; .648 forward offset scale (+20% from .54 in BOMB02; applies to cruise, boost and maneuver; lateral offset unchanged); 10-unit side offset at normalized full turn, scaled with flight speed; 1 round, 5 s reload, 3 damage, radius 9.6 (+20% from 8). Existing ground-domain receivers and pooled terrain explosion feedback. No changes to HP: tank/boat 3, Bastion 6. Shared blast deduplicates targets. No crew/barracks damage. Water surface is the existing M04 Y=-16; no new water FX.
- M04 encounter owns movement and reset: after target transforms sync, tick bomb; pause skips ticking; retry/defeat cancel outstanding bomb; reset reload and counters. No delayed damage after expiry or off-map disappearance.

## Acceptance

Compare cruise, boost, S maneuver, left/right turns and quick return to straight flight. Cross should be readable on land/water, accurate in straight flight; side discrepancy while turning is deliberate and should remain modest. Check moving/stationary tank hits, crew return, boat hits/water misses, Bastion damage, R during drop/after hit, Tab while airborne, defeat and Skip Takeoff. Assess weight and rhythm before tuning radius/cooldown or mission timer. BOMB02 feel/playtest positive; BOMB03 local verification pending. Enemy tuning, damage, reload and fall duration unchanged. Full optional lifecycle, final bomb art/audio and new mission ideas are not implemented.

# M05 MORAY06 — pursuit and commit experiment

2026-12-08 | Master baseline `40b1b28d43760488c7d73286e67aed3982950734`. User playtest confirms sustained pressure (including defeat during relaxed play). Provisionally retain; remaining coast/retry/standalone regression checks not reported. A deliberate air-target-first run took about 60s with Moray still alive. Next [LAUNCH01](M05_LAUNCH01.md) timing review before adding the second wave.

User observed after MORAY05: Moray catch up to the edge of attack range, then stop to surface while Lynx continues toward the bombers. Faster submerged travel alone did not keep them involved. Test this with the existing 3+3+4 wave before expanding it.

- M05 Inspector defaults: hunt speed ratio 1.75 (122.5u/s at 70 cruise), yaw 440 deg/s, attack commit range 80u. Effective settings logged on Begin. Master scene does not contain serialized MORAY05 speed/yaw keys; if a local scene was saved with old values, set the two Inspector values explicitly. No rebake or installer.
- Existing outer engagement radius (165u default), minimum surface distance (45u), separation, cooldown, reveal, rounds, HP and surface/dive animation unchanged. Commit requires the current distance inside the inner annulus and the estimated launch position inside the outer radius. Prediction uses current forward speed and the existing rise-to-launch beat (2.6s); no future input or perfect prediction. No change after commit.
- While submerged, the desired point follows the projected position plus a stable per-slot offset (four diagonals, radius 75% of the inner range, 60u by default). No per-frame RNG. Actual movement continues through existing water, coast, operation bounds and separation checks. Wait over land as before. Continuous boost may still outrun the units; desired positions may be blocked by coastline. Test this rather than assume it is solved.
- SUB10 sandbox still uses its original bounded hunt, range and movement. M05 timer unchanged. No M01–M04 changes.

## Local acceptance

Apply/check patch and compile. Start After Atlas, R; confirm MORAY06 log shows expected effective speed, yaw, commit and outer radius. Observe Tab during fighter combat and a long bomber pursuit; after catching up Moray should no longer immediately surface at 165u. Check that they still get valid surface windows and can be destroyed with BOMB03, especially in tight turns or near coast; test land wait, no duplicates, retry and unchanged SUB10. Do not equate stricter commit with more actual attacks until playtested. If they rarely surface, revisit the inner annulus and projected-distance gate before increasing speed again.

# Moray — SUB10 accepted sandbox baseline

2026-12-08 | User accepts Good Enough for M05 combined testing. Individual threat is intentionally modest; do not tune in isolation. M05 integration is now available in [MORAY02](M05_MORAY02.md); sandbox tuning and behavior remain unchanged.

## Current playable sandbox

Open saved `Assets/_Project/Scenes/Sandboxes/MorayFlightSandbox.unity`, or `AirCombat.MorayFlightSandboxAuthoring.OpenOrCreate()` in Edit Mode (never regenerate existing scene). Lynx, standard flight/camera/HUD, Gauss LMB, BOMB03 RMB, R retry. Three Moray have separate bounded areas, hidden patrol/hunt, spacing and staggered cooldown, and a surfaced ground-domain damage window. Hidden hull absent, no hitbox; muted hollow radar glyph; surfaced red ground-defense contact/ring. Underwater silhouette is deliberately disabled in this gameplay sandbox. Radar contact remains range-limited.

Current provisional Inspector baseline: area 370, hidden hunt 32 / patrol 19, cue range 165, minimum surface distance 45, base cooldown 6.5 s from dive, stagger .75 s, spacing 40, HP 3. SUB10 has independent `MoraySandboxRoundTuning` starting with the Barracuda arcade values; preserve existing code/Inspector. Separate live round, accepted eased SUB07 launch presentation, limited in-game correction, swept hit/damage, retry cleanup, flight/weapon stop on defeat. Launched rounds survive boat death. No shared Barracuda/Mantis retuning. These are fictional game settings, not physical modeling.

Surface cycle: rise 1.25 s, settle .35 s, cover .65 s, wait .35 s, launch, exposed 2.5 s, close .75 s, pause .25 s, dive 1.35 s. Independent Moray render art/round retained. No foam/wake polish yet.

## Art comparison retained

`MoraySandbox` is the separate SUB08 visual review; F9 cycle, F10 static surface/submerged toggle, F6 scale, F7 rotate idle, F8 sea, R reset. The rejected fading footprint overlay remains there for possible A/B comparison, not in MorayFlightSandbox. `MorayAuthoring.Rebuild()` refreshes existing hull/lids/round assets; open via `MorayAuthoring.OpenOrCreate()` after compile using Editor delayCall. No rebake needed in ordinary gameplay review. Existing accepted model/livery remain untouched.

## Next

Combine with Harrier waves and carrier pressure in M05, then decide numbers and balance. Candidate final friendly escort event: remaining Moray prioritize friendly special aircraft as an abstract game encounter; not implemented. Tactical map support and production water polish deferred. Local SUB10 user acceptance is not a full automated regression; verify retry, hits, defeat, radar and surfaced damage after integration.

Historical SUB01–10 atom chronology: https://github.com/elkranio/air-combat/blob/60cde2706fa14843683f344c91228f4e1f7eb416/Docs/MORAY.md

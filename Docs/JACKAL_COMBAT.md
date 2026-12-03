# JACKAL06 — arcade gun-pass sandbox

Jackal V5 appearance accepted by user. First combat pass, pending Unity playtest. Use **Air Combat > Sandbox > Jackal - Install JACKAL06 (1 aircraft)**, or the 2/3 aircraft variants. All select existing CombatSandbox mode 10 and preserve the existing player (Kestrel/AC01+AAM), scene geometry and other mode IDs. R resets. Count and exclusive settings are exposed on CombatSandboxEncounter.

Independent approach / prepare / strafe / breakaway / reposition loops; no special Viper counterturn, no immunity. 8 HP, speeds 95/55/105, 0.7 s visible cyan warning, up to 1.5 s of gunfire at 16 rounds/s, 6 s individual recovery. A group has staggered initial positions/eligibility and a 0.9 s minimum interval between attack preparations (not a group tactical AI). Close range, poor alignment or boundary may abort a pass. Single Jackal can remain vulnerable when pursued. Dedicated runtime arcade tracers, nose flash, and projectile list; no shared weapon asset or data changes. Fired rounds persist after shooter death, but clear on R/defeat. No campaign integration.

Check warning before first shot, readability, burst length, evasion, pursuit, repeat passes, boundary, 1/2/3 difficulty, R and defeat, and existing Viper mode. All tuning provisional; compilation and visual behavior require Unity validation.

## JACKAL07 — tracer readability

User playtest: JACKAL06 behavior provisionally accepted against three aircraft. Tracers are too thin on the sand background. Increase Jackal-only tracer width from 0.23 to 0.40 and segment length from 6 to 8, with a warm bright core inside the existing red line. The core is a child renderer and shares the round cleanup; muzzle flash keeps its original material. Existing scene count stays three. No changes to projectile lifetime, hit tests, speed, damage, firing cadence, spread, AI or other weapons. Visual acceptance pending local Play Mode.

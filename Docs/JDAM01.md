# JDAM — arcade guided ground weapon

Current sandbox baseline: JDAM05 tuning, CLEAN-JDAM07 HUD. Open CombatSandbox and select mode 11 (Jdam), or Air Combat > Sandbox > JDAM. AC01 + JDAM; three passive deployed Pickets, two warehouses, one control building. R resets all targets, ammunition, locks, projectiles and effects. No campaign integration yet.

Hover a visible target at any flight speed. The S maneuver requirement was rejected in favor of release-angle consequences. Acquisition 0.5 s, partial/full grace 0.5/1 s, horizontal range 195, one round, RMB fresh press, 5 s rearm, damage 3. No release gate based on heading. Range loss clears lock; offscreen grace does not permit offscreen release. Dedicated launcher/settings/projectile; actual contact with ground receiver, rock or terrain decides the outcome. The accepted fictional drop/glide animation replaces the rejected spline. Existing flight tuning is unchanged by cleanup.

JDAM06's blinking bad-approach warning worked but encouraged staring at the HUD instead of the battlefield. CLEAN-JDAM07 removes the warning and its prediction loop; ordinary lock frame and progress remain. Practice in a future optional virtual range rather than add mandatory prompts. Do not change NURS/AAM settings. Next: mission integration on placeholders, not projectile polish.

Regression: lock at cruise/boost, grace, switching targets, range, release, actual impact or miss, cooldown, R during flight/after kill and unchanged AAM/NURS modes. Unity validation after cleanup pending.

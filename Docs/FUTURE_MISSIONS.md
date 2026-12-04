# Trident Elite — parked mission concepts

2026-12-04 | User's idea dump. Design only, not implemented or scheduled. Finish M04 and GAMEPAD01 first. Preserve these concepts without expanding the current scope.

## Airshow (possible M05)

**Player fantasy:** public demonstration to boost civilian morale, interrupted by an unexpected attack. Begin in a genuinely peaceful show, not a disguised combat mission from the first second.

- Fly a demonstration routine using the existing arcade flight vocabulary: boost, slow maneuvering, direction changes and slalom. Holographic gates or markers are a candidate for readable challenges; do not assume loops, rolls or other new flight axes are needed. Prototype whether the existing controls can support a fun routine before committing to a course.
- Temporary exhibition loadout: RMB emits colored smoke in the faction's colors; crowd cheers for successful displays. LMB uses a harmless exhibition launcher with a similar game feel to the early unused Gauss weapon. Exact visual prop (harpoon or alternative) TBD. Moving balloons burst into confetti. No combat effects during the show.
- Balloon challenge is the optional objective, encountered **before** the primary combat objective. Player may miss, leave balloons or fail the time/accuracy criterion and still progress normally. Choose time, accuracy or both after testing; exact targets and thresholds TBD. No mandatory perfect show.
- At an authored event, an enemy attack interrupts the show. The player approaches the previously discussed large friendly airborne service transport from behind, with an assisted entry sequence conceptually like the runway landing interaction. Inside, replace the show loadout with the combat loadout. An authored drop/release animation lets Lynx fall away and recover to normal playable flight altitude, then normal controls resume.
- Primary objective: defeat the attacking enemy group. Show score and combat outcome remain independent. Aircraft, attack composition, landing/debrief policy and timing TBD. No permanent AI wingmen required.

**Suggested prototypes, not commitments:** (1) small gate course and noncombat balloon scoring; (2) colored smoke/confetti/crowd feedback; (3) transport rendezvous, assisted docking and drop-out as an isolated visual test; (4) phased mission lifecycle and combat. Reuse airborne service platform elsewhere if the interaction feels good. Prefer a brief show and a clear interruption over a long compulsory tutorial on retries.

## Transport escort (mission number TBD)

**Player fantasy:** protect a single friendly transport on an authored flight until it lands at a Trident airfield. Player is the active defender, not a passenger watching allied AI resolve the encounter.

- Player loadout: AC01 autocannon on LMB; fictional protective flare/decoy ability on RMB instead of a secondary offensive weapon. Do not treat this as a simulation of actual countermeasure effectiveness.
- Periodic enemy fighter encounters interrupt the route. Player can move away from transport to engage; enemies may turn their attention toward the player. Keep threats readable and give the player agency rather than allowing unavoidable random losses.
- Occasionally a scripted incoming-threat event calls the player back to the transport. Successful use of the protective ability resolves that event with a visible decoy effect. Use abstract game-event eligibility and a readable cue, not real-world missile/countermeasure calculations.
- Transport has multiple HP and can survive mistakes. No one-hit failure by default. Landing successfully resolves the primary objective. Player loss or transport loss are failure candidates; exact final policy, transport type, route, wave schedule, health, ability charges/cooldown and optional objective are TBD.

**Suggested prototypes, not commitments:** (1) authored transport flight and landing, health feedback and reset; (2) fighter encounters and clear focus/return cues; (3) isolated protective-ability story event with readable feedback; (4) full escort playtest. Avoid unpredictable ally failure, forced formation keeping or continuous babysitting. The interesting decision is when to leave and when to return, not flying at an exact distance indefinitely.

## Shared design opportunities

Airshow introduces unusual uses for existing controls, a peaceful-to-combat contrast and the reusable airborne service transport. Escort introduces a defensive secondary slot and a priority-switching rhythm. Keep both in the backlog until current M04 work and controller experiments finish. Neither mission number nor shared transport identity is locked.

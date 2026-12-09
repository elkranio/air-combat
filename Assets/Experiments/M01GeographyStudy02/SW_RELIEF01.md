# F / SW relief 01

2026-12-09 | Base `6c6be309`. F is the working geography, not final art. User and ChatGPT own sector composition. Start with SW (X -1040..-240, Z -1160..-360); keep the other three test sectors and remaining country at macro geography only. The existing four sectors are a pilot, not a division of the entire mission.

## Global height budget

Cruise Y78; former F cap Y62 leaves only 16 units to the aircraft reference point. New terrain cap Y36 gives at least 42 units to that point (not belly clearance). Floor Y-12. Preserve the raw F stamps and topology parameters. Apply a continuous exponential shoulder to the final sum of global, local and transition contributions above Y18, approaching Y36 with unit derivative at the knee. Deep negative values below Y-6 similarly approach Y-12. Clamp defensively, then apply existing ground pads. D/E have no opt-in and retain their prior clamp. No change to existing collision cliffs, terrain height data, map, camera, light or materials. Lower hills are not necessarily safe for all future props; review before adding them.

## Local SW art draft

Hand-authored additive features in `Drafts/F/SW.json`: broken west ridge, northwest/north drainage hollow, northeast shoulder, southwest hollow, southeast knoll and lower shoulder. Four targeted density regions at 14–15 units; the global spacing remains 22. Existing airfield/structure masks and 90-unit sector feather remain authoritative. The runway and approach need clear open land. The shapes are provisional deltas, not exact final elevations; pad masks may suppress them. The northern hollow feathers into the unchanged global geography; a dedicated seam pass is deferred. No new trees, props or roads.

## Apply and review

In one saved scene in Edit Mode, compile, then `M01GeographyStudy02.GeographyAuthoring.BakeGeography("F")` (refreshes the applied global plan), followed by `M01GeographyStudy02.GeographyAuthoring.BakeSector("F","SW")` (reads the edited local draft). This is the one intentional full F bake to change the height budget; future local iterations use only BakeSector. Do not edit the applied snapshot by hand. D/E and production scenes are untouched. Frame SW in Scene View with `M01GeographyStudy02.SectorOverlay.Frame("SW")` if needed.

Review takeoff, west ridge, southwest hollow and southeast knoll in flight, plus north/east sector boundaries. Check actual baked min/max, no holes, no floating runway or objects, no clipped aircraft at hills. Compare against Locked for face scale, shape diversity and legibility. The intended caps follow analytically from the mapping and pad weights, not a measurement of a Unity bake. Compile, bake, scene appearance and performance are unverified until local testing. Existing F geometry statistics in README refer to the prior Codex bake. Do not integrate into production before visual approval and gameplay-height audit.

# SCENES01 — scene and menu organization

- `Assets/_Project/Scenes/Missions/`: M01–M05.
- `Assets/_Project/Scenes/Sandboxes/`: 10 retained sandbox scenes after CLEAN-04 (including GaussSandbox).
- `Assets/_Project/ArtLab/`: existing technical visual lab stays where it is. ThirdParty demos remain untouched.

- `Assets/Experiments/`: independent visual packages, including the three airfield studies. See [visual experiments](EXPERIMENTS.md).

Scene filenames and GUIDs are unchanged. Move a scene and its `.meta` together. Existing scene contents, prefabs, gameplay and build enable flags are unchanged. Open saved scenes directly in the Project window. Never recreate an authored scene simply to open it.

## Air Combat menu

- `Sandbox/Flight`: Airshow and Atlas.
- `Sandbox/Combat`: existing Jackal, JDAM and Viper mode setup commands (they save CombatSandbox, as before).
- `Sandbox/Art`: Bulwark and carrier family reviews; `Carrier/M05 Launch Timing (LAUNCH01)` creates the new M05CarrierLaunchSandbox once, then opens it on subsequent calls. Existing saved scenes are preserved.
- `Authoring/Bulwark`, `Authoring/Carrier`, `Authoring/Atlas`: model rebuilding and DC11 setup.
- `Authoring/Legacy`: historical one-time sandbox and mission authoring commands. Keep methods available, but do not rerun installers as part of normal testing.
- `Missions`: map baking and shared settings audit. `Tools`: asset audits.

Existing regression runner: `bash Tools/Unity/Regression/run.sh --build-player`. Its scene paths are updated; run after Unity reimports. No test result is asserted by the migration.

The completed SCENES01 and EXPERIMENTS01 migration scripts are archived in `Tools/Archive/Unity/` for historical reference only. Do not rerun them as part of normal development. Keep the regression runner in `Tools/Unity/Regression/`.

## CLEAN-04 — retired visual reviews (2026-12-07)

Removed saved scenes and their metas: CarrierSandbox, BulwarkSandbox, DC03VisualSandbox, DC03RefinedSandbox, DC07VtolSandbox, DC07VtolCarrierSandbox, DC07VtolLiftSandbox, JackalVisualSandbox and ViperVisualSandbox. Their earlier documentation is historical; the seven scene-only menu entries are retired, while callable legacy builders and model rebuild commands are retained. Do not regenerate the retired scenes in normal development.

Retain AirshowSandbox, AtlasSandbox, BulwarkDamageSandbox, BulwarkScenicSandbox, BulwarkSequenceSandbox, CarrierComparisonSandbox, CombatSandbox, DC03SeparationSandbox, GaussSandbox and OperationsSandbox. Use the existing M05 F4/F5/F10 reviews for cinematic work; GaussSandbox for weapon iteration. The next gameplay atom extends the accepted Gauss test with longer visual art and moving non-firing targets; this cleanup does not change it.

No prefab, mesh, material, mission, shared gameplay script, regression runner or Build Settings modification. CLEAN-04 checks tracked textual references by scene name and GUID before removal; this is not a proof about arbitrary dynamically computed paths or binary serialized references. Local Unity reimport/compile and opening retained scenes are required after removal.

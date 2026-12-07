# SCENES01 — scene and menu organization

- `Assets/_Project/Scenes/Missions/`: M01–M05.
- `Assets/_Project/Scenes/Sandboxes/`: 16 saved sandbox scenes, including DC03SeparationSandbox, visual studies and OperationsSandbox.
- `Assets/_Project/ArtLab/`: existing technical visual lab stays where it is. ThirdParty demos remain untouched.

- `Assets/Experiments/`: independent visual packages, including the three airfield studies. See [visual experiments](EXPERIMENTS.md).

Scene filenames and GUIDs are unchanged. Move a scene and its `.meta` together. Existing scene contents, prefabs, gameplay and build enable flags are unchanged. Open saved scenes directly in the Project window. Never recreate an authored scene simply to open it.

## Air Combat menu

- `Sandbox/Flight`: Airshow and Atlas.
- `Sandbox/Combat`: existing Jackal, JDAM and Viper mode setup commands (they save CombatSandbox, as before).
- `Sandbox/Art`: Bulwark and carrier family reviews.
- `Authoring/Bulwark`, `Authoring/Carrier`, `Authoring/Atlas`: model rebuilding and DC11 setup.
- `Authoring/Legacy`: historical one-time sandbox and mission authoring commands. Keep methods available, but do not rerun installers as part of normal testing.
- `Missions`: map baking and shared settings audit. `Tools`: asset audits.

Existing regression runner: `bash Tools/Unity/Regression/run.sh --build-player`. Its scene paths are updated; run after Unity reimports. No test result is asserted by the migration.

The completed SCENES01 and EXPERIMENTS01 migration scripts are archived in `Tools/Archive/Unity/` for historical reference only. Do not rerun them as part of normal development. Keep the regression runner in `Tools/Unity/Regression/`.

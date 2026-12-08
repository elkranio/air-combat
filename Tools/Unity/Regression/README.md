# ARCH01 regression

Run from the repository root in Git Bash on Windows with the Unity Editor version from `ProjectSettings/ProjectVersion.txt` installed.

```bash
bash Tools/Unity/Regression/run.sh
```

Add `--build-player` to also build the Windows Player for the scenes enabled in the snapshot's Build Settings. Set `UNITY_EDITOR` to the full path to `Unity.exe` if it is installed outside the default Unity Hub directory.

```bash
UNITY_EDITOR='D:/Unity/6000.6.10f1/Editor/Unity.exe' \
  bash Tools/Unity/Regression/run.sh --build-player
```

The runner copies the current Git worktree inputs, including local non-ignored assets, into a new Unity project under `Library/Regression/arch01.*/project`. A clean worktree is suitable for a revision-level baseline. The regression scripts are imported only in this copy. Unity imports the project on the first invocation. The runner deletes the disposable copy on exit. Use `--keep-project` to retain it for diagnosis. The neighboring `results` directory always remains with process logs, the tested HEAD and worktree status.

| Output | Coverage |
|---|---|
| `play.log` | 20 scenarios across M01–M05, AtlasSandbox, all 12 CombatSandbox modes, AirshowSandbox and OperationsSandbox. Covers retry, flight and Atlas handback, weapon ownership, map, M05 QA replay, damage FX, M02 cargo/convoy and M04 station actors. Includes radar terrain, assisted landing and JDAM sampling. |
| `editor.log` | Dependency and reachability audits, shared mission authoring audits, Jackal/JDAM/Viper save and repeat-save contracts, and duplicate-encounter rejection. The deliberate invalid inputs produce error-level messages. `F02-*.unity` are scene snapshots from the disposable checks. |
| `render-profiles.log` | Shared production URP and MSAA 4x: all quality tiers, neutral host, additive and standalone working airfield, ArtLab, M01–M05, CombatSandbox and editor quality restoration. Historical override results are not a new verification. |
| `player.log` | Optional standalone Windows build and build summary. |

The suite uses controlled time steps and calls the handlers behind focus-dependent controls. Editor audits can report content findings alongside successful smoke checks. Manual coverage includes keyboard focus, visual appearance, audio playback, full sorties, the optional fresh Viper projectile bake, render output on target hardware and running the built Player. The audit and decisions are in [ARCH01](../../../Docs/ARCH01_CODE_QUALITY.md).

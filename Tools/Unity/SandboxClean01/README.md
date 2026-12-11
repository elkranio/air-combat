# SANDBOX_CLEAN01 — retire intermediate terrain scenes only

First pass: 22 obsolete review scenes and three scene-specific M01 maps, with their original metas. The exact Git blobs are recorded in prepare.py. Do not remove any shared art, prefabs, sources, runtime or editor scripts in this pass. Retain the accepted RIDGE and WALL08J, the active M01 mountain/cloud workbenches, Rock05C/Rock06 references and gameplay labs. Old one-shot authoring menus remain historical reproduction code, not active workflows; invoking them may recreate retired scenes. A subsequent menu/tool cleanup needs its own shared-code dependency audit.

Run only after any concurrent Codex/Unity work is done. Open a retained clean saved scene in the connected editor in idle Edit Mode (e.g. CombatSandbox). From the repository root:

```bash
python Tools/Geometry/Wall08J/lock_reference.py verify
python Tools/Unity/SandboxClean01/prepare.py
unity recompile
unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.SandboxClean01Authoring.Apply();'
python Tools/Geometry/Wall08J/lock_reference.py verify
```

Prepare checks the reviewed Git blob IDs, working tree status, retained textual GUID and name references and writes a local authorization. Unity independently checks the exact whitelist, fresh hashes, actual imported asset dependencies and Build Settings. `Validate()` performs the Unity audit without deleting. Any blocker stops the pass rather than broadening its scope. The cleanup copies exact file and meta bytes to Library/TridentElite/SandboxClean01 before deletion; it attempts rollback on failure. The logged pre-cleanup Git commit is the durable recovery source; do not restore obsolete scenes into a working production checkout for review. No automatic commit, push or scene save. Reopen a retained saved scene after imports and inspect git status. No local Unity compile, import, regression or build claimed by the patch itself.

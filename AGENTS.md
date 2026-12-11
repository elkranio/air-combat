# Repository instructions

## Context budget — mandatory
- L0/L1 startup: read only AGENTS.md + HANDOFF.md, once. Aim for <=8 KiB combined on disk and 3–5k tokens of initial task context including targeted excerpts; these are working budgets, not platform limits. Do not load repo/docs/history recursively or follow every link.
- L2: read only the section/code needed for the task. Discover paths, sizes and headings first; fetch ranges or search exact symbols. README is an optional index, not startup reading. Prefer current saved scene/code and approved contracts over remembered or historical values.
- L3: future ideas, rejected iterations, old logs and [archive](Docs/Archive/README.md) are cold storage. Open a specific item only if requested or needed to resolve the current task. SVG, JSON, base64, geometry, Unity YAML, screenshots and other raw resources stay in their own files; link to them, don't paste them into handoffs/docs or dump them into chat. Process large inputs outside the conversation and return compact findings or selected ranges; filter tool results before emitting them.
- Update HANDOFF in place after accepted work: current state, unresolved risks, exact next step and relevant links. Replace superseded notes instead of accumulating chronology; archive valuable history in Git. Keep global rules here, local rules in topic docs, future ideas in backlog. Never remove a lock, an approved asset, or a required integration contract to save context.
- Chat memory is not a second project database. Do not proactively reconstruct old chats or unrelated projects. At startup, use the repo as source of truth; retrieve prior discussion only when the current request needs it.

## Unity workflow
- Use installed unity-pipeline skill and relevant references. Verify target editor/project, clean saved scene, imports and compile. No second Unity process or silent save/discard of unrelated edits.
- Deliver actual patches/scripts; prefer Git Bash chaining git apply --check, git apply, unity recompile and specific CLI authoring invocation with &&. Public static entry points and menu fallback. Inspect command/Console results. Distinguish applicability, compile, installer, topology, visual acceptance and profiling. State unavailable tools and unrun tests.
- Open saved scenes, never regenerate to resume. After removal of dependencies refresh/compile and reopen retained scene before saving. Editor cheats scene-local/editor-only; resolve actual active enabled player in Edit Mode rather than runtime isActiveAndEnabled. Validate NoClip in actual collision path. Bake only after geometry changes; verify saved map and runtime cache, never bake during flight.
- Full regression: bash Tools/Unity/Regression/run.sh --build-player; coordinate editor shutdown if necessary.

## Art and architecture
- Shared production URP (Assets/_Project/Settings/ArcadeCombat_URP.asset), scene-local light/fog/volume; no local pipeline override. Fixed north-up camera, Phase 01 green/white art. Preserve accepted references, GUIDs and shared dependencies.
- Campaign in Scenes/Missions; review in Scenes/Sandboxes or Scenes/Polish; integrated tools in Editor, reusable art/prefabs in Art/Prefabs. Standalone studies under Assets/Experiments/<StudyName>/, independent namespaces/assemblies. Preserve .meta files; don't add review scenes to build. [Scene contract](Docs/SCENE_LAYOUT.md) when moving assets.

## Terrain guardrails
- WALL08J permanently immutable: never edit/move/delete/regenerate/resave its saved sandbox, native mesh, baked text, GUIDs or live dependencies. [CLIFF_LOCK01](Docs/CLIFF_LOCK01.md) for WALL/lock implementation or shared collision questions. Verify python Tools/Geometry/Wall08J/lock_reference.py verify before/after terrain changes. Do not bypass guards or change hashes. Historical checkpoint WALL08J_APPROVED_PRE_CLEANUP.
- Green separators separate: accepted RIDGE baseline read-only; derive independent assets, not recolored WALL. Preserve original CL06/F banks and campaign until approved promotion. Author closed exterior, one authoritative visual/collision/projectile/radar geometry, Y78 barrier, actual clear routes, robust topology and reproducible generation. Separate ground/forest/mountain contracts. No mandatory plateau props, repeated stamped cuts or artificial lid. Canyon routes parked until Phase 02.
- M01: current handoff and [route contract](Docs/M01_RIDGE_LAYOUT_CORRECT01.md); never restart rejected north-running chain. PROD05 only after art/layout acceptance, PROD06 regression/profile.

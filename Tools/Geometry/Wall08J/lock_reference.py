"""WALL08J immutable reference: prepare a bounded Unity cleanup or verify the lock.
No external Python deps, no Git reset/clean/commit/push, no asset deletion here.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
BASE = '39bedfcbd26e39d1f56afadc1c67e193c7d4b436'
TAG = 'WALL08J_APPROVED_PRE_CLEANUP'
SCENES = 'Assets/_Project/Scenes/Sandboxes/'
EDITOR = 'Assets/_Project/Editor/'
ART = 'Assets/_Project/Art/Environment/'
SCRIPTS = 'Assets/_Project/Scripts/Scenes/'
J_SCENE = SCENES + 'Wall08JFullMassifSandbox.unity'
J_FOLDER = ART + 'Wall08JFullMassif'
J_MESH = J_FOLDER + '/WALL08J_FullMassif_Exterior.asset'
J_TEXT = EDITOR + 'Wall08JFullMassifGeometry.txt'
ROOF_FOLDER = ART + 'Wall06DPlateauRamp'
ROOF_MAT = ROOF_FOLDER + '/WALL06D_Plateau.mat'
PINNED = {
    J_SCENE: 'd4f90b30f30793cde983e450e8c955cbb13a834f',
    J_SCENE + '.meta': 'afff924fe4d76c136c07d2b3fe5470f9d2d17120',
    J_MESH: 'fcc2f73ed5bb61a42ab593b54b28344e9c05b4f7',
    J_MESH + '.meta': '9243f7bd7a3ac4fd23f477c3b07d044c1072cec5',
    J_TEXT: '275884de4d369fda1acaaa0395bd364cb5764863',
    J_TEXT + '.meta': '7e2fd7935ec714a06ab306f86b948999442476e9',
    J_FOLDER + '.meta': '48359c836fcf551484841ae9a80ff36a31bf165c',
    ROOF_MAT: 'cf74080d8a1d88b7cec174f5602c44d2952fec5a',
    ROOF_MAT + '.meta': '883c7020d6fca1d015e677cd1e2efaf5196ce988',
    ROOF_FOLDER + '.meta': 'c9e03e59d7c7479e5cbcf87cfaf325f9fff961dd',
    EDITOR + 'Wall08H4EdgeReliefGeometry.txt': 'b0a30775032636089d563efbca2bae88d12338d5',
    EDITOR + 'Wall08H4EdgeReliefGeometry.txt.meta': 'd1d99d376bf1b168e83089ef76fd49cbc676a1e2',
    EDITOR + 'Wall08I4PlateauReliefGeometry.txt': '15da8bd2615a73b3a012f3ae5bd148310d98b75b',
    EDITOR + 'Wall08I4PlateauReliefGeometry.txt.meta': '8559b28869478ea3fc6b8293f88d40266144b24f',
    EDITOR + 'Wall08I5PlateauReliefGeometry.txt': '197f6d2b7b4c6c25ece2c3028da7d3678df98541',
    EDITOR + 'Wall08I5PlateauReliefGeometry.txt.meta': '2f3e0f3fa04d6b18b9641f49d2859ec8fdd6baa1',
    'Tools/Geometry/Wall07/build.py': '6fee472ebc5ba382f2e35d1365cd6dbb4a1236f9',
    'Tools/Geometry/Wall07/export.py': '7128efa0801a51d68285b791ad6a9017325128d2',
    'Tools/Geometry/Wall07/finish.py': 'de32cdb3264f2875c87c72f00e5be9301e54f929',
    'Tools/Geometry/Wall07/profiles.txt': 'efaf2e814c4bd31fc3883983a8d9f52205d839d1',
    'Tools/Geometry/Wall08E/build.py': '4aee4106d43334c2931799832b2ac675e4f51973',
    'Tools/Geometry/Wall08E/export.py': 'e3f51a5973fb5c5142f8c66d7025080f1168c19f',
    'Tools/Geometry/Wall08E/local.py': '1cae5358526bb36e7411217c19e09f53ec0fa470',
    'Tools/Geometry/Wall08G/build.py': '8ff0ab25d620d0ba96e2e0a535523f742435e524',
    'Tools/Geometry/Wall08G/generate.py': '9a31516984794d7817b3b0fa8678951dbbdd71af',
    'Tools/Geometry/Wall08G/sculpt.py': '7918caac918f456097a3ea237aa4e2205a3175f4',
    'Tools/Geometry/Wall08G/splitbase.py': 'f2287e1f240f02f72ac46dfcfce9cb8b370f26e6',
    'Tools/Geometry/Wall08H/edge_relief.py': '3c29d8fd98f195eb22f0a726202f151ac3044d54',
    'Tools/Geometry/Wall08H/generate.py': 'd206817f983d05bb187f64447715d8a64b410337',
    'Tools/Geometry/Wall08I4/plateau_relief.py': 'dea8b3224691ac0fa7d7179163cec8a37e39720a',
    'Tools/Geometry/Wall08I5/polish.py': '4ab525da2d041e1be39ae3fe1f0b0ab7fb867ee0',
    'Tools/Geometry/Wall08J/build.py': '6c4f3c05af1fbfa510dc8bbc7be09d93de252ebf',
    'Tools/Geometry/Wall08J/full.py': '2e18eba134fe7f16a6d9154d363a2ad1e7e91725',
    'Tools/Geometry/Wall08J/generate.py': 'd9b137efce81965e95b6ea5493b748d3d0f50c04',
}
PLAN = ROOT / 'Library/WallReferenceLock/authorized.json'
OLD_SCENE = re.compile(re.escape(SCENES) + r'Wall0[1-8][^/]*Sandbox\.unity(?:\.meta)?$')
OLD_EDITOR = re.compile(re.escape(EDITOR) + r'Wall0[1-8][^/]*Authoring\.cs(?:\.meta)?$')
OLD_RUNTIME = {SCRIPTS + n + s for n in ('Wall06VisualDiagnostic.cs', 'Wall08FShoulderReview.cs') for s in ('', '.meta')}
OLD_ART = re.compile(re.escape(ART) + r'(Wall0[1-8][^/]+?)(?:\.meta$|/.*)')


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def git(*args, check=True):
    return subprocess.run(['git', *args], cwd=ROOT, check=check, stdout=subprocess.PIPE, stderr=subprocess.PIPE)


def lines(*args):
    return git(*args).stdout.decode('utf-8').splitlines()


def read(path):
    return (ROOT / path).read_text(encoding='utf-8')


def baseline(path):
    return git('show', BASE + ':' + path).stdout.decode('utf-8').replace('\r\n', '\n')


def pinned():
    for path, want in PINNED.items():
        require((ROOT / path).is_file(), 'Missing protected file: ' + path)
        got = git('hash-object', '--path=' + path, path).stdout.decode().strip()
        require(got == want, f'Protected file changed: {path}\nexpected {want}; actual {got}. Restore exact reference, do not update the lock.')


def is_scene(path):
    return bool(OLD_SCENE.fullmatch(path)) and path not in (J_SCENE, J_SCENE + '.meta')


def is_script(path):
    return bool(OLD_EDITOR.fullmatch(path)) or path in OLD_RUNTIME


def art_folder(path):
    m = OLD_ART.fullmatch(path)
    if m and ART + m.group(1) != J_FOLDER:
        return ART + m.group(1)
    return None


def retired(path):
    return path not in PINNED and (is_scene(path) or is_script(path) or bool(art_folder(path)))


def replace(text, old, new):
    require(text.count(old) == 1, 'Expected exactly one documentation/source anchor: ' + old[:140])
    return text.replace(old, new, 1)


def section(text, first, last, new):
    require(text.count(first) == 1 and text.count(last) == 1, 'Missing section: ' + first)
    a, b = text.index(first), text.index(last)
    require(a < b, 'Section order: ' + first)
    return text[:a] + new.rstrip() + '\n\n' + text[b:]


def replace_line(text, starts, new):
    found = [x for x in text.splitlines() if x.startswith(starts)]
    require(len(found) == 1, 'Missing/ambiguous line: ' + starts)
    return replace(text, found[0], new)


def doc_changes(paths):
    out = {}
    def edit(path, change):
        old = baseline(path)
        new = change(old)
        require(read(path) in (old, new), 'Local edits in ' + path + '; reconcile manually before cleanup.')
        out[path] = new
    edit('AGENTS.md', lambda t: section(t, '## Cliff and documentation guardrails', '- In editor installers', '''## Permanent cliff reference (CLIFF_LOCK01 / WALL08J)

- **WALL08J is user-approved and immutable.** Read [the locked cliff contract](Docs/CLIFF_LOCK01.md) before any terrain work. Never delete, move, rename, regenerate, resave or alter `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity`, its native mesh, baked text or their GUIDs. This is the one permanent WALL flight reference. Open the saved scene directly. Preserve its live material and shared asset dependencies. Do not revive old WALL authoring menus or scenes; history is pinned at `WALL08J_APPROVED_PRE_CLEANUP` / `39bedfcbd26e39d1f56afadc1c67e193c7d4b436`.
- Cliff art iteration is closed. No more mandatory plateau props, no shoulder/lid, no repeated stamped cuts, no mosaic detail. Reuse H4/I5/J grammar for derived production geometry only; never edit the locked source. Keep original CL06 prefabs and shared F banks read-only. One authoritative visible closed exterior for collision/projectiles and radar; preserve Y78 barrier, strict topology guards and reproducible offline generation. Next is M01PROD05, not another WALL pass. Verify the lock with `python Tools/Geometry/Wall08J/lock_reference.py verify` before/after terrain changes. Do not bypass the Unity save/delete guard or update pinned hashes to silence CI.
'''))
    edit('HANDOFF.md', lambda t: replace(section(t, '## RESUME HERE', '## Production baseline', '''## RESUME HERE — WALL08J LOCKED / next M01PROD05

**User accepted WALL08J in full, 2026-12-11. Geometry art is closed.** Sole permanent cliff sandbox: `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity`. The mesh/text/scene and original GUIDs are pinned. Open it; never regenerate or resave it. Read [CLIFF_LOCK01 — complete workflow and immutable contract](Docs/CLIFF_LOCK01.md). This records all decisions, failures, geometry, radar/collision, offline reproduction and cleanup. Recovery checkpoint: `39bedfcbd26e39d1f56afadc1c67e193c7d4b436`, tag `WALL08J_APPROVED_PRE_CLEANUP`. Retired scenes/authoring belong in history only; keep live dependencies and offline generators. No compulsory plateau props; optional late polish is parked.

**Next production atom is M01PROD05:** use the approved cliff language and real closed geometry in the original M01; preserve gameplay routes, Y78 collision, ground/forest bindings, mission GUID and encounter. Author derived placement/scale for M01 instead of modifying the reference. Implement real closed-cliff wreck seating/contact and explicitly rebake relevant obstacle/map data. Do not integrate the whole sandbox blindly. PROD06 regression/profile follows. No new WALL art trial unless explicitly reopened by user, and never modify the reference.

Verification boundary: J offline checks passed and user visual approval is recorded. Saved master contains an exact baked radar snapshot; full J contact, cache startup, projectile, retry and performance regression remain separate local checks. Run lock verification after cleanup and shared dependency changes; do not claim unrun tests.
'''), 'Do not change encounter layout or integrate the wall sandbox into M01 before art approval.', 'Do not change encounter layout or paste the entire locked sandbox into M01; use derived geometry/placement. Cliff art approval is complete and props are not a prerequisite.'))
    edit('Docs/CLIFF_WORKFLOW.md', lambda _: '''# Cliff workflow — LOCKED / WALL08J

The user accepted the full WALL08J massif on 2026-12-11. **[CLIFF_LOCK01](CLIFF_LOCK01.md) is the authoritative detailed workflow and immutable art/technical contract.** Read it before terrain tasks. No more WALL design iterations or mandatory plateau props. Open `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity` directly; do not regenerate, move, delete or resave. Keep the original mesh/text/GUIDs and live dependencies. The next production atom is M01PROD05 (derived cliff integration + actual closed-cliff wreck contact), not a new experiment.

The complete earlier workflow, all saved intermediate scenes and old authoring tools remain recoverable in the [pre-cleanup checkpoint](https://github.com/elkranio/air-combat/tree/39bedfcbd26e39d1f56afadc1c67e193c7d4b436), tag `WALL08J_APPROVED_PRE_CLEANUP`. Historical instructions are not current tasks. No old experiments are to be regenerated into Assets. The canonical baked files and reproducible Python generators remain in the repository. See [archive](Archive/README.md).
''')
    edit('Docs/SCENE_LAYOUT.md', lambda t: replace_line(t, '**Current review (2026-12-11):**', '**Cliff reference LOCKED (2026-12-11):** `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity` is the permanent, only active WALL reference. Never delete, move, edit, regenerate or resave it. Retired WALL scenes and their one-shot authoring tools belong in the pinned Git checkpoint, not active Assets; preserve actual live art dependencies and original `.meta` GUIDs. No change to other sandboxes or campaign scenes. No plateau props required. [CLIFF_LOCK01](CLIFF_LOCK01.md). The current mission production surface is original M01; F and Locked airfield are read-only references. After Git removes a scene or mesh bank, reopen a retained saved scene explicitly before saving anything.'))
    edit('README.md', lambda t: replace(replace(replace(t, 'Current art task: [WALL08G secondary relief (08F-A selected)](Docs/CLIFF_WORKFLOW.md), before M01PROD05.', 'Cliff geometry is [locked at WALL08J](Docs/CLIFF_LOCK01.md); next production atom M01PROD05, without mandatory plateau props.'), '| `Sandboxes/Wall08FShoulderStudySandbox.unity` | Current cliff comparison; F6 = selected A (almost no shoulder), F5 freeze, F9 original. Original 08E collision retained for review only. Next WALL08G. |', '| `Sandboxes/Wall08JFullMassifSandbox.unity` | Permanent approved cliff flight reference. Open only; never edit, delete, move or regenerate. |'), '| `Sandboxes/Wall04SeamSandbox.unity` | Historical cliff source and radar comparison; not active resume. |\n', ''))
    edit('Docs/M01_PRODUCTION.md', lambda t: replace(replace_line(t, '**Current status (2026-12-11):**', '**Current status (2026-12-11):** PROD01–04/A are installed; user reported forest green. Their sections below preserve implementation and regression details, not a resume/reinstall sequence. The user accepted [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md) as permanent cliff geometry. No mandatory plateau props or further geometry experiments. PROD05 integration and actual closed-cliff wreck contact are next; do not modify the locked reference, shared F assets, or patrol/flight tuning for art. Full profile and regression remain open.'), '- M01PROD05: after [WALL08 local relief, full massif approval and prop pass](CLIFF_WORKFLOW.md) and user approval, integrate selected cliff art and actual closed-cliff wreck/contact geometry; retain encounter layout until separately agreed. Rebuild relevant map/obstacle snapshots explicitly. No separate visual lid or stale collision proxy.', '- M01PROD05: cliff art approved at [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). Integrate derived approved cliff geometry and actual closed-cliff wreck/contact geometry; retain encounter layout until separately agreed. Preserve locked reference and GUIDs. Rebuild relevant map/obstacle snapshots explicitly. No separate visual lid, stale collision proxy or required plateau props.'))
    edit('Docs/PHASE01_POLISH.md', lambda t: replace(replace(replace_line(t, '**Current status (2026-12-11):**', '**Current status (2026-12-11):** F ground, Watcher destruction and forest are installed in the original M01. User accepted the full [WALL08J cliff reference](CLIFF_LOCK01.md); geometry locked, no further WALL experiments, no mandatory plateau props. Next M01PROD05, then full regression/profile. Older visual-pass and outsourcing sections below are historical reference, not a queue of new installers. The Locked airfield is the approved static look; the Working scene is the historical comparison source.'), 'The current isolated cliff review is WALL08F-A → WALL08G, before scaling, props and PROD05 integration into M01.', 'The isolated cliff study is complete at WALL08J; PROD05 integration into M01 is next, using derived geometry without modifying the locked reference.'), '**Next production target (after the current cliff review):**', '**Next production target (cliff review complete):**'))
    edit('GAMEPLAY_ARCHITECTURE.md', lambda t: replace(t, 'WALL04RF sandbox has its own serialized Y78 radar snapshot; the 2-unit fallback is presentation-only, not a flight/warning/projectile collider.', 'The locked WALL08J sandbox has its own serialized exact Y78 radar snapshot and one authoritative closed exterior; the 2-unit fallback is presentation-only, not a flight/warning/projectile collider. Preserve the reference; derived production geometry requires its own relevant bakes.'))
    edit('Docs/Archive/README.md', lambda t: replace(t, '# Historical archive\n', '# Historical archive\n\n- [WALL08J approved pre-cleanup checkpoint](https://github.com/elkranio/air-combat/tree/39bedfcbd26e39d1f56afadc1c67e193c7d4b436) — all WALL01–J scenes, meshes, authoring code, baked data and prior docs. Tag `WALL08J_APPROVED_PRE_CLEANUP`. Recover historical experiments only in a separate checkout; [CLIFF_LOCK01](../CLIFF_LOCK01.md) is the active contract.\n').replace('Current art review: [WALL04RF](../WALL04.md).', 'WALL04RF is historical; current reference is [WALL08J](../CLIFF_LOCK01.md).'))
    for path in paths:
        if re.fullmatch(r'Docs/WALL(?:01|02|02B|03|04)\.md', path):
            def old_doc(t):
                t = t.replace('**Historical reference only (2026-12-10).** Current working scene is saved WALL04RF; do not rerun this installer/cleanup to resume. See [WALL04](WALL04.md) and [cliff workflow](CLIFF_WORKFLOW.md).', '**Historical reference only.** The active cliff reference is [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). The saved scenes and installers described below are retired into Git history, not current setup.')
                if 'Superseded by WALL06–08 work; current task is [WALL08G](CLIFF_WORKFLOW.md). Keep this scene read-only as historical source.' in t:
                    t = t.replace('Superseded by WALL06–08 work; current task is [WALL08G](CLIFF_WORKFLOW.md). Keep this scene read-only as historical source.', 'Superseded by [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). This scene is retired into Git history, not an active source.')
                return t
            edit(path, old_doc)
        if re.fullmatch(r'Tools/Geometry/Wall0[1-8][^/]*/README\.md', path):
            def old_readme(t):
                a = t.index('\n')
                banner = '\n\n**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.\n'
                if path == 'Tools/Geometry/Wall08J/README.md':
                    banner = '\n\n**User accepted WALL08J; permanently locked.** See [CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md). The saved scene/mesh/text are the authority; the installer paragraph below is historical. Reproduce in scratch only, never overwrite the reference.\n'
                return t[:a] + banner + t[a:]
            edit(path, old_readme)
    return out


def cheat_changes():
    # Scoped fix from the earlier review patch. Apply only to exact original or exact already-fixed files.
    flight = SCRIPTS + 'Wall01Flight.cs'
    warning = 'Assets/_Project/Scripts/UI/TerrainCollisionWarning.cs'
    old = baseline(flight)
    new = replace(old, '        private Afterburner boost;\n', '        private Afterburner boost;\n        private MissionCheats reviewCheats;\n')
    new = replace(new, '            boost=jet.GetComponent<Afterburner>();\n', '            boost=jet.GetComponent<Afterburner>();\n            reviewCheats=jet.GetComponent<MissionCheats>();\n')
    new = replace(new, 'TerrainCollisionWarning.Create(hud.transform,flight,camera);', 'TerrainCollisionWarning.Create(hud.transform,flight,camera,reviewCheats);')
    new = replace(new, '            if(TerrainFlightCollision.TryHit(gameObject.scene,previous,jet.transform.position,3.5f,out Vector3 impact))', '            // Keep the sweep origin current while flying through the review wall.\n            if(reviewCheats&&reviewCheats.NoClip){previous=jet.transform.position;return;}\n            if(TerrainFlightCollision.TryHit(gameObject.scene,previous,jet.transform.position,3.5f,out Vector3 impact))')
    require(read(flight) in (old, new), 'Wall01Flight has local changes; reconcile NoClip manually.')
    old2 = baseline(warning)
    new2 = replace(old2, '        private FlightController flight;\n', '        private FlightController flight;\n        private MissionCheats wallReviewCheats;\n')
    new2 = replace(new2, 'public static void Create(Transform hud, FlightController controller, Camera camera)', 'public static void Create(Transform hud, FlightController controller, Camera camera, MissionCheats wallReviewCheats = null)')
    new2 = replace(new2, '            warning.flight = controller;\n', '            warning.flight = controller;\n            warning.wallReviewCheats = wallReviewCheats;\n')
    new2 = replace(new2, '        private void LateUpdate()\n        {\n', '        private void LateUpdate()\n        {\n            if (wallReviewCheats != null && wallReviewCheats.NoClip)\n            {\n                ClearWarning(); return;\n            }\n')
    require(read(warning) in (old2, new2), 'TerrainCollisionWarning has local changes; reconcile NoClip manually.')
    return {flight: new, warning: new2}


def prepare():
    pinned()
    require(git('merge-base', '--is-ancestor', BASE, 'HEAD', check=False).returncode == 0, 'Expected pinned checkpoint in current branch history.')
    paths = lines('ls-tree', '-r', '--name-only', BASE)
    candidates = sorted(p for p in paths if retired(p))
    scenes = [p for p in candidates if is_scene(p) and p.endswith('.unity')]
    scripts = [p for p in candidates if is_script(p) and p.endswith('.cs')]
    folders = sorted({art_folder(p) for p in candidates if art_folder(p)})
    arts = [p for p in candidates if art_folder(p) and not p.endswith('.meta')]
    require(len(scenes) == 28 and len(scripts) == 25 and len(arts) == 103, 'Unexpected checkpoint retirement set.')
    changed = lines('diff', '--name-only', '--no-renames', BASE, '--')
    untracked = lines('ls-files', '--others', '--exclude-standard')
    bad = [p for p in changed + untracked if retired(p)]
    require(not bad, 'Retired candidate paths have local changes/new files. Preserve them before cleanup:\n' + '\n'.join(bad))
    # Ensure no surviving C# or regression tools refer to a retired authoring type or scene by name.
    names = {Path(p).stem for p in scripts}
    scene_names = {Path(p).name for p in scenes}
    for p in lines('ls-files'):
        if retired(p) or p == EDITOR + 'Wall08JReferenceLock.cs':
            continue
        if p.endswith('.cs') or (p.startswith('Tools/Unity/') and p.endswith(('.sh', '.py', '.json'))):
            if not (ROOT / p).is_file():
                continue
            t = read(p)
            hits = [n for n in names if re.search(r'\b' + re.escape(n) + r'\b', t)] + [n for n in scene_names if n in t]
            require(not hits, 'Surviving source references retired item: ' + p + ' ' + ', '.join(hits))
    docs = doc_changes(paths)
    docs.update(cheat_changes())
    # Build immutable authorization of local bytes including .meta before any asset deletion.
    entries = []
    for p in candidates + list(PINNED):
        require((ROOT / p).is_file(), 'Missing checkpoint file: ' + p)
        entries.append({'path': p, 'sha256': hashlib.sha256((ROOT / p).read_bytes()).hexdigest()})
    if git('rev-parse', '--verify', 'refs/tags/' + TAG, check=False).returncode == 0:
        require(git('rev-parse', TAG + '^{}').stdout.decode().strip() == BASE, 'Recovery tag points to another commit; refuse to move it.')
    else:
        git('tag', '-a', TAG, BASE, '-m', 'User-approved WALL08J; full pre-cleanup recovery checkpoint. Do not move/delete.')
    for p, new in docs.items():
        if read(p) != new:
            (ROOT / p).write_text(new, encoding='utf-8', newline='\n')
    PLAN.parent.mkdir(parents=True, exist_ok=True)
    PLAN.write_text(json.dumps({'version': 1, 'items': entries, 'retiredScenes': scenes, 'retiredScripts': scripts, 'artFolders': folders, 'artAssets': arts}, indent=2) + '\n', encoding='utf-8')
    print(f'CLIFF_LOCK01 prepared: {len(scenes)} retired scenes, {len(scripts)} retired scripts, {len(arts)} art candidates (dependency audit pending); {len(docs)} documentation/source files reconciled. Tag {TAG} created/verified. No assets deleted yet.')


def verify():
    pinned()
    found = sorted(p.relative_to(ROOT).as_posix() for p in (ROOT / SCENES).glob('Wall0*Sandbox.unity'))
    require(found == [J_SCENE], 'Expected exactly one active WALL sandbox; found:\n' + '\n'.join(found))
    for p in (ROOT / EDITOR).glob('Wall0*Authoring.cs'):
        require(not is_script(p.relative_to(ROOT).as_posix()), 'Retired authoring still present: ' + p.name)
    for p in OLD_RUNTIME:
        require(not (ROOT / p).exists(), 'Retired review component still present: ' + p)
    require((ROOT / (EDITOR + 'Wall08JReferenceLock.cs')).is_file(), 'Missing editor guard.')
    require((ROOT / 'Docs/CLIFF_LOCK01.md').is_file(), 'Missing permanent workflow.')
    require('CLIFF_LOCK01' in read('AGENTS.md') and 'WALL08J' in read('HANDOFF.md') and 'CLIFF_LOCK01.md' in read('HANDOFF.md'), 'Stale active instructions.')
    require('reviewCheats&&reviewCheats.NoClip' in read(SCRIPTS + 'Wall01Flight.cs'), 'WALL review NoClip fix missing.')
    print('CLIFF_LOCK01: exact pinned scene/mesh/roof material/baked data/generators and sole active WALL sandbox verified. Unity runtime/profile are separate tests.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['prepare', 'verify'])
    try:
        require(Path(git('rev-parse', '--show-toplevel').stdout.decode().strip()).resolve() == ROOT, 'Run inside the expected repository.')
        {'prepare': prepare, 'verify': verify}[parser.parse_args().action]()
    except (RuntimeError, OSError, subprocess.CalledProcessError, UnicodeError) as e:
        print('CLIFF_LOCK01 STOP: ' + str(e), file=sys.stderr)
        if isinstance(e, subprocess.CalledProcessError):
            print(e.stderr.decode(errors='replace'), file=sys.stderr)
        sys.exit(1)

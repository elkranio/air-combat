#!/usr/bin/env python3
"""EXPERIMENTS01: consolidate independent visual packages without rebaking Unity assets.
Run in Git Bash with Unity closed. Dry-run by default; --apply changes the worktree only.
"""
import argparse
import os
from pathlib import Path
import re
import subprocess
import uuid

NAMES = ('VerdantAirfield', 'VerdantAirfieldArcade', 'GremlinDispatch')
DEST = 'Assets/Experiments'
CARRIER = 'Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity'
STAGE = 'Tools/AirfieldVariants/Stage-AirfieldVariants.ps1'
REVIEW = 'Tools/AirfieldVariants/ReviewAirfields.cs'
RENDER = 'Tools/Unity/Regression/Editor/ArchRenderProbe.cs'
AUTHOR = 'Assets/VerdantAirfield/Editor/AirfieldAuthoring.cs'
GUID = uuid.uuid5(uuid.NAMESPACE_URL, 'trident-elite/EXPERIMENTS01/Assets/Experiments').hex
POLICY = '''## Visual experiments and authored scenes

- Place new **standalone visual experiments** (including Codex art studies) in `Assets/Experiments/<StudyName>/`, with their scene, materials, meshes, prefabs, render profiles and any package-local scripts together. Do not create new study folders directly under `Assets/`.
- Integrated studies that use production assets belong under `Assets/_Project/`: reusable art in `Art/`, reusable prefabs in `Prefabs/`, editor tools in `Editor/`, and saved test scenes in `Scenes/Sandboxes/`. Campaign scenes belong in `Scenes/Missions/`. Existing ArtLab stays in `Assets/_Project/ArtLab/`.
- Keep standalone package-local assemblies, namespaces and serialized references independent. Do not merge them into the production runtime just to organize folders. Preserve `.meta` files when relocating Unity assets. Never regenerate saved authored scenes to relocate or open them.
- Before creating or promoting a visual experiment, read `HANDOFF.md` and `Docs/SCENE_LAYOUT.md`. Update authoring, staging, review and regression paths whenever moving assets. Do not add a scene to the player build unless requested. Keep authoring menus grouped, not one flat menu per experiment.
'''
DOC = '''# EXPERIMENTS01 — standalone visual experiments

Standalone visual studies live under `Assets/Experiments/`, one self-contained directory per study:

| Study | Saved scene |
| --- | --- |
| VerdantAirfield | [Verdant Airfield](../Assets/Experiments/VerdantAirfield/Verdant%20Airfield.unity) |
| VerdantAirfieldArcade | [Verdant Airfield - Arcade](../Assets/Experiments/VerdantAirfieldArcade/Verdant%20Airfield%20-%20Arcade.unity) |
| GremlinDispatch | [Gremlin Dispatch - After Hours](../Assets/Experiments/GremlinDispatch/Gremlin%20Dispatch%20-%20After%20Hours.unity) |

These are still independent packages, with their original folder and asset GUIDs, assemblies, local render profiles and authored scenes. Their staging and capture tools remain in `Tools/AirfieldVariants/`; staging uses the same Experiments root in the disposable verification project. They are not campaign scenes and are not enabled in the player build.

## Integrated carrier studies

The four carrier variants (Baseline/A/B/A2) are already integrated visual assets of `_Project`. Open [CarrierComparisonSandbox](../Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity) or **Air Combat > Sandbox > Art > Carrier > DC11 Carrier Comparison**. The prefab variants remain in `_Project/Prefabs/Environment/`, with native art under `_Project/Art/Environment/DC11_Carriers/` and editor authoring under `_Project/Editor/Carrier01/`. No extra standalone carrier package is needed. A2 visual acceptance is a separate task.

## Rules for subsequent work

''' + POLICY.split('\n\n', 1)[1] + '''
## Verification

After relocation, open Unity and inspect the three airfield scenes and the carrier comparison. Run `bash Tools/Unity/Regression/run.sh --build-player`; this includes the airfield render-profile regression. The migration itself does not run Unity or claim a passing Play Mode/build result. Third-party demo assets, ArtLab and mission/sandbox scene contents are not changed.
'''


def git(*args):
    return subprocess.check_output(['git', *args])


def rewrite(path, text):
    # Match exact directory names, not namespaces, assembly identifiers, or a
    # prefix of VerdantAirfieldArcade. Preserve slash style and serialized GUIDs.
    for name in NAMES:
        text = re.sub(r'Assets/' + name + r'(?![\w.-])', DEST + '/' + name, text)
        text = re.sub(r'Assets\\' + name + r'(?![\w.-])',
                      lambda _: 'Assets\\Experiments\\' + name, text)
    if path == STAGE:
        text = text.replace('"Assets/$folder"', '"Assets/Experiments/$folder"')
    if path == REVIEW:
        text = text.replace('$"Assets/{folder}"', '$"Assets/Experiments/{folder}"')
    if path == 'Docs/SCENE_LAYOUT.md':
        text = text.replace('Independent airfield packages and ThirdParty demos are not moved.',
                            'ThirdParty demos remain untouched.')
        if 'Assets/Experiments/' not in text:
            text = text.replace('\nScene filenames and GUIDs',
                                '\n- `Assets/Experiments/`: independent visual packages, including the three airfield studies. See [visual experiments](EXPERIMENTS.md).\n\nScene filenames and GUIDs', 1)
    if path == 'ART_PIPELINE.md' and 'Assets/Experiments/' not in text:
        text = text.replace('- Authored campaign and sandbox scenes under `Assets/_Project/Scenes/`; do not regenerate.',
                            '- Authored campaign scenes in `Assets/_Project/Scenes/Missions/`, integrated sandboxes in `Assets/_Project/Scenes/Sandboxes/`; do not regenerate.\n- Standalone visual experiments in `Assets/Experiments/<StudyName>/`, not at the root of `Assets/`. See [visual experiments](Docs/EXPERIMENTS.md).')
    if path == 'HANDOFF.md':
        text = text.replace('ArtLab and independent packages unchanged.', 'ArtLab unchanged; standalone packages are grouped by EXPERIMENTS01.')
        if '**EXPERIMENTS01 /' not in text:
            text = text.replace('## Resume here', '## Resume here\n\n**EXPERIMENTS01 / organized.** Standalone airfield studies are under `Assets/Experiments/`; keep future standalone visual studies there. DC11 Baseline/A/B/A2 comparison is already in `Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity`. No carrier rebake or M05 edits. See [visual experiments](Docs/EXPERIMENTS.md) and root `AGENTS.md`. Unity regression pending after relocation.', 1)
    if path == 'README.md':
        if 'Docs/EXPERIMENTS.md' not in text:
            text = text.replace('\n## Editor menu', '\nStandalone visual studies are grouped under `Assets/Experiments/`; see [visual experiments](Docs/EXPERIMENTS.md). Integrated carrier comparison: `Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity`.\n\n## Editor menu', 1)
        text = re.sub(r'(?m)^\| `(Mission\d\d_[^`/]+\.unity)`', r'| `Missions/\1`', text)
        text = re.sub(r'(?m)^\| `([^`/]+Sandbox\.unity)`', r'| `Sandboxes/\1`', text)
    return text


def destination(path):
    for name in NAMES:
        old = 'Assets/' + name
        if path == old + '.meta' or path == old or path.startswith(old + '/'):
            return DEST + '/' + path[len('Assets/'):]
    return path


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--apply', action='store_true')
    args = p.parse_args()
    root = Path(os.fsdecode(git('rev-parse', '--show-toplevel').strip()))
    os.chdir(root)
    if not Path('ProjectSettings/ProjectVersion.txt').is_file():
        raise SystemExit('Not a Unity project root.')
    if Path('Temp/UnityLockfile').exists():
        raise SystemExit('Close Unity before moving assets.')
    if not Path(CARRIER).is_file() or not Path(CARRIER + '.meta').is_file():
        raise SystemExit('Carrier comparison is not at its integrated SCENES01 path; finish SCENES01 first.')
    moves = []
    for name in NAMES:
        src, dst = Path('Assets') / name, Path(DEST) / name
        sm, dm = Path(str(src) + '.meta'), Path(str(dst) + '.meta')
        if src.is_dir() and sm.is_file() and not dst.exists() and not dm.exists():
            moves.extend(((src, dst), (sm, dm)))
        elif dst.is_dir() and dm.is_file() and not src.exists() and not sm.exists():
            continue
        else:
            raise SystemExit(f'Missing/conflicting package or folder meta: {src} -> {dst}')
    # All text edits are planned before moving anything; include local nonignored files.
    grep = subprocess.run(['git', 'grep', '--untracked', '-I', '-l', '-z',
                           '-e', 'VerdantAirfield', '-e', 'GremlinDispatch', '--', '.'],
                          stdout=subprocess.PIPE)
    if grep.returncode not in (0, 1):
        raise SystemExit('git grep failed; no files changed.')
    paths = {os.fsdecode(s) for s in grep.stdout.split(b'\0') if s}
    paths.update((STAGE, REVIEW, RENDER, 'Docs/SCENE_LAYOUT.md', 'ART_PIPELINE.md', 'HANDOFF.md', 'README.md'))
    paths.add(AUTHOR if Path(AUTHOR).is_file() else destination(AUTHOR))
    edits = {}
    for path in sorted(paths):
        if path == 'Tools/Unity/organize_experiments.py' or not Path(path).is_file():
            continue
        raw = Path(path).read_bytes()
        try:
            text = raw.decode('utf-8')
        except UnicodeDecodeError:
            continue
        # Match CRLF and LF files without normalizing unrelated lines.
        changed = rewrite(path, text.replace('\r\n', '\n'))
        if '\r\n' in text:
            changed = changed.replace('\n', '\r\n')
        if changed != text:
            if path.endswith(('.unity', '.meta', '.prefab')):
                raise SystemExit(f'Serialized path needs manual review (no files changed): {path}')
            edits[Path(path)] = changed.encode('utf-8')
    for path, needle in ((STAGE, 'Assets/Experiments/$folder'), (REVIEW, 'Assets/Experiments/{folder}'),
                         (RENDER, 'Assets/Experiments/VerdantAirfield/'),
                         (AUTHOR if Path(AUTHOR).is_file() else destination(AUTHOR), 'Assets/Experiments/VerdantAirfield')):
        f = Path(path)
        if not f.is_file() or needle.encode() not in edits.get(f, f.read_bytes()):
            raise SystemExit(f'Expected updated path missing in {path}; review source before migration.')
    agents = Path('AGENTS.md')
    old = agents.read_bytes() if agents.exists() else b'# Repository instructions\n\n'
    if b'## Visual experiments and authored scenes' not in old:
        edits[agents] = old.rstrip() + b'\n\n' + POLICY.encode('utf-8')
    doc = Path('Docs/EXPERIMENTS.md')
    if not doc.exists():
        edits[doc] = DOC.encode('utf-8')
    folder_meta = Path(DEST + '.meta')
    if not folder_meta.exists():
        edits[folder_meta] = (f'fileFormatVersion: 2\nguid: {GUID}\nfolderAsset: yes\nDefaultImporter:\n'
                              '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n').encode()
    print(f'EXPERIMENTS01: {len(moves)} moves (folders and folder metas), {len(edits)} text/meta edits.')
    for a, b in moves:
        print(f'  move {a} -> {b}')
    for f in edits:
        print(f'  edit {f}')
    if not args.apply:
        print('Dry run only. Use --apply with Unity closed.')
        return
    # Keep the original contents in memory for rollback of the small text edits.
    before = {f: f.read_bytes() if f.exists() else None for f in edits}
    completed, written = [], []
    created_root = not Path(DEST).exists()
    Path(DEST).mkdir(exist_ok=True)
    try:
        for a, b in moves:
            a.rename(b)
            completed.append((a, b))
        for f, data in edits.items():
            target = Path(destination(f.as_posix()))
            written.append((f, target))
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
    except Exception:
        for f, target in reversed(written):
            if before[f] is None:
                target.unlink(missing_ok=True)
            else:
                target.write_bytes(before[f])
        for a, b in reversed(completed):
            b.rename(a)
        if created_root:
            Path(DEST).rmdir()
        raise
    print('EXPERIMENTS01 applied. Open Unity, verify imports, then run regression. No files staged.')


if __name__ == '__main__':
    main()

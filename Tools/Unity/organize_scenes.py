#!/usr/bin/env python3
"""One-time SCENES01 migration. Run from a cleanly closed Unity project.
Dry-run by default; --apply changes the working tree, never the Git index.
Scene files and their .meta files are moved byte-for-byte, not reserialized.
"""
import argparse
import os
from pathlib import Path
import re
import subprocess
import uuid

BASE = 'Assets/_Project/Scenes'
MISSIONS = ('Mission01_FirstSortie', 'Mission02_ConvoyInterdiction',
            'Mission03_SparrowInterception', 'Mission04_BridgeOperation', 'Mission05_Airshow')
SANDBOXES = ('AirshowSandbox', 'AtlasSandbox', 'BulwarkDamageSandbox', 'BulwarkSandbox',
             'CarrierComparisonSandbox', 'CarrierSandbox', 'CombatSandbox', 'DC03RefinedSandbox',
             'DC03VisualSandbox', 'DC07VtolCarrierSandbox', 'DC07VtolLiftSandbox', 'DC07VtolSandbox',
             'JackalVisualSandbox', 'OperationsSandbox', 'ViperVisualSandbox')
SCENES = {**{n: 'Missions' for n in MISSIONS}, **{n: 'Sandboxes' for n in SANDBOXES}}
# Open/review actions remain available, separated from mutating authoring tools.
MENU_GROUPS = {
    'Sandbox/Flight/': ('Airshow', 'Atlas (SERVICE01)',),
    'Sandbox/Combat/': ('Jackal', 'JDAM', 'Viper'),
    'Sandbox/Art/Bulwark/': ('Bulwark visual review', 'Bulwark damaged review'),
    'Sandbox/Art/Carrier/': ('Carrier (DC01)', 'DC03 Story prop', 'DC03b story prop comparison',
                             'DC07b VTOL comparison', 'DC07c VTOL on carrier',
                             'DC07d VTOL lift review', 'DC11 Carrier Comparison'),
    'Authoring/Bulwark/': ('Rebuild Bulwark model', 'Rebuild Bulwark damaged model'),
    'Authoring/Carrier/': ('Rebuild Carrier model (DC01)', 'Rebuild DC03 story prop',
                           'Rebuild DC03b story prop', 'Rebuild DC07b VTOL models',
                           'DC11 Bake Variants', 'DC11b Bake and Install A2'),
    'Authoring/Atlas/': ('Rebuild Atlas model (SERVICE01)',),
    'Authoring/Legacy/Sandbox/': ('Airshow Grandstand (AS01)', 'Atlas Docking (SERVICE02)'),
}
MENUS = {'Air Combat/Sandbox/' + leaf: 'Air Combat/' + group + leaf
         for group, leaves in MENU_GROUPS.items() for leaf in leaves}
MENUS.update({'Air Combat/' + prefix + '/' + leaf: 'Air Combat/Authoring/Legacy/Missions/' + leaf
              for prefix, leaf in [('Missions', 'M04 - Add station blockout'),
                                   ('Mission', 'M05 Airshow (AS02)'),
                                   ('Mission', 'M05 Bind lifecycle (AS03)'),
                                   ('Mission', 'M05 Bind shared systems and map (AS04)'),
                                   ('Mission', 'M05 Bind Atlas (SERVICE04)')]})


def git(*args):
    return subprocess.check_output(['git', *args])


def text_changes(path, text):
    # Match both complete and Root-relative paths, including documentation links.
    for name, folder in SCENES.items():
        text = re.sub(r'Scenes/' + re.escape(name) + r"(?=\.unity\b|[\s\"'`),;#]|$)",
                      'Scenes/' + folder + '/' + name, text)
    if path == 'Tools/Unity/Regression/Editor/ArchSmoke.cs':
        text = text.replace('"Assets/_Project/Scenes/" + mission + ".unity"',
                            '"Assets/_Project/Scenes/Missions/" + mission + ".unity"')
        text = text.replace('"Assets/_Project/Scenes/" + Names[next] + ".unity"',
                            '"Assets/_Project/Scenes/" + (Names[next].StartsWith("Mission", StringComparison.Ordinal) ? "Missions/" : "Sandboxes/") + Names[next] + ".unity"')
    # Exact old routes, longest first so Airshow does not swallow Airshow Grandstand.
    for old, new in sorted(MENUS.items(), key=lambda kv: -len(kv[0])):
        for sep in ('/', ' > ', ' → ', '→', ' -> '):
            a, b = old.replace('/', sep), new.replace('/', sep)
            # Idempotent: the new route does not contain its old prefix + leaf.
            text = text.replace(a, b)
    if path == 'Docs/BULWARK.md':
        text = text.replace('## BULWARK03 — suppressed exterior / REVIEW',
                            '## BULWARK03 — suppressed exterior / ACCEPTED (Good Enough)')
        text = text.replace('Local Unity compile, prefab import, particle presentation, and visual acceptance pending. Commit baked assets and comparison scene after review.',
                            'User reviewed the damaged installation in Unity and accepted it (Good Enough). Fire is recessed inside the model; raise it during future art polish. Clean and damaged variants remain separate. No M05 edits.')
    if path == 'Docs/DC03b.md':
        text = text.replace('# DC03b — fictional cinematic exterior / REVIEW',
                            '# DC03b — fictional cinematic exterior / ACCEPTED (Good Enough)')
        text = text.replace('Local Unity compilation, asset baking and user visual review pending. No existing assets or M05 scene modified.',
                            'User reviewed both variants in Unity and accepted DC03b (Good Enough). Original DC03 remains available. No existing assets or M05 scene modified.')
    if path == 'HANDOFF.md':
        text = text.replace('**DC03b / exterior art review.**', '**DC03b / ACCEPTED (Good Enough).**')
        text = text.replace('**BULWARK03 / damaged exterior visual review.**', '**BULWARK03 / ACCEPTED (Good Enough).**')
        text = text.replace('Local Unity review pending; no M05 or combat changes. [Bulwark]',
                            'User accepted; fire is recessed inside the model, raise it during future art polish. No M05 or combat changes. [Bulwark]')
        if '**SCENES01 /' not in text:
            newline = '\r\n' if '\r\n' in text else '\n'
            text = text.replace('## Resume here', '## Resume here' + newline * 2 + '**SCENES01 / organized.** Campaign scenes are in `Assets/_Project/Scenes/Missions`, sandbox scenes in `Assets/_Project/Scenes/Sandboxes`. Scene and meta bytes preserved; authoring paths, Build Settings and regression paths updated. ArtLab and independent packages unchanged. [Scene layout](Docs/SCENE_LAYOUT.md). Unity regression pending after migration.', 1)
    return text


LAYOUT = '''# SCENES01 — scene and menu organization

- `Assets/_Project/Scenes/Missions/`: M01–M05.
- `Assets/_Project/Scenes/Sandboxes/`: all 15 existing sandbox scenes, including visual studies and OperationsSandbox.
- `Assets/_Project/ArtLab/`: existing technical visual lab stays where it is. Independent airfield packages and ThirdParty demos are not moved.

Scene filenames and GUIDs are unchanged. Move a scene and its `.meta` together. Existing scene contents, prefabs, gameplay and build enable flags are unchanged. Open saved scenes directly in the Project window. Never recreate an authored scene simply to open it.

## Air Combat menu

- `Sandbox/Flight`: Airshow and Atlas.
- `Sandbox/Combat`: existing Jackal, JDAM and Viper mode setup commands (they save CombatSandbox, as before).
- `Sandbox/Art`: Bulwark and carrier family reviews.
- `Authoring/Bulwark`, `Authoring/Carrier`, `Authoring/Atlas`: model rebuilding and DC11 setup.
- `Authoring/Legacy`: historical one-time sandbox and mission authoring commands. Keep methods available, but do not rerun installers as part of normal testing.
- `Missions`: map baking and shared settings audit. `Tools`: asset audits.

Existing regression runner: `bash Tools/Unity/Regression/run.sh --build-player`. Its scene paths are updated; run after Unity reimports. No test result is asserted by the migration.
'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true', help='apply validated plan (close Unity first)')
    args = parser.parse_args()
    root = Path(os.fsdecode(git('rev-parse', '--show-toplevel').strip()))
    os.chdir(root)
    base = Path(BASE)
    if not (root / 'ProjectSettings/ProjectVersion.txt').is_file():
        raise SystemExit('Not a Unity project root.')
    if (root / 'Temp/UnityLockfile').exists():
        raise SystemExit('Close Unity before moving scenes (UnityLockfile exists).')
    unknown = {p.stem for p in base.glob('*.unity')} - SCENES.keys()
    if unknown:
        raise SystemExit('Unexpected root scenes; classify first: ' + ', '.join(sorted(unknown)))
    moves = []
    for name, folder in SCENES.items():
        for suffix in ('.unity', '.unity.meta'):
            src = base / (name + suffix)
            dst = base / folder / (name + suffix)
            if src.is_file() and not dst.exists():
                moves.append((src, dst))
            elif dst.is_file() and not src.exists():
                continue
            else:
                raise SystemExit(f'Missing or conflicting scene/meta: {src} -> {dst}')
    moved_sources = {p.as_posix() for p, _ in moves}
    # Git grep handles ignored Library/Temp and binary assets. Include local untracked files.
    result = subprocess.run(['git', 'grep', '--untracked', '-I', '-l', '-z', '-e', 'Scenes/', '-e', 'Air Combat', '--', '.'], stdout=subprocess.PIPE)
    if result.returncode not in (0, 1):
        raise SystemExit('git grep failed; no files changed.')
    candidates = {os.fsdecode(p) for p in result.stdout.split(b'\0') if p}
    candidates.update(('HANDOFF.md', 'Docs/BULWARK.md', 'Docs/DC03b.md', 'ProjectSettings/EditorBuildSettings.asset', 'Tools/Unity/Regression/Editor/ArchSmoke.cs'))
    edits = {}
    for path in sorted(candidates):
        if path == 'Tools/Unity/organize_scenes.py' or not Path(path).is_file():
            continue
        raw = Path(path).read_bytes()
        try:
            text = raw.decode('utf-8')
        except UnicodeDecodeError:
            continue
        updated = text_changes(path, text)
        if updated != text:
            # Never silently change a serialized scene or meta, including those being moved.
            if path in moved_sources or path.endswith(('.unity', '.unity.meta')):
                raise SystemExit(f'Serialized path reference needs manual review: {path}')
            edits[Path(path)] = updated.encode('utf-8')
    for folder in ('Missions', 'Sandboxes'):
        meta = base / (folder + '.meta')
        if not meta.exists():
            # A new folder GUID only; all original scene GUIDs are preserved.
            guid = uuid.uuid5(uuid.NAMESPACE_URL, 'trident-elite/SCENES01/' + folder).hex
            edits[meta] = f'fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'.encode()
    doc = Path('Docs/SCENE_LAYOUT.md')
    if not doc.exists():
        edits[doc] = LAYOUT.encode('utf-8')
    # Fail on unresolved dynamic scene paths in source; intentional directory roots are fine.
    for path in sorted(candidates):
        if not path.endswith(('.cs', '.py', '.ps1', '.sh')) or path == 'Tools/Unity/organize_scenes.py' or not Path(path).is_file():
            continue
        raw = edits.get(Path(path), Path(path).read_bytes())
        for line in raw.decode('utf-8', errors='replace').splitlines():
            if re.search(r'Scenes/"\s*\+', line) and 'Names[next].StartsWith' not in line:
                raise SystemExit(f'Unresolved dynamic scene path in {path}: {line.strip()}')
    print(f'SCENES01: {len(moves)} file moves, {len(edits)} text/meta edits.')
    for src, dst in moves:
        if src.suffix == '.unity':
            print(f'  {src.name} -> {dst.parent}')
    for path in edits:
        print(f'  edit {path}')
    if not args.apply:
        print('Dry run only. Close Unity and use --apply to execute.')
        return
    for folder in ('Missions', 'Sandboxes'):
        (base / folder).mkdir(parents=True, exist_ok=True)
    for src, dst in moves:
        src.rename(dst)
    for path, data in edits.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    print('SCENES01 applied. Open Unity, verify imports, then run the regression suite. No files staged.')


if __name__ == '__main__':
    main()

"""Authorize only the exact retired assets from the reviewed master snapshot.
Run from the repo root before the Unity dependency-audited cleanup. No deletion here.
"""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

SCENES = 'Assets/_Project/Scenes/Sandboxes/'
MAPS = 'Assets/_Project/Generated/MissionMaps/'
# Name, Git blob of asset, Git blob of original meta.
ROWS = '''
M01MountainContextSandbox.unity f1a362d2ea1f28f9e4dd958d2ce4229e84ec4824 4081c08da022206d653d1d8227636f17dfb031d1
M01MountainLayoutSandbox.unity 29a573f673f4c634121b2f81869cd3c80b6e0f3c 7a09213fa99c3c55fd96c8557e53746bbd349f77
M01MountainMassSandbox.unity 96a3bf4d15c822cde5093f0c130be95b7ddb99fa ad0cc9893cd04545a7c20da46e271882714c0896
Ridge01GreenDividerSandbox.unity bcb3f27485cf5f3d739d32864caf1e3d4b5ae5c4 9d2b11893bf1cf165f1d02867e7ec4da74b79e25
Ridge02GreenDividerSandbox.unity 764d6699e6c0346b64a0f85149a93514587e4003 a334b94adef3f46e0e6605f4819edf2c66421c47
Ridge03GreenDividerSandbox.unity 50314a05af3d1e6eb4779fc9162df02f0e1960e9 8321990adaf51862d5260a5c5b7112b3dfe93138
Ridge04GreenDividerSandbox.unity f0f1f1b4be9706d7a8847d73789789b282365cf5 7d140bbb2c7b10755bb242b17a22995042f45921
Ridge05GreenDividerSandbox.unity d1cf8ae5a8fca834e7e46b7ded585bb0ebf05d67 93e3fa9576965eda01eda5e830e14ad9f60413e8
Ridge06GreenDividerSandbox.unity 71dc3f8c61d8e1fef4ce7d1ff580ae58b2f0493d e3cfee9eb730f21349ac3fe35a339d0cc0db4fc7
Ridge07GreenDividerSandbox.unity 99991c3a2928a135fca4a113115f691ccc3624c7 c416775049975d57eb19d5643a465d5b3f1cea93
Ridge08GreenDividerSandbox.unity 6a892b4fe173041192b8547204362f7493a8a921 5b0899f11e97b07c284330464e6ac7e231ff2526
Ridge09GreenDividerSandbox.unity ddf9d66916caaddf2f01f7177707361f3fce9d8f 4eb32dca0604a276069099694a59642ad52eab91
Ridge10GreenDividerSandbox.unity 2961ba0ec50ac0ec2a6ef894dd53780d1a662a1a df95cf4dec0b18e6f17b8d385f7f4f1656249251
Ridge11GreenDividerSandbox.unity 0bf7c724a8cecc4c7da8fee8eaa0d2a18e35e22f 7173dd3439ad0d968f8a3ff778ac0717702d52a0
RidgePolishGreenBeltSandbox.unity 6b269ec982a5aa10d72754a8e81d7878a43083d3 0028a8055d4d91e35b53d27a18125a3939a8174f
RidgePolishHierarchySandbox.unity 7f966beab40278882a7c16712f48e1b8d6056e50 a9f908b72dc6bc773169f1a9b11bd1df0ab31cca
RidgePolishSlopeGrammarSandbox.unity 08c19c5bc6542333c2486bef4da18c6f0a55824b 497e7a8ff0b503715ebd04fa2a1b0461f57c98bd
RidgePolishTreesSandbox.unity 6111117b449056caa0eb04da687a73d3157e9a6a 89ddaf20de675fb292bd9de99a0c75c7dc4878f5
Rock05ReferenceSandbox.unity ce2e4365e79c6f4b9e3ecdf8614680c482ea2db8 bf49251250327b9baf79bcdab946fe1a96dc7b4b
RockRidgeReview02A.unity 705438541af2d807889cae284276d3f08e2bcff5 ad3ef4b6a84674e945e7d724dbde3fe6711dca76
RockRidgeReview02B.unity f075795ea5edcd16ac5979dd82a1890eacbd15c6 5395d9cdadcfe4afb4f75f80b2396893eea231f4
RockShapeReview01.unity c2ee231b126c2725d8648905295fbceb1d9ed637 fb5160415af9279ce45d7be9fb29919428264b57
M01MountainContextSandbox_ee5e0806.asset 2d05ec2e7d0b898e451f9363b4cfc5128ccd5353 03e043491e5165d56e96b0eaae2368aa36c8b327
M01MountainLayoutSandbox_aa2dec47.asset 01a9430c94ae65962e032cb4fcfb89ac1b6e2b7b 750709ea58150b4b4113c86cb13b93a6edc67ecf
M01MountainMassSandbox_ba7b9416.asset a3999b3f2ae82dd25423c212dca9dd9f496fd1e2 fdaf989904129670c595f2e9f8c673729265c07b
'''
PLAN = Path('Library/TridentElite/SandboxClean01/plan.json')

def git(*args, **kw):
    return subprocess.check_output(['git', *args], **kw).decode('utf-8').strip()

def require(ok, msg):
    if not ok:
        raise SystemExit('SANDBOX_CLEAN01: ' + msg)

def grep(patterns, roots):
    r = subprocess.run(['git', 'grep', '--untracked', '-I', '-l', '-z', '-i', '-F', '-f', '-', '--', *roots], input=('\n'.join(patterns)+'\n').encode(), stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    require(r.returncode in (0, 1), r.stderr.decode(errors='replace'))
    return set(filter(None, r.stdout.decode('utf-8').split('\0')))

def main():
    require(Path('Assets/_Project/Scenes/Sandboxes').is_dir() and git('rev-parse','--show-prefix') == '', 'run at repository root')
    if PLAN.exists():
        PLAN.unlink()  # stale authorizations are invalid even if a new preflight fails
    rows = []
    guids = []
    candidates = set()
    for line in ROWS.strip().splitlines():
        name, blob, meta_blob = line.split()
        p = (SCENES if name.endswith('.unity') else MAPS) + name
        for f, expected in [(p, blob), (p+'.meta', meta_blob)]:
            require(Path(f).is_file() and not Path(f).is_symlink(), 'missing or nonregular: ' + f)
            require(git('rev-parse', 'HEAD:'+f) == expected, 'candidate changed in HEAD: '+f)
            require(not git('status','--porcelain','--',f), 'candidate changed locally: '+f)
            require(git('hash-object','--path='+f,f) == expected, 'candidate bytes differ: '+f)
            candidates.add(f)
        meta = Path(p+'.meta').read_text(encoding='utf-8-sig')
        m = re.search(r'^guid:\s*([0-9a-f]{32})\s*$', meta, re.M | re.I)
        require(m, 'missing GUID: '+p)
        guids.append(m.group(1))
        rows.append(dict(path=p, sha256=hashlib.sha256(Path(p).read_bytes()).hexdigest(), metaSha256=hashlib.sha256(Path(p+'.meta').read_bytes()).hexdigest(), guid=m.group(1)))
    roots=['Assets','ProjectSettings','Packages']
    references = grep(guids, roots) - candidates
    require(not references, 'retained GUID references:\n'+'\n'.join(sorted(references)))
    # Serialized references are checked above. Detect name-based runtime loading too.
    names = [Path(row['path']).stem for row in rows]
    pathrefs = grep(names, roots) - candidates
    # Editor authoring code is historical and retained (shared helpers are not audited for deletion).
    # Anything outside editor source is a blocker, not silently retired.
    runtime = [p for p in pathrefs if not (p.endswith('.cs') and '/Editor/' in p)]
    require(not runtime, 'retained name/path references:\n'+'\n'.join(sorted(runtime)))
    print('Historical editor source references (retained; do not invoke retired installers):')
    print('\n'.join(sorted(pathrefs)) or '(none)')
    PLAN.parent.mkdir(parents=True, exist_ok=True)
    commit=git('rev-parse','HEAD')
    PLAN.write_text(json.dumps(dict(commit=commit, entries=rows), indent=2)+'\n', encoding='utf-8')
    print(f'SANDBOX_CLEAN01: authorized {sum(r["path"].endswith(".unity") for r in rows)} scenes, {sum(r["path"].endswith(".asset") for r in rows)} maps; recovery commit {commit}. No assets removed. Run Unity dependency audit and cleanup.')

if __name__ == '__main__':
    main()

"""EAST_RIDGE_POLISH02: break the broad crowns into unequal alpine masses.

Read the installed 01 export, preserve its topology and exact Y78/78.001
intersection, and generate independent 02 exports plus a guarded Unity installer.
The original 01 authoring remains unchanged. No Blender/Unity process is started.
"""
import importlib.util
import json
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
BANK = ROOT / "Resources/Blender"
PREVIOUS = BANK / "M01_EAST_RIDGE_POLISH01"
OUT = BANK / "M01_EAST_RIDGE_POLISH02"
EDITOR = ROOT / "Assets/_Project/Editor"
COLS = 23

# Explicit, unequal crest envelopes (row, desired summit elevation). Do not
# repeat a generic peak template. Layout_12 keeps its north crown attachment.
ENVELOPES = {
    12: [(7,154),(10,158),(13,148),(16,116),(19,128),(24,171),(27,150),(30,83)],
    13: [(3,142),(8,133),(12,156),(16,195),(19,213),(22,174),(27,119),
         (30,112),(33,126),(36,151),(39,146),(42,80)],
    14: [(3,146),(8,150),(12,128),(16,110),(20,119),(24,160),(27,178),
         (31,130),(36,158),(39,80)],
    15: [(3,161),(8,125),(12,158),(16,205),(20,179),(25,125),(29,114),
         (33,147),(36,183),(39,150),(42,80)],
    16: [(3,176),(8,175),(13,135),(18,115),(23,125),(29,170),(32,192),
         (36,146),(39,139),(42,80)],
    17: [(3,156),(8,137),(12,118),(16,129),(20,176),(24,207),(27,170),
         (31,124),(34,145),(39,187),(42,153),(45,80)],
}
# Broad, oblique buttresses and hollows, not narrow incised lines. Row, column,
# longitudinal radius, transverse radius, relief, transverse drift per row.
FEATURES = {
    12: [(18,15,6,4,-10,.38),(23,14,5,4,10,-.45)],
    13: [(17,16,8,4,12,.47),(24,14,7,5,-17,-.37),(34,8,5,4,8,-.4)],
    14: [(17,14,7,5,-10,.35),(26,16,7,4,13,-.45)],
    15: [(15,16,8,5,14,.45),(24,8,7,4,-13,-.35),(34,14,5,4,9,-.55)],
    16: [(10,15,6,5,10,.5),(20,14,8,5,-14,-.38),(31,8,6,4,12,.43)],
    17: [(21,16,8,5,15,.47),(30,14,7,5,-15,-.4),(38,8,5,4,9,-.43)],
}
# Variable width: the central/eastern rock masses have different shoulder
# profiles. The original upper facets are retained, not uniformly tessellated.
NARROW = {12:13,13:27,14:18,15:25,16:19,17:23}
POWER = {12:1.15,13:1.42,14:1.25,15:1.38,16:1.24,17:1.36}


def load_base():
    spec = importlib.util.spec_from_file_location(
        "east01", ROOT / "Tools/Blender/M01_EAST_RIDGE_POLISH01/sculpt.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def midpoint_key(p, q=None):
    return tuple(round(p[k] if q is None else (p[k]+q[k])/2, 7) for k in "xz")


def midpoints(base, original, current, half, top):
    """01 split() appends only edge midpoints; recover their parent edges.

    Use the installed 01 XZ positions, not the pre-sculpt source. Abort if the
    export is not the expected grid + closure + midpoint topology.
    """
    lookup = defaultdict(set)
    verts = current["vertices"]
    for face in original["faces"][:top]:
        for a,b in base.pairs(base.ids(face)):
            edge = tuple(sorted((a,b)))
            lookup[midpoint_key(verts[a],verts[b])].add(edge)
    parents = {}
    for i in range(2*half,len(verts)):
        candidates = lookup[midpoint_key(verts[i])]
        if len(candidates) != 1:
            raise ValueError(f"ambiguous 01 edge midpoint {i}: {candidates}")
        parents[i] = next(iter(candidates))
    return parents


def feature(chunk,r,c):
    total = 0.0
    for rr,cc,lr,lc,height,drift in FEATURES[chunk]:
        # Smooth broad lobes, avoid engraving new repetitive linear creases.
        t = ((r-rr)/lr)**2 + ((c-cc-drift*(r-rr))/lc)**2
        total += height * max(0.0,1.0-t)**2
    return total


def straddles(base, verts, face):
    ys = [verts[i]["y"] for i in base.ids(face)]
    return any(min(ys) <= level <= max(ys) for level in (78.,base.ALTITUDE))


def sculpt(base, original, current, chunk):
    old = current["vertices"]
    points = [p.copy() for p in old]
    half = len(original["vertices"])//2
    if half % COLS or len(old) < 2*half or original["rim"] != current["rim"]:
        raise ValueError(f"Layout_{chunk}: unexpected source topology")
    rows = half//COLS
    top = next(i for i,f in enumerate(original["faces"]) if max(base.ids(f))>=half)
    parents = midpoints(base,original,current,half,top)
    frozen = set(current["rim"])
    frozen.update(i for i,p in enumerate(old) if p["y"] <= 92)
    crossing = [f for f in current["faces"] if straddles(base,old,f)]
    for face in crossing:
        frozen.update(base.ids(face))
    cap = max(p["y"] for p in old)
    delta = [0.0]*len(old)
    for r in range(1,rows-1):
        row = old[r*COLS:(r+1)*COLS]
        peak = max(p["y"] for p in row)
        if peak <= 92:
            continue
        axis = base.crest(chunk,r)[0]
        summit = min(cap,base.sample(ENVELOPES[chunk],r))
        taper = base.smooth((r-2)/4)*base.smooth((rows-3-r)/4)
        if chunk == 12:
            taper *= base.smooth((r-7)/5)  # APEX04D attachment stays intact.
        for c in range(1,COLS-1):
            i = r*COLS+c
            y = old[i]["y"]
            if i in frozen:
                continue
            h = max(0.,min(1.,(y-78.)/(peak-78.)))
            # Keep flank detail while reshaping the entire upper cross-section.
            # The inner shoulder gets more freedom than the flight-facing one.
            inner = c >= axis
            side = 1.0 if inner else .78
            power = 1+(POWER[chunk]-1)*side
            shoulder = NARROW[chunk]*side*base.smooth(abs(c-axis)/4.5)*h
            target = 78+(summit-78)*h**power-shoulder+feature(chunk,r,c)*h
            blend = taper*base.smooth((y-92)/35)
            delta[i] = min(cap,max(92.,y+(target-y)*blend))-y
    # Preserve the existing tessellation and its directional relief. Midpoint
    # deltas follow the parent edge instead of creating isolated sharp spikes.
    for i,(a,b) in parents.items():
        if i not in frozen:
            y = old[i]["y"]
            delta[i] = min(cap,max(92.,y+(delta[a]+delta[b])/2))-y
    for i,d in enumerate(delta):
        if i not in frozen and d:
            points[i]["y"] += d
    assert all(points[i] == old[i] for i in frozen)
    assert all(p[k] == q[k] for p,q in zip(points,old) for k in "xz")
    assert all(p == q for p,q in zip(points[half:2*half],old[half:2*half]))
    # Crossing faces must be identical at both the float32 runtime levels.
    f32old = [{k:base.float32(v[k]) for k in "xyz"} for v in old]
    f32new = [{k:base.float32(v[k]) for k in "xyz"} for v in points]
    before = [base.ids(f) for f in current["faces"] if straddles(base,f32old,f)]
    after = [base.ids(f) for f in current["faces"] if straddles(base,f32new,f)]
    assert before == after and all(f32old[i] == f32new[i] for f in before for i in f)
    faces = [f.copy() for f in current["faces"]]
    uvs = [uv.copy() for uv in current["cornerUV"]]
    snow_removed = 0
    for j,f in enumerate(faces):
        # No new snow design: only remove stranded snow on newly lowered saddles.
        if f["label"] == 2 and max(points[i]["y"] for i in base.ids(f)) < 128:
            f["label"] = 1
            uvs[3*j:3*j+3] = [base.retile(uv,2,1) for uv in uvs[3*j:3*j+3]]
            snow_removed += 1
    result = {**current,"vertices":points,"faces":faces,"cornerUV":uvs}
    base.validate(original,result,chunk,top)
    changed = sum(p != q for p,q in zip(old,points))
    assert changed > 0
    print(f"POLISH02 Layout_{chunk}: {changed} moved vertices, {len(before)} identical Y78 crossing faces, "
          f"{snow_removed} lowered snow faces; crest {cap:.1f} -> {max(p['y'] for p in points):.1f}")
    return result


def installer_source():
    """Reuse the verified 01 native authoring contract, with 01 as input.

    A separate class, asset folder, layout label, menu and rollback directory
    prevent any modification of 01 assets. Exact substitutions fail closed if
    the baseline authoring has changed incompatibly.
    """
    src = (EDITOR / "M01EastRidgePolish01Authoring.cs").read_text(encoding="utf-8-sig")
    src = src.replace("EastRidgePolish01","EastRidgePolish02").replace("EAST_RIDGE_POLISH01","EAST_RIDGE_POLISH02")
    old = ('static string OriginalMesh(string name) => Base + "Art/Environment/" +\n'
           '            (name == "Layout_12" ? "M01RidgeApex01/" : "M01RidgeLayoutCorrect02/") + name + ".asset";')
    new = ('static string OriginalMesh(string name) => Base + "Art/Environment/M01EastRidgePolish01/" + name + ".asset";')
    source = 'var source = Read(name == "Layout_12" ? "M01_RIDGE_APEX01" : "M01_RIDGE_LAYOUT_CORRECT02", name);'
    assert src.count(old) == 1 and src.count(source) == 1, "01 installer contract changed"
    src = src.replace(old,new).replace(source,'var source = Read("M01_EAST_RIDGE_POLISH01", name);')
    assert src.count('var revised = Read("M01_EAST_RIDGE_POLISH02", name);') == 1
    assert 'public static class M01EastRidgePolish02Authoring' in src
    # The user's local sandbox is newer than the 01 handoff: A7 and the
    # independently revised Layout_12 (INTERIOR12B) are already installed.
    # Keep both read-only, but include them in the complete six-join chain.
    def replace_once(old, new):
        nonlocal src
        assert src.count(old) == 1, ("01 installer contract changed", old)
        src = src.replace(old, new)

    replace_once('Enumerable.Range(12, 6)', 'Enumerable.Range(13, 5)')
    replace_once('public MeshFilter Crown;',
                 'public MeshFilter Crown;\n            public MeshFilter NorthShoulder;')
    replace_once('''            Require(crown && AssetDatabase.GetAssetPath(crown.sharedMesh) ==
                    Base + "Art/Environment/M01RidgeApex04D/A5_LeftRockyShoulder.asset", "A5 binding changed");''', '''            var northShoulder = rocks.Single(r => r.name == "Layout_12").GetComponent<MeshFilter>();
            // These are retained references, not source meshes for the sculpt.
            // Report the actual bindings before any change, and fail closed on
            // unexpected versions rather than replacing them with older assets.
            Require(crown && crown.sharedMesh && northShoulder && northShoulder.sharedMesh,
                    "missing retained A7 / Layout_12 mesh");
            string crownPath = AssetDatabase.GetAssetPath(crown.sharedMesh);
            string shoulderPath = AssetDatabase.GetAssetPath(northShoulder.sharedMesh);
            Debug.Log("EAST_RIDGE_POLISH02 retained bindings: crown=" + crownPath +
                      "; Layout_12=" + shoulderPath);
            Require(crownPath.StartsWith(Base + "Art/Environment/", StringComparison.Ordinal) &&
                    (crownPath.IndexOf("Apex05B", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     Path.GetFileNameWithoutExtension(crownPath).StartsWith("A7", StringComparison.OrdinalIgnoreCase)),
                    "expected retained APEX05B/A7, got " + crownPath);
            Require(shoulderPath.StartsWith(Base + "Art/Environment/", StringComparison.Ordinal) &&
                    shoulderPath.IndexOf("12B", StringComparison.OrdinalIgnoreCase) >= 0,
                    "expected retained RIDGE_INTERIOR12B, got " + shoulderPath);
            Require(northShoulder.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                    northShoulder.GetComponent<MeshRenderer>().enabled &&
                    !northShoulder.GetComponentsInChildren<MeshCollider>().Any(c => c.enabled),
                    "unexpected retained Layout_12 transform or collision setup");''')
    replace_once('East = east, Crown = crown, View = view,',
                 'East = east, Crown = crown, NorthShoulder = northShoulder, View = view,')
    replace_once('new[] { c.Crown }.Concat(c.East).ToArray()',
                 'new[] { c.Crown, c.NorthShoulder }.Concat(c.East).ToArray()')
    return '// Generated by Tools/Blender/M01_EAST_RIDGE_POLISH02/sculpt.py.\n'+src


def main():
    base = load_base()
    cs = installer_source()
    outputs = {}
    for chunk in ENVELOPES:
        if chunk == 12:
            continue  # Retain the already installed INTERIOR12B mesh.
        name = f"Layout_{chunk}_mesh.json"
        bank = "M01_RIDGE_APEX01" if chunk == 12 else "M01_RIDGE_LAYOUT_CORRECT02"
        original = read(BANK / bank / name)
        current = read(PREVIOUS / name)
        outputs[name] = sculpt(base,original,current,chunk)
    # Write only after all five validations have succeeded. Never overwrite 01.
    OUT.mkdir(parents=True,exist_ok=True)
    for name,data in outputs.items():
        (OUT/name).write_text(json.dumps(data,separators=(",",":"))+"\n",encoding="utf-8")
    (EDITOR/"M01EastRidgePolish02Authoring.cs").write_text(cs,encoding="utf-8")
    print("EAST_RIDGE_POLISH02 five exports and independent installer generated; retain A7 and INTERIOR12B.")


if __name__ == "__main__":
    main()

"""D2_POLISH01: hand-placed support faces and short oblique folds.

The accepted-as-working D2 export is read-only. No noise field, no crest
sculpt and no modification of the flight-crossing triangles. The fixed IDs
are checked against the exact reproducible D2 generator before use.
"""
import importlib.util
import json
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location(
    "east02d", ROOT / "Tools/Blender/MASSIF_EAST02D/sculpt.py")
d = importlib.util.module_from_spec(spec)
spec.loader.exec_module(d)
t = d.trials
layout = d.layout
OUT = d.OUT / "D2_POLISH01_mesh.json"

# Signed east/up/north moves, in world units. Deliberately unequal.
# Northern shoulder: spread its support down and out across the lower face.
# Middle: short diagonal transition into a shaded return, not a deep crack.
# Southern shoulder: stagger the supporting plane; retain the upper lip.
MOVES = {
    2621: (-2,-8,1), 2630: (2,-8,0), 2632: (4,-18,-2),
    2633: (1,-8,0), 2635: (3,-7,0), 2642: (1.2,-17,0),
    2644: (1.8,8,-4), 2645: (-1,2,-1), 2647: (-3,8,1),
    2654: (-2.5,12,0), 2656: (-2,-12,2), 2657: (-1,0,1),
    2659: (-3,-7,-1), 2666: (1.8,-19,0), 2668: (.7,-10,-3),
    2669: (1,-5,1), 2671: (2,-5,-1), 2678: (1.8,4,0),
    2680: (-1.5,12,3), 2681: (1,-8,0),
}


def build(base, accepted, parent):
    old = base["vertices"]
    faces = base["faces"]
    half = len(old)//2
    prior_half = len(accepted["vertices"])//2
    top_count = next(i for i,f in enumerate(faces) if max(t.source.ids(f)) >= half)
    locked = set(base["rim"])
    for f in faces:
        if t.source.e.crossing(old,f):
            locked.update(k % half for k in t.source.ids(f))
    moves = dict(MOVES)
    authored = dict(parent)
    # Keep B's nested points coherent with their three parent corners.
    for i,(face_index,weights,_) in enumerate(t.FOLDS["B"],prior_half):
        corners = t.source.ids(accepted["faces"][face_index])
        authored[i] = frozenset.union(*(parent[k] for k in corners))
        delta = tuple(sum(moves.get(k,(0,0,0))[j]*w for k,w in zip(corners,weights))
                      for j in range(3))
        if any(delta):
            moves[i] = delta
    verts = [p.copy() for p in old]
    for k,delta in moves.items():
        assert k not in locked and 100 < old[k]["y"] < 267, ("protected point",k)
        assert all(125<=r<=133 and 3<=c<=7 for r,c in authored[k]), (k,authored[k])
        verts[k] = t.moved(old[k],delta)
        p = verts[k]
        verts[k+half] = layout.p(p["x"],old[k+half]["y"],p["z"])
    uvs = list(base["cornerUV"])
    affected = set()
    min_ratio = 1.
    min_quality = 1.
    for i,f in enumerate(faces):
        ids = t.source.ids(f)
        if not any(k % half in moves for k in ids):
            continue
        if i < top_count:
            affected.add(i)
            assert f["label"] == 1, ("non-rock face",i)
            assert all(125<=r<=133 and 3<=c<=7 for k in ids for r,c in authored[k]), ("scope",i)
            a,b = t.coordinates(old,ids),t.coordinates(verts,ids)
            ratio = t.projected(b)/t.projected(a)
            quality = t.quality(b)
            assert ratio > .25, ("folded projection",i,ratio)
            assert quality > min(.049,t.quality(a)*.80), ("sliver",i,quality)
            min_ratio = min(min_ratio,ratio)
            min_quality = min(min_quality,quality)
        for j,k in enumerate(ids):
            if (old[k]["x"],old[k]["z"]) != (verts[k]["x"],verts[k]["z"]):
                uvs[i*3+j] = t.atlas(verts[k],f["label"])
    assert all(verts[k]==old[k] and verts[k+half]==old[k+half] for k in locked)
    assert max(p["y"] for p in verts)==max(p["y"] for p in old)
    assert t.crossing_signature(verts,faces,uvs)==t.crossing_signature(old,faces,base["cornerUV"])
    assert t.crossing_signature(verts,faces,uvs)==t.crossing_signature(
        accepted["vertices"],accepted["faces"],accepted["cornerUV"])
    candidate = {**base,"vertices":verts,"cornerUV":uvs}
    layout.validate(candidate,top_count,half)
    print(f"D2_POLISH01: {len(moves)} moved upper points, {len(affected)} affected upper faces; "
          f"max {max(math.dist(layout.xyz(old[k]),layout.xyz(verts[k])) for k in moves):.2f}u; "
          f"minimum projection ratio {min_ratio:.3f}, minimum quality {min_quality:.4f}; exact crossing")
    return candidate


def main():
    def read(path):
        return json.loads(path.read_text(encoding="utf-8-sig"))
    accepted = read(t.source.OUTPUT)
    parent = t.parents()
    b = read(t.OUT / "B_mesh.json")
    base = read(d.OUT / "D2_mesh.json")
    assert b == t.build(accepted,"B",parent), "saved B is not the documented source"
    assert base == d.build(b,accepted,"D2",parent), "saved D2 is not the documented source"
    data = build(base,accepted,parent)
    serialized = json.dumps(data,separators=(",",":"))+"\n"
    if OUT.exists():
        assert read(OUT)==data, "existing POLISH01 export differs; do not overwrite a saved study"
    else:
        OUT.write_text(serialized,encoding="utf-8")
    print(OUT)


if __name__ == "__main__":
    main()

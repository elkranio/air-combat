"""POLISH02: replace the old near-horizontal crown band with an inward riser.

The approved rough POLISH01 outer face (columns 0..7), all XZ coordinates,
UVs, materials, flight-crossing triangles and paired underside stay exact.
Only two interior high control bands are raised, with end blends outside
matched hero/flyby views. No terrain-wide generation or grass modeling.
"""
import importlib.util
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location(
    "polish01", ROOT / "Tools/Blender/MASSIF_EAST02D_POLISH01/sculpt.py")
p01 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p01)
t = p01.t
layout = p01.layout
OUT = p01.d.OUT / "D2_POLISH02_mesh.json"


def weight(row):
    if row < 116 or row > 151:
        return 0.
    if row < 121:
        return (row - 116) / 5.
    if row > 145:
        return (151 - row) / 6.
    return 1.


def build(base):
    old = base["vertices"]
    faces = base["faces"]
    half = len(old)//2
    top_count = next(i for i,f in enumerate(faces) if max(t.source.ids(f)) >= half)
    assert (half, len(faces), top_count) == (2771, 11080, 5154), "unexpected POLISH01 topology"
    locked = set(base["rim"])
    for f in faces:
        if t.source.e.crossing(old,f):
            locked.update(k % half for k in t.source.ids(f))
    verts = [p.copy() for p in old]
    moved = set()
    for row in range(117,151):
        crest = old[row*14+7]["y"]
        for col,rise in ((8,105.),(9,180.)):
            k = row*14+col
            p = old[k]
            assert k not in locked and p["y"] > 300.
            y = p["y"] + (crest+rise-p["y"])*weight(row)
            verts[k] = layout.p(p["x"],y,p["z"])
            moved.add(k)
    assert len(moved) == 68
    assert all(verts[k]==old[k] for k in locked)
    assert all(verts[k]==old[k] for k in range(half,len(old)))
    affected = 0
    min_quality = 1.
    for i,f in enumerate(faces):
        ids = t.source.ids(f)
        if not any(k in moved for k in ids):
            continue
        assert i < top_count and f["label"] == 1, ("not upper rock",i)
        a,b = t.coordinates(old,ids),t.coordinates(verts,ids)
        assert t.projected(a)==t.projected(b)>0, ("changed projection",i)
        q = t.quality(b)
        assert q > min(.049,t.quality(a)*.80), ("sliver",i,q)
        min_quality = min(min_quality,q)
        affected += 1
    assert affected == 227, affected
    uvs = base["cornerUV"]
    assert t.crossing_signature(verts,faces,uvs)==t.crossing_signature(old,faces,uvs)
    candidate = {**base,"vertices":verts}
    layout.validate(candidate,top_count,half)
    print(f"POLISH02: {len(moved)} high interior points, {affected} upper faces; "
          f"crest {max(p['y'] for p in verts):.2f}; min quality {min_quality:.4f}; exact flight section")
    return candidate


def main():
    def read(path):
        return json.loads(path.read_text(encoding="utf-8-sig"))
    accepted = read(t.source.OUTPUT)
    parent = t.parents()
    b = read(t.OUT / "B_mesh.json")
    d2 = read(p01.d.OUT / "D2_mesh.json")
    assert b == t.build(accepted,"B",parent), "saved B differs"
    assert d2 == p01.d.build(b,accepted,"D2",parent), "saved D2 differs"
    base = read(p01.OUT)
    assert base == p01.build(d2,accepted,parent), "saved POLISH01 differs"
    data = build(base)
    if OUT.exists():
        assert read(OUT)==data, "existing POLISH02 differs; do not overwrite a saved study"
    else:
        OUT.write_text(json.dumps(data,separators=(",",":"))+"\n",encoding="utf-8")
    print(OUT)


if __name__ == "__main__":
    main()

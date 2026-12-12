"""Three authored relief compositions on the saved EAST02C Trial B wall.

Each table defines signed world-space sculpt moves on the main bands of the
outer wall. Existing edge and face inserts follow their parents. Selected
midpoints articulate the broad planes where they turn under gameplay light.
"""
import argparse
import importlib.util
import json
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Resources/Blender/MASSIF_EAST02D"
SPEC = importlib.util.spec_from_file_location(
    "east02c_trials", ROOT / "Tools/Blender/MASSIF_EAST02C_TRIALS/sculpt.py")
trials = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(trials)
layout = trials.layout
COLS = 14

# Row: (X, Y, Z) offsets at columns 4–6. Unspecified controls stay fixed.
# These profiles define the large surfaces. The selected edge moves below are
# bevel/return controls, rather than a second distribution of noise.
PROFILES = {
    # Two opposed turns meet across a broad unbroken face. Leave the north
    # cap broad and let the southern break begin below it on a diagonal.
    "D1": {
        127: ((0,6,0),(-2,-8,0),(0,-5,0)),
        128: ((-2,-15,2),(4,8,-2),(0,-13,-2)),
        129: ((-1,-27,4),(1,-26,2),(-4,-28,-1)),
        130: ((3,24,-2),(9,18,-4),(2,-31,-2)),
        131: ((0,13,0),(-5,42,1),(3,18,3)),
        132: ((0,6,0),(-1,11,0),(2,19,0)),
    },
    # Narrow northern counterfort and wider southern load-bearing mass.
    # Lift the outer lips and tip the upper faces back into the massif.
    "D2": {
        126: ((0,4,0),(1,8,0),(0,0,0)),
        127: ((2,35,1),(7,32,1),(5,5,-2)),
        128: ((1,28,1),(7,50,1),(6,-20,0)),
        129: ((-2,-18,0),(-7,-9,1),(-7,-8,3)),
        130: ((2,25,-1),(10,29,-3),(8,-42,-3)),
        131: ((5,72,-2),(13,93,0),(6,2,2)),
        132: ((2,25,-1),(2,67,3),(1,29,5)),
    },
    # A southeast fracture bevel descends outward across several cross
    # sections. Two unequal planes terminate it into the neighboring wall.
    "D3": {
        127: ((0,-5,0),(-2,-8,-1),(0,-10,0)),
        128: ((1,9,0),(-4,-24,-1),(4,-28,3)),
        129: ((6,-7,-1),(-3,-34,3),(7,-42,2)),
        130: ((-3,-17,3),(8,27,-2),(7,-31,1)),
        131: ((6,32,0),(8,51,-1),(-3,13,4)),
        132: ((7,26,-2),(0,38,-1),(-4,30,0)),
    },
}

# Conforming edge inserts located by their coarse parent coordinates.
RETURNS = {
    "D1": {(129.5,4.0):(0,-9,1), (130.0,4.5):(-1,-4,1),
           (130.5,4.5):(2,13,-1), (131.0,5.5):(2,-10,0)},
    "D2": {(128.0,5.5):(1,-9,1), (129.5,4.5):(-3,-6,0),
           (130.5,4.0):(2,10,-1), (131.0,5.5):(3,-7,0),
           (131.5,5.0):(1,6,0), (131.5,5.5):(1,-2,0)},
    "D3": {(129.5,5.5):(1,-11,1), (130.0,5.5):(2,-11,1),
           (130.5,5.0):(1,-5,1), (130.5,4.5):(1,8,-1),
           (131.0,4.5):(2,10,-1), (131.5,4.0):(1,7,-1)},
}


def build(base, accepted, variant, parent):
    old = base["vertices"]
    half = len(old)//2
    prior_half = len(accepted["vertices"])//2
    faces = base["faces"]
    top_count = next(i for i,face in enumerate(faces) if max(trials.source.ids(face)) >= half)
    locked = set(base["rim"])
    for face in faces:
        if trials.source.e.crossing(old,face):
            locked.update(i % half for i in trials.source.ids(face))

    controls = {row*COLS+col:delta for row,profile in PROFILES[variant].items()
                for col,delta in zip(range(4,7),profile)}
    delta = {}
    top = [v.copy() for v in old[:half]]
    for i, keys in parent.items():
        if i in locked:
            assert i not in controls
            continue
        coords = tuple(sum(p[j] for p in keys)/len(keys) for j in range(2))
        d = tuple(sum(controls.get(r*COLS+c,(0,0,0))[j] for r,c in keys)/len(keys)
                  for j in range(3))
        if len(keys) == 2:
            d = tuple(a+b for a,b in zip(d,RETURNS[variant].get(coords,(0,0,0))))
        if any(d):
            assert all(125<=r<=133 and 3<=c<=7 for r,c in keys)
            # The deep lips need room in the narrow projected outer bands.
            # Hold their authored elevation and reduce only the plan shift.
            if variant in ("D2","D3"):
                d = (.75*d[0],d[1],.75*d[2])
            delta[i] = d
            top[i] = trials.moved(old[i],d)

    # Move the existing B inserts with the same parent face, preserving B's
    # asymmetric nested relief where it supports the newly shaped plane.
    for i,(face_index,weights,_) in enumerate(trials.FOLDS["B"],prior_half):
        corners = trials.source.ids(accepted["faces"][face_index])
        d = tuple(sum(delta.get(k,(0,0,0))[j]*a for k,a in zip(corners,weights)) for j in range(3))
        if any(d):
            assert i not in locked
            top[i] = trials.moved(old[i],d)
            delta[i] = d

    verts = top + [layout.p(p["x"],old[i+half]["y"],p["z"]) for i,p in enumerate(top)]
    uvs = list(base["cornerUV"])
    affected = []
    min_quality = 1.
    for i,face in enumerate(faces):
        corners = trials.source.ids(face)
        if not any(k % half in delta for k in corners):
            continue
        if i < top_count:
            affected.append(i)
            original = trials.coordinates(old,corners)
            changed = trials.coordinates(verts,corners)
            old_quality = trials.quality(original)
            new_quality = trials.quality(changed)
            min_quality = min(min_quality,new_quality)
            assert trials.projected(changed) > .21*trials.projected(original), (
                variant,"folded projection",i,corners)
            assert new_quality > min(.049,old_quality*.80), (
                variant,"sliver",i,corners,round(new_quality,4),round(old_quality,4))
        for j,k in enumerate(corners):
            if (old[k]["x"],old[k]["z"])!=(verts[k]["x"],verts[k]["z"]):
                uvs[i*3+j] = trials.atlas(verts[k],face["label"])

    assert max(p["y"] for p in verts)==max(p["y"] for p in old)
    assert all(verts[k]==old[k] and verts[half+k]==old[half+k] for k in locked)
    signature = trials.crossing_signature
    assert signature(verts,faces,uvs)==signature(old,faces,base["cornerUV"])
    assert signature(verts,faces,uvs)==signature(
        accepted["vertices"],accepted["faces"],accepted["cornerUV"])
    candidate = {**base,"vertices":verts,"cornerUV":uvs}
    layout.validate(candidate,top_count,half)

    nested_parents = {i:frozenset.union(*(parent[k] for k in trials.source.ids(
        accepted["faces"][f]))) for i,(f,_,_) in enumerate(trials.FOLDS["B"],prior_half)}
    authored = parent | nested_parents
    all_affected = {k for i in affected for k in trials.source.ids(faces[i])}
    rows = {r for k in all_affected for r,c in authored[k]}
    assert 125<=min(rows)<=max(rows)<=133
    points = trials.coordinates(verts,all_affected)
    bounds = [(round(min(p[i] for p in points),2),round(max(p[i] for p in points),2)) for i in range(3)]
    point_max = max(math.dist(layout.xyz(old[i]),layout.xyz(verts[i])) for i in delta)
    print(f"{variant}: rows {min(rows)}..{max(rows)}, XYZ {bounds}; {len(affected)} upper faces, "
          f"{len(delta)} moved points, up to {point_max:.2f}u; minimum changed upper quality {min_quality:.4f}")
    return candidate


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("variants",nargs="*",metavar="D1|D2|D3")
    variants = parser.parse_args().variants or tuple(PROFILES)
    if any(v not in PROFILES for v in variants):
        parser.error("variant must be D1, D2 or D3")
    accepted = json.loads(trials.source.OUTPUT.read_text(encoding="utf-8-sig"))
    base = json.loads((trials.OUT/"B_mesh.json").read_text(encoding="utf-8-sig"))
    parent = trials.parents()
    assert base == trials.build(accepted,"B",parent), "saved B differs from the documented geometry"
    OUT.mkdir(parents=True,exist_ok=True)
    for variant in variants:
        data = build(base,accepted,variant,parent)
        (OUT/f"{variant}_mesh.json").write_text(json.dumps(data,separators=(",",":"))+"\n",encoding="utf-8")


if __name__ == "__main__":
    main()

"""Three direct derivatives of the accepted EAST02C export.

The locked parent faces below are identified in the gameplay projection around
(X1252.85, Y78, Z120.16), pitch 50 and orthographic size 80. IDs refer to the accepted
flat-shaded export, not the pre-subdivision grid. Run sculpt.py A B C to rebuild.
"""
import argparse
import importlib.util
import json
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Resources/Blender/MASSIF_EAST02C_TRIALS"
spec = importlib.util.spec_from_file_location("east02c", ROOT / "Tools/Blender/MASSIF_EAST02C/sculpt.py")
source = importlib.util.module_from_spec(spec)
spec.loader.exec_module(source)
layout = source.b

# Face ID, barycentric location, and requested East / up / North fold.
# Unequal positions and relief break up the primary wall on oblique axes.
FOLDS = {
    # Understated folds in a few broad planes; the face around them stays quiet.
    "A": [(3609,(.38,.29,.33),(1.4,-1.7,-.3)),
          (3661,(.29,.40,.31),(1.9,-1.5,.4)),
          (3663,(.31,.36,.33),(-1.6,1.9,-.6)),
          (3668,(.36,.28,.36),(1.8,-1.2,.3)),
          (3711,(.28,.37,.35),(-1.3,1.7,.2))],
    # Shared angular break across c4.5–5.5 plus three linked secondary planes.
    "B": [(3616,(.37,.32,.31),(-2.7,2.4,1.2)),
          (3664,(.30,.38,.32),(3.1,-2.5,-.4)),
          (3665,(.35,.32,.33),(2.6,-2.6,-.2)),
          (3668,(.32,.36,.32),(-3.1,2.1,1.3)),
          (3711,(.33,.36,.31),(2.7,-2.0,-.8))],
    # Larger connected folds, with a quiet lower wall and a single steep upper turn.
    "C": [(3669,(.34,.32,.34),(4.5,-4.5,-1.4)),
          (3670,(.37,.36,.27),(-4.3,3.8,1.8)),
          (3727,(.46,.27,.27),(1.8,-9.6,-.9))],
}

# Coherent movement of existing shared vertices to pitch whole panels.
# Includes reconstructed midpoints; no grid-index arithmetic on those IDs.
BREAKS = {
    "A": {},
    "B": {2669:(2.0,1.5,-.8),2671:(3.9,-2.5,-1.7),2672:(3.0,-3.3,-1.4),
          2679:(-2.6,1.9,1.2),2674:(-1.6,2.4,.7),2659:(1.2,-1.7,-.5)},
    "C": {1825:(-1.2,-4.2,0),2672:(-2.1,-5.7,.8),2674:(3.3,-7.2,-1.4),
          2675:(2.3,-8.5,-1.6),2682:(1.4,-13.7,-.5),1840:(.5,-17.2,-.4),
          2686:(.7,-7.0,-.3),2685:(0,-8.0,0)},
}


def coordinates(vertices, indices):
    return [layout.xyz(vertices[i]) for i in indices]


def moved(point, delta, scale=1):
    return layout.p(*(a+b*scale for a,b in zip(layout.xyz(point),delta)))


def projected(points):
    a,b,c = points
    return layout.cross(layout.sub(b,a),layout.sub(c,a))[1]


def quality(points):
    a,b,c = points
    area2 = math.hypot(*layout.cross(layout.sub(b,a),layout.sub(c,a)))
    return area2/max(math.dist(a,b)**2,math.dist(b,c)**2,math.dist(c,a)**2)


def crossing_signature(vertices, faces, uvs):
    return [(tuple(coordinates(vertices,source.ids(f))), f["label"], uvs[i*3:i*3+3])
            for i,f in enumerate(faces) if source.e.crossing(vertices,f)]


def atlas(point, label):
    return {"x":layout.f32(.045+.40*((point["x"]+1100)/3300)+.5*label),
            "y":layout.f32(.545+.40*((point["z"]+1800)/4500))}


def parents():
    coarse,top_count,n,_ = layout.build()
    east02 = json.loads(source.SOURCE.read_text(encoding="utf-8-sig"))
    indices = {i:frozenset({divmod(i,source.COLS)}) for i in range(n)}
    for (a,b),i in source.mid_index(coarse,east02,n,top_count).items():
        indices[i] = indices[a] | indices[b]
    return indices


def build(base, trial, parent):
    old = base["vertices"]
    half = len(old)//2
    faces = base["faces"]
    top_count = next(i for i,f in enumerate(faces) if max(source.ids(f)) >= half)
    top = [v.copy() for v in old[:half]]
    protected = set(base["rim"])
    for f in faces:
        if source.e.crossing(old,f):
            protected.update(source.ids(f))
    adjacent = {}
    for i,f in enumerate(faces[:top_count]):
        for vertex in source.ids(f):
            adjacent.setdefault(vertex,set()).add(i)

    changes = BREAKS[trial]
    affected = set().union(*(adjacent[i] for i in changes))
    for k in changes:
        assert k not in protected and old[k]["y"] > 125
    for attempt in range(7):
        scale = .8**attempt
        for i,delta in changes.items():
            top[i] = moved(old[i],delta,scale)
        if all(
            projected(coordinates(top,t)) > .38*projected(coordinates(old,t)) and
            quality(coordinates(top,t)) >= min(.065,.95*quality(coordinates(old,t)))
            for t in (source.ids(faces[i]) for i in affected)
        ):
            break
    else:
        raise ValueError(f"{trial}: broad fold would produce a sliver")

    nested = {}
    offsets = []
    for i,weights,delta in FOLDS[trial]:
        f = faces[i]
        t = source.ids(f)
        assert i < top_count and f["label"] == 1 and min(top[k]["y"] for k in t)>118
        assert not source.e.crossing(old,f)
        pts = coordinates(top,t)
        center = layout.p(*(sum(p[j]*a for p,a in zip(pts,weights)) for j in range(3)))
        for attempt in range(8):
            point = moved(center,delta,.8**attempt)
            triangles = [(a,b,layout.xyz(point)) for a,b in layout.edges(pts)]
            if all(projected(t)>projected(pts)*.13 and quality(t)>=.065 for t in triangles):
                break
        else:
            raise ValueError(f"{trial}: nested face {i} would be too thin")
        nested[i] = len(top)
        top.append(point)
        offsets.append(math.dist(layout.xyz(center),layout.xyz(point)))
        affected.add(i)

    new_half = len(top)
    verts = top + [layout.p(v["x"],-120,v["z"]) for v in top]
    out_faces,out_uv = [],[]
    changed = {i for i in changes if top[i]!=old[i]}

    def append(t,f,uv_by_id):
        out_faces.append({**f, **dict(zip("abc",t))})
        out_uv.extend(uv_by_id[k] if k in uv_by_id else atlas(verts[k],f["label"]) for k in t)

    # Top and bottom use paired XZ triangulation; underside inserts stay coplanar.
    for i,f in enumerate(faces[:2*top_count]):
        old_ids = source.ids(f)
        t = tuple(k if k<half else k-half+new_half for k in old_ids)
        uv = {j:base["cornerUV"][i*3+c] for c,(k,j) in enumerate(zip(old_ids,t))
              if k%half not in changed or (old[k]["x"]==verts[j]["x"] and old[k]["z"]==verts[j]["z"])}
        mid = nested.get(i%top_count)
        if mid is None:
            append(t,f,uv)
        else:
            j=mid if i<top_count else mid+new_half
            for a,b in layout.edges(t):
                append((a,b,j),f,uv)

    for i,f in enumerate(faces[2*top_count:],2*top_count):
        t = tuple(k if k<half else k-half+new_half for k in source.ids(f))
        append(t,f,dict(zip(t,base["cornerUV"][i*3:i*3+3])))

    before_rows = set()
    visible_extent = []
    for i in sorted(affected):
        t = source.ids(faces[i])
        rc = set().union(*(parent[k] for k in t))
        assert all(125<=r<=133 and 3<=c<=7 for r,c in rc), (trial,i,rc)
        before_rows.update(r for r,_ in rc)
        visible_extent.extend(coordinates(top,t))
        if i in nested:
            visible_extent.append(layout.xyz(top[nested[i]]))
    assert all(verts[k if k<half else k-half+new_half]==old[k] for k in protected)
    assert max(p["y"] for p in verts)==max(p["y"] for p in old)
    assert crossing_signature(verts,out_faces,out_uv)==crossing_signature(old,faces,base["cornerUV"])
    assert all(verts[i]==old[i] for i in range(half) if i not in changed)

    candidate = {**base,"vertices":verts,"faces":out_faces,"cornerUV":out_uv}
    # The upper and lower surfaces share a simple projected rim, strictly
    # positive upper facets and aligned separated columns, with a vertical skirt.
    layout.validate(candidate,top_count+2*len(nested),new_half)
    xyz = [(round(min(p[i] for p in visible_extent),2),round(max(p[i] for p in visible_extent),2)) for i in range(3)]
    disp = max((math.dist(layout.xyz(old[i]),layout.xyz(top[i])) for i in changed),default=0)
    print(f"{trial}: rows {min(before_rows)}..{max(before_rows)}, visible changed-face bounds XYZ {xyz}, "
          f"{len(affected)} parent faces, {len(changed)} shared points (max {disp:.2f}u), "
          f"{len(nested)} nested points (max {max(offsets):.2f}u), exact crossing XYZ, labels and UV")
    return candidate


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trials",nargs="*",metavar="A|B|C")
    args = parser.parse_args()
    if any(trial not in FOLDS for trial in args.trials):
        parser.error("trial must be A, B or C")
    base = json.loads(source.OUTPUT.read_text(encoding="utf-8-sig"))
    assert base==source.build(), "installed EAST02C differs from the accepted generator"
    parent = parents()
    OUT.mkdir(parents=True,exist_ok=True)
    for trial in args.trials or ("A","B","C"):
        data = build(base,trial,parent)
        (OUT/f"{trial}_mesh.json").write_text(json.dumps(data,separators=(",",":"))+"\n",encoding="utf-8")


if __name__=="__main__":
    main()

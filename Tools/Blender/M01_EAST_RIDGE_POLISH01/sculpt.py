"""Art-directed derivatives of the six active M01 east-ridge meshes.

Run with Python from the checkout. The installed mesh data and atlas tiles come
from the actual active scene sources. The rim and buried closure are retained.
"""
import json
import math
import struct
from collections import Counter, defaultdict
from itertools import product
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
BANK = ROOT / "Resources/Blender"
OUT = BANK / "M01_EAST_RIDGE_POLISH01"
COLS = 23
ALTITUDE = 78.001

# North-to-south rows. Each tuple gives row, crest column, peak height, valley-side
# displacement, and flank character (negative scarp, positive broad shoulder).
# Deliberately unequal offsets, saddles and peaks; snow fields below are separate.
CRESTS = {
    # Low, wide crown shoulder, with a bare saddle and a smaller transverse spur.
    12: [(3,9,147,0,.4),(6,10,153,16,.6),(9,12,164,29,.7),(12,13,157,24,.4),
         (16,12,132,5,-.4),(20,10,143,12,.1),(24,10,171,31,.6),(28,12,157,15,.2)],
    # Long hollow under the north face of the tallest independent east peak.
    13: [(4,10,142,0,.1),(8,9,153,12,-.1),(12,10,172,26,.1),(16,11,190,43,.5),
         (19,13,213,50,.6),(23,13,187,32,.2),(27,12,144,6,-.7),(31,11,138,4,-.5),
         (35,10,155,15,.2),(39,10,149,10,.5)],
    # A quiet, broken link. One shelf-like buttress is diagonal and falls away.
    14: [(4,12,145,0,.2),(8,11,158,13,.4),(12,10,147,18,-.4),(16,10,135,6,-.7),
         (20,11,145,11,-.2),(24,12,168,26,.5),(27,13,178,38,.8),(31,12,157,25,.5),
         (36,11,161,13,.3)],
    # Central dominant spur above the bend; broad south-sloping secondary mass.
    15: [(4,10,160,0,.1),(8,10,155,10,-.3),(12,11,179,27,.2),(16,13,205,49,.7),
         (20,13,193,44,.3),(24,11,171,24,-.2),(28,10,149,10,-.7),(32,10,162,20,.3),
         (36,11,185,31,.8),(39,10,155,11,.2)],
    # Oblique break at the elbow with an exposed toe and longer, bare saddle.
    16: [(4,10,174,10,.4),(8,11,185,21,.7),(12,12,171,27,.2),(16,12,147,13,-.6),
         (20,11,137,6,-.5),(24,10,148,8,-.4),(28,10,171,24,.2),(32,12,192,37,.7),
         (36,12,164,19,.4),(39,11,136,9,-.2)],
    # A broad south terminal with a split flank and taper well beyond the boundary.
    17: [(4,11,154,3,.1),(8,11,161,15,.2),(12,10,143,11,-.5),(16,10,151,15,-.3),
         (20,11,181,31,.4),(24,13,207,49,.8),(28,14,191,44,.5),(32,13,160,25,-.2),
         (36,11,168,24,.3),(39,10,187,33,.6),(42,11,149,15,.1),(44,13,87,0,-.2)],
}

# Directional rock features: row, column, half-length, half-width, relief, slant.
# Paired signed features define flanks and gullies on the actual mesh.
RIBS = {
    12: [(8,15.2,5,3.8,29,.76),(13,15.9,5,2.4,-12,.67),(15,8.2,5,3.5,20,-.44),
         (19,7.9,5,2.6,-14,-.38),(22,7.4,6,3.1,24,-.47),(25,15.4,4.7,3.4,23,-.8)],
    13: [(11,8.2,7,3.4,18,-.46),(17,16.3,8.5,4.3,37,.73),(22,16,6.6,2.5,-21,.64),
         (17,8.4,7.6,4.1,37,-.62),(22,8.6,6,2.8,-19,-.48),
         (28,7.3,5,3,16,.62),(35,15.2,6,3.4,20,-.77)],
    14: [(8,14.2,5,3.2,16,.73),(20,7.5,8,2.8,-12,.63),(24,15.9,8,4.5,34,-.53),
         (24,8.4,7.3,4.3,25,.54),(29,7.9,4.4,2.8,-15,.57),
         (30,17,5,2.6,-14,-.43),(35,8.1,5,3.8,19,.43)],
    15: [(10,15.3,6,3,18,-.68),(16,17.4,8.3,4.6,37,.60),(21,17.3,7,2.8,-18,.61),
         (17,8.6,7,3.6,32,-.6),(22,9.0,5.5,2.8,-17,-.53),
         (34,15.7,7,4.3,32,-.69),(37,7.3,6,3.6,21,-.63)],
    16: [(8,14.8,6,4,27,.6),(16,7.2,6,3.0,12,-.5),(22,14.7,7,3,-12,.87),
         (28,8.6,7,4,31,-.64),(33,8.2,5.4,2.5,-21,-.55),
         (32,16.7,6.7,4.4,32,-.61),(38,15.4,4,3,-13,-.45)],
    17: [(13,15.2,6,3.5,19,-.65),(22,16.8,8,4.5,35,.60),(27,16.8,7.2,2.6,-19,.67),
         (21,8.6,7.5,3.8,31,-.48),(27,9.3,6,2.6,-20,-.50),
         (36,14.8,6.3,4.6,24,-.73),(38,8,6,3.5,25,.53)],
}

# Local leeward snow fields. A narrow, slanted distribution gives snow tongues
# and exposed rock at summits. More of the south stays bare.
SNOW = {
    12: [(5,11,6,3.7,143,.60),(24,11.3,5,2.0,155,-.3)],
    13: [(19.5,13,7.1,3.3,166,-.38),(22.5,10.3,4.2,1.35,157,.1)],
    14: [(26.8,12.9,3.6,2.1,159,-.40)],
    15: [(16.7,12.9,6.2,3.2,170,-.48),(35,13.2,5.1,2.3,161,-.30)],
    16: [(7,12.8,4.8,2.3,161,.38),(32.4,12.4,5.3,2.6,163,-.69)],
    17: [(24,13.0,6.8,3.1,174,.52),(28,15.8,4.5,1.6,152,.39),(38.9,9.3,4.5,2.3,162,-.35)],
}

DIST = (0,.12,.26,.43,.58,.76,.9,1)
EAST = (1,.87,.72,.52,.33,.15,.035,0)
WEST = (1,.85,.66,.47,.29,.135,.028,0)
SHOULDER = (0,.027,.085,.075,.03,-.034,-.012,0)
PLAN_SHIFT = {12:.32,13:.58,14:.65,15:.12,16:.19,17:.66}


def ids(face):
    return [face[k] for k in "abc"]


def pairs(triangle):
    return zip(triangle, triangle[1:] + triangle[:1])


def normal(a, b, c):
    u = [b[k]-a[k] for k in "xyz"]
    v = [c[k]-a[k] for k in "xyz"]
    return (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])


def smooth(t):
    t = min(1., max(0., t))
    return t*t*(3-2*t)


def sample(knots, x):
    if x <= knots[0][0]:
        return knots[0][1]
    for (a,v),(b,w) in zip(knots, knots[1:]):
        if x <= b:
            return v+(w-v)*(x-a)/(b-a)
    return knots[-1][1]


def crest(chunk, row):
    return [sample([(s[0], s[i]) for s in CRESTS[chunk]], row) for i in range(1,5)]


def relief(chunk, r, c):
    value = 0.
    for row,col,length,width,height,slant in RIBS[chunk]:
        distance = abs(r-row)/length + abs(c-col-slant*(r-row))/width
        value += height * max(0., 1-distance)
    return value


def section(row):
    return [(j+(ALTITUDE-a["y"])/(b["y"]-a["y"]))
            for j,(a,b) in enumerate(zip(row,row[1:]))
            if (a["y"] > ALTITUDE) != (b["y"] > ALTITUDE)]


def float32(value):
    return struct.unpack("f", struct.pack("f",value))[0]


def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))


def cross(a,b):
    return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])


def dot(a,b):
    return sum(x*y for x,y in zip(a,b))


def triangles_intersect(a,b):
    ae,be = ([sub(q,p) for p,q in pairs(t)] for t in (a,b))
    an,bn = cross(ae[0],ae[1]),cross(be[0],be[1])
    axes = [an,bn,*[cross(u,v) for u,v in product(ae,be)]]
    # Include the planar edge axes for coplanar faces.
    axes.extend(cross(n,e) for n,es in ((an,ae),(bn,be)) for e in es)
    for axis in axes:
        scale = math.hypot(*axis)
        if scale <= 1e-10:
            continue
        ap,bp = ([dot(p,axis) for p in t] for t in (a,b))
        if max(ap) < min(bp)-1e-6*scale or max(bp) < min(ap)-1e-6*scale:
            return False
    return True


def verify_intersections(chunk, vertices, faces, half, cap_count):
    positions = [tuple(p[k] for k in "xyz") for p in vertices]
    grid = defaultdict(set)
    tested = []
    for fi,face in enumerate(faces):
        indices = set(ids(face))
        triangle = tuple(positions[i] for i in ids(face))
        low,high = zip(*[(min(a),max(a)) for a in zip(*triangle)])
        cells = list(product(*(range(math.floor(a/32),math.floor(b/32)+1) for a,b in zip(low,high))))
        candidates = set().union(*(grid[cell] for cell in cells))
        for i in candidates:
            other,points,minimum,maximum = tested[i]
            if indices & other or any(a > d or c > b for a,b,c,d in zip(low,high,minimum,maximum)):
                continue
            assert not triangles_intersect(triangle,points), ("intersecting faces",chunk,fi,i)
        for cell in cells:
            grid[cell].add(fi)
        tested.append((indices,triangle,low,high))
    top = lambda f: all(i < half or i >= 2*half for i in ids(f))
    upper_count = sum(top(f) for f in faces)
    assert upper_count >= cap_count
    for face in faces:
        if top(face):
            assert normal(*(vertices[i] for i in ids(face)))[1]>0, ("upper projection fold",chunk,face)


def verify_section(chunk, vertices, faces, altitude):
    contour = defaultdict(set)
    for face in faces:
        cuts = []
        for a,b in pairs(ids(face)):
            ya,yb = vertices[a]["y"],vertices[b]["y"]
            if (ya > altitude) == (yb > altitude):
                continue
            cuts.append((a,a) if ya == altitude else (b,b) if yb == altitude
                        else tuple(sorted((a,b))))
        if cuts and cuts[0] != cuts[1]:
            assert face["label"] == 1, ("section crosses non-rock face",chunk,altitude)
            a,b = cuts
            contour[a].add(b)
            contour[b].add(a)
    assert contour and all(len(neighbors)==2 for neighbors in contour.values()), ("open section",chunk,altitude)
    visited = set()
    remaining = [next(iter(contour))]
    while remaining:
        edge = remaining.pop()
        if edge not in visited:
            visited.add(edge)
            remaining.extend(contour[edge]-visited)
    assert len(visited)==len(contour), ("disconnected section",chunk,altitude)


def form(src, chunk):
    old = src["vertices"]
    points = [p.copy() for p in old]
    half = len(old)//2
    rows = half//COLS
    for r in range(1,rows-1):
        start = r*COLS
        row = old[start:start+COLS]
        limits = section(row)
        if len(limits) != 2:
            continue
        axis,height,width,character = crest(chunk,r)
        blend = smooth((r-1)/5)*smooth((rows-2-r)/5)
        if chunk == 12:  # retain the geometry actually supporting APEX04D
            blend *= .35+.65*smooth((r-4)/8)
        dx = row[-1]["x"]-row[0]["x"]
        dz = row[-1]["z"]-row[0]["z"]
        span = math.hypot(dx,dz)
        for c in range(1,COLS-1):
            i = start+c
            inner = c >= axis
            far = row[-1 if inner else 0]["y"]
            u = (c-axis)/(22-axis) if inner else (axis-c)/axis
            profile = sample(tuple(zip(DIST,WEST if inner else EAST)), u)
            shoulder = character + (.65*width/50 if inner else 0)
            profile += shoulder*sample(tuple(zip(DIST,SHOULDER)),u)*(1. if inner else .53)
            target = far+(height-far)*profile
            # Retain the outside route and buried ends, with full sculpt above the
            # approach face. An inward rock mass gets freedom all the way to its toe.
            outside_guard = .24+.76*smooth((c-limits[0]-.45)/4)
            weight = blend*(1. if inner else outside_guard)
            points[i]["y"] += (target-row[c]["y"])*weight
            rock_weight = 1. if inner else (.63+.37*smooth((row[c]["y"]-84)/43))
            points[i]["y"] += relief(chunk,r,c)*smooth(abs(c-axis)/1.9)*blend*rock_weight
            shift = width*PLAN_SHIFT[chunk]*blend*smooth((c-4)/9)*smooth((22-c)/5)
            for p in (points[i],points[i+half]):
                p["x"] += dx/span*shift
                p["z"] += dz/span*shift
    return points


def retile(uv, previous, label):
    return {"x":uv["x"]+(.5*((label%2)-(previous%2))),
            "y":uv["y"]-(.5*((label//2)-(previous//2)))}


def classify(chunk, r, c, face, label):
    mean = sum(p["y"] for p in face)/3
    maximum = max(p["y"] for p in face)
    n = normal(*face)
    slope = n[1]/math.hypot(*n)
    for row,col,length,width,level,slant in SNOW[chunk]:
        distance = abs(r-row)/length + abs(c-col-slant*(r-row))/width
        if distance < 1 and mean > level+9*distance and slope > .24:
            return 2
    if chunk == 12 and r < 5 and label == 2 and mean > 128:
        return 2  # retain the existing snow tongue behind the crown shoulder
    # Grass belongs on forelands. The diagonal buttresses extend talus downslope;
    # sheltered, lower and gently inclined banks remain green.
    rock = relief(chunk,r,c)
    grass_limit = 54 + 7*slope - min(20,max(-5,rock)*.6)
    return 0 if maximum < min(64,grass_limit) and (slope > .47 or maximum < 25) else 1


def split(src, points, chunk, top):
    faces = src["faces"]
    adj = defaultdict(list)
    for i,f in enumerate(faces):
        for a,b in pairs(ids(f)):
            adj[tuple(sorted((a,b)))].append(i)
    marked = set()
    for i,f in enumerate(faces[:top]):
        corners = ids(f)
        p = [points[k] for k in corners]
        n = normal(*p)
        projected = abs(.766*n[1]+.643*n[2])/2
        if projected < 108 or min(v["y"] for v in p) < 92:
            continue
        choices = []
        for a,b in pairs(corners):
            edge = tuple(sorted((a,b)))
            if all(j<top and min(points[k]["y"] for k in ids(faces[j]))>87 for j in adj[edge]):
                choices.append((math.dist(tuple(points[a][k] for k in "xyz"),
                                          tuple(points[b][k] for k in "xyz")),edge))
        if choices:
            marked.add(max(choices)[1])

    mid = {}
    for a,b in sorted(marked):
        p,q = points[a],points[b]
        r,c = (a//COLS+b//COLS)/2,(a%COLS+b%COLS)/2
        delta = relief(chunk,r,c)-(relief(chunk,a//COLS,a%COLS)+relief(chunk,b//COLS,b%COLS))/2
        mid[a,b] = len(points)
        v = {k:(p[k]+q[k])/2 for k in "xyz"}
        v["y"] += min(4.5,max(-4.5,delta))
        points.append(v)

    output,uvs = [],[]
    for i,f in enumerate(faces):
        corners = ids(f)
        uvs_by_id = dict(zip(corners,src["cornerUV"][3*i:3*i+3]))
        m = [mid.get(tuple(sorted(e))) for e in pairs(corners)]
        rc = {k: (k//COLS,k%COLS) for k in corners}
        for (a,b),j in zip(pairs(corners),m):
            if j is not None:
                uvs_by_id[j] = {k:(uvs_by_id[a][k]+uvs_by_id[b][k])/2 for k in "xy"}
                rc[j] = tuple((u+v)/2 for u,v in zip(rc[a],rc[b]))
        count = sum(j is not None for j in m)
        if count == 0:
            triangles = [corners]
        elif count == 3:
            a,b,c = corners
            x,y,z = m
            triangles = [(a,x,z),(x,b,y),(z,y,c),(x,y,z)]
        else:
            start = next(j for j in range(3) if m[j] is not None and
                         (count==1 or m[(j+1)%3] is not None))
            a,b,c = (corners[(start+j)%3] for j in range(3))
            x,y = m[start],m[(start+1)%3]
            triangles = [(a,x,c),(x,b,c)] if count==1 else [(a,x,c),(x,y,c),(x,b,y)]
        for t in triangles:
            label = f["label"]
            if i < top:
                r,c = (sum(rc[j][axis] for j in t)/3 for axis in (0,1))
                label = classify(chunk,r,c,[points[j] for j in t],label)
            output.append({**f, **dict(zip("abc",t)), "label":label})
            uvs.extend(retile(uvs_by_id[j],f["label"],label) for j in t)
    return {**src,"vertices":points,"faces":output,"cornerUV":uvs},len(marked)


def validate(src, data, chunk, top):
    v = [{k:float32(p[k]) for k in "xyz"} for p in data["vertices"]]
    e = Counter()
    band = Counter()
    assert len({tuple(round(p[k]*1000) for k in "xyz") for p in v})==len(v)
    volume = 0.
    for f in data["faces"]:
        indices = ids(f)
        e.update(pairs(indices))
        p = [v[i] for i in indices]
        cross = normal(*p)
        assert math.hypot(*cross)>1e-5, ("degenerate",chunk,indices)
        volume += sum(p[0][k]*q for k,q in zip("xyz",cross))/6
        if min(x["y"] for x in p)<=ALTITUDE<=max(x["y"] for x in p):
            band[f["label"]] += 1
    assert volume>0 and all(n==1 and e[b,a]==1 for (a,b),n in e.items())
    assert len(v)-len(e)//2+len(data["faces"])==2 and band[0]==0 and band[2]==0
    assert all(src["vertices"][i]==data["vertices"][i] for i in src["rim"])
    half = len(src["vertices"])//2
    for r in range(half//COLS):
        a,b = (section(p[r*COLS:(r+1)*COLS]) for p in (src["vertices"],v))
        assert len(a)==len(b) and (not b or len(b)==2), ("section split",chunk,r,a,b)
        assert not a or abs(a[0]-b[0])<2.1,("outer section",chunk,r,a,b)
    for i,f in enumerate(data["faces"]):
        for uv in data["cornerUV"][3*i:3*i+3]:
            label=f["label"]
            assert .5*(label%2)-1e-6 <= uv["x"] <= .5*(label%2+1)+1e-6
            assert .5*(1-label//2)-1e-6 <= uv["y"] <= .5*(2-label//2)+1e-6
    verify_intersections(chunk,v,data["faces"],half,top)
    verify_section(chunk,v,data["faces"],78.)
    verify_section(chunk,v,data["faces"],float32(ALTITUDE))
    print(f"Layout_{chunk}: {len(src['vertices'])} -> {len(v)} welded vertices; "
          f"{len(src['faces'])} -> {len(data['faces'])} faces; "
          f"crest Y{max(p['y'] for p in v):.1f}; {band[1]} rock section faces")


def main():
    OUT.mkdir(parents=True,exist_ok=True)
    for chunk in CRESTS:
        name = f"Layout_{chunk}_mesh.json"
        bank = "M01_RIDGE_APEX01" if chunk==12 else "M01_RIDGE_LAYOUT_CORRECT02"
        src = json.loads((BANK/bank/name).read_text(encoding="utf-8"))
        half = len(src["vertices"])//2
        top = next(i for i,f in enumerate(src["faces"]) if max(ids(f))>=half)
        points = form(src,chunk)
        for f in src["faces"][:top]:
            a,b,c = ids(f)
            assert normal(points[a],points[b],points[c])[1]>0, ("folded upper face",chunk,a,b,c)
        result,_ = split(src,points,chunk,top)
        validate(src,result,chunk,top)
        (OUT/name).write_text(json.dumps(result,separators=(",",":"))+"\n",encoding="utf-8")


if __name__ == "__main__":
    main()

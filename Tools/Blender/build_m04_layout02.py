"""Offline geometry bake for the fictional M04 river blockout.
Requires Python with Shapely >= 2.1; the checked-in JSON needs no Python in Unity.
Run from any directory. Source is the approved vector layout, not a real map.
"""
import json, re, xml.etree.ElementTree as ET
from pathlib import Path
from shapely import constrained_delaunay_triangles
from shapely.geometry import Polygon, LineString, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
svg = ET.parse(ROOT / 'Docs/M04_LAYOUT02.svg').getroot()
geo = svg.find('.//{*}g[@id="geo"]')
water_path = next(e for e in geo if e.attrib.get('fill') == '#6bafc3')
water = Polygon([(float(x), float(y)) for x,y in re.findall(r'(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)', water_path.attrib['d'])])
assert water.is_valid

# The SVG is clipped at the map edges. Continue its existing channels off-map,
# preserving the junction and all central geometry. Far end sections are linear
# extrapolations so clipping a corner does not create an artificial dam.
def sections(x):
    g = water.intersection(LineString([(x,-1000),(x,4000)]))
    lines = [g] if g.geom_type == 'LineString' else list(g.geoms)
    return sorted([(l.bounds[1],l.bounds[3]) for l in lines])

def extrapolate(x0,x1,x2,section):
    a,b = sections(x0)[section], sections(x1)[section]
    y2 = tuple(b[i]+(b[i]-a[i])*(x2-x1)/(x1-x0) for i in range(2))
    return Polygon([(x0,a[0]),(x1,b[0]),(x2,y2[0]),(x2,y2[1]),(x1,b[1]),(x0,a[1])])

# Margin lies outside the 4000 x 2800 layout. It keeps the view filled at edges.
frame = box(-250,-250,4250,3050)
west = extrapolate(20,0,-500,0)
ne = extrapolate(3700,3800,4500,0)
se = extrapolate(3700,3800,4500,1)
water = unary_union([water.intersection(box(0,0,3800,2800)),west,ne,se]).simplify(.25,preserve_topology=True)
assert water.is_valid and water.geom_type == 'Polygon'
# Exact shoreline at Y=-16 (same as the original WATER09 study).
# Grass -> steep exposed earth -> shallow ledge -> bed.
levels = [(8,0),(4,-9),(0,-16),(-5,-22),(-25,-35),(-38,-38)]
contours = [water.buffer(d,quad_segs=5).simplify(.025,preserve_topology=True) if d else water for d,_ in levels]
assert all(c.is_valid for c in contours)
verts=[]; grass=[]; earth=[]; waterverts=[]; watertris=[]

def polygons(g):
    if g.geom_type=='Polygon':
        if g.area>1e-8: yield g
    elif hasattr(g,'geoms'):
        for a in g.geoms: yield from polygons(a)

def height(x,y):
    from shapely.geometry import Point
    q=Point(x,y)
    d=water.boundary.distance(q) * (-1 if water.contains(q) else 1)
    # Offset contours are simplified by 0.025 units. Snap their vertices to
    # the corresponding cross-section height so the flat grass joins the bank.
    for distance,y_level in levels:
        if abs(d-distance) < .06: return y_level
    if d >= levels[0][0]: return levels[0][1]
    for (a,ya),(b,yb) in zip(levels,levels[1:]):
        if d>=b: return ya+(yb-ya)*(a-d)/(a-b)
    return levels[-1][1]

def bake(g,vertices,indices,flat=None):
    area=0; count=0
    for p in polygons(g):
        for tri in constrained_delaunay_triangles(p).geoms:
            if tri.area<1e-8: continue
            pts=list(tri.exterior.coords)[:3]
            # SVG Y points south; Unity Z points north. CCW SVG -> upward Unity normal.
            (ax,ay),(bx,by),(cx,cy)=pts
            if (bx-ax)*(cy-ay)-(by-ay)*(cx-ax)<0: pts[1],pts[2]=pts[2],pts[1]
            i=len(vertices)//3
            for x,y in pts: vertices.extend((round(x-2000,5),round(height(x,y) if flat is None else flat,5),round(1400-y,5)))
            indices.extend((i,i+1,i+2)); area+=tri.area; count+=1
    assert abs(area-g.area)<max(.01,g.area*1e-9),(area,g.area)
    return count,area

regions=[frame.difference(contours[0])]+[a.difference(b).intersection(frame) for a,b in zip(contours,contours[1:])]+[contours[-1].intersection(frame)]
assert abs(sum(r.area for r in regions)-frame.area)<.01
assert abs(unary_union(regions).area-frame.area)<.01
# Topological partition: three dry land sectors and one connected water channel.
assert len(list(polygons(regions[0])))==3
assert len(list(polygons(water.intersection(frame))))==1
stats=[bake(regions[0],verts,grass,0)]
for region in regions[1:]: stats.append(bake(region,verts,earth))
# Slightly overlap the dry side; opaque ground depth hides the overlap.
water_area=water.buffer(.6,quad_segs=5).intersection(frame)
wstats=bake(water_area,waterverts,watertris,0)
# No zero-area triangles after decimal serialization.
for vv,ii in [(verts,grass+earth),(waterverts,watertris)]:
    for k in range(0,len(ii),3):
        a,b,c=(vv[i*3:i*3+3] for i in ii[k:k+3]); n=(b[2]-a[2])*(c[0]-a[0])-(b[0]-a[0])*(c[2]-a[2]); assert n>0,n
out=ROOT/'Assets/_Project/Editor/M04Layout02Geometry.json'
out.write_text(json.dumps(dict(vertices=verts,grass=grass,earth=earth,waterVertices=waterverts,waterTriangles=watertris),separators=(',',':'))+'\n',encoding='utf-8')
print('Land/bed triangles:',sum(x[0] for x in stats),'Water triangles:',wstats[0],'Coverage:',sum(x[1] for x in stats),'Dry sectors:',len(list(polygons(regions[0]))),'Water components:',len(list(polygons(water.intersection(frame)))))

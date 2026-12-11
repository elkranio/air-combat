"""APEX04A: refine the exact committed APEX03A export, no replacement footprint.
Run from repo: python Tools/Blender/M01_RIDGE_APEX04/refine.py
Optional Blender: blender -b --factory-startup --python Tools/Blender/M01_RIDGE_APEX04/refine.py -- --blend
"""
from pathlib import Path
from collections import Counter
import json, math, sys, bisect

ROOT = Path(__file__).resolve().parents[2].parent
SRC = ROOT / 'Resources/Blender/M01_RIDGE_APEX03/A_AlpineCrown_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_APEX04'
NAME = 'A2_CentralCascade'
# Z, west rim, west crest, east crest, east rim: original A guide, only used for masks.
GUIDE = [(770,423,474,828,881),(800,408,473,822,891),(833,397,476,806,892),
 (865,402,479,794,888),(901,403,488,785,887),(938,415,507,769,881),
 (969,429,515,757,872),(1007,443,533,752,858),(1043,463,547,743,847),
 (1076,482,568,722,826),(1110,511,583,698,807),(1145,534,599,683,778),
 (1182,562,620,669,749),(1218,586,641,676,718),(1246,603,646,676,692),
 (1268,602,642,670,692),(1295,619,647,666,681)]
# Explicit inner ridge network, descending toward the valley. Columns: Z,
# west cleft (t,y), primary spine (t,y), east cleft (t,y), secondary spine (t,y).
# t is the fraction between the two original side crests; heights are absolute.
# Offsets in Z and t give staggered crests, not a row of identical teeth.
CASCADE = [
 (850,.22,78,.40,98,.62,78,.79,101),
 (883,.20,84,.37,125,.63,81,.83,111),
 (907,.17,93,.35,151,.59,88,.78,135),
 (932,.23,91,.44,123,.66,99,.85,154),
 (960,.20,106,.43,169,.68,103,.82,140),
 (985,.25,108,.47,194,.71,119,.86,167),
 (1008,.27,123,.49,166,.69,113,.83,191),
 (1031,.24,134,.43,187,.64,126,.81,172),
 (1054,.19,145,.37,218,.61,138,.79,193),
 (1081,.23,145,.43,191,.65,149,.82,216),
 (1107,.26,165,.46,211,.66,157,.84,194),
 (1131,.23,177,.41,237,.63,170,.82,221),
 (1157,.19,192,.39,222,.65,191,.85,232),
 (1182,.22,218,.44,237,.67,211,.84,233),
 (1200,.24,225,.46,244,.68,220,.85,238),
]
# z along each shoulder at its crest and toe, signed relief, half-width in z.
# Explicit buttress/cleft pairs, unequal length, not stochastic height noise.
WEST=[(872,823,13,19),(911,861,-12,15),(962,910,20,24),(1007,957,-16,18),
      (1049,991,17,22),(1091,1035,-12,16),(1136,1085,15,19),(1171,1128,-9,16)]
EAST=[(879,817,15,20),(927,883,-13,17),(968,933,18,22),(1022,968,-17,19),
      (1061,1015,13,16),(1106,1051,-14,20),(1148,1106,16,21),(1185,1143,-9,17)]

def clamp(x): return max(0.,min(1.,x))
def smooth(x):
    t=clamp(x); return t*t*(3-2*t)
def lerp(a,b,t): return a+(b-a)*t
def row(table,z):
    k=max(0,min(len(table)-2,bisect.bisect_right([v[0] for v in table],z)-1)); a,b=table[k:k+2]
    t=clamp((z-a[0])/(b[0]-a[0])); return [lerp(x,y,t) for x,y in zip(a[1:],b[1:])]
def interp(keys,t):
    for (a,y),(b,v) in zip(keys,keys[1:]):
        if t<=b: return lerp(y,v,clamp((t-a)/(b-a)))
    return keys[-1][1]
def sculpt(p):
    x,y,z=p
    # Lock summit/north cap, southern joins and all near-foot/flight-plane relief.
    if y<=18 or z>=1205 or z<=850: return p
    w,l,r,e=row(GUIDE,z); fade=smooth((z-850)/58)*smooth((1205-z)/43)
    t=(x-l)/(r-l)
    if 0<t<1:
        if y<=80: return p
        a,ya,b,yb,c,yc,d,yd=row(CASCADE,z)
        # Piecewise-linear profile: precise fold at each crest and cleft, no smooth noise.
        # Anchor edge values to the original surface (no silhouette changes).
        target=interp([(0,y),(a,ya),(b,yb),(c,yc),(d,yd),(1,y)],t)
        blend=smooth(t/.12)*smooth((1-t)/.12)*fade
        delta=(target-y)*blend
    else:
        q=(l-x)/(l-w) if t<=0 else (x-r)/(e-r)
        if not 0<q<1: return p
        # Triangular ridge profiles across z, taper to zero at crest and toe.
        delta=0.
        for start,end,amp,width in WEST if t<=0 else EAST:
            center=lerp(start,end,q); dist=(z-center)/(width*(.85 if z<center else 1.15))
            delta+=amp*max(0.,1-abs(dist))
        delta*=smooth(q/.16)*smooth((1-q)/.22)*fade
    # Preserve the exact Y78 crossing triangles separately; keep all other upper vertices above plane.
    if y<78: new=min(77.9,y+delta*smooth((y-18)/20)*smooth((78-y)/18))
    elif y<=80: return p
    else: new=max(79.1,min(254.5,y+delta*smooth((y-80)/26)))
    return (x,new,z)

def cross(a,b,c):
    u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]
    return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
def face_ids(f): return f['a'],f['b'],f['c']
def uv(p,label):
    x,_,z=p; u=.5+(x-647)/575; v=.5+(z-1033)/575
    return {'x':(label%2*1024+8+u*1008)/2048,'y':1-(label//2*1024+8+(1-v)*1008)/2048}
def validate(v,f):
    es=Counter((a,b) for tri,_ in f for a,b in zip(tri,tri[1:]+tri[:1]))
    assert all(n==1 and es[b,a]==1 for (a,b),n in es.items()),'nonmanifold/orientation'
    assert all(sum(x*x for x in cross(*(v[i] for i in tri)))>1e-8 for tri,_ in f),'degenerate'
    assert len(v)-len(es)//2+len(f)==2,'not a single genus-zero shell'
    assert all(math.isfinite(x) for p in v for x in p)

def refine(data):
    v=[tuple(p[k] for k in 'xyz') for p in data['vertices']]
    source=[(face_ids(f),f['label']) for f in data['faces']]
    assert len(v)==1518 and len(source)==3032 and len(data['rim'])==108, 'unexpected APEX03A source'
    # Compare quantized geometry, topology and rim to the actual A in master.
    h=2166136261
    for value in [math.floor(x*10000+.5) for p in v for x in p]+[i for tri,_ in source for i in tri]+data['rim']:
        h=((h^(value&0xffffffff))*16777619)&0xffffffff
    assert h==3021419375, 'source A changed; refusing stale sculpt guides'
    n=len(v)//2; top=[(t,l) for t,l in source if max(t)<n]
    assert len(top)==1408 and all(cross(*(v[i] for i in t))[1]>0 for t,_ in top)
    # Protect complete source triangles touching the cruise section, plus the rim.
    # Their child faces remain exactly coplanar after subdivision.
    protected=set(data['rim']); protect_edges=set()
    def key(a,b): return tuple(sorted((a,b)))
    for t,_ in top:
        yy=[v[i][1] for i in t]
        if min(yy)<=78.001<=max(yy):
            protected.update(t); protect_edges.update(key(a,b) for a,b in zip(t,t[1:]+t[:1]))
    rim=data['rim']; protect_edges.update(key(a,b) for a,b in zip(rim,rim[1:]+rim[:1]))
    original=v[:]; mid={}; out=[]
    def midpoint(a,b):
        k=key(a,b)
        if k not in mid:
            mid[k]=len(v); v.append(tuple((x+y)/2 for x,y in zip(original[a],original[b])))
        return mid[k]
    for i in range(n):
        if i not in protected: v[i]=sculpt(original[i])
    for (a,b,c),label in top:
        ab,bc,ca=midpoint(a,b),midpoint(b,c),midpoint(c,a)
        for i,j,k in ((a,b,ab),(b,c,bc),(c,a,ca)):
            if key(i,j) not in protect_edges: v[k]=sculpt(tuple((x+y)/2 for x,y in zip(original[i],original[j])))
        out.extend((t,label) for t in ((a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca)))
    # The buried floor is unchanged. Split only the skirt triangle incident to a new rim midpoint.
    for t,label in source:
        if max(t)<n: continue
        edges=[(a,b,c) for a,b,c in zip(t,t[1:]+t[:1],t[2:]+t[:2]) if key(a,b) in mid]
        assert len(edges)<=1
        if edges:
            a,b,c=edges[0]; m=mid[key(a,b)]; out.extend([((a,m,c),label),((m,b,c),label)])
        else: out.append((t,label))
    assert all(cross(*(v[i] for i in t))[1]>0 for t,_ in out[:4*len(top)])
    # Retain exact original face labels, including snow distribution.
    # Rim samples are still the original straight segments, now with shared midpoint vertices.
    refined_rim=[i for a,b in zip(rim,rim[1:]+rim[:1]) for i in (a,mid[key(a,b)])]
    validate(v,out)
    assert max(p[1] for p in v)==255 and all(v[i]==original[i] for i in protected)
    for t,_ in top:
        ys=[original[i][1] for i in t]
        if min(ys)<=78.001<=max(ys):
            for a,b in zip(t,t[1:]+t[:1]):
                assert v[mid[key(a,b)]]==tuple((x+y)/2 for x,y in zip(original[a],original[b]))
    return {'version':1,'vertices':[dict(zip('xyz',p)) for p in v],
      'faces':[dict(a=t[0],b=t[1],c=t[2],slot=0,label=l) for t,l in out],
      'cornerUV':[uv(v[i],l) for t,l in out for i in t],'rim':refined_rim}

def save_blend(data):
    import bpy
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    mesh=bpy.data.meshes.new(NAME); mesh.from_pydata([(p['x'],-p['z'],p['y']) for p in data['vertices']],[],[face_ids(f) for f in data['faces']]); mesh.update()
    obj=bpy.data.objects.new(NAME,mesh); bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj; obj.select_set(True)
    image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True); image.pack()
    for name,color in [('Grass',(.30,.44,.17,1)),('Rock',(.35,.34,.32,1)),('Snow',(.86,.82,.72,1))]:
        mat=bpy.data.materials.new(name); mat.diffuse_color=color; mat.use_nodes=True; tex=mat.node_tree.nodes.new('ShaderNodeTexImage'); tex.image=image; mat.node_tree.links.new(tex.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']); mesh.materials.append(mat)
    layer=mesh.uv_layers.new(name='M01 face atlas')
    for poly,face in zip(mesh.polygons,data['faces']): poly.use_smooth=False; poly.material_index=face['label']
    for loop,p in zip(layer.data,data['cornerUV']): loop.uv=(p['x'],p['y'])
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(NAME+'.blend')),compress=True)

def main():
    data=refine(json.loads(SRC.read_text(encoding='utf-8')))
    OUT.mkdir(parents=True,exist_ok=True)
    (OUT/(NAME+'_mesh.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print(NAME,len(data['vertices']),'vertices',len(data['faces']),'triangles; source A intact; Y78 crossing faces locked')
    if '--blend' in sys.argv: save_blend(data)
if __name__=='__main__': main()

import sys,math,importlib.util,json,hashlib
from pathlib import Path
H=Path(__file__).resolve().parent
sys.path.insert(0,str(H.parent/'M01_MOUNTAIN_CHUNK02'))
from cage import make_cage
from shape import assemble, locate

def module(name,path):
    spec=importlib.util.spec_from_file_location(name,path);obj=importlib.util.module_from_spec(spec);spec.loader.exec_module(obj);return obj
b=module('bshape',H.parent/'M01_MOUNTAIN_CHUNK02B'/'shape.py')
n=module('north08',H.parent/'M01_MOUNTAIN_CHUNK07_08'/'shape.py')
def make_b(g):
    v,f,s,r,uv=make_cage(lambda x,y:g(x-150,y-720));d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t,label=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r};d,_=b.broaden(d)
    for face,old in zip(d['faces'],s):face['label']=old
    return d

def slice_union(meshes):
    # Independent planar union of clipped *upper* triangles at Y78.
    # A heightfield solid with buried bottom covers precisely these XZ polygons.
    import numpy as np
    from shapely import set_precision, union_all
    from shapely.geometry import Polygon
    polys=[]
    for mesh in meshes:
        v=np.asarray([[p['x'],p['y'],p['z']] for p in mesh['vertices']]);f=np.asarray([[q[k] for k in ('a','b','c')] for q in mesh['faces']]); pts=v[f];n=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]);
        for tri in pts[(n[:,1]>1e-6)&(pts[:,:,1].max(axis=1)>78)]:
            clipped=[]
            for a,b in zip(tri,np.roll(tri,-1,axis=0)):
                if a[1]>=78:clipped.append((a[0],a[2]))
                if (a[1]>=78)!=(b[1]>=78):
                    # Same canonical interpolation order for shared triangle edges.
                    a,b=(a,b) if a[1]<b[1] else (b,a)
                    q=a+(b-a)*((78-a[1])/(b[1]-a[1]));clipped.append((q[0],q[2]))
            if len(clipped)>=3:
                p=Polygon(clipped)
                if p.area>1e-8:polys.append(set_precision(p,.0001))
    u=union_all(polys,grid_size=.0001)
    assert u.is_valid and u.geom_type=='Polygon',('disconnected Y78 union',u.geom_type)
    return u

def check(d,g):
    a,_=n.make(d,g,340.,7);a,_=n.make(a,g,370.,8)
    before=json.dumps(a);out,stats,probes=assemble(a,g,2550);assert json.dumps(a)==before
    assert len(out)==9 and len(probes)>350
    u=slice_union([a]+out)
    from shapely.geometry import Point
    assert all(u.covers(Point(p['x'],p['z'])) for p in probes)
    assert u.bounds[3]>=2770
    print('Independent connected Y78 polygon',round(u.area),round(u.bounds[3]),'probes',len(probes),flush=True)
    print('PASS 09–17',[(round(s['joinX']),round(s['joinZ']),round(s['northZ']),s['topFaces'],s['overlapSamples']) for s in stats],flush=True)
if __name__=='__main__':
    for g in [lambda x,z:-12.,lambda x,z:10.,lambda x,z:36.,lambda x,z:12+8*math.sin((x+150)/45)*math.cos((z+720)/38)]:
        check(make_b(g),g)
    import numpy as np
    for name in ('M01_MOUNTAIN_CHUNK02A','M01_MOUNTAIN_CHUNK02E','M01_MOUNTAIN_CHUNK02F','M01_MOUNTAIN_CHUNK02C'):
        sys.path.insert(0,str(H.parent/name))
    from masks import paint
    from compare import face_uv
    from retopo import refine
    g2=module('g2_exposure',H.parent/'M01_MOUNTAIN_CHUNK02G2'/'exposure.py')
    g3=module('g3_exposure',H.parent/'M01_MOUNTAIN_CHUNK02G3'/'exposure.py')
    v,f,s,r,uv=make_cage(lambda x,y:10.)
    d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t,label=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
    bd,_=b.broaden(d);rock,snow,*_=paint(d);rock=np.rint(rock*255).astype(np.uint8);snow=np.rint(snow*255).astype(np.uint8)
    cont,_,_=face_uv(bd,rock,snow);old_uv=[dict(x=float(x),y=float(y)) for x,y in cont]
    fd,_=refine(bd,old_uv,rock,snow);g2d,_=g2.relabel(fd);g3d,_=g3.relabel(g2d,fd)
    check(g3d,lambda x,z:10.)
    print('FULL B/E/F/G2/G3/07/08/09–17 PASS',flush=True)

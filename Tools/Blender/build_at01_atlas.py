#!/usr/bin/env python3
"""AT01 Atlas V1, editable low-poly air-service transport. +Z forward / +Y up.
Plain Python generates Unity geometry; Blender background also saves editable blend.
No external dependencies. Closed door rest poses and local hinge origins are explicit.
"""
from pathlib import Path
from collections import Counter
from math import sin, cos, pi
import json

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/Service01/AT01Geometry.json'
PALETTE = {'Hull': (65,88,108), 'Upper': (105,134,151), 'Lower': (43,60,76),
           'Frame': (37,47,56), 'Steel': (126,143,150), 'Glass': (38,102,120),
           'Mark': (224,126,56), 'Light': (108,234,203), 'White': (222,232,231)}
PARTS = []
PIVOTS = {'RearDoor_L':(-8.35,0,-19.05),'RearDoor_R':(8.35,0,-19.05),
          'DropDoor_L':(-8.05,-3.65,0),'DropDoor_R':(8.05,-3.65,0)}
SOCKETS = {'RearMouth':(0,0,-19.05),'Approach':(0,0,-43), 'Berth':(0,0,0),
           'DropExit':(0,-8,0)}

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def mean(v): return tuple(sum(p[i] for p in v)/len(v) for i in range(3))

def solid(name, asm, mat, v, faces, paint=None):
    v = [tuple(p) for p in v]; tris=[]; c=mean(v)
    for f in faces:
        f=list(f); a,b,d=(v[i] for i in f[:3]); n=cross(sub(b,a),sub(d,a))
        assert dot(n,n)>1e-10,name
        if dot(n,sub(c,a))>0: f.reverse()
        for i in range(1,len(f)-1): tris.append((f[0],f[i],f[i+1]))
    checked(name,asm,mat,v,tris,paint)

def checked(name,asm,mat,v,tris,paint=None):
    edges=Counter((a,b) for t in tris for a,b in zip(t,t[1:]+t[:1]))
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),name
    vol=sum(dot(v[a],cross(v[b],v[c])) for a,b,c in tris)/6
    assert abs(vol)>1e-8,name
    if vol<0: tris=[(a,c,b) for a,b,c in tris]
    groups={}
    for t in tris:
        a,b,c=(v[i] for i in t); n=cross(sub(b,a),sub(c,a)); assert dot(n,n)>1e-10,name
        m=paint(mean([a,b,c]),n) if paint else mat
        groups.setdefault(m,[]).append(t)
    for m,t in groups.items(): PARTS.append((name,asm,m,v,t))

def prism(name,asm,mat,a,b):
    n=len(a); assert len(b)==n
    solid(name,asm,mat,a+b,[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)])

def extrude(name,asm,mat,profile,z0,z1):
    prism(name,asm,mat,[(x,y,z0) for x,y in profile],[(x,y,z1) for x,y in profile])

def box(name,asm,mat,x0,x1,y0,y1,z0,z1):
    extrude(name,asm,mat,[(x0,y0),(x1,y0),(x1,y1),(x0,y1)],z0,z1)

PROFILE=[(-.70,-1),(.70,-1),(1,-.60),(1,.60),(.70,1),(-.70,1),(-1,.60),(-1,-.60)]
def loft(name,asm,mat,sections,profile=PROFILE,paint=None):
    # Consistent cap/side winding for variable faceted longitudinal cross sections.
    v=[(x+u*w,y+q*h,z) for z,x,y,w,h in sections for u,q in profile]; n=len(profile); last=len(v)-n
    faces=[tuple(reversed(range(n))),tuple(range(last,last+n))]
    for j in range(len(sections)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;faces.append((a,b,b+n,a+n))
    tris=[(f[0],f[i],f[i+1]) for f in faces for i in range(1,len(f)-1)]
    checked(name,asm,mat,v,tris,paint)

def bodypaint(p,n): return 'Upper' if n[1]>.2 and p[1]>2.5 else 'Lower' if n[1]<-.2 and p[1]<0 else 'Hull'
# Hollow service bay. All five sections stay outside the internal flight clearance.
# Roof and wall are real continuous surface solids; no fake dark cap over entry.
roof=[(-10.6,3.2),(10.6,3.2),(10.6,3.65),(8.2,5.25),(-8.2,5.25),(-10.6,3.65)]
extrude('Chamfered roof','Body','Upper',roof,-19,17)
for s,label in [(-1,'L'),(1,'R')]:
    wall=[(s*x,y) for x,y in [(8.35,-3.9),(9.05,-4.65),(10.7,-2.8),(10.7,3.6),(8.35,3.6)]]
    extrude('Bay side '+label,'Body','Hull',wall,-19,17)
    box('Interior skin '+label,'Interior','Frame',min(s*8.32,s*8.15),max(s*8.32,s*8.15),-3.1,3.05,-18.95,16.9)
    box('Guide rail '+label,'Interior','Steel',min(s*7.75,s*8.02),max(s*7.75,s*8.02),-3.1,-2.7,-18,14)
    # Mechanical hinge covers stay beyond the actual drop aperture.
    box('Belly sill '+label,'Body','Lower',min(s*8.05,s*9.05),max(s*8.05,s*9.05),-4.25,-3.15,-19,17)
    # Orange technical accent, integrated across chamfered shoulder.
    prism('Shoulder flash '+label,'Body','Mark',[(s*8.25,5.265,-12),(s*10.35,3.845,-12),(s*10.35,3.845,-8),(s*8.25,5.265,-8)],[(s*8.25,5.29,-12),(s*10.35,3.87,-12),(s*10.35,3.87,-8),(s*8.25,5.29,-8)])
    for z in (-18.1,-13,-7,7,13):
        box('Bay guide lamp '+label,'Interior','Light',min(s*8.12,s*7.98),max(s*8.12,s*7.98),1.8,2.1,z-.38,z+.38)
    box('Rear frame '+label,'Body','Steel',min(s*8.35,s*9.05),max(s*8.35,s*9.05),-3.15,3.2,-19.27,-18.98)
    box('Rear entry light '+label,'Body','Light',min(s*8.37,s*8.92),max(s*8.37,s*8.92),2.1,2.48,-19.34,-19.26)
# Forward and aft floor sections: clear hole x +/- 8.05, z +/- 9.8.
box('Rear threshold','Interior','Frame',-8.05,8.05,-4.15,-3.15,-19,-9.8)
box('Forward service deck','Interior','Frame',-8.05,8.05,-4.15,-3.15,9.8,17)
box('Front bulkhead','Interior','Frame',-8.35,8.35,-3.15,3.2,16.65,17.0)
# Blunt chamfered flight deck and nose, smoothly tapering into full bay width.
loft('Forward fuselage','Body','Hull',[(17,0,.1,10.7,4.75),(20,0,.35,9.8,4.55),(23.8,0,.65,6.6,3.45),(26.7,0,.45,3.1,1.9),(28,0,.3,1.1,.8)],paint=bodypaint)
loft('Raised flight deck','Body','Hull',[(19.2,0,4.06,5.9,.72),(21.8,0,4.02,5.6,.92),(24.0,0,3.53,4.3,.80),(26.2,0,2.65,2.7,.45)],paint=bodypaint)
loft('Flight deck glazing','Body','Glass',[(21.8,0,4.45,5.35,.58),(23.4,0,4.12,4.65,.66),(24.9,0,3.50,3.65,.55),(25.8,0,3.0,2.65,.35)])
loft('Flight deck centre frame','Body','Frame',[(21.8,0,5.01,.18,.07),(23.4,0,4.78,.18,.07),(24.9,0,4.05,.17,.07),(25.8,0,3.35,.16,.07)])
# Two low-profile longitudinal service covers on the roof.
for s,label in [(-1,'L'),(1,'R')]:
    loft('Dorsal equipment cover '+label,'Body','Hull',[(-15,s*5.7,5.27,.85,.10),(-13,s*5.7,5.34,1.10,.17),(12,s*5.7,5.34,1.10,.17),(15,s*5.7,5.27,.85,.10)])
# Main wing: thick root, swept leading edge, thinner outer tips and orange band.
def wing(name,asm,mat,s,a,b):
    def ring(v):
        x,zf,za,y,h=v; c=zf-za
        return [(s*x,y,zf),(s*x,y+h,zf-c*.30),(s*x,y+h*.68,zf-c*.72),(s*x,y,za),(s*x,y-h*.52,zf-c*.69),(s*x,y-h*.68,zf-c*.24)]
    prism(name,asm,mat,ring(a),ring(b))
for s,label in [(-1,'L'),(1,'R')]:
    asm='Wing_'+label
    w=[(7.5,10.8,-8,4.0,1.65),(15,8.4,-9,4.2,1.18),(26.5,1.5,-11.2,4.65,.64),(29.2,-.4,-11.8,4.83,.42),(31,-1.8,-12.1,4.95,.28)]
    for i,(a,b) in enumerate(zip(w,w[1:])): wing('Main wing '+label+str(i),asm,'Mark' if i==2 else 'Upper' if i else 'Hull',s,a,b)
    x=s*15.0
    loft('Twin tail boom '+label,'Boom_'+label,'Hull',[(-32,x,3.45,.72,.72),(-29,x,3.4,1.28,1.38),(-22,x,3.15,1.75,1.60),(-10,x,2.55,2.15,2.1),(-3,x,2.25,2.1,2.15),(5,x,2.9,1.62,1.25),(9,x,3.55,.65,.52)],paint=bodypaint)
    # Tall fins, elevated bridge tailplane leaves approach fully unobstructed.
    profile=[(4.0,-23),(11.2,-27.5),(11.2,-31),(4.0,-32)]
    prism('Swept fin '+label,'Fin_'+label,'Hull',[(x-.34,y,z) for y,z in profile],[(x+.34,y,z) for y,z in profile])
    stripe=[(10.0,-26.75),(11.2,-27.5),(11.2,-31),(10.0,-31.2)]
    prism('Fin cap '+label,'Fin_'+label,'Mark',[(x-.355,y,z) for y,z in stripe],[(x+.355,y,z) for y,z in stripe])
    # Elevated stabilizer mounted clear of rear entrance and corridor.
    wing('Tailplane '+label,'Tailplane','Upper',s,(0,-26,-32,7.3,.55),(15,-25,-32.1,7.3,.55))
    wing('Tailplane tip '+label,'Tailplane','Upper',s,(15,-25,-32.1,7.3,.55),(20,-28,-33,7.5,.30))

# Annular engine nacelle: actual inlet/exhaust cavities, recessed fan, coloured collar.
def engine(label,x,z,y,r):
    asm='Engine_'+label; n=16
    rings=[(-6.3,.66),(-5.3,.88),(-2.2,1.04),(2.6,1.05),(4.15,.96),(4.5,.86),(4.5,.69),(3.8,.66),(1.6,.64),(-4.9,.54),(-6.3,.49)]
    v=[(x+r*rr*cos(2*pi*k/n),y+r*rr*sin(2*pi*k/n),z+zz) for zz,rr in rings for k in range(n)]
    tris=[]; groups=[]
    for j in range(len(rings)):
        q=(j+1)%len(rings)
        for k in range(n):
            l=(k+1)%n;a,b,c,d=j*n+k,j*n+l,q*n+l,q*n+k
            tris += [(a,b,c),(a,c,d)]
    def paint(p,norm):
        zz=p[2]-z; radius=((p[0]-x)**2+(p[1]-y)**2)**.5/r
        if radius<.76: return 'Frame'
        if zz>3.7: return 'Steel'
        if zz<-5.0: return 'Lower'
        return 'Upper' if norm[1]>.2 else 'Hull'
    checked('Nacelle '+label,asm,'Hull',v,tris,paint)
    circle=[(cos(2*pi*i/12),sin(2*pi*i/12)) for i in range(12)]
    loft('Recessed fan '+label,asm,'Frame',[(z+2.35,x,y,r*.65,r*.65),(z+2.45,x,y,r*.65,r*.65)],circle)
    loft('Fan hub '+label,asm,'Steel',[(z+2.45,x,y,r*.20,r*.20),(z+3.0,x,y,r*.12,r*.12)],circle)
    for k in range(9):
        a=2*pi*k/9; b=a+.26
        pts=[(x+r*q*cos(ang),y+r*q*sin(ang)) for q,ang in [(.21,a),(.61,a+.27),(.61,b+.27),(.21,b)]]
        extrude('Fan blade '+label+str(k),asm,'Steel',pts,z+2.46,z+2.52)
    loft('Exhaust core '+label,asm,'Dark' if 'Dark' in PALETTE else 'Frame',[(z-5.8,x,y,r*.47,r*.47),(z-5.55,x,y,r*.47,r*.47)],circle)
    box('Engine pylon '+label,asm,'Lower',x-.75,x+.75,y+r*.70,4.25,z-2.0,z+1.6)
for s,label in [(-1,'L'),(1,'R')]:
    engine(label+'1',s*16.8,2.8,.75,2.6)
    engine(label+'2',s*25.2,-1.2,1.4,2.3)

# Doors in true closed pose. Separate assemblies carry correct animation pivots.
for s,label in [(-1,'L'),(1,'R')]:
    asm='RearDoor_'+label
    profile=[(s*x,y) for x,y in [(.045,-3.14),(7.7,-3.14),(8.28,-2.65),(8.28,2.65),(7.7,3.14),(.045,3.14)]]
    extrude('Rear clamshell '+label,asm,'Hull',profile,-19.55,-19.05)
    box('Rear door inset '+label,asm,'Lower',min(s*.6,s*7.25),max(s*.6,s*7.25),-2.3,2.3,-19.60,-19.55)
    box('Rear door marker '+label,asm,'Mark',min(s*1,s*7),max(s*1,s*7),-.38,.38,-19.64,-19.60)
    asm='DropDoor_'+label
    box('Belly drop door '+label,asm,'Lower',min(s*.055,s*8.05),max(s*.055,s*8.05),-4.22,-3.17,-9.76,9.76)
    box('Belly door edge '+label,asm,'Mark',min(s*.08,s*.43),max(s*.08,s*.43),-4.25,-4.22,-9.35,9.35)
# Large dorsal Trident mark, intentionally geometric and visible at game scale.
for x in (-1.9,0,1.9): box('Trident tine','Body','White',x-.24,x+.24,5.25,5.29,1.3,5.7 if x==0 else 4.7)
box('Trident bar','Body','White',-2.14,2.14,5.25,5.29,1.0,1.48)
box('Trident stem','Body','White',-.28,.28,5.25,5.29,-1.8,1.0)

def vector(p): return dict(zip(('x','y','z'),(round(x,6) for x in p)))
def export():
    assemblies=[]
    for asm in dict.fromkeys(p[1] for p in PARTS):
        pieces=[p for p in PARTS if p[1]==asm]; points=[p for _,_,_,v,_ in pieces for p in v]
        pivot=PIVOTS.get(asm,(0,0,0)); verts=[]; slots=[]
        for m in dict.fromkeys(p[2] for p in pieces):
            triangles=[]
            for _,_,mat,v,t in pieces:
                if mat!=m: continue
                used=sorted({i for tri in t for i in tri}); remap={i:len(verts)+j for j,i in enumerate(used)}
                verts.extend(vector(sub(v[i],pivot)) for i in used)
                triangles.extend(remap[i] for tri in t for i in tri)
            slots.append({'material':m,'triangles':triangles})
        assemblies.append({'name':asm,'pivot':vector(pivot),'vertices':verts,'slots':slots})
    data={'palette':[{'name':k,'rgb':list(v)} for k,v in PALETTE.items()], 'assemblies':assemblies,
          'sockets':[{'name':k,'position':vector(v)} for k,v in SOCKETS.items()]}
    OUT.parent.mkdir(parents=True,exist_ok=True); OUT.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    points=[p for _,_,_,v,_ in PARTS for p in v]
    print('AT01',len(assemblies),'assemblies',sum(len(t) for *_,t in PARTS),'triangles', 'bounds', [min(p[i] for p in points) for i in range(3)],[max(p[i] for p in points) for i in range(3)])
    try: import bpy
    except ImportError: return
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    def bl(p): return (p[0],-p[2],p[1])
    def empty(name,position,parent=None):
        o=bpy.data.objects.new(name,None); bpy.context.collection.objects.link(o); o.parent=parent; o.location=bl(position); o.empty_display_size=.6; return o
    root=empty('AT01_Atlas',(0,0,0)); mats={}
    for key,rgb in PALETTE.items():
        m=bpy.data.materials.new('AT01_'+key); m.diffuse_color=(*(x/255 for x in rgb),1); mats[key]=m
    for a in assemblies:
        p=tuple(a['pivot'][k] for k in ('x','y','z')); mesh=bpy.data.meshes.new(a['name']); triangles=[]
        for sl in a['slots']: triangles.extend(tuple(sl['triangles'][i:i+3]) for i in range(0,len(sl['triangles']),3))
        mesh.from_pydata([bl(tuple(v[k] for k in ('x','y','z'))) for v in a['vertices']],[],triangles); mesh.update()
        for i,sl in enumerate(a['slots']): mesh.materials.append(mats[sl['material']])
        index=0
        for i,sl in enumerate(a['slots']):
            for _ in range(len(sl['triangles'])//3): mesh.polygons[index].material_index=i; index+=1
        obj=bpy.data.objects.new(a['name'],mesh); bpy.context.collection.objects.link(obj); obj.parent=root; obj.location=bl(p)
    for k,p in SOCKETS.items(): empty(k,p,root)
    bpy.context.scene.unit_settings.system='METRIC'
    path=ROOT/'Resources/Blender/AT01_Atlas.blend'; path.parent.mkdir(parents=True,exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=str(path))

if __name__=='__main__': export()

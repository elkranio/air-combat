"""Generate stylized, nonfunctional Bulwark exterior art in Unity coordinates.
Run from any directory with Python 3; no third-party dependencies.
"""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/BulwarkGeometry.json'
PARTS = []


def part(name, parent, pivot, rotation=(0, 0, 0)):
    p = dict(name=name, parent=parent, pivot=dict(zip('xyz', pivot)),
             rotation=dict(zip('xyz', rotation)), vertices=[], slots=[])
    PARTS.append(p)
    return p


def face(p, mat, points, center):
    a, b, c = points[:3]
    u = [b[i]-a[i] for i in range(3)]
    v = [c[i]-a[i] for i in range(3)]
    normal = [u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]]
    if sum(normal[i]*(a[i]-center[i]) for i in range(3)) < 0:
        points = points[::-1]
    offset = len(p['vertices'])
    p['vertices'].extend(dict(zip('xyz', (round(n, 5) for n in q))) for q in points)
    slot = next((s for s in p['slots'] if s['material']==mat), None)
    if slot is None:
        slot = dict(material=mat, triangles=[])
        p['slots'].append(slot)
    for i in range(1,len(points)-1):
        slot['triangles'].extend([offset, offset+i, offset+i+1])


def rings(p, mat, rows, side_materials=None):
    center = tuple(sum(q[i] for row in rows for q in row)/sum(map(len,rows)) for i in range(3))
    n = len(rows[0])
    face(p, mat, rows[0], center)
    for j in range(len(rows)-1):
        for i in range(n):
            k = (i+1)%n
            face(p, side_materials[j] if side_materials else mat,
                 [rows[j][i],rows[j][k],rows[j+1][k],rows[j+1][i]],center)
    face(p, mat, rows[-1],center)


def octagon(w,d,ch):
    x,z=w/2,d/2
    return [(-x+ch,-z),(x-ch,-z),(x,-z+ch),(x,z-ch),(x-ch,z),(-x+ch,z),(-x,z-ch),(-x,-z+ch)]


def shell(p, mat, x,z, levels, bands=None):
    rings(p,mat,[[(x+u,y,z+v) for u,v in octagon(w,d,ch)] for y,w,d,ch in levels],bands)


def box(p, mat, x,y,z,w,h,d,ch=.12):
    ch=min(ch,w*.24,d*.24)
    shell(p,mat,x,z,[(y-h/2,w,d,ch),(y+h/2,w,d,ch)])


def disk(p,mat,x,z,levels,n=12):
    rings(p,mat,[[(x+r*math.cos(2*math.pi*i/n),y,z+r*math.sin(2*math.pi*i/n)) for i in range(n)] for y,r in levels])


def rod(p,mat,x,y,levels,n=8):
    rings(p,mat,[[(x+r*math.cos(2*math.pi*i/n),y+r*math.sin(2*math.pi*i/n),z) for i in range(n)] for z,r in levels])


# Grounded foundation: deeper armored skirt, recessed top, and wide side access zones.
base=part('Base','',(0,0,0))
shell(base,'BaseHull',0,0,[(0,17,15,2),(.42,17,15,2),(.62,16.4,14.4,1.9),(1.72,15.2,13.2,1.65),(2.0,14.2,12.2,1.5)],['BaseHull','Dark','Hull','Armor'])
shell(base,'BaseDeck',0,0,[(1.94,14.2,12.2,1.5),(2.15,14.2,12.2,1.5)])
for x in (-5.85,5.85):
    for z in (-4.65,4.65):
        shell(base,'Hull',x,z,[(1.95,2.1,1.65,.3),(2.33,1.65,1.28,.25)],['Armor'])
        box(base,'Mark',x,2.35,z,1.2,.06,.5,.04)
for sign in (-1,1):
    x=sign*7.78
    box(base,'Dark',x,1.07,-.75,.64,.75,4.4,.05)
    box(base,'Hull',sign*8.08,1.07,-.75,.15,.55,3.8,.05)
    for z in (-2.0,-1.35,-.7,-.05,.6):
        box(base,'Dark',sign*8.17,1.08,z,.12,.33,.32,.025)
    box(base,'Insignia',sign*6.35,2.16,1.55,.65,.045,2.0,.04)
    box(base,'Mark',sign*6.35,2.17,3.0,.65,.055,.55,.04)
# A broad recessed rear service face, not a separate raised block.
box(base,'Dark',0,1.22,-6.85,5.1,.85,.22,.1)
box(base,'Hull',0,1.22,-6.99,4.45,.63,.12,.08)
for x in (-1.55,-.8,0,.8,1.55):
    box(base,'Dark',x,1.22,-7.07,.42,.3,.055,.02)
# A dark visible seam separates the fixed plinth from the blue-grey upper shell.
disk(base,'Dark',0,0,[(2.13,4.95),(2.60,4.95)],16)
disk(base,'Steel',0,0,[(2.60,4.48),(2.81,4.48)],16)
disk(base,'Dark',0,0,[(2.81,4.05),(3.1,4.05)],16)

# Swept, layered exterior with dark shoulder inserts and orange accents.
yaw=part('TurretYaw','',(0,3.1,0))
shell(yaw,'Hull',0,-.55,[(0,8.0,7.6,1.2),(.42,9.3,8.4,1.4),(1.0,10.4,8.8,1.5),(2.7,10.2,8.8,1.6),(3.5,8.4,7.4,1.3)],['Dark','Hull','Hull','Armor'])
for sign in (-1,1):
    x=sign*4.86
    shell(yaw,'Armor',x,-.55,[(.7,1.15,5.8,.3),(1.15,1.65,6.4,.45),(2.48,1.3,5.7,.32),(2.86,.85,4.8,.25)],['Dark','Hull','Armor'])
    box(yaw,'Dark',sign*5.45,1.83,-1.6,.17,.75,2.9,.05)
    for z in (-2.6,-2.05,-1.5,-.95):
        box(yaw,'Steel',sign*5.55,1.85,z,.13,.43,.22,.025)
    box(yaw,'Mark',sign*4.65,2.72,.45,.65,.16,2.1,.06)
    box(yaw,'Insignia',sign*4.3,3.04,-.15,.64,.06,1.0,.04)
# Integrated rear equipment volume gives the silhouette a direction.
shell(yaw,'Hull',0,-4.2,[(.45,7.5,3.0,.65),(1.05,8.0,3.7,.75),(2.65,7.4,3.6,.7),(3.25,6.3,2.8,.6)],['Dark','Hull','Armor'])
box(yaw,'Dark',0,1.8,-6.03,5.8,1.25,.18,.13)
for x in (-2.1,-1.4,-.7,0,.7,1.4,2.1):
    box(yaw,'Steel',x,1.8,-6.14,.32,.82,.13,.025)
for x in (-2.15,2.15):
    box(yaw,'Mark',x,3.13,-4.45,.7,.10,1.25,.05)
box(yaw,'Dark',0,3.28,-4.45,2.1,.08,1.15,.14)
# Sculpted pale sensor head at rear; distinct dark face.
sensor=part('SensorHead','TurretYaw',(-1.55,3.43,-1.8))
shell(sensor,'Dark',0,0,[(0,3.7,3.25,.65),(.55,3.7,3.25,.65)])
shell(sensor,'Insignia',0,0,[(.5,3.35,3.1,.65),(1.05,3.8,3.55,.8),(3.7,3.65,3.4,.78),(4.45,2.8,2.55,.65),(4.65,1.9,1.75,.45)],['Armor','Insignia','Insignia','Armor'])
box(sensor,'Dark',0,2.45,1.73,2.85,1.66,.25,.18)
box(sensor,'Sensor',0,2.45,1.88,2.3,1.12,.12,.14)
box(sensor,'Mark',0,1.37,1.75,2.25,.18,.14,.04)
for sign in (-1,1):
    box(sensor,'Armor',sign*1.78,1.72,0,.16,.62,1.7,.04)
# Asymmetric secondary optical housing, visually distinct from sensor head.
shell(yaw,'Hull',2.45,-1.95,[(3.45,2.5,2.65,.35),(4.0,2.75,2.8,.45),(4.95,2.4,2.45,.4),(5.2,1.9,2.0,.35)],['Dark','Hull','Armor'])
box(yaw,'Dark',2.45,4.48,-.62,1.9,.8,.18,.12)
box(yaw,'Sensor',2.0,4.48,-.49,.62,.56,.14,.12)
box(yaw,'Sensor',2.88,4.48,-.49,.53,.42,.14,.1)
# Nonfunctional external gun silhouette. No internal parts or physical specifications.
pitch=part('GunPitch','TurretYaw',(0,2.0,2.5),(-12,0,0))
shell(pitch,'Armor',0,.7,[(-1.25,4.4,4.3,.7),(-.65,5.0,4.7,.8),(1.0,4.5,4.2,.7),(1.6,3.4,3.3,.65)],['Dark','Hull','Armor'])
box(pitch,'Dark',0,1.55,1.05,2.15,.20,1.65,.18)
box(pitch,'Mark',0,1.68,1.05,1.45,.06,.62,.06)
for x in (-2.08,2.08):
    box(pitch,'Dark',x,0,.1,.38,1.38,2.7,.08)
    box(pitch,'Mark',x,0,1.0,.43,.35,.72,.05)
rod(pitch,'Dark',0,0,[(2.4,1.35),(3.5,1.35),(4.0,1.15)],12)
cluster=part('BarrelCluster','GunPitch',(0,0,3.65))
# Solid faceted decorative rods and capped face, not engineered weapon parts.
rod(cluster,'Dark',0,0,[(0,.55),(5.25,.55)],10)
for i in range(6):
    a=math.tau*i/6
    rod(cluster,'Steel',.82*math.cos(a),.82*math.sin(a),[(0,.27),(4.85,.27),(5.2,.22)],8)
for z in (0.25,3.05,4.72):
    rod(cluster,'Hull',0,0,[(z-.15,1.18),(z+.15,1.18)],12)
rod(cluster,'Dark',0,0,[(5.0,1.15),(5.38,1.15),(5.57,.96)],12)
for i in range(6):
    a=math.tau*i/6
    rod(cluster,'Steel',.71*math.cos(a),.71*math.sin(a),[(5.55,.21),(5.63,.18)],8)
    rod(cluster,'Dark',.71*math.cos(a),.71*math.sin(a),[(5.63,.12),(5.65,.12)],8)

OUT.write_text(json.dumps({'parts':PARTS},separators=(',',':'))+'\n',encoding='utf-8')
print(f'{OUT}: {len(PARTS)} parts, {sum(len(s["triangles"])//3 for p in PARTS for s in p["slots"])} triangles')

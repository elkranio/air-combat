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


# Broad octagonal foundation, dark inset band, integrated corner piers.
base=part('Base','',(0,0,0))
shell(base,'BaseHull',0,0,[(0,17,15,2),(.35,17,15,2),(1.5,15,13,1.8),(2.0,14.4,12.4,1.7)],['BaseHull','Hull','Armor'])
shell(base,'BaseDeck',0,0,[(1.94,14.4,12.4,1.7),(2.15,14.4,12.4,1.7)])
for x in (-5.85,5.85):
    for z in (-4.65,4.65):
        box(base,'Dark',x,1.98,z,1.8,.22,1.4,.28)
        box(base,'Mark',x,2.1,z,1.15,.06,.36,.04)
for x in (-6.2,6.2):
    box(base,'Dark',x,1.12,-.7,.22,.52,3.8,.06)
    for z in (-1.9,-1.2,-.5,.2,.9):
        box(base,'Steel',x,1.14,z,.31,.16,.32,.035)
box(base,'Dark',0,1.35,-6.45,3.1,.66,.28,.1)
box(base,'Hull',0,1.35,-6.59,2.6,.48,.12,.08)
disk(base,'Dark',0,0,[(2.13,4.85),(2.52,4.85)],16)
disk(base,'Steel',0,0,[(2.52,4.45),(2.84,4.45)],16)
disk(base,'Hull',0,0,[(2.84,4.05),(3.1,4.05)],16)

# Swept, layered exterior with dark shoulder inserts and orange accents.
yaw=part('TurretYaw','',(0,3.1,0))
shell(yaw,'Hull',0,-.55,[(0,8.0,7.6,1.2),(.65,10.4,8.8,1.5),(2.55,10.2,8.8,1.6),(3.5,8.4,7.4,1.3)],['Hull','Hull','Armor'])
for sign in (-1,1):
    x=sign*4.86
    shell(yaw,'Armor',x,-.55,[(.7,1.15,5.8,.3),(1.15,1.65,6.4,.45),(2.48,1.3,5.7,.32),(2.86,.85,4.8,.25)],['Dark','Hull','Armor'])
    box(yaw,'Dark',sign*5.45,1.83,-1.6,.17,.75,2.9,.05)
    for z in (-2.6,-2.05,-1.5,-.95):
        box(yaw,'Steel',sign*5.55,1.85,z,.13,.43,.22,.025)
    box(yaw,'Mark',sign*4.65,2.72,.45,.65,.16,2.1,.06)
    box(yaw,'Insignia',sign*4.3,3.04,-.15,.64,.06,1.0,.04)
box(yaw,'Dark',0,1.7,-4.95,5.8,1.35,.2,.13)
for x in (-2.1,-1.4,-.7,0,.7,1.4,2.1):
    box(yaw,'Steel',x,1.71,-5.08,.32,.9,.13,.025)
box(yaw,'Armor',0,3.49,-3.0,3.35,.28,1.65,.28)
box(yaw,'Dark',0,3.65,-3.0,2.7,.08,1.13,.14)
# Sculpted pale sensor head at rear; distinct dark face.
sensor=part('SensorHead','TurretYaw',(-1.55,3.43,-1.8))
shell(sensor,'Dark',0,0,[(0,3.7,3.25,.65),(.55,3.7,3.25,.65)])
shell(sensor,'Insignia',0,0,[(.5,3.35,3.1,.65),(1.05,3.8,3.55,.8),(3.15,3.65,3.4,.78),(3.85,2.8,2.55,.65),(4.05,1.9,1.75,.45)],['Armor','Insignia','Insignia','Armor'])
box(sensor,'Sensor',0,2.12,1.73,2.5,1.35,.18,.18)
box(sensor,'Dark',0,2.12,1.84,1.75,.65,.08,.08)
box(sensor,'Mark',0,1.14,1.75,2.25,.13,.12,.04)
# Asymmetric secondary optical housing, visually distinct from sensor head.
shell(yaw,'Hull',2.45,-1.95,[(3.45,2.5,2.65,.35),(4.0,2.75,2.8,.45),(4.95,2.4,2.45,.4),(5.2,1.9,2.0,.35)],['Dark','Hull','Armor'])
box(yaw,'Dark',2.45,4.48,-.62,1.9,.8,.18,.12)
box(yaw,'Sensor',2.0,4.48,-.49,.62,.56,.14,.12)
box(yaw,'Sensor',2.88,4.48,-.49,.53,.42,.14,.1)
# Nonfunctional external gun silhouette. No internal parts or physical specifications.
pitch=part('GunPitch','TurretYaw',(0,2.0,2.5),(-12,0,0))
shell(pitch,'Armor',0,.7,[(-1.25,4.4,4.3,.7),(-.65,5.0,4.7,.8),(1.0,4.5,4.2,.7),(1.6,3.4,3.3,.65)],['Dark','Hull','Armor'])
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

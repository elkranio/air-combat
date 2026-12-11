"""APEX04D: angular western shoulder, derived exclusively from A4.
Run from project root: python Tools/Blender/M01_RIDGE_APEX04/refine_d.py
Optional Blender: blender -b --factory-startup --python Tools/Blender/M01_RIDGE_APEX04/refine_d.py -- --blend
"""
import json, sys
import refine as base
import refine_c as prior
OUT=base.OUT
SRC=OUT/'A4_LeftMerge_mesh.json'
NAME='A5_LeftRockyShoulder'
# Cross-slope control lines. Z, crest offset (fraction of inter-crest width),
# crest elevation, inner break offset and elevation, toe offset and elevation.
# A single narrow crown, then sharp asymmetric buttresses that spread into the
# saddle. The broken crest and toe paths are deliberately NOT parallel.
WEST=[
 (865, .00,153,.12,137,.32,105),
 (890, .00,164,.10,133,.34,112),
 (912, .025,177,.17,151,.37,119),
 (930, .065,185,.24,161,.41,132),
 (950, .015,207,.12,155,.32,138),
 (971,-.015,187,.095,146,.37,140),
 (990, .045,212,.23,185,.43,150),
 (1009,.075,222,.26,191,.40,157),
 (1025,.005,205,.12,164,.32,156),
 (1045,-.025,215,.12,174,.36,165),
 (1063,.035,234,.23,202,.43,174),
 (1081,.06,238,.20,198,.37,178),
 (1098,.00,217,.10,174,.31,174),
 (1117,.03,226,.20,205,.40,187),
 (1138,.06,239,.23,216,.40,200),
 (1157,.00,231,.12,211,.34,207),
 (1177,.03,245,.16,228,.36,224),
 (1197,.01,250,.12,241,.34,236),
 (1214,.00,254,.10,249,.32,245),
 (1230,.00,238,.12,234,.32,232),
]
# Four finite rock spurs with asymmetric triangular cross profiles. Coordinates
# in (t,z); each runs from the single crest downslope and dies before the saddle.
# z at crest, z at tip, tip t, amplitude, sharp-side width, broad-side width.
SPURS=[(951,872,.37,17,13,28),(1019,945,.40,21,15,34),
       (1087,984,.39,24,13,31),(1151,1080,.37,15,12,25)]
# Three outer buttresses at distinct lengths, tied to the same crest, not noise.
OUTER=[(962,881,13,15,29),(1063,975,18,14,32),(1140,1081,14,14,28)]

def wedge(z,center,sharp,broad):
    return max(0.,1-abs(z-center)/(sharp if z<center else broad))

def sculpt(p):
    x,y,z=p
    if y<=80.01 or y>=254.99 or z<=865 or z>=1230:return p
    w,l,r,e=base.row(base.GUIDE,z); t=(x-l)/(r-l)
    if t>=.46:return p
    fade=base.smooth((z-865)/50)*base.smooth((1230-z)/30)
    c,h,b,hb,toe,ht=base.row(WEST,z)
    if t>=c:
        # Short steep inner wall, secondary shoulder, then the original saddle.
        target=base.interp([(c,h),(b,hb),(toe,ht),(.46,y)],t)
        for start,end,tip,amp,sharp,broad in SPURS:
            q=(t-c)/(tip-c)
            if 0<q<1:
                target+=amp*wedge(z,base.lerp(start,end,q),sharp,broad)*min(q*4,1,(1-q)*4)
        weight=base.smooth((.46-t)/.065)
    else:
        # Outer slope uses a continuous piecewise crown profile, with diagonal
        # buttresses. The lower slope fades into the locked flight contour.
        q=(c-t)/(c-(w-l)/(r-l))
        if not 0<=q<1:return p
        target=base.interp([(0,h),(.16,h-18),(.37,h-55),(.64,h-119),(1,-18)],q)
        for start,end,amp,sharp,broad in OUTER:
            target+=amp*wedge(z,base.lerp(start,end,q),sharp,broad)*min(q*5,1,(1-q)*3)
        weight=base.smooth((1-q)/.22)
    delta=(target-y)*weight*fade*base.smooth((y-80.01)/28)*.86
    return x,max(80.01,min(254.5,y+delta)),z

def refine(data):
    v=[tuple(p[k] for k in 'xyz') for p in data['vertices']]
    f=[(base.face_ids(t),t['label']) for t in data['faces']]
    assert len(v)==3684 and len(f)==7364 and len(data['rim'])==216,'unexpected A4 source'
    expected=prior.refine(json.loads(prior.SRC.read_text(encoding='utf-8')))
    assert all(data[k]==expected[k] for k in ('faces','rim','cornerUV')),'A4 topology/atlas changed'
    assert all(abs(p[k]-q[k])<1e-5 for p,q in zip(data['vertices'],expected['vertices']) for k in 'xyz'),'A4 geometry changed'
    top=[tri for tri,_ in f if base.cross(*(v[i] for i in tri))[1]>0];assert len(top)==5632
    upper={i for t in top for i in t};locked=set(data['rim'])
    for tri in top:
        ys=[v[i][1] for i in tri]
        if min(ys)<=78.001 and max(ys)>=78:locked.update(tri)
    new=[sculpt(p) if i in upper and i not in locked else p for i,p in enumerate(v)]
    base.validate(new,f)
    assert all(new[i]==v[i] for i in locked)
    assert all((a[0],a[2])==(b[0],b[2]) for a,b in zip(v,new))
    assert max(p[1] for p in new)==255
    assert all((a[1]>78)==(b[1]>78) and (a[1]>78.001)==(b[1]>78.001) for a,b in zip(v,new))
    assert all(base.cross(*(new[i] for i in t))[1]>0 for t in top)
    for a,b in zip(v,new):
        if a!=b:
            _,l,r,_=base.row(base.GUIDE,a[2]); assert (a[0]-l)/(r-l)<.46
    print(NAME,len(v),'vertices',len(f),'triangles;',sum(a!=b for a,b in zip(v,new)),'vertices sculpted;',len(locked),'locked')
    return dict(data,vertices=[dict(zip('xyz',p)) for p in new])

def main():
    data=refine(json.loads(SRC.read_text(encoding='utf-8')))
    (OUT/(NAME+'_mesh.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    if '--blend' in sys.argv:
        base.NAME=NAME; base.save_blend(data)
if __name__=='__main__':main()

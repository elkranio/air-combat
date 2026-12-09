"""Deterministic authored low-poly Lynx meshes, +Z nose, +Y up, Unity units.
Run with standard Python 3; writes Models/*.json beside this source. No Blender needed.
Faces are grouped by the five existing PF02 material slots.
"""
from pathlib import Path
import json, math

MATS = ('Hull', 'Wing', 'Dark', 'Glass', 'Mark')

def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,k): return tuple(x*k for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def mean(v): return tuple(sum(p[i] for p in v)/len(v) for i in range(3))

class Model:
    def __init__(self): self.parts={m:[] for m in MATS}
    def tri(self,m,a,b,c,normal):
        n=cross(sub(b,a),sub(c,a))
        if dot(n,n)<1e-10: raise ValueError(('degenerate',m,a,b,c))
        if dot(n,normal)<0: b,c=c,b
        self.parts[m].extend((a,b,c))
    def face(self,m,pts,normal):
        for i in range(1,len(pts)-1): self.tri(m,pts[0],pts[i],pts[i+1],normal)
    def loft(self,rings,materials,cap0=True,cap1=True):
        # Orient lateral panels from each local station's center, cap along axis.
        centers=[mean(r) for r in rings]
        for k,(a,b) in enumerate(zip(rings,rings[1:])):
            mat=materials[k] if isinstance(materials,list) else materials
            for i in range(len(a)):
                j=(i+1)%len(a); pts=[a[i],a[j],b[j],b[i]]
                self.face(mat,pts,sub(mean(pts),mean([centers[k],centers[k+1]])))
        if cap0: self.face(materials[0] if isinstance(materials,list) else materials,rings[0],sub(centers[0],centers[1]))
        if cap1: self.face(materials[-1] if isinstance(materials,list) else materials,rings[-1],sub(centers[-1],centers[-2]))
    def ringz(self,x,z,w,ylo,yhi):
        # Clipped octagonal section, strong dorsal planes and shoulder chines.
        ym=(ylo+yhi)*.5; h=(yhi-ylo)*.5
        return [(x+u*w,ym+v*h,z) for u,v in [(1,.10),(.72,.76),(.27,1),(-.27,1),(-.72,.76),(-1,.10),(-.56,-1),(.56,-1)]]
    def body(self,stations,x=0,mat='Hull',cap0=True,cap1=True):
        self.loft([self.ringz(x,*r) for r in stations],mat,cap0,cap1)
    def wing(self,s,stations,materials):
        # (abs x, leading z, trailing z, mid-height, half thickness, ridge fraction)
        rings=[]
        for x,le,te,y,h,f in stations:
            z=le+(te-le)*f
            rings.append([(s*x,y,le),(s*x,y+h,z),(s*x,y,te),(s*x,y-h*.72,z)])
        self.loft(rings,materials)
    def fin(self,s,stations,mat):
        # (abs x, y, leading z, trailing z, half width)
        rings=[]
        for x,y,le,te,w in stations:
            z=le+(te-le)*.39
            rings.append([(s*x,y,le),(s*x+w,y,z),(s*x,y,te),(s*x-w,y,z)])
        self.loft(rings,mat)
    def aperture(self,x,z,y,w,h,depth,front=True,rect=False,outer=None):
        # Hollow collar: real recessed dark lining, not a painted disk on the hull.
        if rect:
            shape=[(1,.55),(.78,1),(-.78,1),(-1,.55),(-1,-.55),(-.78,-1),(.78,-1),(1,-.55)]
        else: shape=[(math.cos(i*math.tau/10),math.sin(i*math.tau/10)) for i in range(10)]
        sign=1 if front else -1
        def ring(z0,w0,h0): return [(x+a*w0,y+b*h0,z0) for a,b in shape]
        outer=ring(z,w,h) if outer is None else outer
        inner=[(x+(a-x)*.73,y+(b-y)*.69,z+sign*.025) for a,b,_ in outer]
        recess=[(x+(a-x)*.67,y+(b-y)*.62,z-sign*depth) for a,b,_ in outer]
        for i in range(len(outer)):
            j=(i+1)%len(outer)
            self.face('Hull',[outer[i],outer[j],inner[j],inner[i]],(0,0,sign))
            pts=[inner[i],inner[j],recess[j],recess[i]]
            n=sub((x,y,mean(pts)[2]),mean(pts)); self.face('Dark',pts,n)
        self.face('Dark',recess,(0,0,sign))
    def build(self,c):
        self.body(c['body'],mat=['Hull']*(len(c['body'])-2)+['Dark'])
        self.body(c['canopy'],mat='Glass')
        for s in (-1,1):
            # Shoulder and engine share the same structural envelope at the original sockets.
            self.body(c['pod'],s*1.30,cap0=False,cap1=False)
            self.aperture(s*1.30,-6.23,-.16,.60,.47,.29,False,c['rect'],self.ringz(s*1.30,*c['pod'][0]))
            self.aperture(s*1.30,c['intake_z'],c['intake_y'],c['intake_w'],c['intake_h'],.36,True,True,self.ringz(s*1.30,*c['pod'][-1]))
            mark_segments=c.get('wing_mark_segments',1)
            self.wing(s,c['wing'],['Wing']*(len(c['wing'])-1-mark_segments)+['Mark']*mark_segments)
            self.wing(s,c['tail'],'Wing')
            if 'canard' in c: self.wing(s,c['canard'],'Wing')
            self.fin(s,c['fin'],['Hull','Hull','Dark'])
            # Compact gun blister with recessed front, aligned to stock muzzle.
            self.body([(1.56,.16,-.25,.04),(2.30,.14,-.24,.03)],s*1.35,'Dark',True,False)
            self.aperture(s*1.35,2.30,-.105,.14,.135,.12,True,False,self.ringz(s*1.35,2.30,.14,-.24,.03))
        return self
    def data(self,name):
        return {'name':name,'parts':[{'slot':k,'vertices':[round(t,5) for v in self.parts[k] for t in v]} for k in MATS]}

# All variants share the stock socket envelope: X ±1.30, Z -6.23 nozzle;
# guns ±1.35 at Z 2.30, nose +7.22, span ~9.56, top ~2.06.
# Body stations are (Z, width, bottom Y, top Y), listed aft-to-forward.
CONFIG={
'A_Sabre':{
'body':[(-5.96,.52,-.49,.62),(-4.3,.80,-.62,.92),(-1.6,1.10,-.75,1.04),(1.0,1.12,-.70,.96),(2.7,.82,-.53,.81),(4.5,.51,-.34,.48),(6.65,.16,-.11,.15),(7.22,.025,-.025,.025)],
'canopy':[(1.45,.31,.54,.91),(2.18,.48,.56,1.31),(3.25,.45,.48,1.34),(4.20,.30,.34,.92),(4.78,.09,.27,.39)],
'pod':[(-6.23,.60,-.63,.31),(-5.60,.69,-.72,.50),(-3.85,.78,-.77,.72),(-1.35,.83,-.69,.67),(.70,.78,-.58,.55),(2.17,.54,.04,.68)],
'intake_z':2.17,'intake_y':.36,'intake_w':.54,'intake_h':.47,'rect':False,
'wing':[(1.03,1.30,-4.06,.02,.22,.38),(2.15,.45,-3.87,.02,.18,.38),(3.90,-1.34,-3.31,.04,.10,.41),(4.75,-1.99,-2.83,.08,.04,.45)],
 'tail':[(1.37,-3.76,-6.10,.10,.11,.4),(2.57,-4.26,-6.03,.12,.08,.42),(3.35,-4.85,-5.84,.15,.035,.43)],
 'fin':[(1.58,.36,-3.39,-5.75,.22),(1.74,1.12,-3.96,-5.62,.16),(2.02,1.92,-4.60,-5.48,.075),(2.07,2.04,-4.69,-5.32,.035)]},
'B_Kite':{
'body':[(-5.96,.54,-.48,.60),(-4.2,1.02,-.64,.88),(-1.5,1.37,-.73,.90),(1.5,1.27,-.63,.89),(3.15,.91,-.44,.72),(4.85,.53,-.25,.44),(6.65,.16,-.10,.13),(7.22,.025,-.025,.025)],
'canopy':[(1.15,.32,.50,.84),(1.95,.49,.50,1.19),(3.15,.46,.43,1.24),(4.30,.29,.29,.87),(4.95,.08,.22,.33)],
'pod':[(-6.23,.67,-.56,.24),(-5.22,.67,-.71,.48),(-3.0,.83,-.74,.64),(-.2,.88,-.65,.60),(1.2,.79,-.56,.53),(2.11,.57,.035,.65)],
'intake_z':2.11,'intake_y':.3425,'intake_w':.57,'intake_h':.45,'rect':True,
'wing':[(.95,2.05,-5.56,.015,.25,.37),(2.08,.88,-5.30,.01,.20,.37),(3.24,-.42,-4.62,.035,.12,.39),(4.04,-1.26,-3.75,.06,.085,.41),(4.77,-2.00,-3.24,.09,.035,.44)],
 'tail':[(1.36,-4.31,-6.04,.16,.12,.4),(2.17,-4.55,-6.03,.18,.08,.42),(2.75,-5.18,-5.87,.20,.035,.43)],
 'fin':[(1.63,.34,-3.45,-5.82,.22),(1.88,.97,-4.01,-5.63,.15),(2.25,1.69,-4.63,-5.41,.07),(2.32,1.83,-4.78,-5.25,.035)]},
'C_Panther':{
'body':[(-5.95,.70,-.47,.62),(-4.0,1.22,-.68,.78),(-1.4,1.54,-.74,.82),(1.45,1.32,-.64,.79),(3.20,.92,-.42,.64),(5.0,.48,-.23,.40),(6.65,.15,-.10,.13),(7.22,.025,-.025,.025)],
'canopy':[(1.35,.32,.44,.77),(2.1,.48,.46,1.10),(3.36,.40,.39,1.17),(4.45,.25,.26,.78),(5.03,.08,.19,.30)],
'pod':[(-6.23,.72,-.52,.20),(-5.42,.77,-.72,.48),(-3.1,.87,-.76,.60),(-.1,.92,-.68,.56),(1.0,.80,-.59,.48),(1.99,.61,.03,.61)],
'intake_z':1.99,'intake_y':.32,'intake_w':.61,'intake_h':.43,'rect':True,
'wing':[(1.05,2.42,-4.92,0,.24,.31),(2.02,1.60,-4.73,.01,.20,.32),(3.02,-.35,-4.04,.035,.15,.34),(4.04,-.02,-3.00,.07,.095,.37),(4.78,.14,-2.40,.10,.04,.43)],
 'tail':[(1.44,-3.76,-6.10,.13,.13,.38),(2.58,-4.02,-6.05,.19,.08,.40),(3.60,-4.72,-5.65,.25,.035,.42)],
 'fin':[(1.55,.29,-3.86,-5.95,.22),(1.97,.83,-4.08,-5.70,.15),(2.61,1.43,-4.65,-5.41,.07),(2.75,1.54,-4.78,-5.19,.035)]}}


# Second-round silhouettes: preserve the first three configs byte-for-byte.
# The engine axes, nozzle plane, gun blisters and original materials stay fixed.
from copy import deepcopy
CONFIG['A2_Sabre']=deepcopy(CONFIG['A_Sabre'])
a=CONFIG['A2_Sabre']
a.update({
    'body':[(-5.96,.52,-.43,.57),(-4.3,.77,-.53,.81),(-1.6,1.04,-.63,.93),(1.0,1.04,-.60,.87),(2.7,.76,-.44,.72),(4.5,.46,-.27,.41),(6.85,.13,-.08,.12),(7.54,.025,-.025,.025)],
    'canopy':[(1.55,.29,.49,.82),(2.28,.45,.51,1.19),(3.36,.41,.42,1.22),(4.38,.26,.29,.80),(4.94,.07,.23,.33)],
    'wing':[(1.03,1.27,-4.18,.02,.18,.38),(2.18,.30,-4.12,.025,.14,.38),(2.75,-.42,-3.18,.04,.12,.40),(3.97,-1.62,-3.18,.06,.085,.41),(4.76,-2.16,-2.87,.08,.035,.45)],
    'canard':[(.65,4.20,2.77,.18,.075,.39),(1.46,3.83,2.92,.17,.065,.40),(2.32,3.28,3.06,.13,.025,.46)],
    'tail':[(1.37,-3.92,-6.12,.10,.10,.40),(2.56,-4.36,-6.04,.12,.065,.42),(3.42,-4.94,-5.85,.15,.032,.43)],
    'fin':[(1.58,.35,-3.55,-5.83,.20),(1.90,1.03,-4.03,-5.65,.13),(2.39,1.73,-4.66,-5.46,.06),(2.48,1.87,-4.78,-5.30,.03)]})

CONFIG['C2_Panther']=deepcopy(CONFIG['C_Panther'])
c=CONFIG['C2_Panther']
c.update({
    # Wide chine stays; dorsal and belly depths are reduced, not just the wings.
    'body':[(-5.95,.62,-.35,.43),(-4.0,1.12,-.49,.55),(-1.4,1.43,-.51,.60),(1.45,1.21,-.43,.59),(3.20,.77,-.29,.49),(5.14,.36,-.16,.29),(6.93,.11,-.065,.095),(7.64,.025,-.025,.025)],
    'canopy':[(1.55,.29,.31,.59),(2.23,.43,.33,.84),(3.49,.36,.28,.90),(4.60,.22,.19,.59),(5.12,.07,.14,.23)],
    'pod':[(-6.23,.68,-.46,.14),(-5.42,.73,-.51,.27),(-3.1,.78,-.52,.37),(-.1,.85,-.46,.40),(1.0,.73,-.39,.37),(1.99,.56,.035,.47)],
    'intake_y':.2525,'intake_w':.56,'intake_h':.35,
    'wing':[(1.05,2.34,-4.78,.015,.17,.31),(2.02,1.51,-4.61,.02,.14,.32),(3.08,-.58,-3.78,.035,.105,.34),(4.03,-.20,-3.05,.06,.065,.37),(4.78,.08,-2.48,.085,.032,.43)],
    'tail':[(1.44,-3.80,-6.10,.10,.085,.38),(2.68,-4.18,-6.05,.14,.055,.40),(3.64,-4.86,-5.65,.19,.030,.42)],
    'fin':[(1.58,.25,-3.90,-5.95,.18),(2.00,.67,-4.25,-5.72,.11),(2.62,1.20,-4.79,-5.46,.055),(2.76,1.31,-4.92,-5.27,.028)]})

# Third exploration: genuine forward sweep, not just a forward-kinked wing tip.
# Socket centres/planes remain identical to stock. Span is deliberately ~10-13%
# larger than original for silhouette readability, with low wing thickness.
CONFIG['D_Fang'] = {
    # Slender central spine, independent aft wing and small forward canards.
    'body':[(-5.96,.45,-.34,.42),(-4.3,.65,-.48,.65),(-1.6,.88,-.52,.76),(1.0,.90,-.49,.72),(2.7,.68,-.35,.61),(4.5,.40,-.21,.36),(6.65,.12,-.07,.10),(7.48,.022,-.022,.022)],
    'canopy':[(1.48,.26,.40,.65),(2.22,.42,.42,1.02),(3.36,.40,.35,1.08),(4.50,.24,.22,.71),(5.05,.07,.17,.27)],
    'pod':[(-6.23,.56,-.52,.20),(-5.55,.65,-.56,.35),(-3.85,.74,-.55,.44),(-1.35,.79,-.49,.45),(.70,.71,-.40,.43),(2.17,.54,-.01,.60)],
    'intake_z':2.17,'intake_y':.295,'intake_w':.54,'intake_h':.305,'rect':False,
    'wing':[(1.02,-.40,-4.88,.015,.17,.40),(2.05,.18,-4.42,.025,.13,.40),(3.45,1.16,-2.62,.045,.095,.42),(4.77,2.38,-.58,.075,.05,.43),(5.30,2.94,.72,.10,.026,.46)],
    'canard':[(.57,4.33,2.82,.14,.065,.40),(1.36,4.02,2.91,.14,.05,.40),(2.26,3.55,3.12,.13,.024,.44)],
    'tail':[(1.38,-4.65,-6.12,.11,.08,.42),(2.28,-4.92,-6.10,.14,.052,.42),(3.12,-5.27,-5.94,.19,.025,.44)],
    'fin':[(1.57,.22,-3.93,-5.99,.19),(1.88,.77,-4.36,-5.79,.115),(2.25,1.52,-4.91,-5.48,.055),(2.34,1.63,-5.03,-5.32,.027)]}

CONFIG['E_Scythe'] = {
    # Strong swept inner panel, reverse-swept outer panel; no canards.
    'body':[(-5.94,.53,-.34,.43),(-4.12,.89,-.48,.60),(-1.50,1.17,-.55,.70),(1.04,1.15,-.49,.70),(2.92,.76,-.34,.60),(4.70,.40,-.19,.33),(6.72,.12,-.065,.10),(7.40,.022,-.022,.022)],
    'canopy':[(1.51,.27,.39,.66),(2.35,.43,.42,1.01),(3.50,.39,.34,1.04),(4.47,.24,.24,.72),(5.02,.065,.16,.25)],
    'pod':[(-6.23,.62,-.48,.16),(-5.40,.68,-.54,.32),(-3.40,.79,-.55,.43),(-.98,.83,-.50,.46),(.82,.77,-.40,.40),(2.20,.56,.01,.58)],
    'intake_z':2.20,'intake_y':.295,'intake_w':.56,'intake_h':.285,'rect':True,
    'wing':[(.96,2.54,-4.70,.00,.19,.33),(2.04,1.12,-4.92,.01,.145,.36),(3.15,-.90,-4.46,.025,.105,.38),(4.72,1.04,-1.31,.05,.06,.42),(5.48,2.08,.20,.085,.027,.46)],
    'tail':[(1.36,-4.03,-6.10,.12,.08,.41),(2.55,-4.44,-6.08,.16,.055,.42),(3.50,-5.10,-5.86,.22,.026,.45)],
    'fin':[(1.58,.23,-3.72,-5.96,.18),(2.00,.74,-4.13,-5.72,.115),(2.64,1.37,-4.83,-5.46,.055),(2.76,1.48,-4.94,-5.27,.028)]}

CONFIG['F_Wraith'] = {
    # Integrated low stealth lifting body, broad front-swept wing and short
    # rear control surfaces. The wings form a clean continuous planform.
    'body':[(-5.94,.62,-.28,.37),(-4.1,1.17,-.40,.52),(-1.45,1.48,-.44,.55),(1.50,1.38,-.40,.58),(3.22,.92,-.27,.47),(5.06,.40,-.14,.28),(6.80,.11,-.06,.09),(7.44,.022,-.022,.022)],
    'canopy':[(1.66,.28,.31,.57),(2.40,.43,.33,.84),(3.56,.38,.28,.91),(4.64,.24,.18,.59),(5.18,.065,.13,.22)],
    'pod':[(-6.23,.66,-.46,.14),(-5.52,.73,-.47,.23),(-3.30,.84,-.48,.34),(-.90,.88,-.42,.38),(.80,.76,-.34,.35),(2.05,.58,.02,.47)],
    'intake_z':2.05,'intake_y':.245,'intake_w':.58,'intake_h':.225,'rect':True,
    'wing':[(.85,3.76,-5.54,.015,.18,.32),(1.92,2.38,-5.36,.015,.145,.33),(2.85,.76,-4.73,.02,.11,.35),(4.57,2.20,-1.76,.045,.06,.40),(5.39,3.17,.55,.06,.028,.44)],
    'tail':[(1.33,-4.49,-6.10,.08,.07,.40),(2.16,-4.72,-6.08,.10,.045,.42),(2.86,-5.25,-5.94,.13,.025,.45)],
    'fin':[(1.55,.19,-3.78,-5.94,.17),(2.03,.47,-4.17,-5.72,.10),(2.69,.99,-4.86,-5.46,.05),(2.81,1.10,-4.97,-5.28,.026)]}

# LYNX05: Berkut-inspired planform. Rounded tips are built into the mesh,
# not achieved with smooth shading. Keep the low-poly facets and socket axes.
CONFIG['G_Berkut'] = {
    'body':[(-5.96,.43,-.30,.40),(-4.3,.67,-.43,.57),(-1.6,.88,-.49,.72),(1.0,.91,-.45,.71),(2.65,.72,-.34,.59),(4.5,.51,-.25,.45),(5.85,.30,-.16,.27),(7.22,.13,-.07,.11),(8.05,.022,-.022,.022)],
    'canopy':[(2.15,.27,.39,.60),(2.87,.39,.38,.94),(4.12,.36,.33,1.02),(5.16,.24,.25,.72),(5.65,.075,.19,.30)],
    'pod':[(-6.23,.58,-.50,.18),(-5.55,.65,-.52,.32),(-3.85,.72,-.53,.47),(-1.35,.76,-.48,.46),(.70,.71,-.40,.43),(2.17,.54,-.01,.60)],
    'intake_z':2.17,'intake_y':.295,'intake_w':.54,'intake_h':.305,'rect':False,
    # Broad swept-forward outer panels, softened leading/trailing corners
    # and a short nearly elliptical tip instead of a pointed hook.
    'wing':[(.95,-.22,-4.12,.01,.155,.39),
            (1.85,-.54,-4.12,.02,.135,.39),
            (2.70,-.08,-3.48,.035,.115,.40),
            (3.85,.70,-2.36,.055,.085,.42),
            (4.72,1.26,-1.42,.075,.062,.43),
            (5.16,1.47,-.94,.085,.045,.44),
            (5.43,1.40,-.58,.09,.032,.45),
            (5.61,1.18,-.21,.095,.023,.47),
            (5.67,.82,.22,.095,.015,.48)],
    'wing_mark_segments':3,
    'canard':[(.40,4.52,3.00,.12,.064,.40),(1.30,4.25,2.95,.13,.052,.41),(1.95,3.88,3.04,.13,.037,.43),(2.25,3.60,3.19,.13,.024,.44),(2.30,3.47,3.29,.13,.015,.46)],
    'tail':[(1.36,-4.45,-6.12,.11,.08,.42),(2.12,-4.75,-6.18,.13,.062,.42),(2.77,-5.11,-6.09,.15,.043,.43),(3.06,-5.39,-5.93,.16,.026,.44),(3.13,-5.55,-5.78,.16,.015,.45)],
    'fin':[(1.56,.25,-3.83,-5.92,.17),(1.74,.77,-4.12,-5.81,.115),(2.05,1.44,-4.54,-5.57,.063),(2.15,1.57,-4.72,-5.43,.027)]}

if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'Models'; out.mkdir(exist_ok=True)
    for name,c in CONFIG.items():
        data=Model().build(c).data(name)
        (out/(name+'.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in data['parts']),'triangles')

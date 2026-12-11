"""Independent north/south extension of RIDGE05C relief, applied after the approved 1.45x seat.
Only existing vertex Y values change. Protected faces: original local C relief and both ends.
"""
from pathlib import Path
import sys
import numpy as np
ROOT=Path(__file__).resolve().parents[3]

def read(name):
    lines=(ROOT/'Assets/_Project/Editor'/name).read_text().splitlines()
    _,nv,nf,ntop=lines[0].split();nv,nf,ntop=map(int,(nv,nf,ntop))
    return np.array([list(map(float,x.split())) for x in lines[1:1+nv]],dtype=np.float32),np.array([list(map(int,x.split())) for x in lines[1+nv:]],dtype=int),ntop

def geometry():
    p,f,ntop=read('Ridge05CGeometry.txt');a,fa,_=read('Ridge04AGeometry.txt');assert np.array_equal(f,fa)
    x,y,z=p.T.astype(float);tri=f[:,:3]
    protected=np.any((np.abs(x)>=180)[tri],axis=1)|np.any((p[:,1]!=a[:,1])[tri],axis=1)
    frozen=np.zeros(len(p),bool);frozen[tri[protected].ravel()]=True
    frozen|=(y<=-9)|(y>=92)
    def lobe(cx,cz,angle,along,across):
        a=np.deg2rad(angle);u=(x-cx)*np.cos(a)+(z-cz)*np.sin(a);v=-(x-cx)*np.sin(a)+(z-cz)*np.cos(a)
        return np.maximum(0,1-(u/along)**2-(v/across)**2)**1.25
    # Broad, oblique masses: no periodic folds or narrow vertical ribs.
    w=np.clip((y-9)/15,0,1)*np.clip((92-y)/20,0,1)
    n=np.clip((z-9)/20,0,1);s=np.clip((-z-12)/20,0,1)
    north=33*lobe(-132,67,115,55,33)+27*lobe(-53,79,64,52,29)+36*lobe(49,62,112,54,32)+24*lobe(131,72,48,48,27)-11*lobe(-87,72,78,43,23)-13*lobe(4,77,105,42,22)-8*lobe(95,72,82,35,20)
    south=33*lobe(-144,-65,113,51,31)+25*lobe(146,-63,68,46,26)-9*lobe(-108,-75,80,40,19)
    d=(w*(n*north+s*south)).astype(np.float32);d[frozen]=0;d[np.abs(d)<.15]=0
    assert not np.any(d[tri[protected]]) and np.count_nonzero(d)>30
    print('changed vertices',np.count_nonzero(d),'faces',np.count_nonzero(np.any(d[tri]!=0,axis=1)),'protected faces',np.count_nonzero(protected),'range',d.min(),d.max())
    return p,f,ntop,d,protected

if __name__=='__main__':
    p,f,t,d,_=geometry();out=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Assets/_Project/Editor/Ridge07Relief.txt'
    out.write_text('RIDGE07 '+str(len(p))+'\n'+'\n'.join(f'{v:.9g}' for v in d)+'\n',encoding='utf-8',newline='\n')

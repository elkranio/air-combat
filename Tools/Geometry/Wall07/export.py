"""Export the verified baked mesh and preserve the three WALL06H shading corrections."""
import argparse
import numpy as np
import trimesh
import build as g

parser=argparse.ArgumentParser()
parser.add_argument('output',help='Path to Wall07FullMesaGeometry.txt')
args=parser.parse_args()
new=np.load(g.D/'final.npz');p,f,s=new['v'],new['f'],new['slots'];m=trimesh.Trimesh(vertices=p,faces=f,process=False)
norm=m.face_normals.copy()
# Actual WALL06H source faces 439/440/441, with the accepted neighboring normals.
A=[-46.25275040,115.60158539,-118.18734741]
B=[-32.5,106.25530243,-128.05688477]
C=[-32.5,106.13324738,-128.08312988]
D=[-46.44364548,114.10562897,-118.39978790]
E=[-31.36816406,106.30926514,-128.86914062]
patches=[([A,B,C],[-.48776508,.18351838,-.85346718],[-.35166537,.40818467,-.84244688]),([A,C,D],[-.48780756,.18344728,-.85345819],[-.35166537,.40818467,-.84244688]),([B,E,C],[-.57980486,.17127936,-.79654862],[-.56947425,.35842570,-.73975002])]
for pts,before,after in patches:
    one=trimesh.Trimesh(vertices=pts,faces=[[0,1,2]],process=False);_,d,_=trimesh.proximity.closest_point_naive(one,m.triangles_center)
    ids=np.where((d<.01)&(m.face_normals@np.array(before)>.999)&(s!=0))[0];assert len(ids)==1,ids
    norm[ids]=np.array(after)/np.linalg.norm(after)
    print('H shading match',ids.tolist())
for k in np.flatnonzero(s==0):
    x=m.triangles_center[k,0];slope=.0546875
    for a,b,delta in zip(new['cuts'][::2],new['cuts'][1::2],[-11,-16,-10]):
        if a<x<b:slope+=delta/(b-a)
    n=np.array([-slope,1,-.009765625]);norm[k]=n/np.linalg.norm(n)
assert np.min(np.einsum('ij,ij->i',norm,m.face_normals))>.94
fmt=lambda v:format(float(v),'.9g')
lines=[f'WALL07 {len(p)} {len(f)}']
lines+=[' '.join(map(fmt,row)) for row in p]
lines+=[' '.join(map(str,row))+f' {s[i]} '+' '.join(map(fmt,norm[i])) for i,row in enumerate(f)]
with open(args.output,'w',encoding='utf-8',newline='\n') as out:out.write('\n'.join(lines)+'\n')

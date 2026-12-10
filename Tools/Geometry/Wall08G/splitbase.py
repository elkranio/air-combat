import numpy as np

def split(v,f,ids,axis,cut):
 p=[x.copy() for x in v];val=list(v@axis-cut);es={};out=[];tags=[]
 def intersect(a,b):
  u,w=sorted((a,b));k=(u,w)
  if abs(val[u])<1e-9:return u
  if abs(val[w])<1e-9:return w
  if k not in es:
   t=val[u]/(val[u]-val[w]);es[k]=len(p);p.append(p[u]+t*(p[w]-p[u]));val.append(0.)
  return es[k]
 def clip(face,upper):
  a=face[-1];r=[]
  for b in face:
   A=val[a]>=0 if upper else val[a]<=0;B=val[b]>=0 if upper else val[b]<=0
   if A!=B:r.append(intersect(a,b))
   if B:r.append(b)
   a=b
  return [x for i,x in enumerate(r) if x!=r[i-1]]
 for face,s in zip(f,ids):
  ys=[val[i] for i in face]
  polys=[clip(face,False),clip(face,True)] if min(ys)<-1e-9 and max(ys)>1e-9 else [face]
  for poly in polys:
   for i in range(1,len(poly)-1):out.append([poly[0],poly[i],poly[i+1]]);tags.append(s)
 return np.array(p),np.array(out),np.array(tags)

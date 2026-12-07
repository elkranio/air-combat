using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Art review only. Clip a jittered lattice to the original footprint, in
    // its local XZ plane. Shared boundaries use the same deterministic lattice.
    internal static class RiverFacetMesh
    {
        private static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;
        private static uint Hash(int x, int z)
        {
            unchecked { uint h=(uint)x*374761393u+(uint)z*668265263u; h=(h^(h>>13))*1274126177u; return h^(h>>16); }
        }
        private static Vector2 Node(int x,int z,float step)
        {
            uint h=Hash(x,z);
            return new Vector2(x+((h&65535u)/65535f-.5f)*.34f,
                z+((h>>16)/65535f-.5f)*.34f)*step;
        }
        private static int Clip(Vector2[] input,int count,Vector2[] output,Vector2 a,Vector2 b,float sign)
        {
            if(count==0)return 0;
            int n=0; Vector2 edge=b-a, prev=input[count-1];
            float pd=Cross(edge,prev-a)*sign;
            for(int i=0;i<count;i++)
            {
                Vector2 cur=input[i]; float cd=Cross(edge,cur-a)*sign;
                if((pd>=0)!=(cd>=0)) output[n++]=Vector2.LerpUnclamped(prev,cur,pd/(pd-cd));
                if(cd>=0) output[n++]=cur;
                prev=cur; pd=cd;
            }
            return n;
        }
        internal static Mesh Build(Mesh source, float step = 8f)
        {
            step=Mathf.Max(1f,step);
            var vertices=source.vertices; var indices=source.GetTriangles(0);
            var result=new List<Vector3>(); var triangles=new List<int>();
            var a=new Vector2[8]; var b=new Vector2[8];
            float planeY=source.bounds.center.y;
            for(int t=0;t<indices.Length;t+=3)
            {
                Vector3 v0=vertices[indices[t]],v1=vertices[indices[t+1]],v2=vertices[indices[t+2]];
                Vector2 p=new Vector2(v0.x,v0.z), q=new Vector2(v1.x,v1.z), r=new Vector2(v2.x,v2.z);
                float area=Cross(q-p,r-p); if(Mathf.Abs(area)<.00001f)continue;
                float sign=Mathf.Sign(area);
                int x0=Mathf.FloorToInt(Mathf.Min(p.x,Mathf.Min(q.x,r.x))/step)-1;
                int x1=Mathf.CeilToInt(Mathf.Max(p.x,Mathf.Max(q.x,r.x))/step)+1;
                int z0=Mathf.FloorToInt(Mathf.Min(p.y,Mathf.Min(q.y,r.y))/step)-1;
                int z1=Mathf.CeilToInt(Mathf.Max(p.y,Mathf.Max(q.y,r.y))/step)+1;
                for(int z=z0;z<z1;z++)for(int x=x0;x<x1;x++)
                {
                    Vector2 bl=Node(x,z,step),br=Node(x+1,z,step),tl=Node(x,z+1,step),tr=Node(x+1,z+1,step);
                    if((Hash(x,z)&1u)==0){Emit(bl,tl,tr);Emit(bl,tr,br);}
                    else {Emit(bl,tl,br);Emit(br,tl,tr);}
                }
                void Emit(Vector2 u,Vector2 v,Vector2 w)
                {
                    a[0]=u;a[1]=v;a[2]=w;
                    int n=Clip(a,3,b,p,q,sign); n=Clip(b,n,a,q,r,sign);n=Clip(a,n,b,r,p,sign);
                    for(int j=1;j+1<n;j++)
                    {
                        Vector2 f=b[0],g=b[j],h=b[j+1];
                        float winding=Cross(g-f,h-f);if(Mathf.Abs(winding)<.00001f)continue;
                        if(winding>0){Vector2 swap=g;g=h;h=swap;}
                        int first=result.Count;
                        result.Add(new Vector3(f.x,planeY,f.y));result.Add(new Vector3(g.x,planeY,g.y));result.Add(new Vector3(h.x,planeY,h.y));
                        triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
                    }
                }
            }
            if(result.Count==0) throw new System.InvalidOperationException("WATERLAB03: empty facet footprint.");
            var mesh=new Mesh{name=$"River study / runtime lattice {step:F0}",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(result);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            Bounds bounds=mesh.bounds;bounds.Expand(new Vector3(0,6,0));mesh.bounds=bounds;
            Debug.Log($"River study: step {step:F0}, {triangles.Count/3:N0} triangles, source footprint unchanged.");
            return mesh;
        }
    }
}

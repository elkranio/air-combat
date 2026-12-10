using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AirCombat
{
    // Editor-only radar presentation fallback. Does not touch collision sections.
    internal static class WallRadarGridBake
    {
        private const double Cell = 2.0;
        private struct Edge
        {
            public double X0, Z0, X1, Z1;
            public Edge(Vector2 a, Vector2 b)
            { X0=a.x; Z0=a.y; X1=b.x; Z1=b.y; }
            public bool Cross(double z, out double x)
            {
                x=0;
                if ((Z0>z)==(Z1>z)) return false;
                x=X0+(X1-X0)*(z-Z0)/(Z1-Z0);
                return true;
            }
        }
        private sealed class Section
        {
            public string Name;
            public List<Edge> Edges=new List<Edge>();
            public double MinZ=double.PositiveInfinity, MaxZ=double.NegativeInfinity;
            public void Add(Vector2 a,Vector2 b)
            {
                if ((a-b).sqrMagnitude<=1e-12f) return;
                Edges.Add(new Edge(a,b));
                MinZ=Math.Min(MinZ,Math.Min(a.y,b.y)); MaxZ=Math.Max(MaxZ,Math.Max(a.y,b.y));
            }
        }
        // Canonical endpoint order matches the runtime altitude slice, including
        // the +.001 plane convention. Compute each shared intersection once in
        // the same direction regardless of triangle winding.
        private static Section Slice(MeshFilter f,float altitude)
        {
            var s=new Section{Name=f.transform.parent ? f.transform.parent.name+" / "+f.name : f.name};
            var v=f.sharedMesh.vertices; var m=f.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i++) v[i]=m.MultiplyPoint3x4(v[i]);
            double h=altitude+.001f;
            var t=f.sharedMesh.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                Vector2 a=default,b=default; int n=0;
                for(int j=0;j<3;j++)
                {
                    Vector3 p=v[t[i+j]],q=v[t[i+(j+1)%3]];
                    if((p.y>h)==(q.y>h)) continue;
                    if(p.y>q.y){var temp=p;p=q;q=temp;}
                    double u=(h-p.y)/((double)q.y-p.y);
                    var hit=new Vector2((float)(p.x+((double)q.x-p.x)*u),(float)(p.z+((double)q.z-p.z)*u));
                    if(n++==0)a=hit;else b=hit;
                }
                if(n==2)s.Add(a,b);
            }
            return s;
        }
        private static bool Crossings(Section s,double z,List<double> xs)
        {
            xs.Clear();
            foreach(var e in s.Edges) if(e.Cross(z,out double x)) xs.Add(x);
            xs.Sort();
            return (xs.Count&1)==0;
        }
        // Sample cell centers using per-solid even/odd, then OR the solids.
        // Never XOR neighboring/intersecting chunks with each other.
        internal static void Bake(MeshFilter[] filters,float altitude,out Vector2[] outline,out Vector2[] fill)
        {
            var sections=filters.Select(f=>Slice(f,altitude)).Where(s=>s.Edges.Count!=0).ToArray();
            if(sections.Length==0) throw new InvalidOperationException("WALL04RF: no source intersects flight plane.");
            double minX=sections.Min(s=>s.Edges.Min(e=>Math.Min(e.X0,e.X1)));
            double maxX=sections.Max(s=>s.Edges.Max(e=>Math.Max(e.X0,e.X1)));
            double minZ=sections.Min(s=>s.MinZ),maxZ=sections.Max(s=>s.MaxZ);
            if(new[]{minX,maxX,minZ,maxZ}.Any(v=>double.IsNaN(v)||double.IsInfinity(v)))
                throw new InvalidOperationException("WALL04RF: nonfinite section bounds.");
            double x0=Math.Floor(minX/Cell)*Cell,z0=Math.Floor(minZ/Cell)*Cell;
            int w=(int)Math.Ceiling((maxX-x0)/Cell),h=(int)Math.Ceiling((maxZ-z0)/Cell);
            if(w<=0||h<=0||w>4096||h>4096||(long)w*h>2000000)
                throw new InvalidOperationException($"WALL04RF: unexpected grid {w} x {h}.");
            var solid=new bool[h,w];var xs=new List<double>(); int retries=0;
            for(int j=0;j<h;j++)
            {
                double z=z0+(j+.5)*Cell;
                foreach(var s in sections)
                {
                    if(z<s.MinZ||z>=s.MaxZ)continue;
                    // Near-vertex numeric degeneracy: use a tiny alternate row
                    // sample. If still open, name the actual bad mesh and stop.
                    if(!Crossings(s,z,xs))
                    {
                        if(!Crossings(s,z+.001,xs)&&!Crossings(s,z-.001,xs))
                            throw new InvalidOperationException($"WALL04RF: open section '{s.Name}' at Y{altitude:F3}, Z{z:F3}; odd crossing count {xs.Count}. Existing scene unchanged.");
                        retries++;
                    }
                    for(int i=0;i<xs.Count;i+=2)
                    {
                        int a=Math.Max(0,(int)Math.Ceiling((xs[i]-x0)/Cell-.5));
                        int b=Math.Min(w,(int)Math.Ceiling((xs[i+1]-x0)/Cell-.5));
                        for(int k=a;k<b;k++)solid[j,k]=true;
                    }
                }
            }
            // Merge identical occupied horizontal runs across adjacent rows.
            // Emit two triangles per rectangle, not per cell.
            var tris=new List<Vector2>();var edges=new List<Vector2>();
            Vector2 P(int x,int z)=>new Vector2((float)(x0+x*Cell),(float)(z0+z*Cell));
            void Rect(int a,int b,int lo,int hi)
            {
                var p=P(a,lo);var q=P(b,lo);var r=P(b,hi);var s=P(a,hi);
                tris.Add(p);tris.Add(q);tris.Add(r);tris.Add(p);tris.Add(r);tris.Add(s);
            }
            var previous=new Dictionary<(int,int),int>();int occupied=0;
            for(int j=0;j<=h;j++)
            {
                var current=new Dictionary<(int,int),int>();
                if(j<h)for(int x=0;x<w;)
                {
                    if(!solid[j,x]){x++;continue;}
                    int a=x;while(x<w&&solid[j,x])x++;
                    occupied+=x-a;var key=(a,x);
                    current.Add(key,previous.TryGetValue(key,out int lo)?lo:j);
                }
                foreach(var pair in previous)if(!current.ContainsKey(pair.Key))Rect(pair.Key.Item1,pair.Key.Item2,pair.Value,j);
                previous=current;
            }
            bool At(int x,int z)=>x>=0&&x<w&&z>=0&&z<h&&solid[z,x];
            // Only emit true occupied/empty boundaries. Merge straight runs,
            // but preserve direction changes and holes; no interior seams.
            for(int z=0;z<=h;z++)for(int x=0;x<w;)
            {
                int sign=(At(x,z)?1:0)-(At(x,z-1)?1:0);
                if(sign==0){x++;continue;}
                int a=x;do{x++;}while(x<w&&(At(x,z)?1:0)-(At(x,z-1)?1:0)==sign);
                edges.Add(P(a,z));edges.Add(P(x,z));
            }
            for(int x=0;x<=w;x++)for(int z=0;z<h;)
            {
                int sign=(At(x,z)?1:0)-(At(x-1,z)?1:0);
                if(sign==0){z++;continue;}
                int a=z;do{z++;}while(z<h&&(At(x,z)?1:0)-(At(x-1,z)?1:0)==sign);
                edges.Add(P(x,a));edges.Add(P(x,z));
            }
            if(occupied==0||edges.Count==0||tris.Count==0)throw new InvalidOperationException("WALL04RF: empty sampled union.");
            outline=edges.ToArray();fill=tris.ToArray();
            Debug.Log($"WALL04RF: {sections.Length}/{filters.Length} intersecting sources; {w}x{h} grid, {occupied} occupied cells, {retries} near-vertex row retries, {outline.Length/2} exterior segments, {fill.Length/3} triangles.");
        }
    }
}

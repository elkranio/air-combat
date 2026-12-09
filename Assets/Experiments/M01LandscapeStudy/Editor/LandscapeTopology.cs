using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01LandscapeStudy
{
    internal sealed class LandscapeTopology
    {
        internal static readonly Rect Footprint = Rect.MinMaxRect(-1200,-1600,400,0);
        private static readonly Rect Interior = Rect.MinMaxRect(-1182,-1582,382,-18);
        private readonly LandscapePlan plan;
        private readonly Func<Vector2,float> height;
        private readonly Func<float,float,Vector3> sourceVertex;
        private readonly List<Face> faces = new List<Face>();
        private readonly List<Vector3>[] border = Enumerable.Range(0,4).Select(_=>new List<Vector3>()).ToArray();

        internal LandscapeTopology(LandscapePlan plan, Func<Vector2,float> height, Func<float,float,Vector3> sourceVertex)
        { this.plan=plan; this.height=height; this.sourceVertex=sourceVertex; }

        internal List<Face> Build(char mode)
        {
            switch (mode)
            {
                case 'A': MeadowGrid(); break;
                case 'B': RidgeSections(); break;
                case 'C': AuthoredTriangles(); break;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
            for(int side=0;side<4;side++)
            {
                var outer=new List<Vector3>();
                for(int i=0;i<=100;i++)
                {
                    var p=Side(Footprint,side,i*.01f);
                    outer.Add(sourceVertex(p.x,p.y));
                }
                Connect(outer,border[side]);
            }
            return faces;
        }

        private Vector3 Point(Vector2 p) => new Vector3(p.x,height(p),p.y);
        private static Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);

        private void Add(Vector3 a,Vector3 b,Vector3 c)
        {
            var y=Vector3.Cross(b-a,c-a).y;
            if(Mathf.Abs(y)<.0001f) return;
            faces.Add(y>0 ? new Face(a,b,c) : new Face(a,c,b));
        }

        private static Vector2 Side(Rect r,int side,float t)
        {
            switch(side)
            {
                case 0: return new Vector2(Mathf.Lerp(r.xMin,r.xMax,t),r.yMin);
                case 1: return new Vector2(r.xMax,Mathf.Lerp(r.yMin,r.yMax,t));
                case 2: return new Vector2(Mathf.Lerp(r.xMin,r.xMax,t),r.yMax);
                default: return new Vector2(r.xMin,Mathf.Lerp(r.yMin,r.yMax,t));
            }
        }

        // Zipper triangulation joins ordered sections with different sample counts.
        // Advance the section whose next sample is earlier along the common axis.
        private void Connect(IReadOnlyList<Vector3> a,IReadOnlyList<Vector3> b)
        {
            Vector2 start=XZ(a[0]), axis=XZ(a[a.Count-1])-start;
            float T(Vector3 p)=>Vector2.Dot(XZ(p)-start,axis);
            int i=0,j=0;
            while(i<a.Count-1 || j<b.Count-1)
            {
                if(j==b.Count-1 || (i<a.Count-1 && T(a[i+1])<=T(b[j+1])))
                { Add(a[i],a[i+1],b[j]); i++; }
                else
                { Add(a[i],b[j+1],b[j]); j++; }
            }
        }

        private void MeadowGrid()
        {
            var n=Mathf.CeilToInt(Interior.width/plan.spacing);
            var grid=new Vector3[n+1,n+1];
            var random=new System.Random(plan.seed);
            for(int z=0;z<=n;z++)
                for(int x=0;x<=n;x++)
                {
                    Vector2 p=new Vector2(Mathf.Lerp(Interior.xMin,Interior.xMax,(float)x/n),
                        Mathf.Lerp(Interior.yMin,Interior.yMax,(float)z/n));
                    if(x>0 && x<n && z>0 && z<n)
                        p+=new Vector2((float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f)*plan.spacing*.49f;
                    var v=grid[x,z]=Point(p);
                    if(z==0) border[0].Add(v);
                    if(x==n) border[1].Add(v);
                    if(z==n) border[2].Add(v);
                    if(x==0) border[3].Add(v);
                }
            for(int z=0;z<n;z++)
                for(int x=0;x<n;x++)
                {
                    var a=grid[x,z]; var b=grid[x+1,z]; var c=grid[x+1,z+1]; var d=grid[x,z+1];
                    var center=height((XZ(a)+XZ(b)+XZ(c)+XZ(d))*.25f);
                    var ac=Mathf.Abs(.5f*(a.y+c.y)-center);
                    var bd=Mathf.Abs(.5f*(b.y+d.y)-center);
                    if(ac<bd || (Mathf.Approximately(ac,bd) && (x+z)%2==0))
                    { Add(a,b,c); Add(a,c,d); }
                    else
                    { Add(a,b,d); Add(b,c,d); }
                }
        }

        private void RidgeSections()
        {
            var anchors=new List<float>();
            foreach(var stroke in plan.strokes)
                for(int i=0;i<stroke.Count;i++) anchors.Add(stroke.Point(i).y);
            var rows=new List<float> { Interior.yMin,Interior.yMax };
            foreach(var z in anchors.OrderBy(y=>y))
                if(z>Interior.yMin+12 && z<Interior.yMax-12 && !rows.Any(y=>Mathf.Abs(y-z)<12)) rows.Add(z);
            for(float z=Interior.yMin+plan.spacing;z<Interior.yMax-6;z+=plan.spacing)
                if(!rows.Any(y=>Mathf.Abs(y-z)<11)) rows.Add(z);
            rows.Sort();
            List<Vector3> previous=null;
            for(int row=0;row<rows.Count;row++)
            {
                float z=rows[row];
                var samples=new List<float> { Interior.xMin,Interior.xMax };
                void Insert(float x)
                {
                    if(x>Interior.xMin+9 && x<Interior.xMax-9 && !samples.Any(a=>Mathf.Abs(a-x)<9)) samples.Add(x);
                }
                foreach(var stroke in plan.strokes)
                    for(int i=1;i<stroke.Count;i++)
                    {
                        Vector2 a=stroke.Point(i-1),b=stroke.Point(i);
                        if(z<Mathf.Min(a.y,b.y) || z>=Mathf.Max(a.y,b.y)) continue;
                        var x=Mathf.LerpUnclamped(a.x,b.x,(z-a.y)/(b.y-a.y));
                        // The samples at the crest and both changes of slope are part of the topology.
                        foreach(var step in new[]{0f,.24f,.69f,1f})
                        {
                            Insert(x-step*stroke.width);
                            Insert(x+step*stroke.eastWidth);
                        }
                    }
                for(float x=Interior.xMin+plan.spacing*1.1f;x<Interior.xMax-6;x+=plan.spacing*1.22f)
                    Insert(x+Mathf.Sin(z*.047f+x*.14f)*3.2f);
                samples.Sort();
                var profile=samples.Select(x=>Point(new Vector2(x,z))).ToList();
                if(row==0) border[0].AddRange(profile);
                if(row==rows.Count-1) border[2].AddRange(profile);
                border[1].Add(profile[profile.Count-1]);
                border[3].Add(profile[0]);
                if(previous!=null) Connect(previous,profile);
                previous=profile;
            }
        }

        private void AuthoredTriangles()
        {
            var points=new List<Vector2>();
            var occupied=new HashSet<Vector2Int>();
            void Insert(Vector2 p)
            {
                var key=new Vector2Int(Mathf.RoundToInt(p.x/2f),Mathf.RoundToInt(p.y/2f));
                if(occupied.Add(key)) points.Add(p);
            }
            var n=Mathf.CeilToInt(Interior.width/plan.spacing);
            for(int side=0;side<4;side++)
                for(int i=0;i<=n;i++)
                {
                    var p=Side(Interior,side,(float)i/n);
                    border[side].Add(Point(p));
                    Insert(p);
                }

            var controls=new List<Vector2>();
            foreach(var stroke in plan.strokes)
                for(int i=1;i<stroke.Count;i++)
                {
                    var a=stroke.Point(i-1);
                    var b=stroke.Point(i);
                    var normal=new Vector2((b-a).y,-(b-a).x).normalized;
                    int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/17f);
                    for(int k=0;k<=steps;k++)
                    {
                        var line=Vector2.Lerp(a,b,(float)k/steps);
                        foreach(var t in new[]{-.84f,-.53f,-.26f,0f,.22f,.48f,.81f})
                        {
                            var p=line+normal*t*(t<0 ? stroke.width : stroke.eastWidth);
                            if(p.x<Interior.xMin+8 || p.x>Interior.xMax-8 ||
                                p.y<Interior.yMin+8 || p.y>Interior.yMax-8 ||
                                controls.Any(s=>(s-p).sqrMagnitude<46)) continue;
                            controls.Add(p);
                            Insert(p);
                        }
                    }
                }
            var random=new System.Random(plan.seed);
            for(float z=Interior.yMin+plan.spacing;z<Interior.yMax-10;z+=plan.spacing*1.25f)
                for(float x=Interior.xMin+plan.spacing;x<Interior.xMax-10;x+=plan.spacing*1.25f)
                {
                    var p=new Vector2(x+(float)random.NextDouble()*12f-6f,z+(float)random.NextDouble()*12f-6f);
                    if(!controls.Any(s=>(s-p).sqrMagnitude<110)) Insert(p);
                }
            var vertices=points.Select(Point).ToArray();
            foreach(var tri in Delaunay(points))
                Add(vertices[tri.A],vertices[tri.B],vertices[tri.C]);
        }

        private static IEnumerable<Triangle> Delaunay(List<Vector2> source)
        {
            var nodes=new List<Vector2>(source) {new Vector2(-9000,-5000),new Vector2(8000,-5000),new Vector2(0,11000)};
            int n=source.Count;
            var triangles=new List<Triangle> { new Triangle(n,n+1,n+2,nodes) };
            var edges=new HashSet<(int,int)>();
            for(int next=0;next<n;next++)
            {
                edges.Clear();
                var p=nodes[next];
                for(int i=triangles.Count-1;i>=0;i--)
                {
                    var t=triangles[i];
                    if(!t.Contains(p)) continue;
                    Toggle(t.A,t.B); Toggle(t.B,t.C); Toggle(t.C,t.A);
                    int last=triangles.Count-1;
                    triangles[i]=triangles[last];
                    triangles.RemoveAt(last);
                }
                foreach(var edge in edges.OrderBy(e=>e.Item1).ThenBy(e=>e.Item2))
                    if(Mathf.Abs(Cross(nodes[edge.Item2]-nodes[edge.Item1],p-nodes[edge.Item1]))>.0001f)
                        triangles.Add(new Triangle(edge.Item1,edge.Item2,next,nodes));
            }
            return triangles.Where(t=>t.A<n && t.B<n && t.C<n);

            void Toggle(int a,int b)
            {
                var key=a<b ? (a,b) : (b,a);
                if(!edges.Add(key)) edges.Remove(key);
            }
        }

        private static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;

        private readonly struct Triangle
        {
            internal readonly int A,B,C;
            private readonly double x,z,radiusSquared;

            internal Triangle(int a,int b,int c,IReadOnlyList<Vector2> points)
            {
                A=a; B=b; C=c;
                var p=points[a]; var q=points[b]-p; var r=points[c]-p;
                double d=2d*((double)q.x*r.y-(double)q.y*r.x);
                double q2=(double)q.x*q.x+(double)q.y*q.y;
                double r2=(double)r.x*r.x+(double)r.y*r.y;
                double dx=(q2*r.y-r2*q.y)/d, dz=(q.x*r2-r.x*q2)/d;
                x=p.x+dx; z=p.y+dz; radiusSquared=dx*dx+dz*dz;
            }

            internal bool Contains(Vector2 p)
            {
                double dx=p.x-x,dz=p.y-z;
                return dx*dx+dz*dz<=radiusSquared+.000001;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01GeographyStudy02
{
    internal sealed class GeographyMesh
    {
        private readonly AppliedGeography model;
        private readonly GroundPads pads;
        private static readonly int[] MaterialIds={6,8,9,11,28,29,100};
        private static readonly Vector3 GoldenDaylight=new Vector3(.534f,.707f,-.464f);

        internal GeographyMesh(AppliedGeography model,GroundPads pads)
        {
            this.model=model;
            this.pads=pads;
            model.Prepare();
        }

        internal float Height(Vector2 p,int owner)
        {
            float value=0;
            foreach(var mass in model.geography.masses) value+=mass.Sample(p);
            foreach(var ridge in model.geography.ridges) value+=ridge.Sample(p);
            if(owner>=0)
            {
                var rect=GeographyLayout.Sectors[owner];
                var sector=model.sectors[owner];
                float dist=Mathf.Min(p.x-rect.xMin,rect.xMax-p.x,p.y-rect.yMin,rect.yMax-p.y);
                if(dist>0)
                {
                    float local=0;
                    foreach(var mass in sector.masses) local+=mass.Sample(p);
                    foreach(var ridge in sector.ridges) local+=ridge.Sample(p);
                    foreach(var point in sector.controls)
                    {
                        float radius=Vector2.Distance(p,new Vector2(point.x,point.z));
                        local+=point.height*(1f-Mathf.SmoothStep(0,1,radius/point.radius));
                    }
                    value+=local*Mathf.SmoothStep(0,1,dist/sector.feather);
                }
            }
            for(int i=0;i<model.seams.Length;i++)
            {
                var edge=GeographyLayout.Seams[i];
                value+=model.seams[i].Sample(p,edge.start,edge.end);
            }
            // Compress the final composed height, not individual stamps. The
            // same function runs on both sides of every tile/sector boundary.
            var plan=model.geography;
            float start=plan.heightCompressionStart;
            if(start>0f && start<plan.maxHeight)
            {
                if(value>start)
                {
                    float room=plan.maxHeight-start;
                    value=start+room*(1f-Mathf.Exp(-(value-start)/room));
                }
                // Keep shallow depressions; gently compress deep hollows too.
                float lowStart=plan.minHeight*.5f;
                if(value<lowStart && plan.minHeight<0f)
                {
                    float room=lowStart-plan.minHeight;
                    value=lowStart-room*(1f-Mathf.Exp((value-lowStart)/room));
                }
            }
            if(owner>=0)
                foreach(var cut in model.sectors[owner].bedrock ?? Array.Empty<BedrockCut>()) value+=cut.Sample(p);
            return pads.Apply(p,Mathf.Clamp(value,plan.minHeight,plan.maxHeight));
        }

        internal (Mesh mesh,int[] materials) Build(Rect rect)
        {
            int owner=GeographyLayout.Owner(rect.center);
            var sample=Samples(rect,owner);
            var origin=GeographyLayout.Origin(rect);
            var points=sample.Select(p=>new Vector3(p.x-origin.x,Height(p,owner),p.y-origin.z)).ToArray();
            var triangles=Triangulate(sample,rect);
            var v=new List<Vector3>(triangles.Count*3);
            var n=new List<Vector3>(triangles.Count*3);
            var lists=MaterialIds.Select(_=>new List<int>()).ToArray();
            double covered=0;
            foreach(var t in triangles)
            {
                var a=points[t.a];
                var b=points[t.b];
                var c=points[t.c];
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.y<0) { (b,c)=(c,b); cross=-cross; }
                covered+=cross.y*.5;
                var normal=cross.normalized;
                var center=(a+b+c)/3f+origin;
                int material=Material(center,normal,owner);
                var slot=lists[material];
                slot.Add(v.Count); slot.Add(v.Count+1); slot.Add(v.Count+2);
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
            }
            if(Math.Abs(covered-rect.width*rect.height)>.08)
                throw new InvalidOperationException($"Terrain coverage error in {rect}: {covered}.");
            var mesh=new Mesh {name=GeographyLayout.TileName(rect)};
            if(v.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            var used=Enumerable.Range(0,lists.Length).Where(i=>lists[i].Count>0).ToArray();
            mesh.subMeshCount=used.Length;
            for(int i=0;i<used.Length;i++) mesh.SetTriangles(lists[used[i]],i,false);
            mesh.RecalculateBounds();
            return (mesh,used.Select(i=>MaterialIds[i]).ToArray());
        }

        internal static IEnumerable<Vector2> Border(Rect r)
        {
            int xCount=Mathf.CeilToInt(r.width/21);
            int zCount=Mathf.CeilToInt(r.height/21);
            for(int i=0;i<=xCount;i++)
            {
                float x=Mathf.Lerp(r.xMin,r.xMax,(float)i/xCount);
                yield return new Vector2(x,r.yMin);
                yield return new Vector2(x,r.yMax);
            }
            for(int i=1;i<zCount;i++)
            {
                float z=Mathf.Lerp(r.yMin,r.yMax,(float)i/zCount);
                yield return new Vector2(r.xMin,z);
                yield return new Vector2(r.xMax,z);
            }
        }

        private List<Vector2> Samples(Rect r,int owner)
        {
            var list=Border(r).ToList();
            var random=new System.Random(unchecked(model.geography.seed*397^(int)r.xMin*137^(int)r.yMin*617));
            const float edge=5.5f;
            void Interior(Vector2 p,float separation)
            {
                if(p.x<r.xMin+edge || p.x>r.xMax-edge || p.y<r.yMin+edge || p.y>r.yMax-edge) return;
                float limit=separation*separation;
                if(!list.Any(q=>(q-p).sqrMagnitude<limit)) list.Add(p);
            }

            var sector=owner>=0 ? model.sectors[owner] : null;
            float spacing=model.geography.spacing;
            if(sector!=null)
            {
                foreach(var c in sector.controls) Interior(new Vector2(c.x,c.z),4f);
                foreach(var cut in sector.bedrock ?? Array.Empty<BedrockCut>())
                    cut.AddSamples(r,p=>Interior(p,5.5f));
            }
            var focused=sector==null ? model.geography.density : model.geography.density.Concat(sector.density);
            foreach(var d in focused)
            {
                if(!r.Overlaps(new Rect(d.x-d.radius,d.z-d.radius,2*d.radius,2*d.radius))) continue;
                var center=new Vector2(d.x,d.z);
                var step=d.spacing;
                for(float z=d.z+Mathf.Ceil((r.yMin-d.z)/step)*step;z<r.yMax;z+=step)
                    for(float x=d.x+Mathf.Ceil((r.xMin-d.x)/step)*step;x<r.xMax;x+=step)
                    {
                        var p=new Vector2(x,z)+Jitter(step);
                        if((p-center).sqrMagnitude<d.radius*d.radius) Interior(p,step*.55f);
                    }
            }
            foreach(var ridge in model.geography.ridges) ridge.AddSamples(r,spacing*.85f,p=>Interior(p,spacing*.49f));
            if(sector!=null)
                foreach(var ridge in sector.ridges) ridge.AddSamples(r,spacing*.63f,p=>Interior(p,spacing*.39f));
            var cols=Mathf.CeilToInt(r.width/spacing);
            var rows=Mathf.CeilToInt(r.height/spacing);
            for(int z=0;z<rows;z++)
                for(int x=0;x<cols;x++)
                {
                    var p=new Vector2(r.xMin+r.width*(x+.5f)/cols,r.yMin+r.height*(z+.5f)/rows);
                    Interior(p+Jitter(spacing),spacing*.50f);
                }
            return list;

            Vector2 Jitter(float scale)=>new Vector2((float)random.NextDouble()-.5f,
                (float)random.NextDouble()-.5f)*scale*.58f;
        }

        private int Material(Vector3 p,Vector3 normal,int owner)
        {
            float exposure=Vector3.Dot(normal,GoldenDaylight);
            if(owner>=0)
                foreach(var cut in model.sectors[owner].bedrock ?? Array.Empty<BedrockCut>())
                {
                    int slot=cut.MaterialSlot(p,normal,exposure);
                    if(slot>=0) return slot;
                }
            if(normal.y<.945f && exposure<.49f) return 3;
            // Select a smaller subset of genuinely high, sun-facing facets.
            float highY=model.geography.softHighMeadow ? 20f : 12f;
            float highExposure=model.geography.softHighMeadow ? .84f : .813f;
            if(p.y>highY && normal.y<.978f && exposure>highExposure) return 2;
            if(p.y<-4.5f && exposure<.74f) return 1;
            return 0;
        }

        // Bowyer–Watson in a tile-local coordinate frame. The rectangular hull includes every fixed edge sample.
        private static List<(int a,int b,int c)> Triangulate(List<Vector2> source,Rect rect)
        {
            var points=source.Select(p=>p-rect.min).ToList();
            int count=points.Count;
            points.Add(new Vector2(-2000,-1000));
            points.Add(new Vector2(2200,-1000));
            points.Add(new Vector2(100,3000));
            var work=new List<CircleTriangle>{new CircleTriangle(count,count+1,count+2,points)};
            var boundary=new HashSet<(int,int)>();
            for(int p=0;p<count;p++)
            {
                boundary.Clear();
                for(int i=work.Count-1;i>=0;i--)
                {
                    var candidate=work[i];
                    if(!candidate.InCircle(points[p])) continue;
                    Toggle(candidate.A,candidate.B);
                    Toggle(candidate.B,candidate.C);
                    Toggle(candidate.C,candidate.A);
                    work[i]=work[work.Count-1];
                    work.RemoveAt(work.Count-1);
                }
                foreach(var edge in boundary.OrderBy(e=>e.Item1).ThenBy(e=>e.Item2))
                {
                    var u=points[edge.Item2]-points[edge.Item1];
                    var v=points[p]-points[edge.Item1];
                    if(Math.Abs((double)u.x*v.y-(double)u.y*v.x)>.00001)
                        work.Add(new CircleTriangle(edge.Item1,edge.Item2,p,points));
                }
            }
            return work.Where(t=>t.A<count && t.B<count && t.C<count).Select(t=>(t.A,t.B,t.C)).ToList();

            void Toggle(int a,int b)
            {
                var key=a<b ? (a,b) : (b,a);
                if(!boundary.Add(key)) boundary.Remove(key);
            }
        }

        private readonly struct CircleTriangle
        {
            internal readonly int A,B,C;
            private readonly double x,y,radiusSquared;

            internal CircleTriangle(int a,int b,int c,IReadOnlyList<Vector2> points)
            {
                A=a; B=b; C=c;
                var p=points[a];
                var u=points[b]-p;
                var v=points[c]-p;
                double divisor=2*((double)u.x*v.y-(double)u.y*v.x);
                double u2=(double)u.x*u.x+(double)u.y*u.y;
                double v2=(double)v.x*v.x+(double)v.y*v.y;
                double dx=(u2*v.y-v2*u.y)/divisor;
                double dy=(u.x*v2-v.x*u2)/divisor;
                x=p.x+dx;
                y=p.y+dy;
                radiusSquared=dx*dx+dy*dy;
            }

            internal bool InCircle(Vector2 p)
            {
                double dx=p.x-x,dy=p.y-y;
                return dx*dx+dy*dy<=radiusSquared+.000001;
            }
        }
    }

    internal sealed class GroundPads
    {
        private readonly Transform airfield;
        private readonly Rect field;
        private readonly List<Rect> structures=new List<Rect>();
        private readonly List<Rect> rockBases=new List<Rect>();
        internal Rect AirfieldLocalBounds=>field;
        internal IReadOnlyList<Rect> Structures=>structures;

        internal GroundPads(GameObject[] roots)
        {
            airfield=roots.Single(r=>r.name=="Mission01 / Airfield").transform.GetChild(0);
            field=Footprint(airfield,airfield);
            var scattering=roots.Single(r=>r.name=="Mission01 / ENV04 field sites").transform;
            foreach(Transform site in scattering)
                if(site.gameObject.activeInHierarchy && site.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled))
                    structures.Add(Footprint(site,null));
            var objectives=roots.Single(r=>r.name=="Mission01 / Objectives");
            foreach(var renderer in objectives.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
            {
                var b=renderer.bounds;
                if(b.min.y<3f && b.size.x>1f && b.size.z>1f) structures.Add(GroundRect(b));
            }
            foreach(var root in roots.Where(r=>r.name.Contains("CL06") || r.name.Contains("massif extension")))
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
                {
                    var b=renderer.bounds;
                    if(b.min.y>2f) continue;
                    if(b.size.y<16f && b.size.x<55f && b.size.z<55f) structures.Add(GroundRect(b));
                    else
                    {
                        b.size=new Vector3(b.size.x*.62f,b.size.y,b.size.z*.62f);
                        rockBases.Add(GroundRect(b));
                    }
                }
        }

        internal float Apply(Vector2 p,float height)
        {
            var local=airfield.InverseTransformPoint(new Vector3(p.x,0,p.y));
            float weight=Mathf.SmoothStep(0,1,(Distance(field,local.x,local.z)-43)/105f);
            if(weight<=0) return 0;
            foreach(var rect in structures)
            {
                var d=Distance(rect,p.x,p.y);
                if(d<=39) return 0;
                if(d<97) weight=Mathf.Min(weight,Mathf.SmoothStep(0,1,(d-39)/58f));
            }
            if(height<0)
                foreach(var rect in rockBases)
                    if(Distance(rect,p.x,p.y)<32)
                        weight=Mathf.Min(weight,Mathf.SmoothStep(0,1,Distance(rect,p.x,p.y)/32f));
            return height*weight;
        }

        private static Rect Footprint(Transform root,Transform space)
        {
            var bounds=new Bounds();
            bool first=true;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
            {
                var mesh=renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if(!mesh || !mesh.isReadable)
                {
                    var b=renderer.bounds;
                    for(int i=0;i<8;i++) Include(b.center+Vector3.Scale(b.extents,
                        new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    continue;
                }
                foreach(var p in mesh.vertices) Include(renderer.transform.TransformPoint(p));
            }
            if(first) throw new InvalidOperationException($"No ground footprint for {root.name}.");
            return GroundRect(bounds);

            void Include(Vector3 point)
            {
                var p=space ? space.InverseTransformPoint(point) : point;
                if(first) { bounds=new Bounds(p,Vector3.zero); first=false; }
                else bounds.Encapsulate(p);
            }
        }

        private static Rect GroundRect(Bounds b)=>Rect.MinMaxRect(b.min.x,b.min.z,b.max.x,b.max.z);

        private static float Distance(Rect r,float x,float z)
        {
            var a=Mathf.Max(0,r.xMin-x,x-r.xMax);
            var b=Mathf.Max(0,r.yMin-z,z-r.yMax);
            return Mathf.Sqrt(a*a+b*b);
        }
    }
}

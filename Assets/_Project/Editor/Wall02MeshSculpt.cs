using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Editor-only edits to actual CL06 triangle meshes, not a new rock generator.
    internal sealed class Wall02MeshSculpt
    {
        private const float Weld = .001f;
        private const float CutTolerance = .002f;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly Dictionary<Vector3Int,int> welded = new Dictionary<Vector3Int,int>();
        private List<Face> faces = new List<Face>();
        private readonly Matrix4x4 toLocal;
        private readonly int slots;
        private readonly bool hasUv, hasColor;
        public int PocketCount { get; private set; }
        public int CutCount { get; private set; }
        private readonly struct Corner
        {
            public readonly int Id;
            public readonly Vector2 Uv;
            public readonly Color Color;
            public Corner(int id, Vector2 uv, Color color) { Id=id; Uv=uv; Color=color; }
        }
        private readonly struct Face
        {
            public readonly Corner A,B,C;
            public readonly int Slot;
            public Face(Corner a,Corner b,Corner c,int slot) { A=a; B=b; C=c; Slot=slot; }
            public Corner At(int i) => i==0?A:i==1?B:C;
            public bool Has(int id) => A.Id==id||B.Id==id||C.Id==id;
        }
        private sealed class Edge
        {
            public Corner A,B;
            public int Count, Direction, Slot;
        }
        private static (int,int) Key(int a,int b) => a<b?(a,b):(b,a);
        private static Vector3Int WeldKey(Vector3 p) => new Vector3Int(
            Mathf.RoundToInt(p.x/Weld),Mathf.RoundToInt(p.y/Weld),Mathf.RoundToInt(p.z/Weld));
        private int Point(Vector3 p)
        {
            var key=WeldKey(p);
            if(welded.TryGetValue(key,out int id)) return id;
            id=points.Count;points.Add(p);welded.Add(key,id);return id;
        }
        public Wall02MeshSculpt(MeshFilter filter,Transform root)
        {
            var m=filter.sharedMesh;
            if(!m||!m.isReadable) throw new InvalidOperationException("WALL02: source mesh must be readable: "+filter.name);
            Matrix4x4 toRoot=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            if(toRoot.determinant<=0f)throw new InvalidOperationException("WALL02: mirrored/degenerate chunk: "+filter.name);
            toLocal=toRoot.inverse;slots=m.subMeshCount;
            var verts=m.vertices; var uv=m.uv;var color=m.colors;
            hasUv=uv.Length==verts.Length;hasColor=color.Length==verts.Length;
            var corners=new Corner[verts.Length];
            for(int i=0;i<verts.Length;i++)corners[i]=new Corner(Point(toRoot.MultiplyPoint3x4(verts[i])),hasUv?uv[i]:Vector2.zero,hasColor?color[i]:Color.white);
            for(int s=0;s<slots;s++)
            {
                if(m.GetTopology(s)!=MeshTopology.Triangles)throw new InvalidOperationException("WALL02: non-triangle source.");
                var t=m.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    var f=new Face(corners[t[i]],corners[t[i+1]],corners[t[i+2]],s);
                    if(!Nondegenerate(f))throw new InvalidOperationException("WALL02: source contains a collapsed triangle: "+filter.name);
                    faces.Add(f);
                }
            }
            Validate("source "+filter.name);
        }
        private Vector3 Normal(Face f) => Vector3.Cross(points[f.B.Id]-points[f.A.Id],points[f.C.Id]-points[f.A.Id]);
        private bool Nondegenerate(Face f) => f.A.Id!=f.B.Id&&f.B.Id!=f.C.Id&&f.C.Id!=f.A.Id&&Normal(f).sqrMagnitude>1e-10f;
        public Bounds Bounds
        {
            get
            {
                var b=new Bounds(points[faces[0].A.Id],Vector3.zero);
                foreach(var f in faces)for(int j=0;j<3;j++)b.Encapsulate(points[f.At(j).Id]);
                return b;
            }
        }
        private Dictionary<(int,int),Edge> Edges()
        {
            var edges=new Dictionary<(int,int),Edge>();
            foreach(var f in faces)for(int j=0;j<3;j++)
            {
                Corner a=f.At(j),b=f.At((j+1)%3);var key=Key(a.Id,b.Id);
                if(!edges.TryGetValue(key,out var e)) { e=new Edge{A=a,B=b,Slot=f.Slot};edges.Add(key,e); }
                e.Count++;e.Direction+=a.Id<b.Id?1:-1;
            }
            return edges;
        }
        private double Volume()
        {
            Vector3 origin=points[faces[0].A.Id];double volume=0;
            foreach(var f in faces)
            {
                Vector3 a=points[f.A.Id]-origin,b=points[f.B.Id]-origin,c=points[f.C.Id]-origin;
                volume+=Vector3.Dot(a,Vector3.Cross(b,c))/6.0;
            }
            return volume;
        }
        public void Validate(string label)
        {
            if(faces.Count<4||faces.Any(f=>!Nondegenerate(f))||Edges().Values.Any(e=>e.Count!=2||e.Direction!=0)||Math.Abs(Volume())<1)
                throw new InvalidOperationException("WALL02: invalid closed oriented mesh ("+label+"). Nothing saved.");
        }
        public void RemoveTriangularPockets()
        {
            // Only a closed three-triangle inward fan with a triangular rim.
            // No hull, smoothing, random erosion, or broad concavity removal.
            var b=Bounds;float limit=Mathf.Max(b.size.x,b.size.z)*.85f;
            float sign=Volume()>0?1f:-1f;
            var incident=new Dictionary<int,List<Face>>();
            foreach(var f in faces)for(int j=0;j<3;j++)
            {
                int id=f.At(j).Id;
                if(!incident.TryGetValue(id,out var list)){list=new List<Face>();incident.Add(id,list);}list.Add(f);
            }
            // Non-overlapping candidates only; re-evaluate topology after each cut.
            var consumed=new HashSet<int>();
            foreach(var entry in incident.OrderBy(e=>e.Key))
            {
                int apex=entry.Key;
                if(entry.Value.Count!=3||consumed.Contains(apex))continue;
                var fan=faces.Where(f=>f.Has(apex)).ToArray();if(fan.Length!=3)continue;
                var rim=new Dictionary<int,Corner>();var next=new Dictionary<int,int>();bool valid=true;
                foreach(var f in fan)
                {
                    int j=f.A.Id==apex?0:f.B.Id==apex?1:2;
                    var a=f.At((j+1)%3);var c=f.At((j+2)%3);
                    if(next.ContainsKey(a.Id)){valid=false;break;}
                    next.Add(a.Id,c.Id);rim[a.Id]=a;rim[c.Id]=c;
                }
                if(!valid||rim.Count!=3||rim.Keys.Any(consumed.Contains))continue;
                int aId=rim.Keys.Min();if(!next.TryGetValue(aId,out int bId)||!next.TryGetValue(bId,out int cId)||!next.TryGetValue(cId,out int end)||end!=aId)continue;
                Vector3 aP=points[aId],bP=points[bId],cP=points[cId];
                Vector3 cross=Vector3.Cross(bP-aP,cP-aP);if(cross.sqrMagnitude<.01f)continue;
                Vector3 normal=cross.normalized*sign;
                float span=Mathf.Max((aP-bP).magnitude,Mathf.Max((bP-cP).magnitude,(cP-aP).magnitude));
                float depth=-Vector3.Dot(points[apex]-aP,normal);
                if(Mathf.Abs(normal.y)>.8f||span>limit||depth<Mathf.Max(.4f,span*.02f)||depth>span*.75f)continue;
                // The inward tip must project into the rim, not outside it.
                Vector3 p=points[apex]+normal*depth;
                Vector3 n=cross.normalized;
                if(Vector3.Dot(Vector3.Cross(bP-aP,p-aP),n)<-.01f||Vector3.Dot(Vector3.Cross(cP-bP,p-bP),n)<-.01f||Vector3.Dot(Vector3.Cross(aP-cP,p-cP),n)<-.01f)continue;
                // Match neighboring shell material, not the dark pocket accent.
                var adjacent=faces.Where(f=>!f.Has(apex)&&((f.Has(aId)&&f.Has(bId))||(f.Has(bId)&&f.Has(cId))||(f.Has(cId)&&f.Has(aId))));
                int slot=adjacent.Select(f=>f.Slot).GroupBy(s=>s).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).Select(g=>g.Key).DefaultIfEmpty(fan[0].Slot).First();
                faces.RemoveAll(f=>f.Has(apex));faces.Add(new Face(rim[aId],rim[bId],rim[cId],slot));
                consumed.Add(apex);consumed.Add(aId);consumed.Add(bId);consumed.Add(cId);PocketCount++;
            }
            Validate("pocket removal");
        }
        // Use only live face vertices; a previous pocket repair or cut can
        // leave unused positions in the weld table.
        public (float Min,float Max) Projection(Vector3 normal)
        {
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            foreach(var f in faces)for(int j=0;j<3;j++)
            {
                float d=Vector3.Dot(normal,points[f.At(j).Id]);
                min=Mathf.Min(min,d);max=Mathf.Max(max,d);
            }
            return (min,max);
        }
        public float PlaneClearance(Vector3 normal,float distance)
        {
            float nearest=float.PositiveInfinity;
            foreach(var f in faces)for(int j=0;j<3;j++)
                nearest=Mathf.Min(nearest,Mathf.Abs(Vector3.Dot(normal,points[f.At(j).Id])-distance));
            return nearest;
        }
        // Cut replaces the face list, then appends cap faces to that new list.
        // A checkpoint is safe as long as the intervening operation is Cut,
        // not RemoveTriangularPockets (which edits its list in place).
        public Action CutRollback()
        {
            var previousFaces=faces;int pointCount=points.Count,cutCount=CutCount;
            return ()=>
            {
                faces=previousFaces;CutCount=cutCount;
                for(int i=points.Count-1;i>=pointCount;i--)welded.Remove(WeldKey(points[i]));
                if(points.Count>pointCount)points.RemoveRange(pointCount,points.Count-pointCount);
            };
        }
        // Retain the half-space dot(normal,p)<=distance and close the cut.
        public void Cut(Vector3 normal,float distance)
        {
            var ids=faces.SelectMany(f=>new[]{f.A.Id,f.B.Id,f.C.Id}).Distinct().ToArray();
            float Signed(int id)=>Vector3.Dot(normal,points[id])-distance;
            if(ids.All(id=>Signed(id)<=CutTolerance))return;
            if(ids.All(id=>Signed(id)>=-CutTolerance))throw new InvalidOperationException("WALL02: corner cut would remove an entire chunk.");
            float sign=Volume()>0?1f:-1f;
            var old=faces;var output=new List<Face>();var intersections=new Dictionary<(int,int),int>();
            Corner Intersect(Corner a,Corner b)
            {
                float da=Signed(a.Id),db=Signed(b.Id);
                if(Mathf.Abs(da)<=CutTolerance)return a;
                if(Mathf.Abs(db)<=CutTolerance)return b;
                float t=da/(da-db);var key=Key(a.Id,b.Id);
                if(!intersections.TryGetValue(key,out int id))
                {
                    id=Point(Vector3.LerpUnclamped(points[a.Id],points[b.Id],t));intersections.Add(key,id);
                }
                return new Corner(id,Vector2.LerpUnclamped(a.Uv,b.Uv,t),Color.LerpUnclamped(a.Color,b.Color,t));
            }
            foreach(var f in old)
            {
                var poly=new List<Corner>(4);
                void Push(Corner c){if(poly.Count==0||poly[poly.Count-1].Id!=c.Id)poly.Add(c);}
                for(int j=0;j<3;j++)
                {
                    var a=f.At(j);var b=f.At((j+1)%3);
                    bool ai=Signed(a.Id)<=CutTolerance,bi=Signed(b.Id)<=CutTolerance;
                    if(ai)Push(a);if(ai!=bi)Push(Intersect(a,b));
                }
                if(poly.Count>1&&poly[0].Id==poly[poly.Count-1].Id)poly.RemoveAt(poly.Count-1);
                for(int j=1;j+1<poly.Count;j++)
                {
                    var tri=new Face(poly[0],poly[j],poly[j+1],f.Slot);
                    if(Nondegenerate(tri))output.Add(tri);
                }
            }
            faces=output;
            var boundary=Edges().Values.Where(e=>e.Count==1).ToArray();
            if(boundary.Length<3)throw new InvalidOperationException("WALL02: cut did not yield a closed rim.");
            // Reverse shell boundary edges to orient the cap. Multiple disjoint loops allowed.
            var next=new Dictionary<int,Edge>();
            foreach(var e in boundary)
            {
                if(Mathf.Abs(Signed(e.A.Id))>CutTolerance*2||Mathf.Abs(Signed(e.B.Id))>CutTolerance*2||next.ContainsKey(e.B.Id))
                    throw new InvalidOperationException("WALL02: ambiguous cut boundary.");
                next.Add(e.B.Id,e);
            }
            while(next.Count>0)
            {
                int start=next.Keys.Min(),id=start;var loop=new List<Corner>();var materials=new List<int>();
                do
                {
                    if(!next.TryGetValue(id,out var e))throw new InvalidOperationException("WALL02: open cut rim.");
                    next.Remove(id);loop.Add(e.B);materials.Add(e.Slot);id=e.A.Id;
                }while(id!=start);
                int slot=materials.GroupBy(s=>s).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).First().Key;
                Cap(loop,normal*sign,slot);
            }
            CutCount++;Validate("corner cut");
        }
        // WALL05A fallback: keep both sides of the actual section, split the
        // crossing faces, then compress only the upper part into a thin shell.
        // Unlike a cap, this does not need a simple polygon or ear clipping.
        // Terminal edit: call Build next, not another sculpt operation.
        public void CompressAbove(float level,float thickness)
        {
            var box=Bounds;
            if(thickness<=0f||box.max.y<=level+thickness||box.min.y>=level||
                PlaneClearance(Vector3.up,level)<.006f)
                throw new InvalidOperationException("WALL05A: unsafe upper compression plane.");
            double before=Volume();
            var old=faces;var output=new List<Face>(old.Count*2);
            var intersections=new Dictionary<(int,int),int>();
            float Signed(int id)=>points[id].y-level;
            Corner Intersect(Corner a,Corner b)
            {
                float da=Signed(a.Id),db=Signed(b.Id);
                float t=da/(da-db);var key=Key(a.Id,b.Id);
                if(!intersections.TryGetValue(key,out int id))
                {
                    var p=Vector3.LerpUnclamped(points[a.Id],points[b.Id],t);p.y=level;
                    // A shared original topological edge must have exactly one
                    // split vertex. Do not spatially merge unrelated crossings.
                    id=points.Count;points.Add(p);intersections.Add(key,id);
                }
                return new Corner(id,Vector2.LerpUnclamped(a.Uv,b.Uv,t),Color.LerpUnclamped(a.Color,b.Color,t));
            }
            void EmitHalf(Face f,bool upper)
            {
                var poly=new List<Corner>(4);
                for(int j=0;j<3;j++)
                {
                    var a=f.At(j);var b=f.At((j+1)%3);
                    bool ai=(Signed(a.Id)>0f)==upper,bi=(Signed(b.Id)>0f)==upper;
                    if(ai)poly.Add(a);if(ai!=bi)poly.Add(Intersect(a,b));
                }
                for(int j=1;j+1<poly.Count;j++)
                {
                    var tri=new Face(poly[0],poly[j],poly[j+1],f.Slot);
                    if(!Nondegenerate(tri))throw new InvalidOperationException("WALL05A: collapsed split face.");
                    output.Add(tri);
                }
            }
            foreach(var f in old)
            {
                int above=0;for(int j=0;j<3;j++)if(Signed(f.At(j).Id)>0f)above++;
                if(above==0||above==3)output.Add(f);
                else {EmitHalf(f,false);EmitHalf(f,true);}
            }
            faces=output;
            Validate("WALL05A split before compression");
            float ratio=thickness/(box.max.y-level);
            foreach(int id in faces.SelectMany(f=>new[]{f.A.Id,f.B.Id,f.C.Id}).Distinct())
            {
                var p=points[id];if(p.y<=level)continue;
                p.y=level+(p.y-level)*ratio;points[id]=p;
            }
            Validate("WALL05A compressed upper shell");
            double after=Volume();
            if(Math.Sign(after)!=Math.Sign(before)||Math.Abs(after)>=Math.Abs(before)||
                Bounds.max.y>level+thickness+.01f)
                throw new InvalidOperationException("WALL05A: upper compression volume/bounds guard.");
        }
        private void Cap(List<Corner> loop,Vector3 normal,int slot)
        {
            // Ear clipping in the actual vertical cut plane. Preserve all rim
            // vertices (including collinear points) to avoid T-junctions.
            float Turn(Corner a,Corner b,Corner c)=>Vector3.Dot(Vector3.Cross(points[b.Id]-points[a.Id],points[c.Id]-points[a.Id]),normal);
            while(loop.Count>3)
            {
                bool found=false;
                for(int i=0;i<loop.Count;i++)
                {
                    int prev=(i+loop.Count-1)%loop.Count,next=(i+1)%loop.Count;
                    var a=loop[prev];var b=loop[i];var c=loop[next];
                    if(Turn(a,b,c)<=.00001f)continue;
                    bool occupied=false;
                    for(int j=0;j<loop.Count;j++)if(j!=prev&&j!=i&&j!=next)
                    {
                        var p=loop[j];if(Turn(a,b,p)>=-.00001f&&Turn(b,c,p)>=-.00001f&&Turn(c,a,p)>=-.00001f){occupied=true;break;}
                    }
                    if(occupied)continue;
                    faces.Add(new Face(a,b,c,slot));loop.RemoveAt(i);found=true;break;
                }
                if(!found)throw new InvalidOperationException("WALL02: non-simple/degenerate cap; inspect chunk before retry.");
            }
            if(loop.Count!=3||Turn(loop[0],loop[1],loop[2])<=.00001f)throw new InvalidOperationException("WALL02: collapsed cap.");
            faces.Add(new Face(loop[0],loop[1],loop[2],slot));
        }
        // WALL02B: work on each *actual* convex side ridge, not on the
        // assembled massif's four AABB corners. All distances are in root units.
        public (int Candidates,int Beveled,int Skipped) BevelSideRidges()
        {
            var bounds=Bounds;
            double initialVolume=Math.Abs(Volume());
            float sign=Volume()>0?1f:-1f;
            float width=Mathf.Min(bounds.size.x,bounds.size.z);
            var adjacency=new Dictionary<(int,int),List<Face>>();
            foreach(var face in faces)for(int j=0;j<3;j++)
            {
                var key=Key(face.At(j).Id,face.At((j+1)%3).Id);
                if(!adjacency.TryGetValue(key,out var pair))
                {pair=new List<Face>(2);adjacency.Add(key,pair);}
                pair.Add(face);
            }
            var candidates=new List<(int A,int B,Vector3 Bisector,float Length,float HalfSin)>();
            foreach(var pair in adjacency)
            {
                if(pair.Value.Count!=2)continue;
                int a=pair.Key.Item1,b=pair.Key.Item2;
                Vector3 p=points[a],q=points[b],d=q-p;
                float length=d.magnitude;
                // Exclude horizontal crown/base edges, small chips and
                // triangulation diagonals in an otherwise flat wall.
                if(length<Mathf.Max(18f,bounds.size.y*.23f)||Mathf.Abs(d.y)<length*.82f)continue;
                var f=pair.Value[0];var g=pair.Value[1];
                Vector3 n=Normal(f).normalized*sign,m=Normal(g).normalized*sign;
                if(Mathf.Abs(n.y)>.52f||Mathf.Abs(m.y)>.52f)continue;
                float dot=Vector3.Dot(n,m);
                if(dot>Mathf.Cos(24f*Mathf.Deg2Rad)||dot<-.92f)continue;
                // Both adjacent third vertices must be on the inside of the
                // opposite face plane. Do not cut into concave seam valleys.
                int otherF=Enumerable.Range(0,3).Select(i=>f.At(i).Id).Single(i=>i!=a&&i!=b);
                int otherG=Enumerable.Range(0,3).Select(i=>g.At(i).Id).Single(i=>i!=a&&i!=b);
                if(Vector3.Dot(n,points[otherG]-p)>=-.025f||Vector3.Dot(m,points[otherF]-p)>=-.025f)continue;
                Vector3 bisector=(n+m).normalized;
                if(bisector.sqrMagnitude<.9f)continue;
                candidates.Add((a,b,bisector,length,Mathf.Sqrt(Mathf.Clamp01((1f-dot)*.5f))));
            }
            int changed=0,skipped=0;
            // Fixed original candidate list. Never recursively bevel the new
            // facet edges, even if a subsequent cut subdivides them.
            foreach(var edge in candidates.OrderByDescending(c=>c.Length).ThenBy(c=>c.A).ThenBy(c=>c.B))
            {
                Vector3 p=points[edge.A],q=points[edge.B];
                Vector3 direction=(q-p)/edge.Length;
                if(direction.y<0f)direction=-direction;
                Vector3 center=(p+q)*.5f;
                var live=faces.SelectMany(f=>new[]{f.A.Id,f.B.Id,f.C.Id}).Distinct().ToArray();
                float Along(Vector3 v)=>Vector3.Dot(v-center,direction);
                float OffRidge(Vector3 v)=>(v-center-direction*Along(v)).magnitude;
                // A previous adjacent cut may have shortened this edge. It
                // still qualifies only if a real long part of the old ridge lives.
                var ridge=live.Select(i=>points[i]).Where(v=>OffRidge(v)<.015f&&Mathf.Abs(Along(v))<=edge.Length*.5f+.015f).ToArray();
                if(ridge.Length<2||ridge.Max(Along)-ridge.Min(Along)<edge.Length*.55f){skipped++;continue;}
                float variation=((edge.A*17+edge.B*11)%7-3)*.035f;
                // About 8–12 units along the adjoining wall planes at
                // original CL06 scale, not a barely visible sub-unit bevel.
                float setback=Mathf.Clamp(width*.105f,6f,12f)*(1f+variation);
                float nominalInset=setback*edge.HalfSin;
                double before=Math.Abs(Volume());
                bool done=false;
                foreach(float fraction in new[]{1f,.8f,.6f})
                {
                    float inset=nominalInset*fraction;
                    if(inset<1.6f)continue;
                    // A tiny tilt varies the facet width from bottom to top;
                    // a purely parallel cut is the fallback for awkward caps.
                    foreach(float tiltFactor in new[]{1f,0f})
                    {
                        float tilt=Mathf.Min(.028f,inset*.36f/(edge.Length*.5f))*tiltFactor;
                        if((edge.A+edge.B)%2==0)tilt=-tilt;
                        Vector3 normal=(edge.Bisector+direction*tilt).normalized;
                        foreach(float jitter in new[]{0f,.11f,-.11f,.27f,-.27f})
                        {
                            float distance=Vector3.Dot(normal,center)-inset+jitter;
                            if(ridge.Any(v=>Vector3.Dot(normal,v)-distance<1.0f))continue;
                            // Half-space cuts are only valid for a local,
                            // supporting ridge. Never shave a remote bulge
                            // just because it lies on the same side of a plane.
                            float locality=Mathf.Max(13f,setback*fraction*2.35f+3f);
                            var outside=live.Select(i=>points[i]).Where(v=>Vector3.Dot(normal,v)>distance+CutTolerance).ToArray();
                            if(outside.Length==0||outside.Length==live.Length||outside.Any(v=>OffRidge(v)>locality))continue;
                            if(PlaneClearance(normal,distance)<.025f)continue;
                            Action rollback=CutRollback();
                            try
                            {
                                int count=CutCount;
                                Cut(normal,distance);
                                double after=Math.Abs(Volume());
                                if(CutCount!=count+1||Math.Sign(Volume())!=(int)sign||after>=before-.01||after<before*.91||after<initialVolume*.74)
                                    throw new InvalidOperationException("edge bevel volume guard");
                                changed++;done=true;break;
                            }
                            catch(InvalidOperationException){rollback();}
                        }
                        if(done)break;
                    }
                    if(done)break;
                }
                if(!done)skipped++;
            }
            Validate("WALL02B side ridges");
            return (candidates.Count,changed,skipped);
        }

        // WALL03: cut the actual upper shoulder of the already beveled
        // front-row chunks. Keep the lower shell and other rows intact.
        public (int Candidates,int Beveled,int Skipped) BevelTopLip(int variationSeed,float sizeScale=1f)
        {
            if(float.IsNaN(sizeScale)||float.IsInfinity(sizeScale)||sizeScale<=0f||sizeScale>1f)
                throw new ArgumentOutOfRangeException(nameof(sizeScale));
            var bounds=Bounds;
            double initialVolume=Math.Abs(Volume());
            float sign=Volume()>0?1f:-1f;
            float height=bounds.size.y;
            float width=Mathf.Min(bounds.size.x,bounds.size.z);
            var adjacency=new Dictionary<(int,int),List<Face>>();
            foreach(var face in faces)for(int j=0;j<3;j++)
            {
                var key=Key(face.At(j).Id,face.At((j+1)%3).Id);
                if(!adjacency.TryGetValue(key,out var pair))
                {pair=new List<Face>(2);adjacency.Add(key,pair);}
                pair.Add(face);
            }
            var candidates=new List<(int A,int B,Vector3 Wall,Vector3 Roof,float Length,float HalfSin)>();
            foreach(var pair in adjacency)
            {
                if(pair.Value.Count!=2)continue;
                int a=pair.Key.Item1,b=pair.Key.Item2;
                Vector3 p=points[a],q=points[b],d=q-p;
                float length=d.magnitude;
                if(length<Mathf.Max(7f,width*.075f)||Mathf.Abs(d.y)>length*.60f||
                    Mathf.Min(p.y,q.y)<bounds.min.y+height*.56f)continue;
                var f=pair.Value[0];var g=pair.Value[1];
                Vector3 n=Normal(f).normalized*sign,m=Normal(g).normalized*sign;
                if(n.y>m.y){var temp=n;n=m;m=temp;}
                // Lower, steeper face must point toward the south/front or
                // a nearby side return. The second face climbs toward the crown.
                if(n.y<-.18f||n.y>.58f||m.y<.37f||m.y-n.y<.18f||n.z>-.12f)continue;
                if((p.z+q.z)*.5f>bounds.center.z+width*.10f)continue;
                float dot=Vector3.Dot(n,m);
                if(dot>Mathf.Cos(15f*Mathf.Deg2Rad)||dot<-.45f)continue;
                Vector3 fn=Normal(f).normalized*sign,gn=Normal(g).normalized*sign;
                int otherF=Enumerable.Range(0,3).Select(i=>f.At(i).Id).Single(i=>i!=a&&i!=b);
                int otherG=Enumerable.Range(0,3).Select(i=>g.At(i).Id).Single(i=>i!=a&&i!=b);
                if(Vector3.Dot(fn,points[otherG]-p)>=-.025f||Vector3.Dot(gn,points[otherF]-p)>=-.025f)continue;
                candidates.Add((a,b,n,m,length,Mathf.Sqrt(Mathf.Clamp01((1f-dot)*.5f))));
            }
            int changed=0,skipped=0;
            // Fixed source list, not newly generated cap edges. Prefer the
            // wall/shoulder break over the already sloped shoulder/crown break.
            foreach(var edge in candidates.OrderBy(c=>c.Wall.y).ThenByDescending(c=>c.Length).ThenBy(c=>c.A))
            {
                Vector3 p=points[edge.A],q=points[edge.B];
                Vector3 direction=(q-p)/edge.Length,center=(p+q)*.5f;
                var live=faces.SelectMany(f=>new[]{f.A.Id,f.B.Id,f.C.Id}).Distinct().ToArray();
                float Along(Vector3 v)=>Vector3.Dot(v-center,direction);
                float OffRidge(Vector3 v)=>(v-center-direction*Along(v)).magnitude;
                var ridge=live.Select(i=>points[i]).Where(v=>OffRidge(v)<.018f&&Mathf.Abs(Along(v))<=edge.Length*.5f+.018f).ToArray();
                if(ridge.Length<2||ridge.Max(Along)-ridge.Min(Along)<edge.Length*.42f){skipped++;continue;}
                float variation=((variationSeed*13+edge.A*17+edge.B*11)%9-4)*.045f;
                // Wide enough to read from the flight camera; avoid a uniform
                // band by varying setback, normal bias and occasional tilt.
                float setback=Mathf.Clamp(height*.15f,13f,25f)*(1f+variation)*sizeScale;
                float nominalInset=setback*edge.HalfSin;
                float floor=Mathf.Max(bounds.min.y+height*.48f,Mathf.Min(p.y,q.y)-setback*1.25f);
                double before=Math.Abs(Volume());bool done=false;
                foreach(float fraction in new[]{1f,.8f,.62f,.48f})
                {
                    float inset=nominalInset*fraction;
                    if(inset<.9f*sizeScale)continue;
                    foreach(float bias in new[]{.42f+variation*.35f,.5f,.62f})
                    {
                        Vector3 bisector=Vector3.Lerp(edge.Wall,edge.Roof,bias).normalized;
                        foreach(float tiltFactor in new[]{1f,0f})
                        {
                            float tilt=Mathf.Min(.035f,inset*.22f/(edge.Length*.5f))*tiltFactor;
                            if((variationSeed+edge.A+edge.B)%2==0)tilt=-tilt;
                            Vector3 normal=(bisector+direction*tilt).normalized;
                            if(normal.y<.17f||normal.z>-.08f)continue;
                            foreach(float jitter in new[]{0f,.12f,-.12f,.29f,-.29f})
                            {
                                float distance=Vector3.Dot(normal,center)-inset+jitter*sizeScale;
                                float Signed(Vector3 v)=>Vector3.Dot(normal,v)-distance;
                                if(ridge.Any(v=>Signed(v)<.55f*sizeScale)||PlaneClearance(normal,distance)<.018f)continue;
                                var outside=live.Select(i=>points[i]).Where(v=>Signed(v)>CutTolerance).ToArray();
                                float locality=Mathf.Max(18f,setback*fraction*2.35f+4f);
                                // Allow collinear subdivisions of the same top
                                // break, but not a far-away bump or the rear crown.
                                if(outside.Length==0||outside.Length==live.Length||outside.Any(v=>
                                    v.y<floor||v.z>bounds.center.z+width*.22f||OffRidge(v)>locality||
                                    Mathf.Abs(Along(v))>edge.Length*.5f+Mathf.Max(12f,width*.27f)))continue;
                                // Also inspect the actual future cut intersections.
                                // Clipping an upper vertex must not reach down and
                                // change the already accepted lower rib or base.
                                bool local=true;
                                foreach(var e in Edges().Values)
                                {
                                    Vector3 u=points[e.A.Id],v=points[e.B.Id];
                                    float du=Signed(u),dv=Signed(v);
                                    if((du>CutTolerance)==(dv>CutTolerance))continue;
                                    Vector3 hit=Vector3.LerpUnclamped(u,v,du/(du-dv));
                                    if(hit.y<floor||hit.z>bounds.center.z+width*.26f||OffRidge(hit)>locality+3f)
                                    {local=false;break;}
                                }
                                if(!local)continue;
                                Action rollback=CutRollback();
                                try
                                {
                                    int count=CutCount;Cut(normal,distance);
                                    double after=Math.Abs(Volume());
                                    if(CutCount!=count+1||Math.Sign(Volume())!=(int)sign||after>=before-.01||
                                        after<before*.93||after<initialVolume*.86)
                                        throw new InvalidOperationException("top lip volume guard");
                                    changed++;done=true;break;
                                }
                                catch(InvalidOperationException){rollback();}
                            }
                            if(done)break;
                        }
                        if(done)break;
                    }
                    if(done)break;
                }
                if(!done)skipped++;
            }
            Validate("WALL03 upper shoulder");
            return (candidates.Count,changed,skipped);
        }

        public Mesh Build(string name)
        {
            var verts=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();
            var tris=Enumerable.Range(0,slots).Select(_=>new List<int>()).ToArray();
            foreach(var f in faces)for(int j=0;j<3;j++)
            {
                var c=f.At(j);tris[f.Slot].Add(verts.Count);verts.Add(toLocal.MultiplyPoint3x4(points[c.Id]));uv.Add(c.Uv);colors.Add(c.Color);
            }
            var mesh=new Mesh{name=name,indexFormat=verts.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(verts);if(hasUv)mesh.SetUVs(0,uv);if(hasColor)mesh.SetColors(colors);
            mesh.subMeshCount=slots;for(int s=0;s<slots;s++)mesh.SetTriangles(tris[s],s,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}

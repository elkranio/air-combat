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

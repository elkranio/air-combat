using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // RIDGE07: extend local slope relief from the accepted saved RIDGE06C.
    // Preserve both ends and the accepted RIDGE05C modified faces exactly.
    public static class Ridge07Authoring
    {
        const string Base = "Assets/_Project/";
        const string Template = Base + "Scenes/Sandboxes/Ridge06GreenDividerSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/Ridge07GreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/Ridge07GreenDivider";
        const string DataPath = Base + "Editor/Ridge05CGeometry.txt";
        const float FlightY = 78f;

        static void Require(bool good, string why)
        {
            if (!good) throw new InvalidOperationException("RIDGE07: " + why);
        }
        static T Asset<T>(string path) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new InvalidOperationException("RIDGE07: missing " + path);
            return value;
        }
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string[] Tokens(string s) => s.Split(new[]{' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
        static bool Green(Material m) => m && (m.name.IndexOf("Meadow", StringComparison.OrdinalIgnoreCase) >= 0 ||
            m.name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0);

        sealed class Face
        {
            public int a,b,c,slot;
            public Face(int a,int b,int c,int slot){this.a=a;this.b=b;this.c=c;this.slot=slot;}
        }
        sealed class Shape
        {
            public Vector3[] p;
            public Face[] f;
            public int topCount;
            public int[] toes;
        }
        static Shape ReadShape(string path = DataPath, string header = "RIDGE05")
        {
            var lines = Asset<TextAsset>(path).text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            var head = Tokens(lines[0]);
            Require(head.Length==4 && head[0]==header, "geometry header changed.");
            int nv=int.Parse(head[1]), nf=int.Parse(head[2]), top=int.Parse(head[3]);
            Require(nv==348 && nf==692 && top==640 && lines.Length==1+nv+nf, "geometry count mismatch.");
            var p=new Vector3[nv];var f=new Face[nf];
            for(int i=0;i<nv;i++)
            {
                var t=Tokens(lines[i+1]);Require(t.Length==3,"malformed vertex.");
                p[i]=new Vector3(F(t[0]),F(t[1]),F(t[2]));
                Require(!float.IsNaN(p[i].sqrMagnitude)&&!float.IsInfinity(p[i].sqrMagnitude),"nonfinite vertex.");
            }
            for(int i=0;i<nf;i++)
            {
                var t=Tokens(lines[1+nv+i]);Require(t.Length==4,"malformed face.");
                int a=int.Parse(t[0]),b=int.Parse(t[1]),c=int.Parse(t[2]),slot=int.Parse(t[3]);
                Require(a>=0&&b>=0&&c>=0&&a<nv&&b<nv&&c<nv&&a!=b&&b!=c&&c!=a&&slot>=0&&slot<4,"invalid face.");
                f[i]=new Face(a,b,c,slot);
            }
            var toes=Enumerable.Range(0,nv).Where(i=>p[i].y==-9f).ToArray();
            Require(toes.Length>=12 && Enumerable.Range(0,nv).Count(i=>p[i].y==-70f)==toes.Length,"buried perimeter count changed.");
            return new Shape{p=p,f=f,topCount=top,toes=toes};
        }

        // Read actual selected render triangles, not a resampled TerrainData.
        // The small local cache exists only during authoring; runtime uses the
        // existing flight obstacle path and the shared saved visual meshes.
        sealed class GroundChunk
        {
            public Bounds bounds;
            public Vector3[] p;
            public int[][] triangles;
            public Material[] materials;
            public GroundChunk(MeshFilter mf)
            {
                var mr=mf.GetComponent<MeshRenderer>();var mesh=mf.sharedMesh;
                bounds=mr.bounds;p=mesh.vertices;
                for(int i=0;i<p.Length;i++)p[i]=mf.transform.TransformPoint(p[i]);
                materials=mr.sharedMaterials;
                Require(materials.Length==mesh.subMeshCount && materials.All(m=>m),"invalid ground material slots: "+mf.name);
                triangles=new int[mesh.subMeshCount][];
                for(int i=0;i<triangles.Length;i++)
                { Require(mesh.GetTopology(i)==MeshTopology.Triangles,"nontriangular F tile.");triangles[i]=mesh.GetTriangles(i); }
            }
            public void Sample(float x,float z,ref float height,ref Material mat)
            {
                if(x<bounds.min.x-.01f||x>bounds.max.x+.01f||z<bounds.min.z-.01f||z>bounds.max.z+.01f)return;
                for(int s=0;s<triangles.Length;s++)
                {
                    var t=triangles[s];
                    for(int i=0;i<t.Length;i+=3)
                    {
                        Vector3 a=p[t[i]],b=p[t[i+1]],c=p[t[i+2]];
                        if(x<Mathf.Min(a.x,Mathf.Min(b.x,c.x))-.001f||x>Mathf.Max(a.x,Mathf.Max(b.x,c.x))+.001f||
                           z<Mathf.Min(a.z,Mathf.Min(b.z,c.z))-.001f||z>Mathf.Max(a.z,Mathf.Max(b.z,c.z))+.001f)continue;
                        float ux=b.x-a.x,uz=b.z-a.z,vx=c.x-a.x,vz=c.z-a.z,dx=x-a.x,dz=z-a.z;
                        float den=ux*vz-uz*vx;if(Mathf.Abs(den)<1e-8f)continue;
                        float u=(dx*vz-dz*vx)/den,v=(ux*dz-uz*dx)/den;
                        if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                        float y=a.y+(b.y-a.y)*u+(c.y-a.y)*v;
                        if(y>height){height=y;mat=materials[s];}
                    }
                }
            }
        }
        sealed class Ground
        {
            public GroundChunk[] chunks;
            public Material meadow;
            public (float y,Material mat) Sample(float x,float z)
            {
                float height=float.NegativeInfinity;Material mat=null;
                foreach(var c in chunks)c.Sample(x,z,ref height,ref mat);
                Require(mat && !float.IsInfinity(height) && !float.IsNaN(height),$"F ground has no sample at {x:F2},{z:F2}.");
                return(height,mat);
            }
            public Ground(MeshFilter[] fs)
            {
                chunks=fs.Select(f=>new GroundChunk(f)).ToArray();
                // Prefer the actual dominant green material in the area where
                // this ridge is seated, rather than inventing another green.
                var samples=new List<Material>();float low=1000f,high=-1000f;
                for(int x=-800;x<=800;x+=160)for(int z=-800;z<=800;z+=160)
                {
                    var s=Sample(x,z);low=Mathf.Min(low,s.y);high=Mathf.Max(high,s.y);
                    if(Mathf.Abs(x)<=480&&Mathf.Abs(z)<=160&&Green(s.mat))samples.Add(s.mat);
                }
                Require(high-low>2f && high<FlightY-10f,$"expected actual nonflat F terrain below flight plane, got {low:F2}..{high:F2}.");
                meadow=samples.GroupBy(m=>m).OrderByDescending(g=>g.Count()).Select(g=>g.Key).FirstOrDefault();
                if(!meadow)meadow=chunks.SelectMany(c=>c.materials).FirstOrDefault(Green);
                Require(meadow && meadow.HasProperty("_BaseColor"),"no saved meadow material in selected F tiles.");
                Debug.Log($"RIDGE07: {chunks.Length} original F chunks; sampled height {low:F2}..{high:F2}; green {meadow.name}.");
            }
        }
        static void Seat(Shape shape,Ground ground)
        {
            // Every top vertex follows the exact ground sample. Buried toe
            // segments are additionally checked along their length; lower only
            // endpoints when a valley dips between them. The foot therefore
            // fades into the actual slopes rather than sitting on a flat plinth.
            var p=shape.p;var toe=new HashSet<int>(shape.toes);
            // Match the exact F ground near the foot. Blend to a fixed +12
            // summit datum by relative Y65, so the shape above cruise remains
            // independent of local ground noise and retains its real saddles.
            for(int i=0;i<p.Length;i++)if(p[i].y!=-70f)
            {
                float w=Mathf.Clamp01((65f-p[i].y)/35f);
                p[i].y+=Mathf.Lerp(12f,ground.Sample(p[i].x,p[i].z).y,w);
            }
            var segments=new HashSet<(int,int)>();
            for(int i=0;i<shape.topCount;i++)
            {
                var f=shape.f[i];int[] a={f.a,f.b,f.c};
                for(int j=0;j<3;j++)
                {int u=a[j],v=a[(j+1)%3];if(toe.Contains(u)&&toe.Contains(v))segments.Add((Mathf.Min(u,v),Mathf.Max(u,v)));}
            }
            Require(segments.Count==toe.Count,"open top perimeter.");
            foreach(var e in segments)
            {
                var a=p[e.Item1];var b=p[e.Item2];
                int steps=Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z))/5f);
                float lowest=float.PositiveInfinity;
                for(int j=0;j<=steps;j++){var q=Vector3.Lerp(a,b,(float)j/steps);lowest=Mathf.Min(lowest,ground.Sample(q.x,q.z).y);}
                p[e.Item1].y=Mathf.Min(p[e.Item1].y,lowest-3f);p[e.Item2].y=Mathf.Min(p[e.Item2].y,lowest-3f);
            }
            Require(shape.toes.All(i=>p[i].y>-69f),"toe below buried base.");
        }
        static Shape Raise(Shape baseline, Ground ground, float factor)
        {
            var p=(Vector3[])baseline.p.Clone();
            for(int i=0;i<p.Length;i++)
            {
                var v=p[i];float h=ground.Sample(v.x,v.z).y;
                p[i].y=v.y+(factor-1f)*Mathf.Max(0f,v.y-h);
                Require(p[i].x==v.x&&p[i].z==v.z,"horizontal geometry changed.");
            }
            Require(baseline.toes.All(i=>p[i]==baseline.p[i]),"buried toe moved.");
            return new Shape{p=p,f=baseline.f,topCount=baseline.topCount,toes=baseline.toes};
        }
        static Shape Extend(Shape canonical, Shape baseline, Shape originalA, Ground ground)
        {
            var lines=Asset<TextAsset>(Base+"Editor/Ridge07Relief.txt").text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            Require(lines.Length==1+baseline.p.Length&&lines[0]=="RIDGE07 "+baseline.p.Length,"invalid relief data.");
            var delta=lines.Skip(1).Select(F).ToArray();
            var p=(Vector3[])baseline.p.Clone();
            int changed=0, protectedFaces=0;
            for(int i=0;i<canonical.f.Length;i++)
            {
                var f=canonical.f[i];var af=originalA.f[i];
                Require(f.a==af.a&&f.b==af.b&&f.c==af.c&&f.slot==af.slot,"A/C topology mismatch.");
                var ids=new[]{f.a,f.b,f.c};
                bool protect=ids.Any(j=>Mathf.Abs(canonical.p[j].x)>=180f||canonical.p[j].y!=originalA.p[j].y);
                if(protect){Require(ids.All(j=>delta[j]==0f),"protected south or end face changed.");protectedFaces++;}
            }
            for(int i=0;i<p.Length;i++)
            {
                Require(canonical.p[i].x==originalA.p[i].x&&canonical.p[i].z==originalA.p[i].z,"A/C XZ mismatch.");
                float d=delta[i];Require(!float.IsNaN(d)&&!float.IsInfinity(d)&&Mathf.Abs(d)<40f,"invalid height delta.");
                if(d==0f)continue;
                Require(canonical.p[i].y>-9f&&canonical.p[i].y<92f,"toe/base/high summit moved.");
                float h=ground.Sample(p[i].x,p[i].z).y;
                // Do not carve through the seated ground on a locally shallow slope.
                if(d<0f)d=Mathf.Max(d,-Mathf.Max(0f,p[i].y-h-2f));
                p[i].y+=d; if(p[i].y!=baseline.p[i].y)changed++;
            }
            Require(changed>30,"relief unexpectedly empty.");
            Debug.Log($"RIDGE07: {changed} edited vertices; {protectedFaces} protected faces unchanged.");
            return new Shape{p=p,f=baseline.f,topCount=baseline.topCount,toes=baseline.toes};
        }
        static void Validate(Shape s)
        {
            var p=s.p;var edges=new Dictionary<(int,int),(int count,int balance)>();double volume=0;
            var neighbors=new List<int>[p.Length];for(int i=0;i<p.Length;i++)neighbors[i]=new List<int>();
            var keys=new HashSet<(int,int,int)>();
            foreach(var q in p)Require(keys.Add((Mathf.RoundToInt(q.x*1000),Mathf.RoundToInt(q.y*1000),Mathf.RoundToInt(q.z*1000))),"duplicate 1mm weld key.");
            void Edge(int a,int b)
            {
                var k=(Mathf.Min(a,b),Mathf.Max(a,b));edges.TryGetValue(k,out var n);
                edges[k]=(n.count+1,n.balance+(a<b?1:-1));neighbors[a].Add(b);neighbors[b].Add(a);
            }
            for(int i=0;i<s.f.Length;i++)
            {
                var f=s.f[i];var a=p[f.a];var b=p[f.b];var c=p[f.c];var n=Vector3.Cross(b-a,c-a);
                Require(n.sqrMagnitude>4e-10f && (i>=s.topCount||n.y>0),"degenerate or downward upper face.");
                volume+=Vector3.Dot(a,Vector3.Cross(b,c))/6.0;Edge(f.a,f.b);Edge(f.b,f.c);Edge(f.c,f.a);
            }
            Require(volume>1&&edges.Values.All(e=>e.count==2&&e.balance==0)&&p.Length-edges.Count+s.f.Length==2,"not a closed oriented genus-zero surface.");
            var seen=new HashSet<int>{0};var queue=new Queue<int>();queue.Enqueue(0);
            while(queue.Count>0)foreach(int i in neighbors[queue.Dequeue()])if(seen.Add(i))queue.Enqueue(i);
            Require(seen.Count==p.Length,"disconnected mesh.");
            // Continuous barrier over the central 360 units. Intersect the actual
            // seated top with each cross-section; verify a real above-Y78 core.
            float minCrest=float.PositiveInfinity;
            for(float x=-180.37f;x<180f;x+=2f)
            {
                float top=float.NegativeInfinity;
                for(int i=0;i<s.topCount;i++)
                {
                    var f=s.f[i];int[] ids={f.a,f.b,f.c};
                    for(int j=0;j<3;j++)
                    {var a=p[ids[j]];var b=p[ids[(j+1)%3]];if((a.x>x)==(b.x>x))continue;top=Mathf.Max(top,Mathf.LerpUnclamped(a.y,b.y,(x-a.x)/(b.x-a.x)));}
                }
                minCrest=Mathf.Min(minCrest,top);
            }
            Require(minCrest>FlightY+12f,"central crest below required Y90 margin: "+minCrest);
            ValidateSection(s,FlightY+.001f);
            Debug.Log($"RIDGE07: {p.Length} welded vertices, {s.f.Length} faces, central sampled crest minimum Y{minCrest:F2}, peak Y{p.Max(v=>v.y):F2}.");
        }
        static void ValidateSection(Shape s,float y)
        {
            // Raised side peaks may create extra closed sections at cruise.
            // Require one connected main section spanning the central 360 units.
            var graph=new Dictionary<(int,int),List<(int,int)>>();
            (int,int) Hit(Vector3 a,Vector3 b)
            {
                if(a.y>b.y){var tmp=a;a=b;b=tmp;}
                var q=Vector3.LerpUnclamped(a,b,(y-a.y)/(b.y-a.y));
                return (Mathf.RoundToInt(q.x*1000f),Mathf.RoundToInt(q.z*1000f));
            }
            void Add((int,int) a,(int,int) b)
            {if(!graph.TryGetValue(a,out var links)){links=new List<(int,int)>();graph.Add(a,links);}links.Add(b);}
            foreach(var f in s.f)
            {
                int[] ids={f.a,f.b,f.c};var hits=new List<(int,int)>(2);
                for(int j=0;j<3;j++)
                {var a=s.p[ids[j]];var b=s.p[ids[(j+1)%3]];if((a.y>y)!=(b.y>y))hits.Add(Hit(a,b));}
                Require(hits.Count==0||hits.Count==2,"invalid flight slice crossing.");
                if(hits.Count==2&&hits[0]!=hits[1]){Add(hits[0],hits[1]);Add(hits[1],hits[0]);}
            }
            Require(graph.Count>=3&&graph.Values.All(v=>v.Count==2),"flight slice is open or degenerate.");
            var seen=new HashSet<(int,int)>();
            int loops=0;bool main=false;
            foreach(var start in graph.Keys)
            {
                if(!seen.Add(start))continue;
                var component=new List<(int,int)>{start};var queue=new Queue<(int,int)>();queue.Enqueue(start);
                while(queue.Count>0)foreach(var v in graph[queue.Dequeue()])if(seen.Add(v)){component.Add(v);queue.Enqueue(v);}
                loops++;
                if(component.Min(v=>v.Item1)>-180370||component.Max(v=>v.Item1)<180000)continue;
                // Sample width inside the same component, not across unrelated peaks.
                bool wide=true;
                var cuts=component.Select(v=>(double)v.Item1).Where(x=>x>-180000&&x<180000)
                    .Concat(new[]{-180000d,180000d}).Distinct().OrderBy(x=>x).ToArray();
                var samples=new List<double>();
                for(int x=-180000;x<=180000;x+=2000)samples.Add(x+.01);
                for(int k=1;k<cuts.Length;k++)
                {
                    double l=cuts[k-1],r=cuts[k],eps=Math.Min(.01,(r-l)*.25);
                    samples.Add(l+eps);samples.Add((l+r)*.5);samples.Add(r-eps);
                }
                foreach(double x in samples)
                {
                    var hits=new List<double>();
                    foreach(var u in component)foreach(var v in graph[u])
                    {
                        if(u.Item1>=v.Item1||!((u.Item1<=x)&&(v.Item1>x)))continue;
                        hits.Add(u.Item2+(v.Item2-u.Item2)*(x-u.Item1)/(v.Item1-u.Item1));
                    }
                    hits.Sort();double width=0;
                    if(hits.Count%2!=0){wide=false;break;}
                    for(int i=0;i<hits.Count;i+=2)width=Math.Max(width,hits[i+1]-hits[i]);
                    if(width<=7000){wide=false;break;}
                }
                main|=wide;
            }
            Require(main,"no continuous main Y78 barrier with width >7 at grid and critical X samples over central 360 units.");
            Debug.Log($"RIDGE07: Y78 section has {loops} closed loops (including the continuous main barrier).");
        }
        // RIDGE06C is the exact source: preserve its mesh, original triangle order,
        // and material slot assignment. New variants only move heights and normals.
        static Mesh Derive(Shape s, Shape baseline, Mesh source, string label)
        {
            var v=source.vertices;var n=source.normals;
            Require(v.Length==s.f.Length*3&&n.Length==v.Length,"expected one vertex triplet per original face.");
            for(int i=0;i<s.f.Length;i++)
            {
                var f=s.f[i];var old=baseline.f[i];
                Require(f.a==old.a&&f.b==old.b&&f.c==old.c&&f.slot==old.slot,"face order or material tag changed.");
                var before=new[]{baseline.p[f.a],baseline.p[f.b],baseline.p[f.c]};
                var after=new[]{s.p[f.a],s.p[f.b],s.p[f.c]};
                for(int j=0;j<3;j++)Require((v[3*i+j]-before[j]).sqrMagnitude<.000001f,"saved RIDGE06C differs from canonical seated geometry at face "+i);
                if(before[0]==after[0]&&before[1]==after[1]&&before[2]==after[2])continue;
                var normal=Vector3.Cross(after[1]-after[0],after[2]-after[0]).normalized;
                for(int j=0;j<3;j++){v[3*i+j]=after[j];n[3*i+j]=normal;}
            }
            var mesh=Object.Instantiate(source);mesh.name="RIDGE07 / "+label;
            mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();return mesh;
        }
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE07 - Full slope relief comparison")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compile/import to finish.");
            Require(SceneManager.sceneCount==1,"open exactly one scene.");
            Require(initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path),"open a saved scene.");
            Require(!initial.isDirty,"save your scene changes first (Ctrl+S).");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);Debug.Log("RIDGE07: existing review opened; no rebake.");return;}
            Asset<SceneAsset>(Template);
            var labels=new[]{"Control","Full"};var canonical=ReadShape();var originalA=ReadShape(Base+"Editor/Ridge04AGeometry.txt","RIDGE04");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;Scene scene=default;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Template,Destination),"could not copy RIDGE06 review.");copied=true;
                scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var controller=roots.Select(r=>r.GetComponent<Ridge06Comparison>()).Single(r=>r);
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.gameObject.activeInHierarchy,"expected scene-local review cheats.");
                var floor=roots.Single(r=>r.name=="RIDGE06 / Saved M01 F ground excerpt");
                var filters=floor.GetComponentsInChildren<MeshFilter>(false);
                Require(filters.Length>0&&filters.All(f=>f.sharedMesh&&f.sharedMesh.isReadable&&EditorUtility.IsPersistent(f.sharedMesh)&&f.GetComponent<MeshRenderer>()),"missing persistent F tiles.");
                var oldRoots=new[]{roots.Single(r=>r.name=="RIDGE06 / Variant A"),
                    roots.Single(r=>r.name=="RIDGE06 / Variant B"),roots.Single(r=>r.name=="RIDGE06 / Variant C")};
                var control=oldRoots[2];var mf=control.GetComponent<MeshFilter>();var mr=control.GetComponent<MeshRenderer>();
                Require(mf&&mr&&mf.sharedMesh&&mf.sharedMesh.isReadable&&control.GetComponent<RadarTerrainObstacle>(),"missing saved C exterior.");
                Require(control.transform.position==Vector3.zero&&control.transform.rotation==Quaternion.identity&&control.transform.localScale==Vector3.one,"unexpected C world transform; inspect before scaling.");
                var source=mf.sharedMesh;var materials=mr.sharedMaterials;
                var rock=Asset<Material>(Base+"Art/Environment/Ridge04GreenDivider/PaletteStudy/RIDGE04_Stone_B3_Deeper.mat");
                var transition=Asset<Material>(Base+"Art/Environment/Ridge04GreenDivider/PaletteStudy/RIDGE04_Transition_B3_Deeper.mat");
                var cap=Asset<Material>(Base+"Art/Environment/Ridge04GreenDivider/RIDGE04_AlpineSnow.mat");
                // RIDGE04 appends sampled F meadow materials after the four fixed
                // slots. RIDGE05C preserves them; never truncate or remap them.
                Require(materials.Length>=4&&materials.Length==source.subMeshCount&&materials.All(m=>m),
                    $"invalid C material slots: renderer={materials.Length}, mesh={source.subMeshCount}.");
                Require(materials[1]==transition&&materials[2]==rock&&materials[3]==cap,
                    $"expected B3 transition/stone and snow in slots 1/2/3; got {materials[1].name}, {materials[2].name}, {materials[3].name}.");
                Debug.Log($"RIDGE07: retained all {materials.Length} C material slots, including {materials.Length-4} additional F meadow slots.");
                var ground=new Ground(filters);var seated=ReadShape();Seat(seated,ground);
                var baseline=Raise(seated,ground,1.45f);
                var shapes=new[]{baseline,Extend(canonical,baseline,originalA,ground)};
                foreach(var shape in shapes)Validate(shape);
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"Ridge07GreenDivider")),"could not create isolated art folder.");folder=true;
                Object.DestroyImmediate(controller.gameObject);foreach(var old in oldRoots)old.SetActive(false);
                floor.name="RIDGE07 / Saved M01 F ground excerpt";
                var variants=new Ridge07Comparison.Variant[2];var obstacleFilters=new MeshFilter[2];
                for(int i=0;i<2;i++)
                {
                    // Exact saved control is read-only. Derive checks every original vertex triplet.
                    var mesh=i==0?source:Derive(shapes[i],baseline,source,labels[i]);
                    if(i!=0)AssetDatabase.CreateAsset(mesh,Art+"/RIDGE07_"+labels[i]+".asset");
                    var ridge=new GameObject("RIDGE07 / Variant "+labels[i]);
                    var filter=ridge.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                    var renderer=ridge.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;renderer.receiveShadows=true;
                    ridge.AddComponent<RadarTerrainObstacle>();
                    new Wall02MeshSculpt(filter,ridge.transform).Validate("RIDGE07 exterior "+labels[i]);
                    variants[i]=new Ridge07Comparison.Variant{root=ridge,renderer=renderer,baseMaterials=materials};obstacleFilters[i]=filter;ridge.SetActive(false);
                }
                foreach(var old in oldRoots)Object.DestroyImmediate(old);
                var props=new SerializedObject(cheats);
                foreach(string key in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
                {var prop=props.FindProperty(key);Require(prop!=null,"missing cheat "+key);prop.boolValue=true;}
                props.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                flight.ConfigureReviewName("RIDGE07 / FULL SLOPE RELIEF");flight.gameObject.name="RIDGE07 flight session";EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                for(int i=0;i<2;i++)
                {
                    var v=variants[i];v.root.SetActive(true);
                    bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==1&&edges.Length>=6&&fill.Length>=3;
                    if(!exact)WallRadarGridBake.Bake(new[]{obstacleFilters[i]},FlightY,out edges,out fill);
                    Require(edges.Length>=6&&edges.Length%2==0&&fill.Length>=3&&fill.Length%3==0,"invalid radar bake "+labels[i]);
                    v.edges=edges;v.fill=fill;v.radarOnly=!exact;v.root.SetActive(false);
                    Debug.Log($"RIDGE07 {labels[i]}: radar {(exact?"exact":"grid HUD only")}, {edges.Length/2} edges.");
                }
                variants[1].root.SetActive(true);
                var comparison=new GameObject("RIDGE07 / Comparison controls").AddComponent<Ridge07Comparison>();
                comparison.Configure(variants,cheats);EditorUtility.SetDirty(comparison);
                var obstacles=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                Require(obstacles.Length==2&&obstacles.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==1,"expected one active obstacle of two.");
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated review.");saved=true;
                Selection.activeGameObject=variants[1].root;
                Debug.Log("RIDGE07: F6 exact RIDGE06C, F8 full relief, F9 collision probe. Fixed B3, 4 snow. RIDGE06, M01 and WALL08J unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
    }
}

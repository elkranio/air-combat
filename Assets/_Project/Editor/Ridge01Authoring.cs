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
    // RIDGE01A+B: isolated green divider review. The WALL reference is a
    // read-only flight/lighting template, NOT a source of ridge geometry.
    public static class Ridge01Authoring
    {
        const string Base = "Assets/_Project/";
        const string Template = Base + "Scenes/Sandboxes/Wall08JFullMassifSandbox.unity";
        const string Mission = Base + "Scenes/Missions/Mission01_FirstSortie.unity";
        const string Destination = Base + "Scenes/Sandboxes/Ridge01GreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/Ridge01GreenDivider";
        const string DataPath = Base + "Editor/Ridge01Geometry.txt";
        const string GroundName = "Geography Study 02 / Ground";
        const float FlightY = 78f, HalfPatch = 1060f, HalfFlight = 850f;
        // Four F pilot sectors meet here, within the full saved M01 extent.
        static readonly Vector3 Centre = new Vector3(-240f, 0f, -360f);
        static readonly Vector3 Start = new Vector3(-430f, FlightY, -365f);

        static void Require(bool good, string why)
        {
            if (!good) throw new InvalidOperationException("RIDGE01: " + why);
        }
        static T Asset<T>(string path) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new InvalidOperationException("RIDGE01: missing " + path);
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
        static Shape ReadShape()
        {
            var lines = Asset<TextAsset>(DataPath).text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            var head = Tokens(lines[0]);
            Require(head.Length==4 && head[0]=="RIDGE01", "geometry header changed.");
            int nv=int.Parse(head[1]), nf=int.Parse(head[2]), top=int.Parse(head[3]);
            Require(nv>=100 && nf>=200 && top>0 && top<nf && lines.Length==1+nv+nf, "geometry count mismatch.");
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
                Require(a>=0&&b>=0&&c>=0&&a<nv&&b<nv&&c<nv&&a!=b&&b!=c&&c!=a&&slot>=0&&slot<3,"invalid face.");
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
                Debug.Log($"RIDGE01: {chunks.Length} original F chunks; sampled height {low:F2}..{high:F2}; green {meadow.name}.");
            }
        }
        // Snapshot only persistent asset references and world transforms while M01
        // is loaded. Never depend on SetActiveScene during additive loading.
        sealed class GroundTile
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public Vector3 position,scale;
            public Quaternion rotation;
            public Matrix4x4 matrix;
            public UnityEngine.Rendering.ShadowCastingMode shadow;
            public bool receiveShadows;
            public uint renderingLayerMask;
        }
        static GroundTile[] ReadGround(Scene source)
        {
            Require(source.IsValid()&&source.isLoaded&&source.path==Mission,"M01 source not loaded.");
            var root=source.GetRootGameObjects().Single(r=>r.name==GroundName);
            var tiles=new List<GroundTile>();
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr=mf.GetComponent<MeshRenderer>();
                if(!mr||!mr.enabled||!mf.gameObject.activeInHierarchy)continue;
                var b=mr.bounds;
                if(b.max.x<Centre.x-HalfPatch||b.min.x>Centre.x+HalfPatch||b.max.z<Centre.z-HalfPatch||b.min.z>Centre.z+HalfPatch)continue;
                Require(mf.sharedMesh && mf.sharedMesh.isReadable && EditorUtility.IsPersistent(mf.sharedMesh),"F tile must be saved and readable: "+mf.name);
                var materials=mr.sharedMaterials;
                Require(materials.All(m=>m&&EditorUtility.IsPersistent(m)),"F tile requires persistent materials: "+mf.name);
                var matrix=mf.transform.localToWorldMatrix;matrix.m03-=Centre.x;matrix.m23-=Centre.z;
                tiles.Add(new GroundTile{name=mf.name,mesh=mf.sharedMesh,materials=materials,
                    position=mf.transform.position-Centre,rotation=mf.transform.rotation,scale=mf.transform.lossyScale,
                    matrix=matrix,shadow=mr.shadowCastingMode,receiveShadows=mr.receiveShadows,renderingLayerMask=mr.renderingLayerMask});
            }
            Require(tiles.Count>0 && tiles.Count<250,"unexpected number of F chunks: "+tiles.Count);
            return tiles.ToArray();
        }
        static MeshFilter[] CopyGround(GroundTile[] tiles,Scene destination)
        {
            Require(SceneManager.sceneCount==1&&destination.IsValid()&&destination.isLoaded&&
                SceneManager.GetActiveScene()==destination&&destination.path==Destination,"review scene not isolated before ground creation.");
            var target=new GameObject("RIDGE01 / Saved M01 F ground excerpt");
            Require(target.scene==destination,"ground root created outside review scene.");
            var copies=new List<MeshFilter>();
            foreach(var tile in tiles)
            {
                Require(tile.mesh&&tile.materials.All(m=>m),"persistent F asset unloaded: "+tile.name);
                var go=new GameObject(tile.name);go.transform.SetParent(target.transform,false);
                go.transform.SetPositionAndRotation(tile.position,tile.rotation);
                go.transform.localScale=tile.scale;
                var c=go.transform.localToWorldMatrix;
                for(int k=0;k<16;k++)Require(Mathf.Abs(tile.matrix[k]-c[k])<.001f,"unsupported F transform: "+tile.name);
                var copy=go.AddComponent<MeshFilter>();copy.sharedMesh=tile.mesh;
                var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=tile.materials;
                renderer.shadowCastingMode=tile.shadow;renderer.receiveShadows=tile.receiveShadows;
                renderer.renderingLayerMask=tile.renderingLayerMask;
                copies.Add(copy);
            }
            return copies.ToArray();
        }
        static void Seat(Shape shape,Ground ground)
        {
            // Every top vertex follows the exact ground sample. Buried toe
            // segments are additionally checked along their length; lower only
            // endpoints when a valley dips between them. The foot therefore
            // fades into the actual slopes rather than sitting on a flat plinth.
            var p=shape.p;var toe=new HashSet<int>(shape.toes);
            for(int i=0;i<p.Length;i++)if(p[i].y!=-70f)p[i].y+=ground.Sample(p[i].x,p[i].z).y;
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
            // Continuous barrier over the central 680 units. Intersect the actual
            // seated top with each cross-section; verify a real above-Y78 core.
            float minCrest=float.PositiveInfinity;
            for(float x=-350.37f;x<350f;x+=2f)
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
            Require(minCrest>FlightY+5f,"central crest can be flown over: "+minCrest);
            ValidateSection(s,FlightY+.001f);
            Debug.Log($"RIDGE01: {p.Length} welded vertices, {s.f.Length} faces, central sampled crest minimum Y{minCrest:F2}, peak Y{p.Max(v=>v.y):F2}.");
        }
        static void ValidateSection(Shape s,float y)
        {
            // A single simple connected section is needed, not several disjoint
            // cones that happen to sit in the same authored mesh.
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
            var seen=new HashSet<(int,int)>();var queue=new Queue<(int,int)>();
            var start=graph.Keys.First();seen.Add(start);queue.Enqueue(start);
            while(queue.Count>0)foreach(var v in graph[queue.Dequeue()])if(seen.Add(v))queue.Enqueue(v);
            Require(seen.Count==graph.Count,"flight slice has disconnected islands.");
        }
        static Material NewMaterial(string name,Color color,Material template)
        {
            var m=new Material(template){name=name};m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0f);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.04f);
            AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        static Mesh Build(Shape s,Ground ground,out Material[] materials)
        {
            Require(ColorUtility.TryParseHtmlString("#96734E",out Color warm),"invalid stone palette.");
            var rock=NewMaterial("RIDGE01_WarmStone",warm,ground.meadow);
            var transition=NewMaterial("RIDGE01_WeatheredGreen",Color.Lerp(ground.meadow.GetColor("_BaseColor"),warm,.32f),ground.meadow);
            var mats=new List<Material>{ground.meadow,transition,rock};var sub=new List<List<int>>{new List<int>(),new List<int>(),new List<int>()};
            var verts=new List<Vector3>(s.f.Length*3);var normals=new List<Vector3>(s.f.Length*3);
            for(int i=0;i<s.f.Length;i++)
            {
                var f=s.f[i];var a=s.p[f.a];var b=s.p[f.b];var c=s.p[f.c];int slot=f.slot;
                if(slot==0&&i<s.topCount)
                {
                    var centre=(a+b+c)/3f;var sample=ground.Sample(centre.x,centre.z);
                    // Near the grassline copy the actual meadow material below
                    // this face; higher green mass uses the local dominant grass.
                    if(centre.y-sample.y<22f&&Green(sample.mat))
                    {
                        slot=mats.IndexOf(sample.mat);
                        if(slot<0){slot=mats.Count;mats.Add(sample.mat);sub.Add(new List<int>());}
                    }
                }
                var n=Vector3.Cross(b-a,c-a).normalized;
                foreach(var q in new[]{a,b,c}){sub[slot].Add(verts.Count);verts.Add(q);normals.Add(n);}
            }
            var mesh=new Mesh{name="RIDGE01 / Green mountain divider"};mesh.SetVertices(verts);mesh.SetNormals(normals);
            mesh.subMeshCount=sub.Count;for(int i=0;i<sub.Count;i++)mesh.SetTriangles(sub[i],i,false);mesh.RecalculateBounds();
            materials=mats.ToArray();return mesh;
        }

        [MenuItem("Air Combat/Authoring/Rocks/RIDGE01 - Green divider flight sandbox")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&
                SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!initial.isDirty&&!string.IsNullOrEmpty(initial.path),"use one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);Debug.Log("RIDGE01: existing saved review opened; no rebake.");return;}
            Asset<SceneAsset>(Template);Asset<SceneAsset>(Mission);var shape=ReadShape();
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;Scene scene=default,source=default;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Template,Destination),"could not copy flight template.");copied=true;
                scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var session=flight.GetComponent<FlightSession>();
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var rig=roots.Select(r=>r.GetComponent<CombatCameraRig>()).Single(r=>r);
                var hud=roots.Select(r=>r.GetComponent<CombatHud>()).Single(r=>r);
                var old=roots.Single(r=>r.name=="WALL08J - Full massif relief");
                var floor=roots.Single(r=>r.name=="Isolated Locked meadow");
                Require(session&&player&&rig&&hud&&RenderSettings.sun&&old.GetComponent<WallRadarSnapshot>()&&old.GetComponentsInChildren<RadarTerrainObstacle>(true).Length==1,"unexpected saved flight template.");
                // Dispose copied WALL assets from the NEW scene only. Original
                // protected scene/mesh/text remain untouched.
                Object.DestroyImmediate(old);Object.DestroyImmediate(floor);
                source=EditorSceneManager.OpenScene(Mission,OpenSceneMode.Additive);
                var tiles=ReadGround(source);
                Require(EditorSceneManager.CloseScene(source,true),"cannot close read-only M01 source.");source=default;
                scene=SceneManager.GetSceneByPath(Destination);
                Require(scene.IsValid()&&scene.isLoaded&&SceneManager.sceneCount==1&&
                    SceneManager.GetActiveScene()==scene,"review scene not isolated after closing M01.");
                var filters=CopyGround(tiles,scene);
                var ground=new Ground(filters);Seat(shape,ground);Validate(shape);
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"Ridge01GreenDivider")),"could not create isolated art folder.");folder=true;
                var mesh=Build(shape,ground,out var materials);AssetDatabase.CreateAsset(mesh,Art+"/RIDGE01_Exterior.asset");
                var ridge=new GameObject("RIDGE01 / Single green divider");
                var body=new GameObject("Closed ridge exterior");body.transform.SetParent(ridge.transform,false);
                var mf=body.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mr=body.AddComponent<MeshRenderer>();mr.sharedMaterials=materials;mr.receiveShadows=true;
                var obstacle=body.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(mf,ridge.transform).Validate("RIDGE01 imported exterior");
                var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.gameObject.activeInHierarchy,"expected scene-local review cheats.");
                var props=new SerializedObject(cheats);
                foreach(string key in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
                {var prop=props.FindProperty(key);Require(prop!=null,"missing cheat "+key);prop.boolValue=true;}
                props.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                var offset=rig.transform.position-player.transform.position;
                player.transform.SetPositionAndRotation(Start,Quaternion.LookRotation(Vector3.right,Vector3.up));
                rig.transform.position=Start+offset;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,HalfFlight);session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                var sessionData=new SerializedObject(session);var altitude=sessionData.FindProperty("altitudeComparison");
                Require(altitude!=null,"flight template altitude field missing.");altitude.boolValue=false;sessionData.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(session);flight.ConfigureReviewName("RIDGE01 / GREEN DIVIDER / MACRO");flight.gameObject.name="RIDGE01 flight session";EditorUtility.SetDirty(flight);
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()==1,"expected a single real obstacle.");
                AssetDatabase.SaveAssets();
                bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==1&&edges.Length>=6&&fill.Length>=3;
                if(!exact)WallRadarGridBake.Bake(new[]{mf},FlightY,out edges,out fill);
                Require(edges.Length>=6&&edges.Length%2==0&&fill.Length>=3&&fill.Length%3==0,"invalid radar bake.");
                ridge.AddComponent<WallRadarSnapshot>().Configure(FlightY,edges,fill,new[]{obstacle},new[]{mf},!exact);
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated review.");saved=true;
                Selection.activeGameObject=ridge;
                Debug.Log($"RIDGE01 installed: {Destination}; radar {(exact?"exact":"grid HUD only")}, {edges.Length/2} edges; F ground is visual-only below Y78. Play / R / hold Space. Disable NoClip in Play for actual obstacle contact test. Original M01 and WALL08J unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(source.IsValid()&&source.isLoaded)EditorSceneManager.CloseScene(source,true);
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
    }
}

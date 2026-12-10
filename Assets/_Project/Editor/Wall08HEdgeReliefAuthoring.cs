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
    // Three separate local art reviews. The visible exterior in each is the actual obstacle;
    // the saved 08E, 08F and 08G scenes remain untouched.
    public static class Wall08HEdgeReliefAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall08EStepCollapseSandbox.unity";
        static string Destination(string mode) => "Assets/_Project/Scenes/Sandboxes/Wall08H"+mode+"EdgeReliefSandbox.unity";
        const string EditorPath = "Assets/_Project/Editor/";
        const string Parent = "Assets/_Project/Art/Environment";
        static string Folder(string mode) => "Wall08H"+mode+"EdgeRelief";
        const string ReferenceG = Parent+"/Wall08GSecondaryRelief/WALL08G_SecondaryRelief_Exterior.asset";
        static string MeshName(string mode) => "WALL08H"+mode+"_EdgeRelief_Exterior";
        const float FlightY = 78f;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static float F(string s)=>float.Parse(s,NumberStyles.Float,Inv);
        static int I(string s)=>int.Parse(s,NumberStyles.Integer,Inv);
        static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y)&&!float.IsInfinity(v.z);

        // The 08E exporter preserves text face order in the flat-shaded vertex
        // array; submesh indices identify the real material for every source tag.
        static Material[] ReadSourceTags(MeshFilter body,MeshRenderer renderer)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(EditorPath+"Wall08EStepCollapseGeometry.txt");
            if(!asset)throw new InvalidOperationException("WALL08H: missing accepted 08E text data.");
            var t=asset.text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);int at=0;
            if(t[at++]!="WALL08E")throw new InvalidOperationException("WALL08H: unexpected 08E header.");
            int nv=I(t[at++]),nf=I(t[at++]);
            var mesh=body.sharedMesh;var v=mesh.vertices;var mats=renderer.sharedMaterials;
            if(nv!=1263||nf!=2522||t.Length!=3+nv*3+nf*7||v.Length!=nf*3||mesh.subMeshCount!=mats.Length||mats.Any(m=>!m))
                throw new InvalidOperationException("WALL08H: unexpected 08E source layout.");
            var points=new Vector3[nv];for(int i=0;i<nv;i++)points[i]=new Vector3(F(t[at++]),F(t[at++]),F(t[at++]));
            var byFace=new Material[nf];
            for(int s=0;s<mats.Length;s++)
            {
                var idx=mesh.GetTriangles(s);
                for(int j=0;j<idx.Length;j+=3)
                {
                    int face=idx[j]/3;
                    if(face>=nf||idx[j]!=face*3||idx[j+1]!=face*3+1||idx[j+2]!=face*3+2||byFace[face])
                        throw new InvalidOperationException("WALL08H: source triangle order changed.");
                    byFace[face]=mats[s];
                }
            }
            var tags=new Material[26];
            for(int i=0;i<nf;i++)
            {
                for(int j=0;j<3;j++)
                    if((v[3*i+j]-points[I(t[at++])]).sqrMagnitude>1e-8f)
                        throw new InvalidOperationException("WALL08H: source geometry differs from accepted 08E at face "+i);
                int tag=I(t[at++]);at+=3;
                if(tag<0||tag>=tags.Length||!byFace[i]||(tags[tag]&&tags[tag]!=byFace[i]))
                    throw new InvalidOperationException("WALL08H: inconsistent source material tag.");
                tags[tag]=byFace[i];
            }
            return tags;
        }

        static Mesh Build(string mode,Material[] tags,out Material[] materials)
        {
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>(EditorPath+"Wall08H"+mode+"EdgeReliefGeometry.txt");
            if(!data)throw new InvalidOperationException("WALL08H: missing baked exterior data.");
            var tokens=data.text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);int at=0;
            if(tokens[at++]!="WALL08H"+mode)throw new InvalidOperationException("WALL08H: unexpected data header.");
            int nv=I(tokens[at++]),nf=I(tokens[at++]);
            if(nv<4||nv>10000||nf!=2*nv-4||tokens.Length!=3+nv*3+nf*7)throw new InvalidOperationException("WALL08H: invalid data size.");
            var points=new Vector3[nv];var weld=new HashSet<Vector3Int>();
            for(int i=0;i<nv;i++)
            {
                var p=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(!Finite(p)||!weld.Add(new Vector3Int(Mathf.RoundToInt(p.x/.001f),Mathf.RoundToInt(p.y/.001f),Mathf.RoundToInt(p.z/.001f))))
                    throw new InvalidOperationException("WALL08H: invalid or duplicate welded vertex "+i);
                points[i]=p;
            }
            var verts=new List<Vector3>(nf*3);var normals=new List<Vector3>(nf*3);
            var mats=new List<Material>();var indices=new List<List<int>>();
            var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;var used=new HashSet<int>();
            var neighbors=Enumerable.Range(0,nv).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<nf;i++)
            {
                int a=I(tokens[at++]),b=I(tokens[at++]),c=I(tokens[at++]),tag=I(tokens[at++]);
                var normal=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(a<0||b<0||c<0||a>=nv||b>=nv||c>=nv||a==b||b==c||a==c||tag<0||tag>=tags.Length||!tags[tag])
                    throw new InvalidOperationException("WALL08H: invalid face "+i);
                var p=points[a];var q=points[b];var r=points[c];var cross=Vector3.Cross(q-p,r-p);
                if(cross.sqrMagnitude<=1e-10f||!Finite(normal)||Mathf.Abs(normal.sqrMagnitude-1f)>.002f||Vector3.Dot(normal,cross.normalized)<.94f||
                    (Mathf.Min(p.y,Mathf.Min(q.y,r.y))>78.49f&&cross.normalized.y<-.00001f))
                    throw new InvalidOperationException("WALL08H: bad face geometry/normal "+i);
                volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int[] ids={a,b,c};
                for(int j=0;j<3;j++)
                {
                    int u=ids[j],v=ids[(j+1)%3];var key=u<v?(u,v):(v,u);edges.TryGetValue(key,out var e);
                    edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));used.Add(u);neighbors[u].Add(v);neighbors[v].Add(u);
                }
                int slot=mats.IndexOf(tags[tag]);if(slot<0){slot=mats.Count;mats.Add(tags[tag]);indices.Add(new List<int>());}
                foreach(int j in ids){indices[slot].Add(verts.Count);verts.Add(points[j]);normals.Add(normal.normalized);}
            }
            var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(0);seen.Add(0);
            while(queue.Count>0)foreach(int j in neighbors[queue.Dequeue()])if(seen.Add(j))queue.Enqueue(j);
            if(used.Count!=nv||seen.Count!=nv||volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0)||nv-edges.Count+nf!=2)
                throw new InvalidOperationException("WALL08H: exterior is not a single closed oriented genus-zero solid.");
            var mesh=new Mesh{name=MeshName(mode)};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateBounds();materials=mats.ToArray();return mesh;
        }

        readonly struct Edge
        {
            public readonly Vector2 A,B;
            public Edge(Vector2 a,Vector2 b){A=a;B=b;}
            public float DistanceSquared(Vector2 p)
            {
                var d=B-A;float t=d.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(p-A,d)/d.sqrMagnitude):0;
                return (p-(A+t*d)).sqrMagnitude;
            }
        }
        static List<Edge> Section(Mesh mesh)
        {
            var v=mesh.vertices;var t=mesh.triangles;var result=new List<Edge>();double h=FlightY+.001f;
            for(int i=0;i<t.Length;i+=3)
            {
                Vector2 a=default,b=default;int n=0;
                for(int j=0;j<3;j++)
                {
                    Vector3 p=v[t[i+j]],q=v[t[i+(j+1)%3]];
                    if((p.y>h)==(q.y>h))continue;
                    if(p.y>q.y){var temp=p;p=q;q=temp;}
                    double u=(h-p.y)/((double)q.y-p.y);
                    var hit=new Vector2((float)(p.x+((double)q.x-p.x)*u),(float)(p.z+((double)q.z-p.z)*u));
                    if(n++==0)a=hit;else b=hit;
                }
                if(n==2&&(a-b).sqrMagnitude>1e-12f)result.Add(new Edge(a,b));
            }
            if(result.Count==0)throw new InvalidOperationException("WALL08H: empty Y78 section: "+mesh.name);
            return result;
        }
        static float DirectedDistance(List<Edge> from,List<Edge> to)
        {
            float worst=0;
            foreach(var e in from)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(e.A,e.B)/1f));
                for(int i=0;i<=n;i++)
                {
                    var p=Vector2.Lerp(e.A,e.B,i/(float)n);float best=float.PositiveInfinity;
                    foreach(var q in to)best=Mathf.Min(best,q.DistanceSquared(p));
                    worst=Mathf.Max(worst,best);
                }
            }
            return Mathf.Sqrt(worst);
        }
        static void CheckSection(Mesh reference,Mesh next)
        {
            var a=Section(reference);var b=Section(next);
            float d=Mathf.Max(DirectedDistance(a,b),DirectedDistance(b,a));
            Debug.Log($"WALL08H: imported {reference.name} -> {next.name} Y78.001 section; max bidirectional sampled distance {d:F6} u, {a.Count} -> {b.Count} edges.");
            if(d>.005f)throw new InvalidOperationException("WALL08H: flight barrier drift exceeds .005 u.");
        }
        static void EnableReviewOptions(Scene scene)
        {
            var session=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FlightSession>(true)).Single();
            var jet=new SerializedObject(session).FindProperty("player")?.objectReferenceValue as JetAssembly;
            if(!jet||jet.gameObject.scene!=scene||!jet.gameObject.activeInHierarchy||
                !jet.GetComponent<FlightController>()||!jet.GetComponent<Afterburner>()||EditorUtility.IsPersistent(jet))
                throw new InvalidOperationException("WALL08H: expected active scene-local FlightSession player.");
            var cheats=jet.GetComponent<MissionCheats>();
            if(!cheats)cheats=jet.gameObject.AddComponent<MissionCheats>();
            if(!cheats||cheats.gameObject.scene!=scene||EditorUtility.IsPersistent(cheats))
                throw new InvalidOperationException("WALL08H: could not resolve scene-local MissionCheats.");
            cheats.enabled=true;
            var so=new SerializedObject(cheats);
            foreach(string n in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
            {
                var p=so.FindProperty(n);if(p==null||p.propertyType!=SerializedPropertyType.Boolean)
                    throw new InvalidOperationException("WALL08H: missing cheat option "+n);
                p.boolValue=true;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if(PrefabUtility.IsPartOfPrefabInstance(cheats))PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
            EditorUtility.SetDirty(cheats);
        }
        static void Bake(Scene scene,GameObject root,MeshFilter f,RadarTerrainObstacle obstacle)
        {
            var rocks=new[]{obstacle};var filters=new[]{f};
            bool Valid(Vector2[] e,Vector2[] t)=>e!=null&&t!=null&&e.Length>0&&e.Length%2==0&&t.Length>0&&t.Length%3==0&&
                !e.Concat(t).Any(p=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y));
            bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==1&&Valid(edges,fill);
            if(!exact)WallRadarGridBake.Bake(filters,FlightY,out edges,out fill);
            if(!Valid(edges,fill))throw new InvalidOperationException("WALL08H: invalid radar output.");
            var snapshot=root.GetComponent<WallRadarSnapshot>();if(!snapshot)throw new InvalidOperationException("WALL08H: missing snapshot.");
            snapshot.Configure(FlightY,edges,fill,rocks,filters,!exact);snapshot.enabled=true;EditorUtility.SetDirty(snapshot);
            Debug.Log($"WALL08H: baked {(exact?"exact":"radar-only grid")} outline, {edges.Length/2} edges and {fill.Length/3} fill triangles.");
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL08H - Install all (open H2)")]
        public static void Install(){InstallVariant("1");InstallVariant("3");InstallVariant("2");}
        [MenuItem("Air Combat/Authoring/Rocks/WALL08H1 - Quiet edge")]
        public static void H1()=>InstallVariant("1");
        [MenuItem("Air Combat/Authoring/Rocks/WALL08H2 - Mixed edge")]
        public static void H2()=>InstallVariant("2");
        [MenuItem("Air Combat/Authoring/Rocks/WALL08H3 - Broken edge")]
        public static void H3()=>InstallVariant("3");
        [MenuItem("Air Combat/Authoring/Rocks/WALL08H4 - Hybrid edge")]
        public static void H4()=>InstallVariant("4");
        static void InstallVariant(string mode)
        {
            string destination=Destination(mode), folderName=Folder(mode), meshName=MeshName(mode);
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||SceneManager.sceneCount!=1||
                !initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL08H: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(destination)){EditorSceneManager.OpenScene(destination,OpenSceneMode.Single);return;}
            string art=Parent+"/"+folderName;
            var reference=AssetDatabase.LoadAssetAtPath<Mesh>(ReferenceG);
            if(!reference||!reference.isReadable||reference.name!="WALL08G_SecondaryRelief_Exterior"||reference.vertexCount!=3792*3||
                !AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)||File.Exists(destination)||File.Exists(destination+".meta")||Directory.Exists(art)||AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL08H: missing accepted 08E/08G or partial output; inspect before retrying.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;Scene scene=default;Mesh mesh=null;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,destination))throw new InvalidOperationException("WALL08H: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var root=roots.Single(r=>r.name=="WALL08E - Step collapse half trial");
                var rocks=roots.SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                if(rocks.Length!=1||!rocks[0].enabled||!rocks[0].gameObject.activeInHierarchy||!rocks[0].transform.IsChildOf(root.transform)||!root.GetComponent<WallRadarSnapshot>())
                    throw new InvalidOperationException("WALL08H: expected one accepted 08E obstacle and its snapshot.");
                var mf=rocks[0].GetComponentsInChildren<MeshFilter>(true).Single();var mr=mf.GetComponent<MeshRenderer>();
                if(!mf.sharedMesh||mf.sharedMesh.name!="WALL08E_StepCollapse_Exterior"||!mf.sharedMesh.isReadable||!mr||!mr.enabled)
                    throw new InvalidOperationException("WALL08H: missing visible accepted 08E body.");
                for(int i=0;i<16;i++)if(Mathf.Abs(mf.transform.localToWorldMatrix[i]-Matrix4x4.identity[i])>.0001f)
                    throw new InvalidOperationException("WALL08H: source transform differs from offline geometry.");
                if(root.transform.childCount!=1||root.GetComponentsInChildren<MeshFilter>(true).Length!=1||roots.Any(r=>r.GetComponentInChildren<Wall08FShoulderReview>(true)))
                    throw new InvalidOperationException("WALL08H: unexpected source comparison geometry.");
                var tags=ReadSourceTags(mf,mr);mesh=Build(mode,tags,out var mats);
                CheckSection(reference,mesh);CheckSection(mf.sharedMesh,mesh);
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,folderName)))throw new InvalidOperationException("WALL08H: art folder creation failed.");
                folder=true;AssetDatabase.CreateAsset(mesh,art+"/"+meshName+".asset");
                if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL08H: mesh save failed.");
                // Keep the existing renderer flags, transform, obstacle, layer and
                // scene-local bindings. Only the authoritative mesh/materials change.
                mf.sharedMesh=mesh;mr.sharedMaterials=mats;mr.enabled=true;
                mf.gameObject.name="Edge relief exterior (positive X test)";
                new Wall02MeshSculpt(mf,root.transform).Validate("WALL08H"+mode+" imported exterior");
                EditorUtility.SetDirty(mf);EditorUtility.SetDirty(mr);
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                EnableReviewOptions(scene);
                root.name="WALL08H"+mode+" - Primary edge relief half trial";flight.ConfigureReviewName("WALL08H"+mode+" / PRIMARY EDGE / POSITIVE X TEST");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();Bake(scene,root,mf,rocks[0]);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL08H: scene save failed.");
                saved=true;Selection.activeGameObject=mf.gameObject;
                Debug.Log($"WALL08H{mode}: primary edge only, single authoritative exterior; {mesh.triangles.Length/3} triangles; 08E/F/G retained. NoClip, infinite fuel, hold Space x3 on scene player. Review front/rear/ends/overhead; turn NoClip off for contact test. Check WALL04R startup cache message.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(destination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally {if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);}
        }
    }
}

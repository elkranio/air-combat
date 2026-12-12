using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M01MassifEast02DAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Scenes = Base + "Scenes/Sandboxes/";
        const string Source = Scenes + "M01MassifEast02CTrialBSandbox.unity";
        const string SourceMesh = Base + "Art/Environment/M01MassifEast02CTrials/MASSIF_EAST02C_B_Exterior.asset";
        const string SourceExport = "Resources/Blender/MASSIF_EAST02C_TRIALS/B_mesh.json";
        const string Art = Base + "Art/Environment/M01MassifEast02D";
        const string Menu = "Air Combat/Authoring/Missions/M01 MASSIF_EAST02D/";
        const float Altitude = 78f;

        [Serializable] sealed class Face { public int a,b,c,label,slot; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }

        const int Polish01 = 4;
        const int Polish02 = 5;
        static string VariantName(int variant) => variant==Polish02 ? "D2_POLISH02" : variant==Polish01 ? "D2_POLISH01" : $"D{variant}";
        static string ScenePath(int variant) => Scenes + $"M01MassifEast02{VariantName(variant)}Sandbox.unity";
        static string MeshPath(int variant) => Art + $"/MASSIF_EAST02{VariantName(variant)}_Exterior.asset";
        static string ExportPath(int variant) => $"Resources/Blender/MASSIF_EAST02D/{VariantName(variant)}_mesh.json";
        static string MapPath(Scene scene) => Base + "Generated/MissionMaps/" + scene.name + "_" +
            AssetDatabase.AssetPathToGUID(scene.path).Substring(0,8) + ".asset";

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("MASSIF_EAST02D: " + message);
        }

        static T Active<T>(Scene scene) where T : Behaviour =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>())
                .Single(x => x.enabled && x.gameObject.activeInHierarchy);

        static Scene Clean()
        {
            var scene = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && scene.isLoaded &&
                 !scene.isDirty && !string.IsNullOrEmpty(scene.path), "open one clean saved scene in Edit Mode");
            return scene;
        }

        static MeshFilter Filter(Scene scene)
        {
            var rock = Active<RadarTerrainObstacle>(scene);
            var filter = rock.GetComponent<MeshFilter>();
            Need(filter && filter.sharedMesh && filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity)
                && !rock.GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled), "invalid authoritative rock");
            return filter;
        }

        static Export Read(string path)
        {
            var data = JsonUtility.FromJson<Export>(File.ReadAllText(path));
            Need(data != null && data.version==1 && data.vertices?.Length>0 && data.vertices.Length%2==0 &&
                 data.faces?.Length>0 && data.cornerUV?.Length==data.faces.Length*3 && data.rim?.Length>0,
                 "invalid mesh export " + path);
            return data;
        }

        static Vector3[] Flat(Export data)
        {
            var flat = new Vector3[data.faces.Length * 3];
            for (int i=0; i<data.faces.Length; i++)
            {
                var f = data.faces[i];
                Need(f.slot==0 && (f.label==0 || f.label==1), "wrong material slot");
                flat[3*i]=data.vertices[f.a];
                flat[3*i+1]=data.vertices[f.b];
                flat[3*i+2]=data.vertices[f.c];
                for(int j=0;j<3;j++)
                {
                    var uv=data.cornerUV[3*i+j];
                    Need(uv.x>.5f*f.label && uv.x<.5f*(f.label+1) && uv.y>.5f && uv.y<1f,"atlas tile mismatch");
                }
            }
            return flat;
        }

        static void CompareExports(Export source, Export target, bool raisedCrown=false)
        {
            Need(source.rim.SequenceEqual(target.rim) && source.vertices.Length==target.vertices.Length &&
                 source.faces.Length==target.faces.Length && (raisedCrown || source.vertices.Max(p=>p.y)==target.vertices.Max(p=>p.y)),
                 "source topology, rim or crest changed");
            int half=source.vertices.Length/2;
            if(raisedCrown)
            {
                Need(source.cornerUV.SequenceEqual(target.cornerUV),"POLISH02 UVs changed");
                int moved=0;
                for(int i=0;i<source.vertices.Length;i++)
                {
                    var a=source.vertices[i]; var b=target.vertices[i];
                    if(a.Equals(b)) continue;
                    int row=i/14, col=i%14;
                    Need(i<half && row>=117 && row<=150 && (col==8 || col==9) &&
                         a.x==b.x && a.z==b.z && a.y>300f && b.y>a.y && b.y<600f,
                         "POLISH02 changed a protected point: "+i);
                    moved++;
                }
                Need(moved==68 && target.vertices.Max(p=>p.y)>500f,"unexpected POLISH02 crown extent");
            }
            foreach(int i in source.rim)
                Need(source.vertices[i].Equals(target.vertices[i]) &&
                     source.vertices[i+half].Equals(target.vertices[i+half]),"buried rim moved");
            for(int i=0;i<source.faces.Length;i++)
            {
                var a=source.faces[i];
                var b=target.faces[i];
                Need(a.a==b.a && a.b==b.b && a.c==b.c && a.slot==b.slot && a.label==b.label,
                     "unexpected source topology or face label change");
                Vector3 p=source.vertices[a.a],q=source.vertices[a.b],r=source.vertices[a.c];
                if(Mathf.Min(p.y,q.y,r.y)>Altitude+.001f || Mathf.Max(p.y,q.y,r.y)<Altitude) continue;
                Need(p.Equals(target.vertices[a.a]) && q.Equals(target.vertices[a.b]) &&
                     r.Equals(target.vertices[a.c]) &&
                     Enumerable.Range(3*i,3).All(k=>source.cornerUV[k].Equals(target.cornerUV[k])),
                     "protected crossing triangle changed");
            }
        }

        static Mesh Build(Export data, int variant)
        {
            var flat=Flat(data);
            var mesh=new Mesh {name=Path.GetFileNameWithoutExtension(MeshPath(variant))};
            try
            {
                mesh.vertices=flat;mesh.uv=data.cornerUV;
                mesh.SetTriangles(Enumerable.Range(0,flat.Length).ToArray(),0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
            catch { Object.DestroyImmediate(mesh); throw; }
        }

        // Transient only. The caller owns this mesh and restores the Play Mode binding.
        public static Mesh CreateVisualDraft(int variant)
        {
            Need(Application.isPlaying && SceneManager.GetActiveScene().path==Source && variant>=1 && variant<=3,
                 "visual drafts require saved B in Play Mode");
            var data=Read(ExportPath(variant));
            CompareExports(Read(SourceExport),data);
            return Build(data,variant);
        }

        static (Vector2[] edges,Vector2[] fill) Section(Scene scene)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,Altitude,out var edges,out var fill,out int count)
                && count==1 && edges.Length>0 && fill.Length>0,"invalid live section");
            return (edges,fill);
        }

        static void CheckMap(Scene scene, Vector2[] edges, Vector2[] fill)
        {
            var view=Active<TacticalMapView>(scene);
            var map=view.GeographyData;
            Need(map && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(scene.path) &&
                 AssetDatabase.GetAssetPath(map)==MapPath(scene) && map.ObstacleCount==1 &&
                 map.SectionAltitude==Altitude && map.HasBakedTerrainSection,"invalid isolated map binding");
            var data=new SerializedObject(map);
            CheckPoints(data.FindProperty("terrainEdges"),edges);
            CheckPoints(data.FindProperty("terrainFill"),fill);
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            Need(player && player.gameObject.activeInHierarchy,"missing active player");
            var cheats=new SerializedObject(player.GetComponent<MissionCheats>());
            Need(cheats.FindProperty("skipTakeoff").boolValue && cheats.FindProperty("tripleSpeed").boolValue &&
                 cheats.FindProperty("infiniteAfterburner").boolValue && !cheats.FindProperty("noClip").boolValue &&
                 Active<M01Massif02Review>(scene).Matches(new Vector2(1260f,100f),0),"review settings changed");
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(
                scene,Active<Mission01LaunchSequence>(scene).OperationBounds,fill,view);
        }

        static void CheckPoints(SerializedProperty property,Vector2[] points)
        {
            Need(property!=null && property.arraySize==points.Length,"saved section size mismatch");
            for(int i=0;i<points.Length;i++)
                Need(property.GetArrayElementAtIndex(i).vector2Value.Equals(points[i]),"saved section mismatch");
        }

        static void CheckBurial(Export data,BakedGroundSurface ground)
        {
            int half=data.vertices.Length/2;
            for(int i=0;i<data.rim.Length;i++)
            {
                int a=data.rim[i], b=data.rim[(i+1)%data.rim.Length];
                Buried(data.vertices[a+half],data.vertices[b+half]);
                if(data.vertices[a].y<=-54.9f && data.vertices[b].y<=-54.9f)
                    Buried(data.vertices[a],data.vertices[b]);
            }
            void Buried(Vector3 a,Vector3 b)
            {
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/5));
                for(int j=0;j<=steps;j++)
                {
                    Vector3 p=Vector3.Lerp(a,b,j/(float)steps);
                    Need(ground.TrySample(p,out float y,out _,out _) && y-p.y>2,"burial failed at "+p);
                }
            }
        }

        static void Match(Mesh mesh,Export data) =>
            Need(mesh.vertices.SequenceEqual(Flat(data)) && mesh.uv.SequenceEqual(data.cornerUV) &&
                 mesh.subMeshCount==1 &&
                 mesh.GetTriangles(0).SequenceEqual(Enumerable.Range(0,mesh.vertexCount)),
                 "native mesh does not match the saved export");

        // Orthographic framing is invariant under translation along the optical axis.
        // Expand depth range only in the new scene, never the shared camera settings.
        static void ExtendCrownCamera(Scene scene,Mesh mesh)
        {
            var follow=Active<ArcadeCameraFollow>(scene);
            var camera=follow.GetComponent<Camera>();
            var so=new SerializedObject(follow);
            float pitch=so.FindProperty("pitch").floatValue;
            float yaw=so.FindProperty("yaw").floatValue;
            float size=so.FindProperty("orthographicSize").floatValue;
            var rotation=Quaternion.Euler(pitch,yaw,0);
            var forward=rotation*Vector3.forward;
            float down=-forward.y;
            float upY=Mathf.Abs((rotation*Vector3.up).y);
            Need(camera && camera.orthographic && down>.1f && size>0f,"unexpected review camera");
            var player=new SerializedObject(Active<TacticalMapView>(scene)).FindProperty("player").objectReferenceValue as Transform;
            Need(player,"missing review aircraft");
            // Same height convention as ArcadeCameraFollow.Initialize; leave pose
            // projection unchanged and include margin for either flight heading.
            float height=Mathf.Max(20f,camera.transform.position.y-player.position.y);
            float required=mesh.bounds.max.y-Altitude+size*upY+(camera.nearClipPlane+18f)*down;
            float extra=Mathf.Max(0f,required-height)/down;
            camera.transform.position-=forward*extra;
            camera.farClipPlane=Mathf.Max(camera.farClipPlane+extra,
                (Mathf.Max(height,required)+Altitude-mesh.bounds.min.y+size*upY)/down+20f);
            Debug.Log($"POLISH02 camera depth: +{extra:F1}u; fixed pitch/yaw/size retained");
        }

        static void Install(int variant,Export source,Vector2[] baselineEdges,Vector2[] baselineFill)
        {
            string sourcePath=variant==Polish02 ? ScenePath(Polish01) : variant==Polish01 ? ScenePath(2) : Source;
            string path=ScenePath(variant), target=MeshPath(variant);
            Need(new[]{path,target}.All(p=>!File.Exists(p) && !File.Exists(p+".meta")),
                 "study already exists or partial outputs are present: "+path);
            var data=Read(ExportPath(variant));
            CompareExports(source,data,variant==Polish02);
            Mesh mesh=null;
            string mapPath=null;
            bool sceneCreated=false, mapOwned=false, artCreated=false;
            try
            {
                Need(AssetDatabase.CopyAsset(sourcePath,path),"could not copy saved source scene");
                sceneCreated=true;
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                mapPath=MapPath(scene);
                Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"),"map path is occupied");
                mapOwned=true;
                var ground=Active<MissionGroundSurface>(scene).Data;
                Need(ground && ground.IsValid,"missing F ground");
                CheckBurial(data,ground);
                mesh=Build(data,variant);
                var filter=Filter(scene);
                filter.sharedMesh=mesh;
                new Wall02MeshSculpt(filter,filter.transform).Validate(mesh.name);
                if(variant==Polish02) ExtendCrownCamera(scene,mesh);
                var (edges,fill)=Section(scene);
                Need(edges.SequenceEqual(baselineEdges) && fill.SequenceEqual(baselineFill),
                     "live section differs from saved source");
                if(!AssetDatabase.IsValidFolder(Art))
                {
                    artCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifEast02D"));
                    Need(artCreated,"could not create isolated art folder");
                }
                AssetDatabase.CreateAsset(mesh,target);
                AssetDatabase.SaveAssetIfDirty(mesh);
                Active<M01ChunkLayoutCorrect02Review>(scene).SetLayoutLabel($"M01 / MASSIF_EAST02{VariantName(variant)}");
                EditorSceneManager.MarkSceneDirty(scene);
                var view=Active<TacticalMapView>(scene);
                MissionAutoMap.Refresh(view,true);
                Need(EditorSceneManager.SaveScene(scene),"could not save isolated scene");
                MissionAutoMap.Refresh(view,true);
                Need(!scene.isDirty,"map refresh left the scene dirty");
                EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=sourcePath)
                    EditorSceneManager.OpenScene(sourcePath,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(path)) AssetDatabase.DeleteAsset(path);
                if(mapOwned && File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                if(AssetDatabase.GetAssetPath(mesh)==target) AssetDatabase.DeleteAsset(target);
                if(artCreated) AssetDatabase.DeleteAsset(Art);
                if(mesh && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
                throw;
            }
        }

        [MenuItem(Menu+"Install all from saved B")]
        public static void InstallAll()
        {
            var scene=Clean();
            Need(scene.path==Source,"open the saved B source first");
            var filter=Filter(scene);
            Need(AssetDatabase.GetAssetPath(filter.sharedMesh)==SourceMesh,"unexpected source asset");
            var source=Read(SourceExport);
            Match(filter.sharedMesh,source);
            var (edges,fill)=Section(scene);
            CheckMap(scene,edges,fill);
            for(int i=1;i<=3;i++)
            {
                if(File.Exists(ScenePath(i)))
                {
                    Open(i);
                    VerifySaved();
                }
                else Install(i,source,edges,fill);
                EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
            }
        }

        static void Open(int variant)
        {
            Clean();
            string path=ScenePath(variant);
            Need(File.Exists(path),"install the study first");
            EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
        }

        [MenuItem(Menu+"Open D1")] public static void OpenD1()=>Open(1);
        [MenuItem(Menu+"Open D2")] public static void OpenD2()=>Open(2);
        [MenuItem(Menu+"Open D3")] public static void OpenD3()=>Open(3);
        [MenuItem(Menu+"Open D2 POLISH01")] public static void OpenPolish01()=>Open(Polish01);
        [MenuItem(Menu+"Open D2 POLISH02")] public static void OpenPolish02()=>Open(Polish02);

        [MenuItem(Menu+"Install D2 POLISH01 from saved D2")]
        public static void InstallPolish01()
        {
            var scene=Clean();
            Need(scene.path==ScenePath(2),"open the saved D2 source first");
            var filter=Filter(scene);
            Need(AssetDatabase.GetAssetPath(filter.sharedMesh)==MeshPath(2),"unexpected D2 source mesh");
            var source=Read(ExportPath(2));
            Match(filter.sharedMesh,source);
            CompareExports(Read(SourceExport),source);
            var (edges,fill)=Section(scene);
            CheckMap(scene,edges,fill);
            if(File.Exists(ScenePath(Polish01)))
            {
                OpenPolish01();
                VerifySaved();
                var (targetEdges,targetFill)=Section(SceneManager.GetActiveScene());
                Need(targetEdges.SequenceEqual(edges) && targetFill.SequenceEqual(fill),"POLISH01 differs from D2 section");
            }
            else Install(Polish01,source,edges,fill);
            Debug.Log("D2_POLISH01 installed/verified; visual acceptance pending");
        }

        [MenuItem(Menu+"Install D2 POLISH02 from saved POLISH01")]
        public static void InstallPolish02()
        {
            var scene=Clean();
            Need(scene.path==ScenePath(Polish01),"open saved POLISH01 first");
            VerifySaved();
            var source=Read(ExportPath(Polish01));
            var (edges,fill)=Section(scene);
            if(File.Exists(ScenePath(Polish02)))
            {
                OpenPolish02();
                VerifySaved();
                var (targetEdges,targetFill)=Section(SceneManager.GetActiveScene());
                Need(targetEdges.SequenceEqual(edges) && targetFill.SequenceEqual(fill),"POLISH02 differs from POLISH01 section");
            }
            else Install(Polish02,source,edges,fill);
            Debug.Log("D2_POLISH02 installed/verified; visual acceptance pending");
        }

        [MenuItem(Menu+"Verify current study")]
        public static void VerifySaved()
        {
            var scene=Clean();
            int variant=Enumerable.Range(1,5).Single(i=>scene.path==ScenePath(i));
            var mesh=Filter(scene);
            Need(AssetDatabase.GetAssetPath(mesh.sharedMesh)==MeshPath(variant),"wrong isolated mesh");
            var data=Read(ExportPath(variant));
            string parent=variant==Polish02 ? ExportPath(Polish01) : variant==Polish01 ? ExportPath(2) : SourceExport;
            CompareExports(Read(parent),data,variant==Polish02);
            Match(mesh.sharedMesh,data);
            new Wall02MeshSculpt(mesh,mesh.transform).Validate(mesh.sharedMesh.name);
            var (edges,fill)=Section(scene);
            CheckMap(scene,edges,fill);
        }
    }
}

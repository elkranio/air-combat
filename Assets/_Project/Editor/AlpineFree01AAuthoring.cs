using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirCombat
{
    // Art-only study: clone the approved green flight rig, never the old massif.
    public static class AlpineFree01AAuthoring
    {
        const string Base="Assets/_Project/";
        const string Source=Base+"Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity";
        const string Study=AlpineFree01AReview.ScenePath;
        const string Art=Base+"Art/Environment/AlpineFree01A";
        const string MeshPath=Art+"/Alpine01A.asset";
        const string Export="Resources/Blender/ALPINE_FREE01A/Alpine01A.bin";
        const string Menu="Air Combat/Authoring/ALPINE_FREE01A/";
        const int Triangles=78408;
        static void Need(bool condition,string message)
        { if(!condition)throw new InvalidOperationException("ALPINE_FREE01A: "+message); }
        static Scene Clean()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&
                SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&!string.IsNullOrEmpty(s.path)&&
                PrefabStageUtility.GetCurrentPrefabStage()==null,"open one clean saved scene in idle Edit Mode");
            return s;
        }
        static T One<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static Vector3 ReadVector(BinaryReader r)
        {
            var v=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            Need(Finite(v.x)&&Finite(v.y)&&Finite(v.z),"nonfinite export");return v;
        }
        static Mesh Build()
        {
            Need(File.Exists(Export),"run python Tools/Blender/ALPINE_FREE01A/generate.py first");
            var vertices=new Vector3[Triangles*3];var normals=new Vector3[vertices.Length];
            var slots=new[]{new List<int>(),new List<int>(),new List<int>()};
            using(var r=new BinaryReader(File.OpenRead(Export)))
            {
                Need(r.ReadByte()==65&&r.ReadByte()==76&&r.ReadByte()==80&&r.ReadByte()==49,"bad export signature");
                Need(r.ReadInt32()==Triangles && r.BaseStream.Length==8L+49L*Triangles,"bad export size");
                for(int i=0;i<Triangles;i++)
                {
                    int slot=r.ReadByte();Need(slot<3,"invalid material slot");
                    for(int j=0;j<3;j++)vertices[3*i+j]=ReadVector(r);
                    Vector3 n=ReadVector(r);
                    Vector3 a=vertices[3*i],b=vertices[3*i+1],c=vertices[3*i+2];
                    Need(Vector3.Cross(b-a,c-a).y>0f&&n.y>0f&&Mathf.Abs(n.sqrMagnitude-1f)<.001f,"invalid upward triangle");
                    for(int j=0;j<3;j++){normals[3*i+j]=n;slots[slot].Add(3*i+j);}
                }
            }
            var m=new Mesh{name="ALPINE_FREE01A / dense faceted terrain",indexFormat=IndexFormat.UInt32};
            m.vertices=vertices;m.normals=normals;m.subMeshCount=3;
            for(int i=0;i<3;i++)m.SetTriangles(slots[i],i,false);
            m.RecalculateBounds();
            Need(m.bounds.size.x>=999.9f&&m.bounds.size.z>=999.9f&&m.bounds.min.y<=-11.99f&&m.bounds.max.y>190f,"unexpected terrain bounds");
            return m;
        }
        static Material MakeMaterial(Shader shader,string name,Color color)
        {
            var m=new Material(shader){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);m.SetFloat("_Metallic",0f);
            AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        [MenuItem(Menu+"Install or open")]
        public static void Install()
        {
            string previous=Clean().path;
            if(File.Exists(Study)){Open();VerifySaved();return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"accepted green flight source missing");
            Need(!File.Exists(Study+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial outputs; inspect before retry");
            Need(!EditorBuildSettings.scenes.Any(x=>x.path==Study),"review scene must not be in build");
            var shader=Shader.Find("Universal Render Pipeline/Lit");Need(shader,"URP Lit missing");
            Mesh mesh=null;bool copied=false,folder=false,saved=false;
            try
            {
                // Scene opening can unload unreferenced native Unity objects.
                // Persist all new art before changing scenes, then reload by path.
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","AlpineFree01A")),"art folder creation failed");folder=true;
                mesh=Build();
                AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);
                MakeMaterial(shader,"AlpineGrass",new Color(.44f,.56f,.31f));
                MakeMaterial(shader,"AlpineRock",new Color(.43f,.45f,.46f));
                MakeMaterial(shader,"AlpineSnow",new Color(.88f,.90f,.88f));
                AssetDatabase.SaveAssets();
                Need(AssetDatabase.CopyAsset(Source,Study),"copy failed");copied=true;
                var scene=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                // Remove only these exact source-study roots, in the new scene.
                var retired=new[]{"RIDGE / Accepted 09A","RIDGE / Exact radar snapshot","RIDGE / Collision probes"}
                    .Select(name=>roots.Single(r=>r && r.name==name)).ToArray();
                foreach(var rootToRemove in retired)Object.DestroyImmediate(rootToRemove);
                Need(!scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Any(),"old obstacles remain");
                var ground=scene.GetRootGameObjects().Single(r=>r.name=="RIDGE08 / Saved M01 F ground excerpt");
                Need(ground.activeInHierarchy&&ground.GetComponentsInChildren<MeshRenderer>().Length>0,"F ground missing");
                var player=One<JetAssembly>(scene);var rig=One<CombatCameraRig>(scene);var camera=One<ArcadeCameraFollow>(scene);
                var session=One<FlightSession>(scene);var hud=One<CombatHud>(scene);
                var wall=One<Wall01Flight>(scene);Object.DestroyImmediate(wall);
                Need(player.IsConfigured&&camera.gameObject==rig.gameObject,"unexpected flight rig");
                var cheats=player.GetComponent<MissionCheats>();Need(cheats&&cheats.enabled,"missing existing review cheats");
                var so=new SerializedObject(cheats);
                foreach(string key in new[]{"noClip","infiniteAfterburner","invulnerable"})
                {var p=so.FindProperty(key);Need(p!=null,"missing cheat "+key);p.boolValue=true;}
                so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                var offset=rig.transform.position-player.transform.position;
                player.transform.SetPositionAndRotation(AlpineFree01AReview.Spawn,AlpineFree01AReview.SpawnRotation);
                rig.transform.position=player.transform.position+offset;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,1500f);session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                session.gameObject.name="ALPINE_FREE01A / flight session";EditorUtility.SetDirty(session);
                var review=session.gameObject.AddComponent<AlpineFree01AReview>();review.Configure(player.transform,camera);
                mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
                var mats=new[]{"AlpineGrass","AlpineRock","AlpineSnow"}
                    .Select(name=>AssetDatabase.LoadAssetAtPath<Material>(Art+"/"+name+".mat")).ToArray();
                Need(mesh && mats.All(m=>m),"persistent study art failed to reload");
                var root=new GameObject("ALPINE_FREE01A / mountain district");root.transform.position=AlpineFree01AReview.Center;
                var filter=root.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterials=mats;renderer.receiveShadows=true;
                renderer.shadowCastingMode=ShadowCastingMode.On;
                // No obstacle component, MeshCollider, map or collision bakes in this visual trial.
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene),"could not save isolated study");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();saved=true;
                Selection.activeGameObject=SceneManager.GetActiveScene().GetRootGameObjects().Single(r=>r.name=="ALPINE_FREE01A / mountain district");
                Debug.Log("ALPINE_FREE01A installed: 78,408 triangles; original flight camera; F ground and Daylight Clear; art-only, no collision/map. F1–F6 review views; Q pause.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied&&File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                    if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
                }
                throw;
            }
        }
        [MenuItem(Menu+"Open saved study")]
        public static void Open(){Clean();Need(File.Exists(Study),"install first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);}
        [MenuItem(Menu+"Verify saved study")]
        public static void VerifySaved()
        {
            var s=Clean();Need(s.path==Study,"wrong scene");
            var root=s.GetRootGameObjects().Single(r=>r.name=="ALPINE_FREE01A / mountain district");
            var mesh=root.GetComponent<MeshFilter>().sharedMesh;
            Need(mesh&&AssetDatabase.GetAssetPath(mesh)==MeshPath&&mesh.vertexCount==Triangles*3&&mesh.subMeshCount==3&&
                Enumerable.Range(0,3).Sum(i=>(long)mesh.GetIndexCount(i))==Triangles*3L,"invalid saved mesh");
            Need(!root.GetComponentsInChildren<Collider>(true).Any()&&!s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Any(),"art-only study has collision or radar obstacles");
            Need(One<AlpineFree01AReview>(s)&&One<ArcadeCameraFollow>(s)&&One<FlightSession>(s),"missing flight/review binding");
        }
    }
}

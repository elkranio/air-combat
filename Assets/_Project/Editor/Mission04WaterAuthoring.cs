using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace AirCombat
{
    internal static class Mission04WaterAuthoring
    {
        const string Root = "Assets/_Project/";
        const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        const string Folder = Root + "Art/Environment/Mission04_BridgeOperation";
        const int Rows = 400;
        const float Extent = 2000f;
        const float WaterY = -14f;

        [MenuItem("Air Combat/Missions/M04 - Create Water Foundation")]
        static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath) || AssetDatabase.IsValidFolder(Folder) || Directory.Exists(Folder))
            { Debug.LogError("M04 already exists; open it, never regenerate."); return; }
            try
            {
                var jet = Load("Prefabs/Aircraft/PlayerLynx_Combat.prefab");
                var camera = Load("Prefabs/Camera/ArcadeCameraRig.prefab");
                var hud = Load("Prefabs/UI/CombatHUD.prefab");
                var light = Load("Prefabs/Environment/CombatLightingRig.prefab");
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                var water = Shader.Find("AirCombat/StylizedRiver");
                if (lit == null || water == null || !water.isSupported || jet.GetComponent<JetAssembly>() == null ||
                    camera.GetComponent<CombatCameraRig>() == null || hud.GetComponent<CombatHud>() == null)
                    throw new InvalidOperationException("M04: missing shared components or shader.");
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.CreateFolder(Root + "Art/Environment", "Mission04_BridgeOperation");
                var grass = Mat(lit,"Meadow",new Color32(117,134,90,255));
                var grass2 = Mat(lit,"Meadow variation",new Color32(126,140,95,255));
                var bank = Mat(lit,"Bank",new Color32(139,132,100,255));
                var river = new Material(water) { name = "River" };
                AssetDatabase.CreateAsset(river,Folder+"/River.mat");
                BuildLand(-1,grass,grass2,bank); BuildLand(1,grass,grass2,bank); BuildWater(river);
                Place(light,scene,"M04 / daylight");
                var player = Place(jet,scene,"PlayerLynx_Combat");
                player.transform.SetPositionAndRotation(new Vector3(-300,78,-140),Quaternion.Euler(0,65,0));
                var rig = Place(camera,scene,"M04 / combat camera").GetComponent<CombatCameraRig>();
                rig.transform.position = player.transform.position + new Vector3(0,166,-190);
                var combatHud = Place(hud,scene,"M04 / combat HUD").GetComponent<CombatHud>();
                var session = new GameObject("M04 / water flight trial").AddComponent<FlightSession>();
                session.Configure(player.GetComponent<JetAssembly>(),rig,1500f);
                session.ConfigureHud(combatHud,Array.Empty<RadarAirContact>());
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("M04 save failed.");
                Selection.activeGameObject = player;
                Debug.Log("M04 WATER01 created. Airborne Y78; WASD, R reset. Visual trial only.");
            }
            catch (Exception ex) { Debug.LogException(ex); Debug.LogError("M04 stopped; inspect partial new assets. No regeneration."); }
        }
        [MenuItem("Air Combat/Missions/M04 - Apply WATER02")]
        static void Upgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("Open existing M04 first."); return; }
            var names = new[] { "West bank", "East bank", "River surface" };
            var roots = scene.GetRootGameObjects();
            foreach (var name in names)
            {
                var go = Array.Find(roots, g => g.name == name);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/" + name + ".asset");
                if (go == null || mesh == null || go.GetComponent<MeshFilter>()?.sharedMesh != mesh ||
                    go.GetComponent<MeshRenderer>() == null)
                { Debug.LogError("WATER02 missing expected mesh: " + name); return; }
            }
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Meadow.mat");
            var grass2 = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Meadow variation.mat");
            var bank = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Bank.mat");
            var river = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/River.mat");
            if (!grass || !grass2 || !bank || !river || !river.shader.isSupported)
            { Debug.LogError("WATER02 missing materials or shader."); return; }
            Undo.RecordObject(bank, "WATER02 bank palette");
            bank.SetColor("_BaseColor", new Color32(105,100,81,255));
            EditorUtility.SetDirty(bank);
            Undo.RecordObject(river, "WATER02 water palette");
            river.SetColor("_DeepColor", new Color(.085f,.25f,.31f,1));
            river.SetColor("_ShallowColor", new Color(.20f,.39f,.37f,1));
            river.SetFloat("_RippleStrength", .65f);
            EditorUtility.SetDirty(river);
            BuildLand(-1,grass,grass2,bank); BuildLand(1,grass,grass2,bank); BuildWater(river);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("WATER02 applied to existing M04. Play and inspect banks and moving sunlight.");
        }
        static float Center(float z) => 95f*Mathf.Sin(z*.0017f)+38f*Mathf.Sin(z*.0041f);
        static float HalfWidth(float z) => 115f+22f*Mathf.Sin(z*.0023f+1f)+9f*Mathf.Sin(z*.017f)+3f*Mathf.Sin(z*.061f);
        static float Z(int row) => Mathf.Lerp(-Extent,Extent,row/(float)Rows);
        static float Edge(float z,int side) => Center(z)+side*HalfWidth(z);
        static void BuildLand(int side,Material grass,Material grass2,Material bank)
        {
            const int columns=48;
            var v=new List<Vector3>(); var uv=new List<Vector2>();
            var tris=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int r=0;r<=Rows;r++) for(int c=0;c<=columns;c++)
            {
                float z=Z(r), edge=Edge(z,side);
                float rough = Mathf.PerlinNoise(z*.027f+side*7f, 19f);
                float slope = Mathf.Lerp(12f,34f,rough);
                float x = c==0 ? Center(z) : c==1 ? edge-side*14f : c==2 ? edge :
                    c==3 ? edge+side*slope*.35f : c==4 ? edge+side*slope :
                    Mathf.Lerp(edge+side*slope,side*Extent,(c-4f)/(columns-4f));
                float y = c==0 ? -34f : c==1 ? -23f : c==2 ? WaterY :
                    c==3 ? -9f+rough*5f : c==4 ? 1f+rough*5f :
                    2f+12f*Mathf.PerlinNoise(x*.003f+12,z*.003f+9);
                v.Add(new Vector3(x,y,z)); uv.Add(Vector2.zero);
            }
            for(int r=0;r<Rows;r++) for(int c=0;c<columns;c++)
            {
                int a=r*(columns+1)+c,b=a+1,d=a+columns+1,e=d+1;
                int band=c<3 || (c==3 && Mathf.PerlinNoise(v[a].z*.025f+side*3f,9f)>.53f)?2:(Mathf.PerlinNoise(v[a].x*.009f+8,v[a].z*.009f+5)>.54f?1:0);
                Quad(tris[band],a,b,d,e,side<0);
            }
            MeshObject(side<0?"West bank":"East bank",v,uv,tris,new[]{grass,grass2,bank});
        }
        static void BuildWater(Material mat)
        {
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
            const int columns=40;
            for(int r=0;r<=Rows;r++) for(int c=0;c<=columns;c++)
            {
                float z=Z(r), u=c/(float)columns;
                v.Add(new Vector3(Mathf.Lerp(Edge(z,-1)-2f,Edge(z,1)+2f,u),WaterY,z));
                uv.Add(new Vector2(u,r/(float)Rows));
                if(r<Rows && c<columns) { int a=r*(columns+1)+c; Quad(t,a,a+1,a+columns+1,a+columns+2,false); }
            }
            MeshObject("River surface",v,uv,new[]{t},new[]{mat});
        }
        static void Quad(List<int> t,int a,int b,int c,int d,bool reverse)
        { if(reverse) t.AddRange(new[]{a,b,c,b,d,c}); else t.AddRange(new[]{a,c,b,b,c,d}); }
        static void MeshObject(string name,List<Vector3> v,List<Vector2> uv,List<int>[] tris,Material[] mats)
        {
            var mesh=new Mesh {name=name,indexFormat=IndexFormat.UInt32}; mesh.SetVertices(v); mesh.SetUVs(0,uv);
            mesh.subMeshCount=tris.Length; for(int i=0;i<tris.Length;i++) mesh.SetTriangles(tris[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (name == "River surface") { var bounds=mesh.bounds; bounds.Expand(new Vector3(0,4,0)); mesh.bounds=bounds; }
            string path=Folder+"/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                Undo.RecordObject(existing,"WATER02 mesh");
                EditorUtility.CopySerialized(mesh,existing); UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                var go=Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),g=>g.name==name);
                var renderer=go.GetComponent<MeshRenderer>(); Undo.RecordObject(renderer,"WATER02 shadows");
                renderer.shadowCastingMode=name=="River surface"?ShadowCastingMode.Off:ShadowCastingMode.On;
                return;
            }
            AssetDatabase.CreateAsset(mesh,path);
            var created=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); created.GetComponent<MeshFilter>().sharedMesh=mesh;
            var mr=created.GetComponent<MeshRenderer>(); mr.sharedMaterials=mats;
            mr.shadowCastingMode=name=="River surface"?ShadowCastingMode.Off:ShadowCastingMode.On;
        }
        static Material Mat(Shader shader,string name,Color color)
        { var m=new Material(shader){name=name}; m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",0); AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat"); return m; }
        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Root+path) ?? throw new InvalidOperationException("Missing "+path);
        static GameObject Place(GameObject prefab,Scene scene,string name)
        { var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene); go.name=name; return go; }
    }
}

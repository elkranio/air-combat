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
        const int Rows = 160;
        const float Extent = 2000f;
        const float WaterY = -4f;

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
        static float Center(float z) => 95f*Mathf.Sin(z*.0017f)+38f*Mathf.Sin(z*.0041f);
        static float HalfWidth(float z) => 115f+22f*Mathf.Sin(z*.0023f+1f)+7f*Mathf.Sin(z*.017f);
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
                float x=c==0?edge-side*12f:c==1?edge:c==2?edge+side*22f:
                    Mathf.Lerp(edge+side*22f,side*Extent,(c-2f)/(columns-2f));
                float y=c==0?-12f:c==1?WaterY:c==2?0f:
                    Mathf.SmoothStep(0,1,(c-2f)/5f)*8f*Mathf.PerlinNoise(x*.003f+12,z*.003f+9);
                v.Add(new Vector3(x,y,z)); uv.Add(Vector2.zero);
            }
            for(int r=0;r<Rows;r++) for(int c=0;c<columns;c++)
            {
                int a=r*(columns+1)+c,b=a+1,d=a+columns+1,e=d+1;
                int band=c<2?2:(Mathf.PerlinNoise(v[a].x*.009f+8,v[a].z*.009f+5)>.54f?1:0);
                Quad(tris[band],a,b,d,e,side<0);
            }
            MeshObject(side<0?"West bank":"East bank",v,uv,tris,new[]{grass,grass2,bank});
        }
        static void BuildWater(Material mat)
        {
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
            for(int r=0;r<=Rows;r++)
            {
                float z=Z(r);
                v.Add(new Vector3(Edge(z,-1)-.15f,WaterY,z)); uv.Add(new Vector2(0,r/(float)Rows));
                v.Add(new Vector3(Edge(z,1)+.15f,WaterY,z)); uv.Add(new Vector2(1,r/(float)Rows));
                if(r<Rows) Quad(t,r*2,r*2+1,r*2+2,r*2+3,false);
            }
            MeshObject("River surface",v,uv,new[]{t},new[]{mat});
        }
        static void Quad(List<int> t,int a,int b,int c,int d,bool reverse)
        { if(reverse) t.AddRange(new[]{a,b,c,b,d,c}); else t.AddRange(new[]{a,c,b,b,c,d}); }
        static void MeshObject(string name,List<Vector3> v,List<Vector2> uv,List<int>[] tris,Material[] mats)
        {
            var mesh=new Mesh {name=name,indexFormat=IndexFormat.UInt32}; mesh.SetVertices(v); mesh.SetUVs(0,uv);
            mesh.subMeshCount=tris.Length; for(int i=0;i<tris.Length;i++) mesh.SetTriangles(tris[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.GetComponent<MeshRenderer>(); renderer.sharedMaterials=mats; renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static Material Mat(Shader shader,string name,Color color)
        { var m=new Material(shader){name=name}; m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",0); AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat"); return m; }
        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Root+path) ?? throw new InvalidOperationException("Missing "+path);
        static GameObject Place(GameObject prefab,Scene scene,string name)
        { var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene); go.name=name; return go; }
    }
}

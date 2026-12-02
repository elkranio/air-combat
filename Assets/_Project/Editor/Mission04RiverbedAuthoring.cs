using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
namespace AirCombat
{
    internal static class Mission04RiverbedAuthoring
    {
        const string Root="Assets/_Project/";
        const string Folder=Root+"Art/Environment/Mission04_BridgeOperation/";
        [MenuItem("Air Combat/Missions/M04 - Replace Environment WATER04")]
        static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=Root+"Scenes/Mission04_BridgeOperation.unity") { Debug.LogError("Open M04 first."); return; }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"M04_Riverbed.fbx");
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!model || !lit) { Debug.LogError("Generate and import riverbed first."); return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var old=scene.GetRootGameObjects();
            foreach(var g in old) if(g.name=="M04 Riverbed" || g.name=="M04 Water04") { Debug.LogError("WATER04 already installed."); return; }
            var terrain=(GameObject)PrefabUtility.InstantiatePrefab(model,scene); terrain.name="M04 Riverbed";
            foreach(var r in terrain.GetComponentsInChildren<MeshRenderer>())
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++) mats[i]=MaterialFor(lit,mats[i] && mats[i].name.Contains("Earth")?"Earth04":"Grass04",mats[i] && mats[i].name.Contains("Earth")?new Color32(101,77,57,255):new Color32(117,134,90,255));
                r.sharedMaterials=mats; r.shadowCastingMode=ShadowCastingMode.On;
            }
            var water=GameObject.CreatePrimitive(PrimitiveType.Plane); water.name="M04 Water04";
            UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.position=new Vector3(0,-16,0); water.transform.localScale=new Vector3(400,1,400);
            var wr=water.GetComponent<MeshRenderer>(); wr.sharedMaterial=MaterialFor(lit,"Water04",new Color32(48,108,130,255)); wr.shadowCastingMode=ShadowCastingMode.Off;
            foreach(var g in old) if(Array.IndexOf(new[]{"West bank","East bank","River surface","River bed","Riverbed","M04 Coast Study"},g.name)>=0) UnityEngine.Object.DestroyImmediate(g);
            EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) { Debug.LogError("Save failed; old assets retained."); return; }
            // Delete only known obsolete M04 assets, and only if no other scene/prefab references them.
            foreach(var guid in AssetDatabase.FindAssets("",new[]{Folder.TrimEnd('/')}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid); var name=System.IO.Path.GetFileName(path);
                if(!(name.StartsWith("Coast_") || Array.IndexOf(new[]{"M04_Coast_Study.fbx","West bank.asset","East bank.asset","River surface.asset","River bed.asset","Riverbed.asset","Meadow.mat","Meadow variation.mat","Bank.mat","River.mat"},name)>=0)) continue;
                bool used=false;
                foreach(var asset in AssetDatabase.GetAllAssetPaths()) if(asset.StartsWith("Assets/") && (asset.EndsWith(".unity") || asset.EndsWith(".prefab")) && Array.IndexOf(AssetDatabase.GetDependencies(asset,true),path)>=0) { used=true; break; }
                if(!used) AssetDatabase.DeleteAsset(path); else Debug.LogWarning("Retained referenced asset: "+path);
            }
            AssetDatabase.SaveAssets(); Selection.activeGameObject=terrain;
        }
        static Material MaterialFor(Shader shader,string name,Color color)
        {
            var path=Folder+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
            m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",0); EditorUtility.SetDirty(m); return m;
        }
    }
}

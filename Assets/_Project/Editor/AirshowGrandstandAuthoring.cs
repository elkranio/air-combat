using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // AS01: bake a reusable asset, then add one instance to the existing lab.
    // No automatic scene save and no writes to the course implementation.
    internal static class AirshowGrandstandAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AirshowSandbox.unity";
        private const string Folder = "Assets/_Project/Art/Environment/Airshow/AS01";
        private const string PrefabPath = "Assets/_Project/Prefabs/Environment/AS01_Grandstand.prefab";
        private static readonly string[] StructureNames = { "Concrete", "Steel", "Navy", "Orange", "Seats", "Canopy", "Rail" };
        private static readonly Color32[] StructureColors = {
            new Color32(155,164,168,255), new Color32(55,69,80,255), new Color32(40,74,108,255),
            new Color32(238,145,52,255), new Color32(81,127,148,255), new Color32(225,229,224,255), new Color32(178,192,198,255) };
        private static readonly Color32[] CrowdColors = {
            new Color32(44,91,143,255), new Color32(232,155,64,255), new Color32(203,87,75,255),
            new Color32(221,220,201,255), new Color32(62,133,112,255), new Color32(111,107,130,255),
            new Color32(235,185,146,255), new Color32(181,128,92,255), new Color32(113,76,58,255),
            new Color32(48,64,81,255), new Color32(103,112,114,255), new Color32(49,43,42,255) };

        [MenuItem("Air Combat/Authoring/Legacy/Sandbox/Airshow Grandstand (AS01)")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            { Debug.LogError("AS01: create/open AirshowSandbox first."); return; }
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            }
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                var existing = root.GetComponentInChildren<AirshowGrandstandCrowd>(true);
                if (!existing) continue;
                Selection.activeGameObject=existing.gameObject;
                Debug.Log("AS01: grandstand already present; selected existing instance.",existing);
                return;
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab=BuildPrefab();
            if (!prefab || !prefab.GetComponent<AirshowGrandstandCrowd>())
            { Debug.LogError("AS01: missing or invalid grandstand prefab."); return; }
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            Undo.RegisterCreatedObjectUndo(instance,"Place AS01 grandstand");
            // Along the first section, on the ground, facing the flight area.
            instance.transform.SetPositionAndRotation(new Vector3(-66f,0f,-882f),Quaternion.Euler(0,90f,0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            Selection.activeGameObject=instance;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("AS01: installed. Play to see animated crowd; save scene only after review.",instance);
        }

        private static GameObject BuildPrefab()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) { Debug.LogError("AS01: URP Lit shader missing."); return null; }
            EnsureFolder(Folder);
            var structure=LoadOrCreateMesh("Structure.asset",AirshowGrandstandGeometry.BuildStructure);
            var part=LoadOrCreateMesh("SpectatorPart.asset",AirshowGrandstandGeometry.BuildSpectatorPart);
            var materials=new Material[StructureNames.Length];
            var palette=new Material[CrowdColors.Length];
            for(int i=0;i<materials.Length;i++) materials[i]=LoadOrCreateMaterial(StructureNames[i],shader,StructureColors[i],false);
            for(int i=0;i<palette.Length;i++) palette[i]=LoadOrCreateMaterial("Crowd_"+i.ToString("00"),shader,CrowdColors[i],true);
            var obj=new GameObject("AS01 / Grandstand",typeof(MeshFilter),typeof(MeshRenderer));
            try
            {
                obj.GetComponent<MeshFilter>().sharedMesh=structure;
                obj.GetComponent<MeshRenderer>().sharedMaterials=materials;
                obj.AddComponent<AirshowGrandstandCrowd>().Configure(part,palette);
                var saved=PrefabUtility.SaveAsPrefabAsset(obj,PrefabPath);
                AssetDatabase.SaveAssets();
                return saved;
            }
            finally { Object.DestroyImmediate(obj); }
        }

        private static Mesh LoadOrCreateMesh(string name,System.Func<Mesh> create)
        {
            string path=Folder+"/"+name;
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh) return mesh;
            mesh=create(); AssetDatabase.CreateAsset(mesh,path); return mesh;
        }
        private static Material LoadOrCreateMaterial(string name,Shader shader,Color color,bool instancing)
        {
            string path=Folder+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat) return mat;
            mat=new Material(shader) { name="AS01 / "+name, enableInstancing=instancing };
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.12f);
            mat.SetFloat("_Metallic",0f);
            AssetDatabase.CreateAsset(mat,path); return mat;
        }
        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            int slash=path.LastIndexOf('/');
            string parent=path.Substring(0,slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,path.Substring(slash+1));
        }
    }
}

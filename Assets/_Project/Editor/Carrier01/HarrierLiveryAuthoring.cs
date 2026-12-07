using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art only. The accepted DC07_B mesh, deck visuals and combat sandbox stay intact.
    public static class HarrierLiveryAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Aircraft = Root + "Prefabs/Aircraft/";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string Paint = Art + "DC07_VTOL/HarrierLiveries/";
        private const string ScenePath = Root + "Scenes/Sandboxes/HarrierLiverySandbox.unity";
        private const string BaseName = "DC07_B_Harrier";

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild Harrier liveries (VTOL07a)")]
        public static void Rebuild()
        {
            CheckEditor();
            Bake();
        }

        [MenuItem("Air Combat/Sandbox/Art/Carrier/Harrier livery comparison (VTOL07a)")]
        public static void OpenOrCreate()
        {
            CheckEditor();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (System.IO.File.Exists(ScenePath) || System.IO.File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("VTOL07a: refusing to overwrite an unimported scene.");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("VTOL07a: missing shared camera.");
            var lighting = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var floor = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            var original = Require<GameObject>(Aircraft + BaseName + ".prefab");
            var roles = Bake();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "VTOL07a / neutral review floor";
            ground.transform.position = new Vector3(0f, -2f, 0f);
            ground.transform.localScale = new Vector3(35f, 1f, 35f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;

            var displays = new Transform[3];
            var prefabs = new[] { original, roles[0], roles[1] };
            for (int i = 0; i < prefabs.Length; i++)
            {
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                obj.transform.SetPositionAndRotation(new Vector3((i - 1) * 24f, 0f, 0f), Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                displays[i] = obj.transform;
            }
            var cameraObject = new GameObject("VTOL07a / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            cameraObject.transform.SetPositionAndRotation(-(rotation * Vector3.forward) * 244f, rotation);
            new GameObject("VTOL07a / review controls").AddComponent<DC07VtolComparison>()
                .Configure(camera, displays, new[] { "ORIGINAL", "FIGHTER", "BOMBER" });
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("VTOL07a: comparison scene save failed.");
            Selection.activeGameObject = displays[1].gameObject;
            Debug.Log("VTOL07a: compare original, fighter and bomber. Play / F6 game scale / F7 rotate / R reset.");
        }

        private static GameObject[] Bake()
        {
            var source = Require<GameObject>(Aircraft + BaseName + ".prefab");
            var mesh = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (!mesh || !mesh.sharedMesh || !renderer)
                throw new InvalidOperationException("VTOL07a: missing original Harrier mesh or renderer.");
            var original = renderer.sharedMaterials;
            var expected = new[] { "Dark", "HullDark", "HullDark", "Hull", "Glass", "Red" };
            if (original.Length != expected.Length || mesh.sharedMesh.subMeshCount != expected.Length)
                throw new InvalidOperationException("VTOL07a: Harrier material slot count changed.");
            for (int i = 0; i < expected.Length; i++)
                if (original[i] != Require<Material>(Art + expected[i] + ".mat"))
                    throw new InvalidOperationException("VTOL07a: unexpected source material in slot " + i);
            if (!AssetDatabase.IsValidFolder(Art + "DC07_VTOL/HarrierLiveries"))
                AssetDatabase.CreateFolder(Art + "DC07_VTOL", "HarrierLiveries");
            if (!AssetDatabase.IsValidFolder(Paint.TrimEnd('/')))
                throw new InvalidOperationException("VTOL07a: cannot create livery material folder.");

            // Body tone, not just small tips, differentiates the two game roles.
            // Canopy and dark mechanical details remain identical.
            var fighter = MakePalette(original, "Fighter",
                new Color32(45, 54, 65, 255), new Color32(75, 91, 108, 255), new Color32(220, 57, 48, 255));
            var bomber = MakePalette(original, "Bomber",
                new Color32(102, 94, 83, 255), new Color32(179, 167, 146, 255), new Color32(133, 35, 44, 255));
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var result = new[] { SaveRole(source, preview, "Fighter", fighter), SaveRole(source, preview, "Bomber", bomber) };
                AssetDatabase.SaveAssets();
                Debug.Log("VTOL07a: two material-only Harrier role prefabs saved; original unchanged.");
                return result;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static Material[] MakePalette(Material[] original, string role, Color lower, Color body, Color accent)
        {
            var palette = (Material[])original.Clone();
            palette[1] = palette[2] = PaintMaterial(original[1], role + "_Lower", lower);
            palette[3] = PaintMaterial(original[3], role + "_Body", body);
            palette[5] = PaintMaterial(original[5], role + "_Accent", accent);
            return palette;
        }

        private static Material PaintMaterial(Material source, string name, Color color)
        {
            string path = Paint + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                if (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta"))
                    throw new InvalidOperationException("VTOL07a: refusing to overwrite unimported " + path);
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = source.shader;
                material.CopyPropertiesFromMaterial(source);
            }
            material.name = "Harrier_" + name;
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject SaveRole(GameObject source, Scene preview, string role, Material[] palette)
        {
            string name = BaseName + "_" + role;
            string path = Aircraft + name + ".prefab";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path) &&
                (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta")))
                throw new InvalidOperationException("VTOL07a: refusing to overwrite unimported " + path);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
            try
            {
                obj.name = name;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = palette;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
                if (!prefab) throw new InvalidOperationException("VTOL07a: prefab save failed: " + path);
                return prefab;
            }
            finally { Object.DestroyImmediate(obj); }
        }

        private static void CheckEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("VTOL07a: wait for compilation and exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("VTOL07a: save or discard dirty scenes first.");
        }

        private static T Require<T>(string path) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new InvalidOperationException("VTOL07a: missing " + path);
            return value;
        }
    }
}

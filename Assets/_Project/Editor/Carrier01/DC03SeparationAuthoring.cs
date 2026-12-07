using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Independent scenic art study. No weapon actors, simulation or mission bindings.
    public static class DC03SeparationAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC03SeparationSandbox.unity";
        private const string MotionScenePath = Root + "Scenes/Sandboxes/BulwarkSequenceSandbox.unity";
        private const string StoryPropPath = Root + "Prefabs/Environment/DC03b_StoryProp.prefab";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string AccentName = "DC03c_ScenicFragment";
        private const string AccentMeshPath = Art + AccentName + ".asset";
        private const string AccentPrefabPath = Root + "Prefabs/Environment/" + AccentName + ".prefab";

        [MenuItem("Air Combat/Sandbox/Art/Carrier/DC03c separation review")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            OpenReview(ScenePath, false);
        }

        [MenuItem("Air Combat/Sandbox/Art/Bulwark/Bulwark sequence review (C04c)")]
        public static void OpenMotionReview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("C04c.1: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("C04c.1: save or discard dirty scenes first.");
            OpenReview(MotionScenePath, true);
        }

        private static void OpenReview(string scenePath, bool motionStudy)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != scenePath)
                    EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(scenePath) || File.Exists(scenePath + ".meta"))
                throw new InvalidOperationException("DC03c: refusing to overwrite an unimported scene.");
            var prop = Require<GameObject>(StoryPropPath);
            var source = prop.GetComponent<MeshFilter>();
            var paint = prop.GetComponent<MeshRenderer>();
            if (!source || !source.sharedMesh || !source.sharedMesh.isReadable || !paint)
                throw new InvalidOperationException("DC03c: readable DC03b render data required.");
            var cameraTemplate = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!cameraTemplate) throw new InvalidOperationException("DC03c: missing production camera.");
            var lighting = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var fragment = motionStudy ? Require<GameObject>(AccentPrefabPath) : BakeFragment();
            var fragmentFilter = fragment.GetComponent<MeshFilter>();
            var fragmentRenderer = fragment.GetComponent<MeshRenderer>();
            if (!fragmentFilter || !fragmentFilter.sharedMesh || !fragmentRenderer)
                throw new InvalidOperationException("DC03c: missing accepted scenic fragment art.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting, scene);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "DC03c / sea backdrop";
            sea.transform.localScale = new Vector3(100f, 1f, 100f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.GetComponent<MeshRenderer>().sharedMaterial = seaMaterial;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cameraObject = new GameObject("DC03c / review camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(cameraTemplate);
            camera.orthographic = true;
            var stage = new GameObject("DC03c / scenic study");
            stage.transform.position = new Vector3(0f, 30f, 0f);
            var preview = stage.AddComponent<DC03SeparationPreview>();
            preview.Configure(camera, source.sharedMesh, paint.sharedMaterials,
                fragmentFilter.sharedMesh, fragmentRenderer.sharedMaterials, motionStudy);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new InvalidOperationException("DC03c: review scene save failed.");
            Selection.activeGameObject = stage;
        }

        // A blunt, faceted graphic shard for the fictional reveal. No internal geometry.
        private static GameObject BakeFragment()
        {
            var materials = new[] { Require<Material>(Art + "HullDark.mat"),
                Require<Material>(Art + "Armor.mat"), Require<Material>(Art + "Red.mat") };
            var shape = new DC11Geometry.Part(AccentName, Vector3.zero);
            var rim = DC11Geometry.Octagon(0, 0, 2.4f, 3.5f, .52f, .7f);
            var inner = DC11Geometry.Inset(rim, 0, 0, .66f, .77f);
            DC11Geometry.Belt(shape, "Dark", inner, -.65f, rim, -.27f);
            DC11Geometry.Belt(shape, "Red", rim, -.27f, rim, .06f);
            DC11Geometry.Belt(shape, "Armor", rim, .06f, inner, .66f);
            DC11Geometry.Flat(shape, "Armor", .66f, inner);
            var underside = new Vector3[inner.Length];
            for (int i = 0; i < inner.Length; i++) underside[i] = new Vector3(inner[i].x, -.65f, inner[i].y);
            shape.Polygon("Dark", Vector3.down, underside);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AccentMeshPath);
            if (!mesh) { mesh = new Mesh { name = AccentName }; AssetDatabase.CreateAsset(mesh, AccentMeshPath); }
            mesh.Clear(); mesh.name = AccentName;
            mesh.SetVertices(shape.Vertices);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(shape.Slots["Dark"], 0, false);
            mesh.SetTriangles(shape.Slots["Armor"], 1, false);
            mesh.SetTriangles(shape.Slots["Red"], 2, false);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var root = new GameObject(AccentName, typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = materials;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, AccentPrefabPath);
                if (!prefab) throw new InvalidOperationException("DC03c: fragment prefab save failed.");
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("DC03c: missing asset: " + path);
            return asset;
        }
    }
}

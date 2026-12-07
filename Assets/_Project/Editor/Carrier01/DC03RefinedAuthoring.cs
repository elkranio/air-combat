using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // DC03b: independent fictional exterior art study. No simulation or combat components.
    public static class DC03RefinedAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string Name = "DC03b_StoryProp";
        private const string MeshPath = Art + Name + ".asset";
        private const string PrefabPath = Root + "Prefabs/Environment/" + Name + ".prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC03RefinedSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Art/Carrier/DC03b story prop comparison")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("DC03b: refusing to overwrite an unimported scene.");
            var original = Require<GameObject>(Root + "Prefabs/Environment/DC03_StoryProp.prefab");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var sourceCamera = cameraPrefab.GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("DC03b: missing production camera.");
            var light = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var floor = Require<Material>(Art + "Deck.mat");
            var refined = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(light, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "DC03b / neutral floor";
            ground.transform.position = new Vector3(0, -.05f, 0);
            ground.transform.localScale = new Vector3(40, 1, 40);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
            var a = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(refined, scene);
            var cameraObject = new GameObject("DC03b / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            var review = new GameObject("DC03b / comparison controls").AddComponent<DC03RefinedPreview>();
            review.Configure(camera, a.transform, b.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(a.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(b.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC03b: scene save failed.");
            Selection.activeGameObject = b;
        }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild DC03b story prop")]
        private static void Rebuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        private static GameObject Bake()
        {
            var materials = new[] { Require<Material>(Art + "HullDark.mat"),
                Require<Material>(Art + "Armor.mat"), Require<Material>(Art + "Red.mat"),
                Require<Material>(Art + "Panel.mat"), Require<Material>(Art + "Hull.mat") };
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            void Triangle(Vector3 a, Vector3 b, Vector3 c, int ink)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-10f)
                    throw new InvalidOperationException("DC03b: degenerate art triangle.");
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles[ink].Add(i); triangles[ink].Add(i + 1); triangles[ink].Add(i + 2);
            }
            // Abstract graphic silhouette: retain DC03's overall visual envelope.
            // The ring values are arbitrary game-art coordinates, not physical specifications.
            float[] z = { -9f, -8.55f, -7.65f, -6.9f, -6.55f, -5.95f, -5.55f,
                -3.2f, -2.95f, -2.55f, .9f, 1.15f, 1.6f, 3.2f, 3.6f, 4.65f, 6.35f, 8.3f, 9f };
            float[] width = { .95f, 1.34f, 1.63f, 1.63f, 1.78f, 1.78f, 1.65f,
                1.65f, 1.81f, 1.81f, 1.81f, 1.82f, 1.82f, 1.82f, 1.75f, 1.61f, 1.26f, .63f, .32f };
            int[] inks = { 0, 3, 0, 4, 3, 0, 4, 0, 2, 1, 3, 4, 1, 3, 4, 1, 3, 0 };
            const int sides = 12;
            Vector3 Ring(int r, int k)
            {
                float a = (k + .5f) * 2f * Mathf.PI / sides;
                return new Vector3(Mathf.Cos(a) * width[r], Mathf.Sin(a) * width[r] * .83f, z[r]);
            }
            for (int r = 0; r < z.Length - 1; r++)
                for (int k = 0; k < sides; k++)
                {
                    int n = (k + 1) % sides;
                    int ink = inks[r];
                    // Contrasting longitudinal graphic panels and sparse Dominion red.
                    if (r == 9 && (k == 1 || k == 4 || k == 7 || k == 10)) ink = 4;
                    if (r == 12 && (k == 2 || k == 8)) ink = 2;
                    if (r == 6 && (k == 0 || k == 6)) ink = 3;
                    var a = Ring(r, k); var b = Ring(r, n);
                    var c = Ring(r + 1, n); var d = Ring(r + 1, k);
                    Triangle(a, b, c, ink); Triangle(a, c, d, ink);
                }
            for (int k = 1; k < sides - 1; k++)
            {
                Triangle(Ring(0, 0), Ring(0, k + 1), Ring(0, k), 0);
                Triangle(Ring(z.Length - 1, 0), Ring(z.Length - 1, k), Ring(z.Length - 1, k + 1), 0);
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!mesh) { mesh = new Mesh { name = Name }; AssetDatabase.CreateAsset(mesh, MeshPath); }
            mesh.Clear(); mesh.name = Name;
            mesh.SetVertices(vertices); mesh.subMeshCount = materials.Length;
            for (int i = 0; i < materials.Length; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var root = new GameObject(Name, typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = materials;
                var result = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (!result) throw new InvalidOperationException("DC03b: prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log($"DC03b: baked {vertices.Count / 3} decorative triangles.");
                return result;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("DC03b: missing asset: " + path);
            return asset;
        }
    }
}

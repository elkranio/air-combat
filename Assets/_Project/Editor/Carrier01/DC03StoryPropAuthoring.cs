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
    // DC03: a static fictional cinematic art prop, with no simulation or weapon components.
    public static class DC03StoryPropAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string MeshPath = Art + "DC03_StoryProp.asset";
        private const string PrefabPath = Root + "Prefabs/Environment/DC03_StoryProp.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC03VisualSandbox.unity";

        // CLEAN-04: retired scene review; model rebuilds remain available.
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
                throw new InvalidOperationException("DC03: refusing to overwrite an unimported scene.");
            var playerPrefab = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var lightPrefab = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hudPrefab = Require<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var carrier = Require<GameObject>(Root + "Prefabs/Environment/DC01_Carrier.prefab");
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var prop = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "DC03 / visual sea";
            sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.GetComponent<MeshRenderer>().sharedMaterial = seaMaterial;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(carrier, scene);
            ship.transform.SetPositionAndRotation(new Vector3(0, 0, 60), Quaternion.Euler(0, 20, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            var display = (GameObject)PrefabUtility.InstantiatePrefab(prop, scene);
            display.transform.SetPositionAndRotation(new Vector3(-26, 78, -55), Quaternion.Euler(0, 35, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(display.transform);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(new Vector3(-44, 78, -100), Quaternion.identity);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            rig.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var session = new GameObject("DC03 / flight session").AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), rig.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(hud.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>(), showWeapons: false);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC03: preview scene save failed.");
            Selection.activeGameObject = display;
        }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild DC03 story prop")]
        private static void Rebuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        // Deliberately abstract faceted exterior. No internal geometry or physical parameters.
        private static GameObject Bake()
        {
            var materials = new[] { Require<Material>(Art + "HullDark.mat"),
                Require<Material>(Art + "Armor.mat"), Require<Material>(Art + "Red.mat"),
                Require<Material>(Art + "Panel.mat") };
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles[material].Add(i); triangles[material].Add(i + 1); triangles[material].Add(i + 2);
            }
            // Graphic silhouette and paint bands in arbitrary game-art units.
            float[] z = { -9, -7.5f, -5.8f, -5.0f, 2.8f, 3.6f, 6.1f, 9.0f };
            float[] width = { .95f, 1.65f, 1.65f, 1.82f, 1.82f, 1.82f, 1.4f, .32f };
            int[] inks = { 0, 3, 0, 1, 2, 1, 3 };
            const int sides = 8;
            Vector3 Ring(int r, int k)
            {
                float a = (k + .5f) * 2f * Mathf.PI / sides;
                return new Vector3(Mathf.Cos(a) * width[r], Mathf.Sin(a) * width[r] * .83f, z[r]);
            }
            for (int r = 0; r < z.Length - 1; r++)
                for (int k = 0; k < sides; k++)
                {
                    int n = (k + 1) % sides;
                    var a = Ring(r, k); var b = Ring(r, n);
                    var c = Ring(r + 1, n); var d = Ring(r + 1, k);
                    Triangle(a, b, c, inks[r]); Triangle(a, c, d, inks[r]);
                }
            for (int k = 1; k < sides - 1; k++)
            {
                Triangle(Ring(0, 0), Ring(0, k + 1), Ring(0, k), 0);
                Triangle(Ring(z.Length - 1, 0), Ring(z.Length - 1, k), Ring(z.Length - 1, k + 1), 2);
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!mesh) { mesh = new Mesh { name = "DC03_StoryProp" }; AssetDatabase.CreateAsset(mesh, MeshPath); }
            mesh.Clear(); mesh.name = "DC03_StoryProp";
            mesh.SetVertices(vertices); mesh.subMeshCount = materials.Length;
            for (int i = 0; i < materials.Length; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var root = new GameObject("DC03_StoryProp", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = materials;
                var result = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (!result) throw new InvalidOperationException("DC03: prefab save failed.");
                AssetDatabase.SaveAssets();
                return result;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("DC03: required asset missing: " + path);
            return asset;
        }
    }
}

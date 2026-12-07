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
    // DC01: only creates the isolated art trial and its native mesh assets.
    public static class CarrierAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Editor/Carrier01/DC01Geometry.json";
        private const string Art = Root + "Art/Environment/DC01_Carrier";
        private const string Prefab = Root + "Prefabs/Environment/DC01_Carrier.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/CarrierSandbox.unity";
        [Serializable] private sealed class Paint { public string name; public int[] rgb; }
        [Serializable] private sealed class Slot { public string material; public int[] triangles; }
        [Serializable] private sealed class Part { public string name; public Vector3 pivot; public Vector3[] vertices; public Slot[] slots; }
        [Serializable] private sealed class Socket { public string name, parent; public Vector3 position; }
        [Serializable] private sealed class Model { public Paint[] palette; public Part[] assemblies; public Socket[] sockets; }

        // CLEAN-04: retired scene review; model rebuilds remain available.
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return; // Never regenerate a saved scene.
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("DC01: unimported scene or orphan meta; refusing to overwrite.");
            var playerPrefab = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var lightPrefab = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hudPrefab = Require<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            if (!playerPrefab.GetComponent<JetAssembly>() || !playerPrefab.GetComponent<FlightController>() ||
                !playerPrefab.GetComponent<PlayerWeaponTrigger>() || !cameraPrefab.GetComponent<CombatCameraRig>() ||
                !hudPrefab.GetComponent<CombatHud>())
                throw new InvalidOperationException("DC01: missing shared flight prefab components.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) prefab = Bake();
            if (!prefab.transform.Find("GroupLift") || !prefab.transform.Find("LiftLower"))
                throw new InvalidOperationException("DC01: missing lift references.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Carrier / visual sea";
            sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.GetComponent<MeshRenderer>().sharedMaterial = seaMaterial;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // Oblique pass with the normal camera and the normal flight plane.
            ship.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 20f, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(new Vector3(-35f, 78f, -175f), Quaternion.identity);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            rig.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var session = new GameObject("Carrier / flight session").AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), rig.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(hud.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>(), showWeapons: false);
            var preview = new GameObject("Carrier / lift preview").AddComponent<CarrierPreview>();
            preview.Configure(ship.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC01: sandbox save failed.");
            Selection.activeGameObject = ship;
            Debug.Log("DC01: carrier model and sandbox created. Play: fly around; F6 lift; R reset. No combat.", ship);
        }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild Carrier model (DC01)")]
        private static void RebuildFromMenu()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        private static GameObject Bake()
        {
            var data = JsonUtility.FromJson<Model>(Require<TextAsset>(Source).text);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (data == null || data.palette == null || data.assemblies == null || data.sockets == null || !shader)
                throw new InvalidOperationException("DC01: invalid geometry source or missing URP Lit.");
            EnsureFolder(Art);
            var materials = new Dictionary<string, Material>();
            foreach (var paint in data.palette)
            {
                string path = Art + "/" + paint.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.name = "DC01_" + paint.name;
                mat.shader = shader;
                Color color = new Color32((byte)paint.rgb[0], (byte)paint.rgb[1], (byte)paint.rgb[2], 255);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", paint.name == "Glass" ? .4f : .16f);
                mat.SetFloat("_Metallic", 0f);
                if (paint.name == "Light")
                { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * .7f); }
                else mat.DisableKeyword("_EMISSION");
                EditorUtility.SetDirty(mat);
                materials.Add(paint.name, mat);
            }
            var root = new GameObject("DC01_Carrier");
            try
            {
                foreach (var part in data.assemblies)
                {
                    var vertices = new List<Vector3>();
                    var indices = new int[part.slots.Length][];
                    var palette = new Material[part.slots.Length];
                    for (int i = 0; i < part.slots.Length; i++)
                    {
                        var slot = part.slots[i];
                        palette[i] = materials[slot.material];
                        indices[i] = new int[slot.triangles.Length];
                        for (int j = 0; j < slot.triangles.Length; j++)
                        {
                            indices[i][j] = vertices.Count;
                            vertices.Add(part.vertices[slot.triangles[j]]);
                        }
                    }
                    string path = Art + "/" + part.name + ".asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
                    mesh.Clear(); mesh.name = "DC01_" + part.name;
                    mesh.SetVertices(vertices);
                    mesh.subMeshCount = indices.Length;
                    for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i, false);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var child = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                    child.transform.SetParent(root.transform, false);
                    child.transform.localPosition = part.pivot;
                    child.GetComponent<MeshFilter>().sharedMesh = mesh;
                    child.GetComponent<MeshRenderer>().sharedMaterials = palette;
                }
                foreach (var socket in data.sockets)
                {
                    var parent = string.IsNullOrEmpty(socket.parent) ? root.transform : root.transform.Find(socket.parent);
                    if (!parent) throw new InvalidOperationException("DC01: missing socket parent " + socket.parent);
                    var child = new GameObject(socket.name);
                    child.transform.SetParent(parent, false);
                    child.transform.localPosition = socket.position;
                }
                var result = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                if (!result) throw new InvalidOperationException("DC01: prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("DC01: baked carrier meshes, independent lift and module pivots.", result);
                return result;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("DC01: required asset missing: " + path);
            return asset;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Isolated visual-only sandbox. No changes to campaign or CombatSandbox.
    internal static class ViperVisualAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/ViperVisualSandbox.unity";
        private const string Geometry = Root + "Editor/ViperGeometry.json";
        private const string Parent = Root + "Art/Aircraft/Dominion";
        private const string Art = Parent + "/Viper";
        private const string Prefab = Root + "Prefabs/Aircraft/Viper.prefab";
        [Serializable] private sealed class Paint { public string name; public int[] rgb; }
        [Serializable] private sealed class Part { public string name, material; public Vector3[] vertices; public int[] triangles; }
        [Serializable] private sealed class Data { public Paint[] palette; public Part[] parts; }

        [MenuItem("Air Combat/Sandbox/Viper - Build Visual Sandbox")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath) || AssetDatabase.LoadMainAssetAtPath(Prefab) || AssetDatabase.IsValidFolder(Art))
            { Debug.LogError("Viper visual assets already exist. Open the saved sandbox; do not regenerate."); return; }
            GameObject model = null;
            bool artCreated = false, prefabCreated = false;
            string previousPath = SceneManager.GetActiveScene().path;
            Scene scene = default;
            try
            {
                var lynx = Load<GameObject>(Root + "Prefabs/Aircraft/PF02_Lynx.prefab");
                var in01 = Load<GameObject>(Root + "Prefabs/Aircraft/IN01_Interceptor.prefab");
                var camera = Load<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
                var light = Load<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                var data = JsonUtility.FromJson<Data>(Load<TextAsset>(Geometry).text);
                if (!shader || !shader.isSupported || !AssetDatabase.IsValidFolder(Parent) ||
                    !camera.GetComponent<Camera>() || !camera.GetComponent<ArcadeCameraFollow>() ||
                    data == null || data.palette == null || data.parts == null || data.parts.Length == 0 ||
                    data.palette.Select(p => p.name).Distinct().Count() != data.palette.Length ||
                    data.palette.Any(p => p.rgb == null || p.rgb.Length != 3 || p.rgb.Any(c => c < 0 || c > 255)) ||
                    data.parts.Select(p => p.name).Distinct().Count() != data.parts.Length ||
                    data.parts.Any(p => p.vertices == null || p.triangles == null || p.triangles.Length == 0 ||
                        p.triangles.Length % 3 != 0 || p.triangles.Any(i => i < 0 || i >= p.vertices.Length) ||
                        !data.palette.Any(m => m.name == p.material)))
                    throw new InvalidOperationException("Viper: invalid geometry or missing shared assets.");
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.CreateFolder(Parent, "Viper"); artCreated = AssetDatabase.IsValidFolder(Art);
                if (!artCreated) throw new IOException("Could not create Viper art folder.");
                var mats = data.palette.ToDictionary(p => p.name, p => {
                    var mat = new Material(shader) { name = "Viper_" + p.name };
                    mat.SetColor("_BaseColor", new Color32((byte)p.rgb[0], (byte)p.rgb[1], (byte)p.rgb[2], 255));
                    mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", p.name == "Glass" ? .30f : .08f);
                    AssetDatabase.CreateAsset(mat, Art + "/" + mat.name + ".mat"); return mat;
                });
                model = new GameObject("Viper");
                var visual = new GameObject("Visual").transform; visual.SetParent(model.transform, false);
                foreach (var part in data.parts)
                {
                    var vertices = part.triangles.Select(i => part.vertices[i]).ToArray();
                    var mesh = new Mesh { name = "Viper_" + part.name.Replace(' ', '_'), vertices = vertices };
                    mesh.triangles = Enumerable.Range(0, vertices.Length).ToArray();
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh, Art + "/" + mesh.name + ".asset");
                    var go = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(visual, false);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    go.GetComponent<MeshRenderer>().sharedMaterial = mats[part.material];
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(model, Prefab);
                prefabCreated = AssetDatabase.LoadMainAssetAtPath(Prefab) != null;
                if (!prefab) throw new IOException("Could not save Viper prefab.");
                Object.DestroyImmediate(model); model = null;
                // Compare at identical world scale and heading, on the shared green palette.
                Place(lynx, scene, "Lynx / reference", new Vector3(-21f, 78f, 0f));
                var viper = Place(prefab, scene, "Viper / visual", new Vector3(0f, 78f, 0f));
                Place(in01, scene, "IN01 / reference", new Vector3(21f, 78f, 0f));
                var daylight = (GameObject)PrefabUtility.InstantiatePrefab(light, scene);
                daylight.name = "Shared combat daylight";
                var groundMat = new Material(shader) { name = "Viper comparison meadow" };
                groundMat.SetColor("_BaseColor", new Color32(117,134,90,255));
                groundMat.SetFloat("_Smoothness", 0f); groundMat.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(groundMat, Art + "/ComparisonGround.mat");
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Comparison meadow";
                ground.transform.localScale = new Vector3(100f,1f,100f);
                Object.DestroyImmediate(ground.GetComponent<Collider>());
                ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
                var observer = Place(camera, scene, "Viper / static game camera", Vector3.zero);
                observer.GetComponent<ArcadeCameraFollow>().enabled = false;
                var view = observer.GetComponent<Camera>();
                view.orthographic = true; view.orthographicSize = 23f;
                var rotation = Quaternion.Euler(50f,0f,0f);
                observer.transform.SetPositionAndRotation(new Vector3(0f,78f,0f) - rotation * Vector3.forward * 240f, rotation);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Viper sandbox.");
                Selection.activeGameObject = viper; SceneView.lastActiveSceneView?.FrameSelected();
                Debug.Log("Viper: Lynx left, Viper center, IN01 right. Game view size 23 for close comparison; use 80 for gameplay scale. No AI or weapons.", viper);
            }
            catch (Exception ex)
            {
                if (model) Object.DestroyImmediate(model);
                // Never delete an existing authored scene. If creation stopped before saving,
                // close only our unsaved new scene and roll back newly created assets.
                if (scene.IsValid() && string.IsNullOrEmpty(scene.path))
                {
                    if (!string.IsNullOrEmpty(previousPath)) EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    if (prefabCreated) AssetDatabase.DeleteAsset(Prefab);
                    if (artCreated) AssetDatabase.DeleteAsset(Art);
                }
                Debug.LogException(ex);
            }
        }

        [MenuItem("Air Combat/Sandbox/Viper - Apply V2 Polish")]
        private static void ApplyPolish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Mesh[] generated = null;
            Mesh[] backups = null;
            Mesh[] originals = null;
            Material[] materials = null;
            Color[] oldColors = null;
            bool editing = false;
            try
            {
                var prefab = Load<GameObject>(Prefab);
                var visual = prefab.transform.Find("Visual");
                var data = JsonUtility.FromJson<Data>(Load<TextAsset>(Geometry).text);
                if (data == null || data.parts == null || data.palette == null || !visual ||
                    visual.childCount != data.parts.Length ||
                    data.parts.Select(p => p.name).Distinct().Count() != data.parts.Length ||
                    data.palette.Select(p => p.name).Distinct().Count() != data.palette.Length ||
                    data.palette.Any(p => p.rgb == null || p.rgb.Length != 3 || p.rgb.Any(c => c < 0 || c > 255)))
                    throw new InvalidOperationException("Viper: unexpected prefab or geometry; unchanged.");
                var mats = data.palette.ToDictionary(p => p.name,
                    p => Load<Material>(Art + "/Viper_" + p.name + ".mat"));
                materials = data.palette.Select(p => mats[p.name]).ToArray();
                if (materials.Any(m => !m.HasProperty("_BaseColor")))
                    throw new InvalidOperationException("Viper: missing color property.");
                oldColors = materials.Select(m => m.GetColor("_BaseColor")).ToArray();
                generated = new Mesh[data.parts.Length];
                backups = new Mesh[data.parts.Length];
                originals = new Mesh[data.parts.Length];
                // Preflight all references before touching any persistent asset.
                for (int i = 0; i < data.parts.Length; i++)
                {
                    var part = data.parts[i];
                    var child = visual.Find(part.name);
                    string meshName = "Viper_" + part.name.Replace(' ', '_');
                    var original = Load<Mesh>(Art + "/" + meshName + ".asset");
                    if (!child || child.GetComponent<MeshFilter>()?.sharedMesh != original ||
                        !mats.TryGetValue(part.material, out var material) ||
                        child.GetComponent<MeshRenderer>()?.sharedMaterial != material ||
                        part.vertices == null || part.triangles == null || part.triangles.Length == 0 ||
                        part.triangles.Length % 3 != 0 || part.triangles.Any(j => j < 0 || j >= part.vertices.Length))
                        throw new InvalidOperationException("Viper: unexpected part " + part.name);
                    originals[i] = original;
                    backups[i] = Object.Instantiate(original); backups[i].name = original.name;
                    var vertices = part.triangles.Select(j => part.vertices[j]).ToArray();
                    var mesh = new Mesh { name = meshName, vertices = vertices };
                    generated[i] = mesh;
                    mesh.triangles = Enumerable.Range(0, vertices.Length).ToArray();
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                }
                editing = true;
                for (int i = 0; i < originals.Length; i++)
                {
                    EditorUtility.CopySerialized(generated[i], originals[i]);
                    EditorUtility.SetDirty(originals[i]);
                }
                for (int i = 0; i < materials.Length; i++)
                {
                    var rgb = data.palette[i].rgb;
                    materials[i].SetColor("_BaseColor", new Color32((byte)rgb[0], (byte)rgb[1], (byte)rgb[2], 255));
                    EditorUtility.SetDirty(materials[i]);
                }
                AssetDatabase.SaveAssets();
                SceneView.RepaintAll();
                Debug.Log("Viper V2 polish applied in place. Mesh/material GUIDs and comparison scene preserved.");
            }
            catch (Exception ex)
            {
                if (editing)
                {
                    for (int i = 0; i < originals.Length; i++)
                    {
                        EditorUtility.CopySerialized(backups[i], originals[i]);
                        EditorUtility.SetDirty(originals[i]);
                    }
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i].SetColor("_BaseColor", oldColors[i]);
                        EditorUtility.SetDirty(materials[i]);
                    }
                    AssetDatabase.SaveAssets();
                }
                Debug.LogException(ex);
            }
            finally
            {
                if (generated != null) foreach (var mesh in generated) if (mesh) Object.DestroyImmediate(mesh);
                if (backups != null) foreach (var mesh in backups) if (mesh) Object.DestroyImmediate(mesh);
            }
        }

        [MenuItem("Air Combat/Sandbox/Viper - Toggle Comparison Scale")]
        private static void ToggleScale()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return;
            var camera = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Viper / static game camera")?.GetComponent<Camera>();
            if (!camera) return;
            Undo.RecordObject(camera, "Viper comparison zoom");
            camera.orthographicSize = camera.orthographicSize < 50f ? 80f : 23f;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Missing asset: " + path);
            return asset;
        }
        private static GameObject Place(GameObject prefab, Scene scene, string name, Vector3 pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.name = name; go.transform.SetPositionAndRotation(pos, Quaternion.identity); return go;
        }
    }
}

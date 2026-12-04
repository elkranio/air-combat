using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Visual review only. No target, collider, projectile or mission logic.
    internal static class M04Cm02ModelAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string ArtParent = Root + "Art/Environment/Mission04_BridgeOperation";
        private const string Art = ArtParent + "/CM02";
        private const string PrefabPath = Root + "Prefabs/Environment/CM02_TridentCruise.prefab";
        private const string ModelPath = Root + "Editor/CM02_Model.json";
        private const string ReviewName = "CM02 / visual review";
        private static readonly string[] Names = { "TridentBlue", "BlueLight", "Slate", "Pale", "SignalOrange", "Charcoal" };
        private static readonly Color32[] Palette = {
            new Color32(221,130,167,255), new Color32(235,158,188,255), new Color32(54,65,75,255),
            new Color32(176,185,184,255), new Color32(237,220,224,255), new Color32(28,35,44,255)
        };
        [Serializable] private sealed class Model { public Part[] parts; }
        [Serializable] private sealed class Part { public string name; public float[] vertices; public int[] indices; }

        [MenuItem("Air Combat/Missions/M04 - Install CM02 visual review")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var review = roots.SingleOrDefault(r => r.name == ReviewName);
            if (review) { Selection.activeGameObject = review; return; }
            var player = roots.SelectMany(r => r.GetComponentsInChildren<JetAssembly>(true))
                .SingleOrDefault(j => j.GetComponent<MissionCheats>() != null);
            var env = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = env ? env.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            if (!player || !ground) { Debug.LogError("CM02: missing saved M04 player or terrain."); return; }
            Physics.SyncTransforms();
            Vector3 position = player.transform.position + player.transform.right * 20f;
            if (!ground.Raycast(new Ray(new Vector3(position.x,150f,position.z), Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y) > .6f)
            { Debug.LogError("CM02: review site not on dry level terrain."); return; }
            // Decorative preview stands next to Lynx; no collision or combat registration.
            position.y = hit.point.y + 1.65f;
            bool createdArt = false, createdPrefab = false;
            GameObject temporary = null, instance = null;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab)
                {
                    if (!AssetDatabase.IsValidFolder(ArtParent) || AssetDatabase.IsValidFolder(Art) || AssetDatabase.LoadMainAssetAtPath(PrefabPath))
                        throw new InvalidOperationException("CM02: unexpected output folder or prefab; no overwrite.");
                    var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (!data || !shader) throw new InvalidOperationException("CM02: missing mesh JSON or URP Lit.");
                    var model = JsonUtility.FromJson<Model>(data.text);
                    if (model == null || model.parts == null || model.parts.Length != Names.Length)
                        throw new InvalidOperationException("CM02: invalid model.");
                    for (int i = 0; i < Names.Length; i++) ValidatePart(model.parts[i], Names[i]);
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(ArtParent, "CM02")))
                        throw new InvalidOperationException("CM02: art folder creation failed.");
                    createdArt = true;
                    temporary = new GameObject("CM02_TridentCruise");
                    var visual = new GameObject("Visual"); visual.transform.SetParent(temporary.transform, false);
                    for (int i = 0; i < Names.Length; i++)
                    {
                        var part = model.parts[i]; var vertices = new Vector3[part.vertices.Length / 3];
                        for (int v = 0; v < vertices.Length; v++)
                            vertices[v] = new Vector3(part.vertices[3*v], part.vertices[3*v+1], part.vertices[3*v+2]);
                        var mesh = new Mesh { name = "CM02_" + part.name, vertices = vertices };
                        mesh.SetTriangles(part.indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                        AssetDatabase.CreateAsset(mesh, Art + "/" + mesh.name + ".asset");
                        var material = new Material(shader) { name = "CM02_" + part.name };
                        material.SetColor("_BaseColor", Palette[i]); material.SetFloat("_Metallic", 0f); material.SetFloat("_Smoothness", .04f);
                        AssetDatabase.CreateAsset(material, Art + "/" + material.name + ".mat");
                        var node = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                        node.transform.SetParent(visual.transform, false);
                        node.GetComponent<MeshFilter>().sharedMesh = mesh;
                        node.GetComponent<MeshRenderer>().sharedMaterial = material;
                    }
                    prefab = PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath, out bool saved);
                    createdPrefab = AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null;
                    if (!saved || !prefab) throw new InvalidOperationException("CM02: prefab save failed.");
                    Object.DestroyImmediate(temporary); temporary = null; AssetDatabase.SaveAssets();
                }
                instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("CM02: review creation failed.");
                instance.name = ReviewName;
                instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f,player.transform.eulerAngles.y,0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance, "CM02 visual review");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("CM02: scene save failed.");
                Selection.activeGameObject = instance;
                Debug.Log("CM02: visual prefab and review installed. Compare with Lynx before takeoff; no gameplay changes.", instance);
            }
            catch (Exception ex)
            {
                if (temporary) Object.DestroyImmediate(temporary);
                if (instance) Object.DestroyImmediate(instance);
                if (createdPrefab) AssetDatabase.DeleteAsset(PrefabPath);
                if (createdArt) AssetDatabase.DeleteAsset(Art);
                Debug.LogException(ex);
            }
        }
        [MenuItem("Air Combat/Missions/M04 - Apply CM02 V2 silhouette")]
        private static void RefreshVisual()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
            if (!prefab || !data)
            { Debug.LogError("CM02 V2: install the visual review first."); return; }
            var meshes = new Mesh[Names.Length];
            var vertices = new Vector3[Names.Length][];
            var triangles = new int[Names.Length][];
            try
            {
                var model = JsonUtility.FromJson<Model>(data.text);
                if (model == null || model.parts == null || model.parts.Length != Names.Length)
                    throw new InvalidOperationException("CM02 V2: invalid model.");
                // Validate every existing asset and prefab reference before mutating any mesh.
                for (int i = 0; i < Names.Length; i++)
                {
                    var part = model.parts[i]; ValidatePart(part, Names[i]);
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "/CM02_" + Names[i] + ".asset");
                    var node = prefab.transform.Find("Visual/" + Names[i]);
                    var filter = node ? node.GetComponent<MeshFilter>() : null;
                    if (!mesh || !filter || filter.sharedMesh != mesh)
                        throw new InvalidOperationException("CM02 V2: existing prefab/mesh mismatch: " + Names[i]);
                    meshes[i] = mesh;
                    vertices[i] = new Vector3[part.vertices.Length / 3];
                    for (int v = 0; v < vertices[i].Length; v++)
                        vertices[i][v] = new Vector3(part.vertices[3*v], part.vertices[3*v+1], part.vertices[3*v+2]);
                    triangles[i] = part.indices;
                }
                Undo.RecordObjects(meshes, "CM02 V2 silhouette");
                for (int i = 0; i < Names.Length; i++)
                {
                    var mesh = meshes[i];
                    mesh.Clear(); mesh.vertices = vertices[i]; mesh.SetTriangles(triangles[i], 0);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                }
                AssetDatabase.SaveAssets();
                SceneView.RepaintAll();
                Debug.Log("CM02 V2: existing six meshes updated in place; prefab and scene references preserved.", prefab);
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private static void ValidatePart(Part p, string name)
        {
            if (p == null || p.name != name || p.vertices == null || p.vertices.Length == 0 || p.vertices.Length % 3 != 0 ||
                p.indices == null || p.indices.Length == 0 || p.indices.Length % 3 != 0 ||
                p.vertices.Any(v => float.IsNaN(v) || float.IsInfinity(v)) || p.indices.Any(i => i < 0 || i >= p.vertices.Length/3))
                throw new InvalidOperationException("CM02: invalid part " + name);
        }
    }
}

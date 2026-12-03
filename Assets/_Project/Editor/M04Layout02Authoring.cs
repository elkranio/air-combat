using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // One-shot M04 geographic blockout. Replace only the old riverbed and water
    // mesh in the saved water study; retain the scene, flight rig and WATER09.
    internal static class M04Layout02Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string Folder = Root + "Art/Environment/Mission04_BridgeOperation/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string GroundPath = Folder + "M04_Layout02_Ground.asset";
        private const string WaterPath = Folder + "M04_Layout02_Water.asset";
        private const string NewBedName = "M04 - LAYOUT02 riverbed";
        private const float WaterY = -16f;

        [Serializable]
        private sealed class Geometry
        {
            public float[] vertices, waterVertices;
            public int[] grass, earth, waterTriangles;
        }

        [MenuItem("Air Combat/Missions/M04 - Apply LAYOUT02 terrain")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var environments = roots.Where(g => g.name == "M04 Environment").ToArray();
            if (environments.Length != 1) { Debug.LogError("M04-TERRAIN01: expected one existing M04 Environment."); return; }
            var environment = environments[0].transform;
            if (environment.Find(NewBedName) != null)
            { Debug.Log("M04-TERRAIN01 already installed. Open the saved scene; do not regenerate."); return; }
            var oldBed = environment.Find("M04 Riverbed");
            var water = environment.Find("M04 Water04");
            var waterFilter = water ? water.GetComponent<MeshFilter>() : null;
            var waterRenderer = water ? water.GetComponent<MeshRenderer>() : null;
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Grass04.mat");
            var earth = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Earth04.mat");
            var water09 = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Water09.mat");
            var dataAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Editor/M04Layout02Geometry.json");
            var sessions = roots.SelectMany(g => g.GetComponentsInChildren<FlightSession>(true)).ToArray();
            var playerProperty = sessions.Length == 1 ? new SerializedObject(sessions[0]).FindProperty("player") : null;
            var player = playerProperty != null ? playerProperty.objectReferenceValue as JetAssembly : null;
            if (environment.childCount != 2 || !oldBed || !water || !waterFilter || !waterRenderer ||
                !grass || !earth || !water09 || !dataAsset || !player || waterRenderer.sharedMaterial != water09)
            { Debug.LogError("M04-TERRAIN01: unexpected baseline or missing WATER09, ground art, geometry or player; unchanged."); return; }
            if (AssetDatabase.LoadMainAssetAtPath(GroundPath) || AssetDatabase.LoadMainAssetAtPath(WaterPath))
            { Debug.LogError("M04-TERRAIN01: output mesh assets already exist. Refusing to overwrite."); return; }

            // Shader flow is aligned by the water object's world rotation. Keep
            // that orientation even though the new ground is already world-aligned.
            Quaternion flowRotation = water.rotation;
            Mesh groundMesh = null, waterMesh = null;
            bool groundSaved = false, waterSaved = false, sceneChanged = false;
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("M04-TERRAIN01 geographic blockout");
            try
            {
                var geometry = JsonUtility.FromJson<Geometry>(dataAsset.text);
                if (geometry == null) throw new InvalidOperationException("Missing layout geometry.");
                groundMesh = BuildMesh("M04 LAYOUT02 ground", geometry.vertices, Quaternion.identity,
                    geometry.grass, geometry.earth);
                waterMesh = BuildMesh("M04 LAYOUT02 water", geometry.waterVertices, Quaternion.Inverse(flowRotation),
                    geometry.waterTriangles);
                AssetDatabase.CreateAsset(groundMesh, GroundPath); groundSaved = true;
                AssetDatabase.CreateAsset(waterMesh, WaterPath); waterSaved = true;
                AssetDatabase.SaveAssets();

                sceneChanged = true;
                Undo.RecordObjects(new UnityEngine.Object[] {environment, water, waterFilter, player.transform}, "M04 LAYOUT02 transforms");
                environment.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                environment.localScale = Vector3.one;
                water.localPosition = new Vector3(0f, WaterY, 0f);
                water.localRotation = flowRotation;
                water.localScale = Vector3.one;
                waterFilter.sharedMesh = waterMesh;
                // WATER09 material, receive-shadows state and render queue remain untouched.
                var bed = new GameObject(NewBedName, typeof(MeshFilter), typeof(MeshRenderer));
                Undo.RegisterCreatedObjectUndo(bed, "Create LAYOUT02 riverbed");
                Undo.SetTransformParent(bed.transform, environment, "Parent LAYOUT02 riverbed");
                bed.transform.localPosition = Vector3.zero;
                bed.transform.localRotation = Quaternion.identity;
                bed.transform.localScale = Vector3.one;
                bed.GetComponent<MeshFilter>().sharedMesh = groundMesh;
                var renderer = bed.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] {grass, earth};
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var collider = Undo.AddComponent<MeshCollider>(bed);
                collider.sharedMesh = groundMesh;
                Undo.DestroyObjectImmediate(oldBed.gameObject);

                // Temporary airborne start near the junction, not a campaign
                // airfield/takeoff authoring pass. R retains this review position.
                player.transform.SetPositionAndRotation(new Vector3(-350f, 78f, -380f), Quaternion.Euler(0f, 45f, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save M04 scene.");
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject = bed;
                Debug.Log("M04-TERRAIN01 installed: existing WATER09, one Y-shaped channel, three dry sectors. Play at Y78; R resets near junction.");
            }
            catch (Exception ex)
            {
                if (sceneChanged) Undo.RevertAllDownToGroup(undo);
                if (waterSaved) AssetDatabase.DeleteAsset(WaterPath); else if (waterMesh) UnityEngine.Object.DestroyImmediate(waterMesh);
                if (groundSaved) AssetDatabase.DeleteAsset(GroundPath); else if (groundMesh) UnityEngine.Object.DestroyImmediate(groundMesh);
                Debug.LogException(ex);
            }
        }

        private static Mesh BuildMesh(string name, float[] packed, Quaternion rotation, params int[][] triangles)
        {
            if (packed == null || packed.Length == 0 || packed.Length % 3 != 0)
                throw new InvalidOperationException(name + ": invalid vertices.");
            var vertices = new Vector3[packed.Length / 3];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                int p = i * 3;
                var v = new Vector3(packed[p], packed[p+1], packed[p+2]);
                if (float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                    float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z))
                    throw new InvalidOperationException(name + ": nonfinite vertex.");
                vertices[i] = rotation * v;
                uv[i] = new Vector2(v.x, v.z) * .05f;
            }
            foreach (var indices in triangles)
            {
                if (indices == null || indices.Length == 0 || indices.Length % 3 != 0)
                    throw new InvalidOperationException(name + ": invalid triangles.");
                for (int i = 0; i < indices.Length; i++)
                    if (indices[i] < 0 || indices[i] >= vertices.Length)
                        throw new InvalidOperationException(name + ": invalid index.");
            }
            var mesh = new Mesh { name = name, indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

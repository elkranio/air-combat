using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace AirCombat
{
    internal static class OperationsSandboxAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/OperationsSandbox.unity";
        private const string ArtFolder = Root + "Art/Environment/OperationsSandbox";

        [MenuItem("Air Combat/Sandbox/OPS01 - Create Operations Sandbox")]
        private static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath) || AssetDatabase.IsValidFolder(ArtFolder))
            { Debug.LogError("OPS01 already exists. Open OperationsSandbox; never regenerate it."); return; }
            try
            {
                var interceptor = Load("Prefabs/Aircraft/IN01_Interceptor.prefab");
                var cameraPrefab = Load("Prefabs/Camera/ArcadeCameraRig.prefab");
                var lighting = Load("Prefabs/Environment/CombatLightingRig.prefab");
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                var terrainLit = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                if (lit == null || terrainLit == null || cameraPrefab.GetComponent<Camera>() == null ||
                    cameraPrefab.GetComponent<ArcadeCameraFollow>() == null || lighting.GetComponent<CombatLightingRig>() == null)
                    throw new InvalidOperationException("Missing shared camera, lighting or URP shaders.");
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.CreateFolder(Root + "Art/Environment", "OperationsSandbox");
                CreateTerrain(terrainLit);
                Place(lighting, scene, "OPS / shared daylight");
                var cameraObject = Place(cameraPrefab, scene, "OPS / static observer");
                cameraObject.GetComponent<ArcadeCameraFollow>().enabled = false;
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true; camera.orthographicSize = 230f; camera.farClipPlane = 3000f;
                var cameraRotation = Quaternion.Euler(50f, 0f, 0f);
                camera.transform.SetPositionAndRotation(new Vector3(35f, 0f, 0f) - cameraRotation * Vector3.forward * 470f, cameraRotation);
                var sector = new GameObject("Sector A / Dominion airfield");
                var pavement = new GameObject("Pavement and markings").transform; pavement.SetParent(sector.transform, false);
                var asphalt = MaterialAsset(lit, "Asphalt", new Color32(65, 70, 73, 255));
                var apron = MaterialAsset(lit, "Apron", new Color32(89, 94, 95, 255));
                var ivory = MaterialAsset(lit, "Runway marks", new Color32(211, 211, 192, 255));
                var amber = MaterialAsset(lit, "Dominion marks", new Color32(200, 148, 67, 255));
                var rubber = MaterialAsset(lit, "Trial rubber", new Color32(38, 40, 42, 255));
                var metal = MaterialAsset(lit, "Trial strut", new Color32(127, 132, 132, 255));
                Slab(pavement, "Runway", -15, 15, -245, 245, asphalt);
                Slab(pavement, "Parallel taxiway", 36, 60, -212, 202, asphalt);
                Slab(pavement, "South connector", 15, 36, -212, -188, asphalt);
                Slab(pavement, "North connector", 15, 36, 178, 202, asphalt);
                Slab(pavement, "Apron", 60, 148, -150, -20, apron);
                for (int z = -220; z <= 220; z += 22) Mark(pavement, "Center line", 0, z, .65f, 11f, ivory);
                foreach (int sign in new[] { -1, 1 })
                {
                    for (int i = -2; i <= 2; i++) Mark(pavement, "Threshold", i * 4.4f, sign * 232f, 1.6f, 12f, ivory);
                    Mark(pavement, "Edge line", sign * 13.8f, 0, .45f, 468f, ivory);
                }
                Mark(pavement, "Taxi guide", 48, 0, .38f, 392f, amber);
                for (int i = 0; i < 2; i++)
                {
                    float x = AirfieldOperationsTrial.StandX(i);
                    Mark(pavement, "Stand left", x - 9, -90, .5f, 27f, amber);
                    Mark(pavement, "Stand right", x + 9, -90, .5f, 27f, amber);
                    Mark(pavement, "Stand rear", x, -103.5f, 18f, .5f, amber);
                    Mark(pavement, "Nose stop", x, -80, 7f, .45f, amber);
                }
                var units = new AirfieldOperationsTrial.Aircraft[2];
                for (int i = 0; i < units.Length; i++)
                {
                    var jet = Place(interceptor, scene, i == 0 ? "IN01 / Alpha" : "IN01 / Bravo");
                    jet.transform.SetParent(sector.transform, false);
                    jet.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var renderers = jet.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length == 0) throw new InvalidOperationException("OPS01: missing IN01 visual meshes.");
                    float bottom = float.PositiveInfinity;
                    foreach (var renderer in renderers) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                    // Temporary, scene-local wheels. Never modify the production aircraft prefab.
                    float groundY = AirfieldOperationsTrial.PavementTop + 1.12f - bottom;
                    var gear = new GameObject("Trial landing gear"); gear.transform.SetParent(jet.transform, false);
                    Wheel(gear.transform, new Vector3(-2.1f, bottom - .69f, -2.4f), rubber, metal);
                    Wheel(gear.transform, new Vector3(2.1f, bottom - .69f, -2.4f), rubber, metal);
                    Wheel(gear.transform, new Vector3(0f, bottom - .69f, 4.8f), rubber, metal);
                    jet.transform.localPosition = new Vector3(AirfieldOperationsTrial.StandX(i), groundY, AirfieldOperationsTrial.StandZ);
                    units[i] = new AirfieldOperationsTrial.Aircraft { root = jet.transform, gear = gear, groundY = groundY };
                }
                sector.AddComponent<AirfieldOperationsTrial>().Configure(units, camera);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("OPS01 scene save failed.");
                Selection.activeGameObject = sector;
                Debug.Log("OPS01 created. Play: T scramble, L land, 1/2/3 fixed views, P pause, F x2, R reset. Existing scenes untouched.", sector);
            }
            catch (Exception ex) { Debug.LogException(ex); Debug.LogError("OPS01 stopped. Inspect any partial new scene/assets; generator never overwrites them."); }
        }

        [MenuItem("Air Combat/Sandbox/OPS01d - Add Repair Hangar")]
        private static void AddRepairHangar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            { Debug.LogError("OPS01d: open the existing OperationsSandbox scene first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.GetComponent<AirfieldOperationsTrial>() != null);
            if (sector == null) { Debug.LogError("OPS01d: sector missing."); return; }
            var trial = sector.GetComponent<AirfieldOperationsTrial>();
            var pavement = sector.transform.Find("Pavement and markings");
            if (sector.transform.Find("OPS / Repair hangar") != null ||
                (pavement != null && pavement.Find("Repair apron") != null))
            { Debug.LogWarning("OPS01d: repair hangar or apron already exists; nothing changed."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Environment/Base/B1f_ArchHangar.prefab");
            var apron = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/Apron.mat");
            var amber = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/Dominion_marks.mat");
            if (prefab == null || apron == null || amber == null || pavement == null)
            { Debug.LogError("OPS01d: missing B1f, pavement or existing OPS materials; nothing changed."); return; }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("OPS01d repair hangar");
            var hangar = Place(prefab, scene, "OPS / Repair hangar");
            Undo.RegisterCreatedObjectUndo(hangar, "Create repair hangar");
            hangar.transform.SetParent(sector.transform, false);
            hangar.transform.SetLocalPositionAndRotation(new Vector3(AirfieldOperationsTrial.HangarX, 0f,
                AirfieldOperationsTrial.HangarZ), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(hangar.transform);
            Slab(pavement, "Repair apron", 60, 198, 20, 78, apron);
            Undo.RegisterCreatedObjectUndo(pavement.Find("Repair apron").gameObject, "Create repair apron");
            for (int i = 0; i < 2; i++)
            {
                string name = "Repair bay guide " + i;
                Mark(pavement, name, 110, AirfieldOperationsTrial.BayZ(i), 100f, .38f, amber);
                Undo.RegisterCreatedObjectUndo(pavement.Find(name).gameObject, "Create bay guide");
            }
            Undo.RecordObject(trial, "Bind repair hangar");
            trial.ConfigureHangar(hangar.transform);
            EditorUtility.SetDirty(trial);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = hangar;
            Debug.Log("OPS01d: hangar installed. Save scene; Play, T, 5/6 burn, L land, 4 hangar view, R reset.", trial);
        }

        private static GameObject Load(string relative)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + relative);
            if (asset == null) throw new InvalidOperationException("Missing prefab: " + relative);
            return asset;
        }
        private static GameObject Place(GameObject asset, Scene scene, string name)
        { var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene); go.name = name; return go; }
        private static Material MaterialAsset(Shader shader, string name, Color color)
        {
            var mat = new Material(shader) { name = name };
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(mat, ArtFolder + "/" + name.Replace(' ', '_') + ".mat"); return mat;
        }
        private static void CreateTerrain(Shader shader)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "OPS grass" };
            var color = new Color32(113, 130, 88, 255);
            texture.SetPixels32(new[] { color, color, color, color }); texture.Apply();
            AssetDatabase.CreateAsset(texture, ArtFolder + "/Grass.asset");
            var layer = new TerrainLayer { diffuseTexture = texture, tileSize = new Vector2(30, 30), smoothness = 0f };
            AssetDatabase.CreateAsset(layer, ArtFolder + "/Grass.terrainlayer");
            var data = new TerrainData { heightmapResolution = 257, alphamapResolution = 64,
                size = new Vector3(3600f, 100f, 3200f), terrainLayers = new[] { layer } };
            var weights = new float[64, 64, 1];
            for (int z = 0; z < 64; z++) for (int x = 0; x < 64; x++) weights[z, x, 0] = 1f;
            data.SetAlphamaps(0, 0, weights);
            AssetDatabase.CreateAsset(data, ArtFolder + "/OperationsGround.asset");
            var go = Terrain.CreateTerrainGameObject(data); go.name = "OPS / shared terrain";
            go.transform.position = new Vector3(-1600f, 0f, -1600f);
            var mat = new Material(shader) { name = "OPS terrain" };
            AssetDatabase.CreateAsset(mat, ArtFolder + "/Terrain.mat");
            var terrain = go.GetComponent<Terrain>(); terrain.materialTemplate = mat;
            terrain.drawInstanced = true;
        }
        private static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = mat; return go;
        }
        private static void Slab(Transform parent, string name, float x0, float x1, float z0, float z1, Material mat)
        {
            var go = Primitive(parent, name, PrimitiveType.Cube, new Vector3((x0+x1)*.5f, .04f, (z0+z1)*.5f),
                new Vector3(x1-x0, .08f, z1-z0), mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        private static void Mark(Transform parent, string name, float x, float z, float width, float length, Material mat)
        {
            var go = Primitive(parent, name, PrimitiveType.Cube, new Vector3(x, .085f, z), new Vector3(width, .01f, length), mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        private static void Wheel(Transform parent, Vector3 at, Material rubber, Material metal)
        {
            var wheel = Primitive(parent, "Wheel", PrimitiveType.Cylinder, at, new Vector3(.86f, .19f, .86f), rubber);
            wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Primitive(parent, "Strut", PrimitiveType.Cube, at + Vector3.up * .45f, new Vector3(.22f, .9f, .22f), metal);
        }
    }
}

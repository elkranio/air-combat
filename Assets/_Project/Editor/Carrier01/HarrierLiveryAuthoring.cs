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

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild Harrier liveries (VTOL07b)")]
        public static void Rebuild()
        {
            CheckEditor();
            Bake();
        }

        [MenuItem("Air Combat/Sandbox/Art/Carrier/Harrier livery comparison (VTOL07b)")]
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

            // A role-only UV mesh preserves the original silhouette and submesh order.
            var paintedMesh = BakePaintMesh(mesh.sharedMesh);
            var fighterMap = BakePaintMap(paintedMesh.bounds, "Fighter", true);
            var bomberMap = BakePaintMap(paintedMesh.bounds, "Bomber", false);
            var fighter = MakePalette(original, "Fighter", new Color32(70, 83, 96, 255), fighterMap);
            var bomber = MakePalette(original, "Bomber", new Color32(49, 55, 53, 255), bomberMap);
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var result = new[] { SaveRole(source, preview, "Fighter", fighter, paintedMesh),
                    SaveRole(source, preview, "Bomber", bomber, paintedMesh) };
                AssetDatabase.SaveAssets();
                Debug.Log("VTOL07b: two painted Harrier role prefabs saved; original unchanged.");
                return result;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static Mesh BakePaintMesh(Mesh source)
        {
            string path = Paint + "Harrier_PaintUV.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                RefuseUnimported(path);
                mesh = Object.Instantiate(source);
                AssetDatabase.CreateAsset(mesh, path);
            }
            else EditorUtility.CopySerialized(source, mesh);
            mesh.name = "Harrier_PaintUV";
            var bounds = source.bounds;
            var vertices = source.vertices;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = new Vector2(Mathf.InverseLerp(bounds.min.x, bounds.max.x, vertices[i].x),
                    Mathf.InverseLerp(bounds.min.z, bounds.max.z, vertices[i].z));
            mesh.uv = uv;
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Texture2D BakePaintMap(Bounds bounds, string role, bool fighter)
        {
            const int size = 512;
            string path = Paint + role + "_Livery.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                RefuseUnimported(path);
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
                AssetDatabase.CreateAsset(texture, path);
            }
            if (texture.width != size || texture.height != size || !texture.isReadable)
                throw new InvalidOperationException("VTOL07b: unexpected paint texture at " + path);
            texture.name = "Harrier_" + role + "_Livery";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = PaintPixel(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, (x + .5f) / size),
                        Mathf.Lerp(bounds.min.z, bounds.max.z, (y + .5f) / size), fighter);
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            EditorUtility.SetDirty(texture);
            return texture;
        }

        // Large local-XZ shapes are stable at gameplay zoom, unlike fine panel noise.
        // Both wings mirror their main paint; the small role marks are asymmetric.
        private static Color32 PaintPixel(float x, float z, bool fighter)
        {
            float a = Mathf.Abs(x);
            Color32 body = fighter ? new Color32(108, 126, 142, 255) : new Color32(75, 79, 71, 255);
            Color32 panel = fighter ? new Color32(84, 99, 116, 255) : new Color32(96, 98, 84, 255);
            Color32 highlight = fighter ? new Color32(138, 150, 160, 255) : new Color32(119, 118, 101, 255);
            Color32 dark = fighter ? new Color32(57, 68, 80, 255) : new Color32(50, 56, 53, 255);
            Color32 accent = fighter ? new Color32(190, 53, 49, 255) : new Color32(139, 43, 53, 255);
            Color32 stencil = fighter ? new Color32(207, 213, 211, 255) : new Color32(185, 185, 163, 255);
            Color32 c = body;

            // Dorsal spine, angled radome edge, and shoulders.
            if (a < 1.30f && z > 3.9f + .38f * a) c = dark;
            else if (a < .85f && z > -4.7f && z < 2.45f) c = panel;
            if (a > 1.22f && a < 3.05f && z > -.25f + .28f * a && z < 3.25f) c = panel;
            if (a > 1.55f && a < 2.65f && z > 1.05f && z < 2.55f) c = fighter ? dark : highlight;
            if (a < .72f && z > -5.35f && z < -3.75f) c = dark;

            // Main wings: broad wedge, dark trailing panel and twin swept markings.
            if (a > 2.05f && z > -3.8f && z < 1.6f)
            {
                float trailing = -2.13f - .17f * (a - 2f);
                if (z < trailing) c = panel;
                else if (z > .95f - .72f * (a - 2f)) c = highlight;
                float stripe = a - (fighter ? .57f : .38f) * (z + 1.45f);
                if (stripe > 4.55f) c = dark;
                if (stripe > 3.75f && stripe < (fighter ? 4.12f : 4.38f)) c = accent;
                if (stripe > 4.32f && stripe < (fighter ? 4.49f : 4.53f)) c = fighter ? accent : highlight;
                // A short, restrained fictional wing insignia and fixed role stencil.
                if (x > 0f && WingEmblem(a - 2.92f, z + 1.72f)) c = stencil;
                if (x < 0f && RoleMark(a - 2.85f, z + 1.65f, fighter)) c = stencil;
            }

            // Tailplane paint echoes the primary wing, rather than solid red tips.
            if (a > .72f && z < -4.25f)
            {
                float stripe = a - .48f * (z + 5.55f);
                if (z < -6.13f) c = panel;
                if (stripe > 2.55f) c = dark;
                if (stripe > 2.02f && stripe < (fighter ? 2.28f : 2.42f)) c = accent;
                if (stripe > 2.43f && stripe < 2.56f) c = fighter ? accent : highlight;
            }
            // Retain a modest faction accent on the central aft surface.
            if (a < .24f && z > -6.18f && z < -5.65f) c = accent;
            return c;
        }

        private static bool WingEmblem(float x, float z)
        {
            float a = Mathf.Abs(x);
            return (a < .32f && z > -.33f && z < .25f &&
                    Mathf.Abs(z - (.18f - 1.25f * a)) < .055f) ||
                   (a < .055f && z > -.37f && z < .13f);
        }

        private static bool RoleMark(float x, float z, bool fighter)
        {
            // A compact F or B, intentionally not a unique aircraft serial number.
            const float cell = .105f;
            int col = Mathf.FloorToInt((-x + 1.5f * cell) / cell);
            int row = Mathf.FloorToInt((2.5f * cell - z) / cell);
            if (col < 0 || col >= 3 || row < 0 || row >= 5) return false;
            if (fighter) return col == 0 || row == 0 || row == 2;
            return col == 0 || (col == 1 && (row == 0 || row == 2 || row == 4)) ||
                   (col == 2 && (row == 1 || row == 3));
        }

        private static void RefuseUnimported(string path)
        {
            if (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta"))
                throw new InvalidOperationException("VTOL07b: refusing to overwrite unimported " + path);
        }

        private static Material[] MakePalette(Material[] original, string role, Color lower, Texture2D map)
        {
            var palette = (Material[])original.Clone();
            palette[1] = palette[2] = PaintMaterial(original[1], role + "_Lower", lower);
            palette[3] = PaintMaterial(original[3], role + "_Body", Color.white);
            palette[5] = PaintMaterial(original[5], role + "_Accent", Color.white);
            // Slot 5 includes the old wingtip color. Use the same map to remove
            // the old hard color boundary without touching the original mesh.
            foreach (int i in new[] { 3, 5 })
            {
                if (!palette[i].HasProperty("_BaseMap"))
                    throw new InvalidOperationException("VTOL07b: expected URP base map property.");
                palette[i].SetTexture("_BaseMap", map);
                palette[i].SetTextureScale("_BaseMap", Vector2.one);
                palette[i].SetTextureOffset("_BaseMap", Vector2.zero);
                if (palette[i].HasProperty("_MainTex")) palette[i].SetTexture("_MainTex", map);
                EditorUtility.SetDirty(palette[i]);
            }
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

        private static GameObject SaveRole(GameObject source, Scene preview, string role, Material[] palette, Mesh mesh)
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
                var filter = obj.GetComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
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

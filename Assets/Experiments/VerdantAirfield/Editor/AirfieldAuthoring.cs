using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VerdantAirfield
{
    public static partial class AirfieldAuthoring
    {
        private const string Root = "Assets/Experiments/VerdantAirfield";
        private const string ScenePath = Root + "/Verdant Airfield.unity";
        private const string CameraTemplate = "Assets/_Project/Prefabs/Camera/ArcadeCameraRig.prefab";

        private enum Tone
        {
            Meadow, MeadowLight, MeadowDeep, Verge, Moss, Hill, GrassDry, Fern,
            PineDeep, Pine, PineTip, Broadleaf, BroadleafTip, Bark, Stone, StoneLight,
            Tarmac, TarmacCool, TarmacWarm, Shoulder, Concrete, ConcreteLight, Joint, Rubber,
            White, Yellow, Red, BlueLight, GreenLight,
            Wall, WallShade, Roof, RoofLight, RoofSeam, Frame, Interior, Door,
            Glass, GlassLight, GlassDark, Equipment, Orange, Tire,
            Jet, JetLight, JetDark, Canopy, Flash
        }

        private static readonly string[] Colors =
        {
            "657950", "71845A", "586F4B", "86906A", "506B51", "566D60", "A8A077", "657F4E",
            "253F39", "36594A", "53715A", "466749", "68865C", "69574A", "69736A", "8A9080",
            "494F54", "525B61", "596061", "7A8175", "808782", "989A8D", "646C67", "43494A",
            "E1E3D1", "DFC371", "B65B42", "76A8BF", "85C2A0",
            "A3A393", "797F74", "557471", "6E8B83", "466361", "394D4B", "323D3A", "607673",
            "376873", "639398", "2B4F59", "888362", "CE8253", "343C3B",
            "697B82", "A0A9A1", "4D626B", "294753", "D18A52"
        };

        [MenuItem("Tools/Verdant Airfield/Rebuild authored map")]
        private static void RebuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Meshes");
            Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            Material[] palette = MakePalette();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeLighting(MakeRenderProfile());
            MakeCamera();

            var terrain = new GameObject("01  Terrain and woodland").transform;
            BuildLandscape(terrain, palette);
            var pavement = new GameObject("02  Runway and movement area").transform;
            BuildMovementArea(pavement, palette);
            var buildings = new GameObject("03  Hangars and flight operations").transform;
            BuildFacilities(buildings, palette);
            var flightline = new GameObject("04  Flightline and ground equipment").transform;
            BuildFlightline(flightline, palette);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("The airfield scene could not be saved.");
            string[] dependencies = AssetDatabase.GetDependencies(ScenePath, true);
            string[] foreign = dependencies.Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
                && !path.StartsWith(Root + "/", StringComparison.Ordinal)).ToArray();
            if (foreign.Length != 0)
                throw new InvalidOperationException("Unexpected scene dependencies: " + string.Join(", ", foreign));
            Debug.Log($"Verdant Airfield saved. {dependencies.Length} dependencies, {scene.rootCount} scene roots.");
        }

        private static Material[] MakePalette()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit is required to author Verdant Airfield.");
            return Enum.GetValues(typeof(Tone)).Cast<Tone>().Select(tone =>
            {
                string path = Root + "/Materials/" + tone + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader) { name = tone.ToString() };
                    AssetDatabase.CreateAsset(mat, path);
                }
                ColorUtility.TryParseHtmlString("#" + Colors[(int)tone], out Color color);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", tone is Tone.Glass or Tone.GlassLight or Tone.GlassDark or Tone.Canopy
                    ? .42f : .07f);
                if (tone is Tone.BlueLight or Tone.GreenLight)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color.linear * .32f);
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }).ToArray();
        }

        private static UniversalRenderPipelineAsset MakeRenderProfile()
        {
            const string rendererPath = Root + "/Rendering/Airfield Forward Renderer.asset";
            const string pipelinePath = Root + "/Rendering/Airfield URP.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.msaaSampleCount = 1;
            pipeline.mainLightShadowmapResolution = 4096;
            pipeline.shadowDistance = 400;
            pipeline.shadowCascadeCount = 4;
            // Keep each flat-shaded submesh's palette binding stable in this Unity version.
            pipeline.useSRPBatcher = false;
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        private static void MakeLighting(UniversalRenderPipelineAsset pipeline)
        {
            var lighting = new GameObject("Daylight").AddComponent<Light>();
            lighting.type = LightType.Directional;
            lighting.transform.rotation = Quaternion.Euler(49, -34, 0);
            lighting.color = new Color(1f, .935f, .82f);
            lighting.intensity = 1.28f;
            lighting.shadows = LightShadows.Soft;
            lighting.shadowStrength = .86f;
            lighting.shadowBias = .06f;
            lighting.shadowNormalBias = .34f;
            RenderSettings.sun = lighting;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.52f, .61f, .69f);
            RenderSettings.ambientEquatorColor = new Color(.33f, .40f, .38f);
            RenderSettings.ambientGroundColor = new Color(.22f, .25f, .19f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            lighting.gameObject.AddComponent<AirfieldRenderProfile>().SetProfile(pipeline);
        }

        private static void MakeCamera()
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(CameraTemplate);
            if (template == null || !template.TryGetComponent(out Camera source))
                throw new InvalidOperationException("The production arcade camera prefab is missing.");

            var view = new GameObject("Main Camera") { tag = "MainCamera" };
            EditorUtility.CopySerialized(source, view.AddComponent<Camera>());
            if (template.TryGetComponent(out UniversalAdditionalCameraData urp))
                EditorUtility.CopySerialized(urp, view.AddComponent<UniversalAdditionalCameraData>());
            if (template.TryGetComponent(out AudioListener listener))
                EditorUtility.CopySerialized(listener, view.AddComponent<AudioListener>());

            // Read only the fixed framing fields. The scene uses a static composition and has no gameplay scripts.
            string serialized = File.ReadAllText(CameraTemplate);
            float pitch = Framing(serialized, "pitch");
            float yaw = Framing(serialized, "yaw");
            view.GetComponent<Camera>().orthographicSize = Framing(serialized, "orthographicSize");
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 center = new(0, 0, 5);
            view.transform.SetPositionAndRotation(center - rotation * Vector3.forward * (126 / Mathf.Sin(pitch * Mathf.Deg2Rad)), rotation);
        }

        private static float Framing(string prefab, string field)
        {
            Match match = Regex.Match(prefab, @"(?m)^  " + field + @": ([-.\d]+)\s*$");
            if (!match.Success) throw new InvalidOperationException($"Camera prefab has no {field} setting.");
            return float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static GameObject Surface(string name, Transform parent, AirfieldGeometry geometry, bool castShadows = true)
        {
            string path = Root + "/Meshes/" + name + ".asset";
            Mesh generated = geometry.CreateMesh(name, out Material[] materials);
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = generated;
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.CopySerialized(generated, mesh);
                UnityEngine.Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(mesh);
            }

            var obj = new GameObject(name);
            if (parent != null) obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            return obj;
        }

        private static GameObject Prefab(string name, AirfieldGeometry geometry)
        {
            GameObject source = Surface(name, null, geometry);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, Root + "/Prefabs/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(source);
            return prefab;
        }

        private static void Place(GameObject prefab, Transform parent, string name, float x, float z, float rotation = 0,
            float scale = 1, float y = .2f)
        {
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            placed.name = name;
            placed.transform.localPosition = new Vector3(x, y, z);
            placed.transform.localRotation = Quaternion.Euler(0, rotation, 0);
            placed.transform.localScale = Vector3.one * scale;
        }

        private static void Box(AirfieldGeometry geometry, Tone tone, float x, float y, float z,
            float width, float height, float depth, Tone? top = null) =>
            geometry.Box((int)tone, new Vector3(x, y, z), new Vector3(width, height, depth), top.HasValue ? (int)top : -1);

        private static Vector2 P(float x, float z) => new(x, z);

        private static void Line(AirfieldGeometry geometry, Tone tone, float x1, float z1, float x2, float z2,
            float width, float y) => geometry.Strip((int)tone, P(x1, z1), P(x2, z2), width, y);

        private static void Pad(AirfieldGeometry geometry, Tone tone, float x, float z, float width, float depth, float y) =>
            geometry.Ground((int)tone, x, z, width, depth, y);
    }
}

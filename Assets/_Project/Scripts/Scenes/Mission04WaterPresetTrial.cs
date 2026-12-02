using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // M04-only comparison. Never edit vendor materials or the accepted scene geometry.
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class Mission04WaterPresetTrial : MonoBehaviour
    {
        [SerializeField] private Material baseline;
        [SerializeField] private Material[] presets;
        private static readonly string[] Names = { "WATER04", "Clear Lite", "Genshin Lite", "Wavy Lite" };
        private MeshRenderer target;
        private Material original;
        private Material[] preview;
        private int current;
        private bool showPanel = true;
        // Preserve WATER07 serialized array: Clear, Genshin, Wavy 2.
        private static readonly int[] SourceIndices = { 2, 5, 3 };

        public void Configure(Material flat, Material[] materials)
        {
            baseline = flat;
            presets = materials;
        }

        private void OnEnable()
        {
            target = GetComponent<MeshRenderer>();
            if (!baseline || presets == null || presets.Length != 8)
            { Debug.LogError("WATER08: missing comparison materials.", this); enabled = false; return; }
            foreach (var m in presets)
                if (!m || !m.shader || !m.shader.isSupported)
                { Debug.LogError("WATER08: missing or unsupported Uber preset.", this); enabled = false; return; }
            original = target.sharedMaterial;
            preview = new Material[SourceIndices.Length];
            Select(0);
        }

        private void Select(int index)
        {
            if (index == 0) target.sharedMaterial = baseline;
            else
            {
                int i = index - 1;
                if (!preview[i])
                {
                    var copy = new Material(presets[SourceIndices[i]]) { name = Names[index] + " (M04 preview)" };
                    Tune(copy, i);
                    preview[i] = copy;
                }
                target.sharedMaterial = preview[i];
            }
            current = index;
            Debug.Log("WATER08: " + Names[current], this);
        }

        private static void Tune(Material m, int i)
        {
            // No displacement on the existing coarse plane; isolate animated normals.
            foreach (string key in new[] { "_ENABLECAUSTICS", "_ENABLEREFRACTION", "_ENABLEPLANERREFLECTION",
                "_ENABLESHORELINE", "_ENABLE_UNDERWATERLAYER", "_ENABLEWAVE" }) Toggle(m, key, false);
            Toggle(m, "_ENABLENORMAL", true);
            Set(m, "_Enable_SurfaceFoam", 0f);
            Set(m, "_Enable_Intersection", 0f);
            Set(m, "_DistanceMask_Start", 250f);
            Set(m, "_DistanceMask_Fade", 150f);
            Set(m, "_Water_Depth", 4f);
            Set(m, "_Reflection_Strength", .05f);
            Set(m, "_ShoreFade", 1f);
            Set(m, "_ShoreFade_Smoothness", .22f);
            Set(m, "_Normal_Scale", i == 0 ? .25f : i == 1 ? .35f : .5f);
            Set(m, "_Normal_Pan", i == 0 ? .09f : i == 1 ? .11f : .15f);
            Set(m, "_Normal_Strength", i == 0 ? .16f : i == 1 ? .24f : .35f);
            Set(m, "_Normal_DistanceStrength", i == 0 ? .10f : i == 1 ? .16f : .22f);
            Set(m, "_Specular_Size", .25f);
            Set(m, "_Specular_Spread", .15f);
            Set(m, "_Specular_Hardness", .3f);
            m.SetColor("_Specular_Color", new Color(1.3f, 1.3f, 1.3f, 1f));
            m.SetColor("_Color_Shallow", new Color(.30f, .62f, .69f, 1f));
            m.SetColor("_Color_Deep", new Color(.16f, .39f, .52f, 1f));
        }

        private static void Set(Material m, string property, float value)
        {
            if (m.HasProperty(property)) m.SetFloat(property, value);
        }

        private static void Toggle(Material m, string keyword, bool on)
        {
            Set(m, keyword, on ? 1f : 0f);
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        private void Update()
        {
            if (preview == null || !Application.isFocused || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f8Key.wasPressedThisFrame) showPanel = !showPanel;
            if (k.digit0Key.wasPressedThisFrame) Select(0);
            else if (k.digit1Key.wasPressedThisFrame) Select(1);
            else if (k.digit2Key.wasPressedThisFrame) Select(2);
            else if (k.digit3Key.wasPressedThisFrame) Select(3);

        }

        private void OnGUI()
        {
            if (!showPanel || preview == null) return;
            GUI.Box(new Rect(12, 12, 366, 88), GUIContent.none);
            GUI.Label(new Rect(22, 18, 346, 21), "WATER08 / " + current + " - " + Names[current] + "   (F8 hide)");
            GUI.Label(new Rect(22, 39, 346, 21), "0 Flat   1 Clear Lite");
            GUI.Label(new Rect(22, 60, 346, 21), "2 Genshin Lite   3 Wavy Lite");
        }

        private void OnDisable()
        {
            if (preview == null) return;
            if (target) target.sharedMaterial = original;
            foreach (var material in preview) if (material) Destroy(material);
            preview = null;
        }
    }
}

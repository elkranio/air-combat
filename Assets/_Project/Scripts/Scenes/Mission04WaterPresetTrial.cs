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
        private static readonly string[] Names = { "WATER04", "Murky", "Wavy", "Clear", "Wavy 2", "Tropical", "Genshin", "Anime", "Old School" };
        private MeshRenderer target;
        private Material original;
        private Material[] preview;
        private int current;
        private bool showPanel = true;
        private static readonly int Planar = Shader.PropertyToID("_ENABLEPLANERREFLECTION");

        public void Configure(Material flat, Material[] materials)
        {
            baseline = flat;
            presets = materials;
        }

        private void OnEnable()
        {
            target = GetComponent<MeshRenderer>();
            if (!baseline || presets == null || presets.Length != 8)
            { Debug.LogError("WATER07: missing comparison materials.", this); enabled = false; return; }
            foreach (var m in presets)
                if (!m || !m.shader || !m.shader.isSupported)
                { Debug.LogError("WATER07: missing or unsupported Uber preset.", this); enabled = false; return; }
            original = target.sharedMaterial;
            preview = new Material[8];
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
                    var copy = new Material(presets[i]) { name = presets[i].name + " (M04 preview)" };
                    // No planar reflection volume in M04. Use probe fallback instead.
                    if (copy.HasProperty(Planar)) copy.SetFloat(Planar, 0f);
                    copy.DisableKeyword("_ENABLEPLANERREFLECTION");
                    preview[i] = copy;
                }
                target.sharedMaterial = preview[i];
            }
            current = index;
            Debug.Log("WATER07: " + Names[current], this);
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
            else if (k.digit4Key.wasPressedThisFrame) Select(4);
            else if (k.digit5Key.wasPressedThisFrame) Select(5);
            else if (k.digit6Key.wasPressedThisFrame) Select(6);
            else if (k.digit7Key.wasPressedThisFrame) Select(7);
            else if (k.digit8Key.wasPressedThisFrame) Select(8);
        }

        private void OnGUI()
        {
            if (!showPanel || preview == null) return;
            GUI.Box(new Rect(12, 12, 366, 88), GUIContent.none);
            GUI.Label(new Rect(22, 18, 346, 21), "WATER07 / " + current + " - " + Names[current] + "   (F8 hide)");
            GUI.Label(new Rect(22, 39, 346, 21), "0 Flat   1 Murky   2 Wavy   3 Clear   4 Wavy 2");
            GUI.Label(new Rect(22, 60, 346, 21), "5 Tropical   6 Genshin   7 Anime   8 Old School");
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

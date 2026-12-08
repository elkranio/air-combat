using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Temporary, scene-local art review; never owns the render pipeline.
    [DisallowMultipleComponent, RequireComponent(typeof(Light))]
    public sealed class Phase01LightingReview : MonoBehaviour
    {
        private struct LightingPreset
        {
            public readonly string Name;
            public readonly float Pitch, Intensity, ShadowStrength;
            public readonly Color Sun, Sky, Equator, Ground;

            public LightingPreset(string name, float pitch, float intensity, float shadowStrength,
                Color sun, Color sky, Color equator, Color ground)
            {
                Name = name;
                Pitch = pitch;
                Intensity = intensity;
                ShadowStrength = shadowStrength;
                Sun = sun;
                Sky = sky;
                Equator = equator;
                Ground = ground;
            }
        }

        private static readonly LightingPreset[] Presets =
        {
            new LightingPreset("A - Golden Daylight", 45f, 1.42f, .78f,
                new Color(1f, .8863f, .7451f), new Color(.58f, .65f, .73f),
                new Color(.35f, .40f, .45f), new Color(.25f, .27f, .29f)),
            new LightingPreset("B - Premium Military", 50f, 1.24f, .88f,
                new Color(.9569f, .9451f, .9059f), new Color(.45f, .51f, .60f),
                new Color(.25f, .29f, .34f), new Color(.16f, .19f, .23f)),
            new LightingPreset("C - Arcade Cinematic", 38f, 1.55f, .82f,
                new Color(1f, .8275f, .6275f), new Color(.50f, .64f, .78f),
                new Color(.26f, .37f, .48f), new Color(.17f, .23f, .30f))
        };

        private Light sun;
        private Quaternion baselineRotation;
        private Color baselineSun, baselineSky, baselineEquator, baselineGround;
        private float baselineIntensity, baselineShadow, baselineAmbientIntensity;
        private AmbientMode baselineMode;
        private bool captured, showLegend = true;
        private int selected;
        private int paletteIndex;
        private Phase01PalettePreview palette;

        private bool IsActiveScene => gameObject.scene == SceneManager.GetActiveScene();

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            sun = GetComponent<Light>();
            if (IsActiveScene) SelectPalette(0);
        }

        private void CaptureBaseline()
        {
            baselineRotation = sun.transform.rotation;
            baselineSun = sun.color;
            baselineIntensity = sun.intensity;
            baselineShadow = sun.shadowStrength;
            baselineSky = RenderSettings.ambientSkyColor;
            baselineEquator = RenderSettings.ambientEquatorColor;
            baselineGround = RenderSettings.ambientGroundColor;
            baselineMode = RenderSettings.ambientMode;
            baselineAmbientIntensity = RenderSettings.ambientIntensity;
            selected = 0;
            captured = true;
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsActiveScene) return;
            if (!captured) SelectPalette(0);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            int index = -1;
            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) index = 0;
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) index = 1;
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) index = 2;
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) index = 3;
            if (index >= 0)
            {
                if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
                {
                    // Historical light comparison always uses the original material palette.
                    SelectPalette(0);
                    SelectPreset(index);
                }
                else SelectPalette(index);
            }
            if (keyboard.hKey.wasPressedThisFrame) showLegend = !showLegend;
        }

        // All palette trials use the accepted Golden Daylight lighting.
        public void SelectPalette(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            if (!captured) CaptureBaseline();
            if (selected != 1) SelectPreset(1);
            if (index != 0 && palette == null) palette = new Phase01PalettePreview(gameObject.scene);
            palette?.Apply(index);
            paletteIndex = index;
            Debug.Log("VISUAL02: " + Phase01PalettePreview.Names[index], this);
        }

        // Also callable by a targeted Play Mode review from the Unity CLI.
        public void SelectPreset(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > Presets.Length) return;
            if (!captured) CaptureBaseline();
            selected = index;
            if (index == 0)
            {
                RestoreSun();
                RestoreAmbient();
            }
            else
            {
                var preset = Presets[index - 1];
                var angles = baselineRotation.eulerAngles;
                sun.transform.rotation = Quaternion.Euler(preset.Pitch, angles.y, angles.z);
                sun.color = preset.Sun;
                sun.intensity = preset.Intensity;
                sun.shadowStrength = preset.ShadowStrength;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = preset.Sky;
                RenderSettings.ambientEquatorColor = preset.Equator;
                RenderSettings.ambientGroundColor = preset.Ground;
                RenderSettings.ambientIntensity = baselineAmbientIntensity;
            }
            Debug.Log("VISUAL01: " + CurrentName, this);
        }

        private string CurrentName => selected == 0 ? "0 - Original" : Presets[selected - 1].Name;

        private void RestoreSun()
        {
            if (!sun) return;
            sun.transform.rotation = baselineRotation;
            sun.color = baselineSun;
            sun.intensity = baselineIntensity;
            sun.shadowStrength = baselineShadow;
        }

        private void RestoreAmbient()
        {
            RenderSettings.ambientMode = baselineMode;
            RenderSettings.ambientSkyColor = baselineSky;
            RenderSettings.ambientEquatorColor = baselineEquator;
            RenderSettings.ambientGroundColor = baselineGround;
            RenderSettings.ambientIntensity = baselineAmbientIntensity;
        }

        private void OnDisable()
        {
            palette?.Dispose();
            palette = null;
            paletteIndex = 0;
            if (!captured) return;
            RestoreSun();
            if (IsActiveScene) RestoreAmbient();
            captured = false;
        }

        private void OnGUI()
        {
            if (!captured || !showLegend || !IsActiveScene) return;
            float width = Mathf.Min(510f, Screen.width - 16f);
            if (width <= 0f) return;
            GUI.Box(new Rect(8f, 8f, width, 73f), GUIContent.none);
            GUI.Label(new Rect(18f, 13f, width - 20f, 20f), "VISUAL02 | " + Phase01PalettePreview.Names[paletteIndex]);
            GUI.Label(new Rect(18f, 33f, width - 20f, 20f), "Light: " + CurrentName + " | Shift+0-3: lighting review");
            GUI.Label(new Rect(18f, 53f, width - 20f, 20f), "0 Original | 1 Verdant | 2 Dry Summer | 3 Arcade | H Hide");
        }
    }

    // Runtime-only material copies, one per affected source material. No AssetDatabase,
    // no asset edits, no cumulative tinting, and no global renderer or pipeline changes.
    internal sealed class Phase01PalettePreview
    {
        internal static readonly string[] Names =
        {
            "0 - Original palette", "1 - Verdant Calm", "2 - Dry Summer", "3 - Arcade Contrast"
        };

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");

        // Authored material RGB, not screen colors. Each row is Verdant / Summer / Arcade.
        private static readonly Dictionary<string, Color[]> Colors = new Dictionary<string, Color[]>
        {
            { "Meadow",       Trio(0x718C53, 0xA29B5D, 0x72A34C) },
            { "MeadowDeep",   Trio(0x68834E, 0x969158, 0x659449) },
            { "MeadowLight",  Trio(0x7C955C, 0xACA665, 0x80AF55) },
            { "Hill",         Trio(0x677F55, 0x92905E, 0x638B51) },
            { "Verge",        Trio(0x80945F, 0xB0A66B, 0x89AE59) },
            { "GrassDry",     Trio(0xA69D6E, 0xC0AD70, 0xBCA565) },
            { "Moss",         Trio(0x506B48, 0x73764B, 0x477D45) },
            { "Pine",         Trio(0x355D4B, 0x485D3F, 0x216A53) },
            { "PineDeep",     Trio(0x294638, 0x354A33, 0x174A40) },
            { "PineTip",      Trio(0x53764C, 0x687A49, 0x459351) },
            { "Broadleaf",    Trio(0x537749, 0x748147, 0x43894A) },
            { "BroadleafTip", Trio(0x75914F, 0x9A9C53, 0x72A94C) },
            { "Fern",         Trio(0x597847, 0x81864D, 0x50A05A) },
            { "Bark",         Trio(0x62584A, 0x776045, 0x6E5542) },
            { "Stone",        Trio(0x77786D, 0x8B8069, 0x75837C) },
            { "StoneLight",   Trio(0x99978A, 0xAA9A7D, 0x99A39A) },
            { "Concrete",     Trio(0xA1A59A, 0xA9A295, 0xA5AEA7) },
            { "ConcreteLight",Trio(0xB8BAAD, 0xC2B8A0, 0xC2C6B9) },
            { "Roof",         Trio(0x35636A, 0x44686C, 0x2F7884) },
            { "RoofLight",    Trio(0x567D80, 0x608083, 0x5099A0) },
            { "RoofSeam",     Trio(0x2C4E53, 0x344E50, 0x245560) },
            { "Wall",         Trio(0xC4C5B2, 0xD4C1A1, 0xD3D0B7) },
            { "WallShade",    Trio(0x8D9688, 0xA49681, 0x8C9C97) },
            { "Tarmac",       Trio(0x343F46, 0x3D4145, 0x303E4A) },
            { "TarmacCool",   Trio(0x45535A, 0x505456, 0x405463) },
            { "TarmacWarm",   Trio(0x535C5B, 0x60615C, 0x53646B) },
            { "Shoulder",     Trio(0x827F6D, 0xA29375, 0x8E927B) }
        };

        private sealed class SlotSet
        {
            internal Renderer Renderer;
            internal Material[] Original;
            internal Material[] Preview;
        }

        private readonly List<SlotSet> slots = new List<SlotSet>();
        private readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

        internal Phase01PalettePreview(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var original = renderer.sharedMaterials;
                Material[] preview = null;
                for (int i = 0; i < original.Length; i++)
                {
                    var source = original[i];
                    if (!source || !source.HasProperty(BaseColor) || !Colors.ContainsKey(source.name)) continue;
                    if (!copies.TryGetValue(source, out var copy))
                    {
                        copy = new Material(source) { name = source.name + " (VISUAL02)", hideFlags = HideFlags.HideAndDontSave };
                        copies.Add(source, copy);
                    }
                    if (preview == null) preview = (Material[])original.Clone();
                    preview[i] = copy;
                }
                if (preview != null) slots.Add(new SlotSet { Renderer = renderer, Original = original, Preview = preview });
            }
            Debug.Log($"VISUAL02: {copies.Count} source materials, {slots.Count} renderers captured.");
        }

        internal void Apply(int index)
        {
            if (index > 0)
            {
                foreach (var pair in copies)
                {
                    var color = Colors[pair.Key.name][index - 1];
                    color.a = pair.Key.GetColor(BaseColor).a;
                    pair.Value.SetColor(BaseColor, color);
                    if (pair.Value.HasProperty(LegacyColor)) pair.Value.SetColor(LegacyColor, color);
                }
            }
            foreach (var slot in slots)
                if (slot.Renderer) slot.Renderer.sharedMaterials = index == 0 ? slot.Original : slot.Preview;
        }

        internal void Dispose()
        {
            Apply(0);
            foreach (var copy in copies.Values)
                if (copy) Object.Destroy(copy);
            copies.Clear();
            slots.Clear();
        }

        private static Color[] Trio(uint a, uint b, uint c) => new[] { Rgb(a), Rgb(b), Rgb(c) };
        private static Color Rgb(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}

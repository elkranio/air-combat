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

        private bool IsActiveScene => gameObject.scene == SceneManager.GetActiveScene();

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            sun = GetComponent<Light>();
            if (IsActiveScene) CaptureBaseline();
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
            if (!captured) CaptureBaseline();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) SelectPreset(0);
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SelectPreset(1);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SelectPreset(2);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SelectPreset(3);
            if (keyboard.hKey.wasPressedThisFrame) showLegend = !showLegend;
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
            if (!captured) return;
            RestoreSun();
            if (IsActiveScene) RestoreAmbient();
            captured = false;
        }

        private void OnGUI()
        {
            if (!captured || !showLegend || !IsActiveScene) return;
            float width = Mathf.Min(390f, Screen.width - 16f);
            if (width <= 0f) return;
            GUI.Box(new Rect(8f, 8f, width, 54f), GUIContent.none);
            GUI.Label(new Rect(18f, 13f, width - 20f, 20f), "VISUAL01 | " + CurrentName);
            GUI.Label(new Rect(18f, 34f, width - 20f, 20f), "0 Original  |  1 A  |  2 B  |  3 C  |  H Hide");
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        private Phase01TerrainPreview terrain;
        private int terrainIndex = -1;
        private Phase01WoodlandPreview woodland;
        private int woodlandIndex = -1;
        private Phase01ForestFloorPreview forestFloor;
        private int floorIndex = -1;
        private int foliageIndex = -1;
        private Phase01PostPreview postPreview;
        private int postIndex = -1;
        private int cinematicIndex = -1;
        private int exposureIndex = -1;
        private int finalGradeIndex = -1;
        private static readonly string[] FinalGradeNames =
            { "0 - Daylight control (VISUAL13/2)", "1 - Daylight Clear",
              "2 - Daylight Open", "3 - Daylight Vivid" };
        private static readonly string[] ExposureNames =
            { "0 - ACES Original (+0.25 EV)", "1 - ACES Bright (+0.40 EV)",
              "2 - ACES Daylight (+0.55 EV)", "3 - ACES Sunny (+0.70 EV)" };
        private static readonly string[] CinematicNames =
            { "0 - Clean Contrast control", "1 - Soft Cinematic", "2 - Balanced Cinematic", "3 - ACES control" };
        private static readonly string[] FoliageNames =
            { "0 - Arcade foliage control", "1 - Fresh Leaf", "2 - Deep Leaf", "3 - Cool Leaf" };

        private bool IsActiveScene => gameObject.scene == SceneManager.GetActiveScene();

        // Editor bake gate: do not persist a partially restored or failed preview.
        public bool IsApprovedFinalGradeActive => Application.isPlaying && IsActiveScene && captured
            && finalGradeIndex == 1 && exposureIndex == 2 && postIndex == 3 && postPreview != null
            && foliageIndex == 2 && floorIndex == 3 && woodlandIndex == 7
            && terrainIndex == 10 && paletteIndex == 3 && selected == 1;
        public Volume ApprovedPreviewVolume => IsApprovedFinalGradeActive ? postPreview.ActiveVolume : null;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            sun = GetComponent<Light>();
            if (IsActiveScene) SelectFinalGrade(1);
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
            if (!captured) SelectFinalGrade(1);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            int index = -1;
            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) index = 0;
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) index = 1;
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) index = 2;
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) index = 3;
            if (index >= 0)
            {
                bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
                bool alt = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
                if (ctrl && alt && shift) SelectWoodland(index);
                else if (ctrl && alt) SelectContrast(index);
                else if (ctrl && shift) SelectGreen(index);
                else if (shift)
                {
                    // Historical light comparison always uses the original material palette.
                    SelectPalette(0);
                    SelectPreset(index);
                }
                else if (alt) SelectPalette(index);
                else if (ctrl) SelectTerrain(index);
                else if (keyboard.dKey.isPressed) SelectDensity(index);
                else if (keyboard.cKey.isPressed) SelectComposition(index);
                else if (keyboard.fKey.isPressed) SelectGroundIntegration(index);
                else if (keyboard.lKey.isPressed) SelectFoliage(index);
                else if (keyboard.pKey.isPressed) SelectPostProcessing(index);
                else if (keyboard.tKey.isPressed) SelectCinematic(index);
                else if (keyboard.eKey.isPressed) SelectExposure(index);
                else SelectFinalGrade(index);
            }
            if (keyboard.hKey.wasPressedThisFrame) showLegend = !showLegend;
        }

        // VISUAL14: final micro-adjustments around the accepted VISUAL13/2.
        public void SelectFinalGrade(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            SelectExposure(2);
            if (postPreview == null || postIndex != 3 || exposureIndex != 2) return;
            try
            {
                postPreview.ApplyFinalGrade(index);
                finalGradeIndex = index;
                Debug.Log("VISUAL14: " + FinalGradeNames[index], this);
            }
            catch (System.Exception ex)
            {
                ClearPostProcessing();
                postIndex = 0;
                Debug.LogError("VISUAL14: restored ungraded control: " + ex, this);
            }
        }

        // VISUAL13: exact ACES control and exposure-only variants.
        public void SelectExposure(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            SelectPostProcessing(3);
            if (postPreview == null || postIndex != 3) return;
            try
            {
                postPreview.ApplyExposure(index);
                exposureIndex = index;
                Debug.Log("VISUAL13: " + ExposureNames[index], this);
            }
            catch (System.Exception ex)
            {
                ClearPostProcessing();
                postIndex = 0;
                Debug.LogError("VISUAL13: restored ungraded control: " + ex, this);
            }
        }

        // VISUAL12: exact VISUAL11/1 and /3 endpoints, with two brighter ACES grades.
        public void SelectCinematic(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            SelectPostProcessing(index == 0 ? 1 : 3);
            if (postPreview == null || postIndex != (index == 0 ? 1 : 3)) return;
            try
            {
                if (index == 1 || index == 2) postPreview.ApplyCinematic(index);
                cinematicIndex = index;
                Debug.Log("VISUAL12: " + CinematicNames[index], this);
            }
            catch (System.Exception ex)
            {
                ClearPostProcessing();
                postIndex = 0;
                Debug.LogError("VISUAL12: restored ungraded control: " + ex, this);
            }
        }

        // VISUAL11: exact VISUAL10/2 nature baseline, vary only the camera post stack.
        public void SelectPostProcessing(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            if (foliageIndex != 2 || floorIndex != 3 || woodlandIndex != 7 ||
                terrainIndex != 10 || paletteIndex != 3 || selected != 1)
                SelectFoliage(2);
            if (foliageIndex != 2 || forestFloor == null || floorIndex != 3 || selected != 1) return;
            cinematicIndex = -1;
            exposureIndex = -1;
            finalGradeIndex = -1;
            try
            {
                if (index > 0) postPreview ??= new Phase01PostPreview(gameObject.scene);
                postPreview?.Apply(index);
                postIndex = index;
                Debug.Log("VISUAL11: " + Phase01PostPreview.Names[index], this);
            }
            catch (System.Exception ex)
            {
                ClearPostProcessing();
                postIndex = 0;
                Debug.LogError("VISUAL11: restored ungraded control: " + ex, this);
            }
        }

        private void ClearPostProcessing()
        {
            postPreview?.Dispose();
            postPreview = null;
            postIndex = -1;
            cinematicIndex = -1;
            exposureIndex = -1;
            finalGradeIndex = -1;
        }

        // VISUAL10: fix the forest-floor strength for the foliage-only comparison.
        public void SelectFoliage(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            SelectGroundIntegration(3);
            if (floorIndex != 3 || forestFloor == null || palette == null) return;
            try
            {
                // Reduce the VISUAL09/3 effect by 10% (32% -> 28.8% in dense cores).
                forestFloor.Apply(3, .90f);
                palette.ApplyFoliage(index);
                foliageIndex = index;
                Debug.Log("VISUAL10: " + FoliageNames[index], this);
            }
            catch (System.Exception ex)
            {
                // Restore both broadleaf colors and the exact historical floor treatment.
                palette.ApplyFoliage(0);
                SelectGroundIntegration(3);
                Debug.LogError("VISUAL10: restored Forest Bed control: " + ex, this);
            }
        }

        private void ClearFoliage()
        {
            ClearPostProcessing();
            if (foliageIndex >= 0) palette?.ApplyFoliage(0);
            foliageIndex = -1;
        }

        // VISUAL09: exact accepted Soft Edges, with three local forest-floor treatments.
        public void SelectGroundIntegration(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            ClearFoliage();
            if (woodlandIndex != 7 || terrainIndex != 10 || paletteIndex != 3 || selected != 1)
                SelectComposition(1);
            if (woodlandIndex != 7 || terrainIndex != 10 || woodland == null) return;
            try
            {
                if (index > 0) forestFloor ??= new Phase01ForestFloorPreview(gameObject.scene, woodland.GetSoftEdgeAnchors());
                forestFloor?.Apply(index);
                floorIndex = index;
                Debug.Log("VISUAL09: " + Phase01ForestFloorPreview.Names[index], this);
            }
            catch (System.Exception ex)
            {
                forestFloor?.Dispose();
                forestFloor = null;
                floorIndex = 0;
                Debug.LogError("VISUAL09: restored Soft Edges control: " + ex, this);
            }
        }

        private void ClearForestFloor()
        {
            ClearFoliage();
            forestFloor?.Dispose();
            forestFloor = null;
            floorIndex = -1;
        }

        // VISUAL08: exact VISUAL07/2 control and three composition refinements.
        public void SelectComposition(int index)
        {
            if (index < 0 || index > 3) return;
            SelectWoodland(index == 0 ? 5 : index + 6);
        }

        // VISUAL07: same original trees, new placement/density only.
        public void SelectDensity(int index)
        {
            if (index < 0 || index > 3) return;
            SelectWoodland(index == 0 ? 0 : index + 3);
        }

        // VISUAL06 uses 1-3, VISUAL07 4-6, VISUAL08 7-9; original 0 is retained.
        public void SelectWoodland(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index >= Phase01WoodlandPreview.Names.Length) return;
            SelectContrast(3);
            if (terrainIndex != 10) return;
            try
            {
                if (index > 0) woodland ??= new Phase01WoodlandPreview(gameObject.scene);
                woodland?.Apply(index);
                woodlandIndex = index;
                Debug.Log(WoodlandReviewName, this);
            }
            catch (System.Exception ex)
            {
                woodland?.Dispose();
                woodland = null;
                woodlandIndex = 0;
                Debug.LogError("Woodland review: restored original woodland: " + ex, this);
            }
        }

        private string WoodlandReviewName => woodlandIndex == 5
            ? "VISUAL08 | 0 - Woodland control (VISUAL07/2)"
            : (woodlandIndex >= 7 ? "VISUAL08 | " : woodlandIndex > 0 && woodlandIndex < 4 ? "VISUAL06 | " : "VISUAL07 | ")
                + Phase01WoodlandPreview.Names[woodlandIndex];

        // VISUAL05: exact Lush control and three small local contrast steps.
        public void SelectContrast(int index)
        {
            if (index < 0 || index > 3) return;
            SelectTerrain(index + 7);
        }

        // VISUAL04 compares colors only, starting from the exact VISUAL03 Natural Green.
        public void SelectGreen(int index)
        {
            if (index < 0 || index > 3) return;
            SelectTerrain(index == 0 ? 1 : index + 3);
        }

        // Ground-only trials: all other objects retain Arcade Contrast under Golden Daylight.
        // Indices 0-3 retain VISUAL03, 4-6 VISUAL04, 7-10 VISUAL05; only 2/3 redistribute faces.
        public void SelectTerrain(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index >= Phase01TerrainPreview.Names.Length) return;
            SelectPalette(3);
            if (index > 0)
            {
                try
                {
                    terrain ??= new Phase01TerrainPreview(gameObject.scene);
                    terrain.Apply(index);
                }
                catch (System.Exception ex)
                {
                    terrain?.Dispose();
                    terrain = null;
                    terrainIndex = 0;
                    Debug.LogError("Terrain review failed; restored Arcade control: " + ex, this);
                    return;
                }
            }
            terrainIndex = index;
            Debug.Log(TerrainReviewName, this);
        }

        // All palette trials use the accepted Golden Daylight lighting.
        public void SelectPalette(int index)
        {
            if (!Application.isPlaying || !IsActiveScene || index < 0 || index > 3) return;
            if (!captured) CaptureBaseline();
            ClearForestFloor();
            woodland?.Restore();
            woodlandIndex = -1;
            terrain?.Restore();
            terrainIndex = -1;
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
            ClearPostProcessing();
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

        private string TerrainReviewName => terrainIndex == 1
            ? "VISUAL04 | 0 - Natural Green"
            : (terrainIndex >= 7 ? "VISUAL05 | " : terrainIndex >= 4 ? "VISUAL04 | " : "VISUAL03 | ")
                + Phase01TerrainPreview.Names[terrainIndex];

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
            ClearForestFloor();
            woodland?.Dispose();
            woodland = null;
            woodlandIndex = -1;
            terrain?.Dispose();
            terrain = null;
            terrainIndex = -1;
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
            float width = Mathf.Min(690f, Screen.width - 16f);
            if (width <= 0f) return;
            GUI.Box(new Rect(8f, 8f, width, 293f), GUIContent.none);
            GUI.Label(new Rect(18f, 13f, width - 20f, 20f), finalGradeIndex >= 0
                ? "VISUAL14 | " + FinalGradeNames[finalGradeIndex]
                : exposureIndex >= 0 ? "VISUAL13 | " + ExposureNames[exposureIndex]
                : cinematicIndex >= 0 ? "VISUAL12 | " + CinematicNames[cinematicIndex]
                : postIndex >= 0 ? "VISUAL11 | " + Phase01PostPreview.Names[postIndex]
                : foliageIndex >= 0 ? "VISUAL10 | " + FoliageNames[foliageIndex] + " | Floor 90%"
                : floorIndex >= 0 ? "VISUAL09 | " + Phase01ForestFloorPreview.Names[floorIndex]
                : woodlandIndex >= 0 ? WoodlandReviewName
                : terrainIndex >= 0 ? TerrainReviewName
                : "VISUAL02 | " + Phase01PalettePreview.Names[paletteIndex]);
            GUI.Label(new Rect(18f, 33f, width - 20f, 20f), "Light: " + CurrentName + " | Palette: " + Phase01PalettePreview.Names[paletteIndex]);
            GUI.Label(new Rect(18f, 53f, width - 20f, 20f), "0 Control | 1 Clear | 2 Open | 3 Vivid | H Hide");
            GUI.Label(new Rect(18f, 73f, width - 20f, 20f), "Ctrl+Shift+0-3: VISUAL04 | Ctrl+0-3: VISUAL03");
            GUI.Label(new Rect(18f, 93f, width - 20f, 20f), "Alt+0-3: palettes | Shift+0-3: lighting");
            GUI.Label(new Rect(18f, 113f, width - 20f, 20f), "Ctrl+Alt+0-3: VISUAL05 contrast");
            GUI.Label(new Rect(18f, 133f, width - 20f, 20f), "Ctrl+Alt+Shift+0-3: VISUAL06 (rejected small trees)");
            GUI.Label(new Rect(18f, 153f, width - 20f, 20f), "Hold D + 0-3: VISUAL07 density");
            GUI.Label(new Rect(18f, 173f, width - 20f, 20f), "Hold C + 0-3: VISUAL08 composition");
            GUI.Label(new Rect(18f, 193f, width - 20f, 20f), "Hold F + 0-3: VISUAL09 forest floor");
            GUI.Label(new Rect(18f, 213f, width - 20f, 20f), "Hold L + 0-3: VISUAL10 foliage");
            GUI.Label(new Rect(18f, 233f, width - 20f, 20f), "Hold P + 0-3: VISUAL11 original post grades");
            GUI.Label(new Rect(18f, 253f, width - 20f, 20f), "Hold T + 0-3: VISUAL12 cinematic grades");
            GUI.Label(new Rect(18f, 273f, width - 20f, 20f), "Hold E + 0-3: VISUAL13 exposure");
        }
    }

    // Workbench-only URP Volume. Keep the saved camera, renderer and assets intact.
    internal sealed class Phase01PostPreview
    {
        internal static readonly string[] Names =
            { "0 - Ungraded (VISUAL10/2)", "1 - Clean Contrast", "2 - Neutral", "3 - ACES" };
        private const int ReviewLayer = 30;
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly bool originalPost;
        private readonly LayerMask originalMask;
        private GameObject holder;
        private VolumeProfile profile;
        private Volume volume;
        internal Volume ActiveVolume => volume;
        private ColorAdjustments grading;
        private Tonemapping tonemapping;
        private LiftGammaGain liftGammaGain;
        private bool disposed;

        internal Phase01PostPreview(Scene scene)
        {
            Camera camera = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
            {
                if (!candidate.isActiveAndEnabled || !candidate.CompareTag("MainCamera")) continue;
                if (camera) throw new System.InvalidOperationException("Ambiguous main camera.");
                camera = candidate;
            }
            if (!camera || !camera.allowHDR || !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                throw new System.InvalidOperationException("Expected the authored HDR URP main camera.");
            cameraData = data;
            originalPost = cameraData.renderPostProcessing;
            originalMask = cameraData.volumeLayerMask;
            // Isolate from other authored scene volumes, without editing project layer names.
            // Refuse to commandeer a layer that already contains a Volume.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var loaded = SceneManager.GetSceneAt(i);
                if (!loaded.isLoaded) continue;
                foreach (var root in loaded.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Volume>(true))
                    if (candidate.gameObject.layer == ReviewLayer)
                        throw new System.InvalidOperationException("Review volume layer already in use.");
            }
            try
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "VISUAL11 temporary grading";
                profile.hideFlags = HideFlags.HideAndDontSave;
                grading = profile.Add<ColorAdjustments>(true);
                tonemapping = profile.Add<Tonemapping>(true);
                liftGammaGain = profile.Add<LiftGammaGain>(true);
                liftGammaGain.active = false;
                grading.colorFilter.value = Color.white;
                grading.hueShift.value = 0f;
                grading.saturation.value = 0f;
                // No stylized filter, glow, lens effect or blur during tone comparison.
                var whiteBalance = profile.Add<WhiteBalance>(true);
                whiteBalance.temperature.value = 0f;
                whiteBalance.tint.value = 0f;
                profile.Add<Bloom>(true).intensity.value = 0f;
                profile.Add<Vignette>(true).intensity.value = 0f;
                profile.Add<MotionBlur>(true).intensity.value = 0f;
                profile.Add<DepthOfField>(true).mode.value = DepthOfFieldMode.Off;
                profile.Add<ChromaticAberration>(true).intensity.value = 0f;
                profile.Add<FilmGrain>(true).intensity.value = 0f;
                profile.Add<LensDistortion>(true).intensity.value = 0f;
                holder = new GameObject("VISUAL11 Runtime Volume");
                holder.SetActive(false);
                holder.hideFlags = HideFlags.HideAndDontSave;
                holder.layer = ReviewLayer;
                volume = holder.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10000f;
                volume.weight = 1f;
                volume.sharedProfile = profile;
            }
            catch { Dispose(); throw; }
        }

        internal void Apply(int index)
        {
            if (disposed || index < 0 || index >= Names.Length)
                throw new System.ArgumentOutOfRangeException(nameof(index));
            // Restore exact VISUAL11 behavior on all historical selections.
            liftGammaGain.active = false;
            grading.saturation.value = 0f;
            if (index == 0) { Restore(); return; }
            // Subtle clean contrast, highlight roll-off, then a different filmic curve.
            // Exposure offsets are artistic starting points, not calibrated matches.
            grading.postExposure.value = index == 1 ? .03f : index == 2 ? .15f : .25f;
            grading.contrast.value = index == 1 ? 7f : index == 2 ? 5f : 0f;
            tonemapping.mode.value = index == 1 ? TonemappingMode.None
                : index == 2 ? TonemappingMode.Neutral : TonemappingMode.ACES;
            cameraData.volumeLayerMask = 1 << ReviewLayer;
            holder.SetActive(true);
            cameraData.renderPostProcessing = true;
        }

        internal void ApplyExposure(int index)
        {
            if (disposed || index < 0 || index > 3)
                throw new System.ArgumentOutOfRangeException(nameof(index));
            // SelectPostProcessing(3) has already restored the exact ACES control.
            // Change exposure alone: no lifted blacks, contrast, hue or saturation tweaks.
            grading.postExposure.value = index == 0 ? .25f : index == 1 ? .40f : index == 2 ? .55f : .70f;
        }

        internal void ApplyFinalGrade(int index)
        {
            if (disposed || index < 0 || index > 3)
                throw new System.ArgumentOutOfRangeException(nameof(index));
            // Caller restored the exact ACES Daylight control. No cumulative grading.
            // Keep the ACES curve and contrast intact; offsets are intentionally tiny.
            if (index == 0) return;
            if (index == 1)
            {
                grading.postExposure.value = .61f;
                return;
            }
            bool vivid = index == 3;
            grading.postExposure.value = vivid ? .58f : .55f;
            liftGammaGain.lift.value = new Vector4(1f, 1f, 1f, vivid ? .002f : .003f);
            liftGammaGain.gamma.value = new Vector4(1f, 1f, 1f, vivid ? .015f : .025f);
            liftGammaGain.gain.value = new Vector4(1f, 1f, 1f, 0f);
            liftGammaGain.active = true;
            // A tiny global chroma test, not a green tint or a material recolor.
            grading.saturation.value = vivid ? 1.5f : 0f;
        }

        internal void ApplyCinematic(int index)
        {
            if (disposed || (index != 1 && index != 2))
                throw new System.ArgumentOutOfRangeException(nameof(index));
            // Both are ACES, not a blend of different tonemappers. The neutral RGB
            // trackballs adjust luminance only; gain is unchanged for highlight roll-off.
            // Soft is the brighter/open-shadow end, Balanced is closer to original ACES.
            Apply(3);
            bool soft = index == 1;
            grading.postExposure.value = soft ? .48f : .38f;
            grading.contrast.value = soft ? -4f : -2f;
            liftGammaGain.lift.value = new Vector4(1f, 1f, 1f, soft ? .018f : .009f);
            liftGammaGain.gamma.value = new Vector4(1f, 1f, 1f, soft ? .10f : .055f);
            liftGammaGain.gain.value = new Vector4(1f, 1f, 1f, 0f);
            liftGammaGain.active = true;
        }

        private void Restore()
        {
            if (holder) holder.SetActive(false);
            if (cameraData)
            {
                cameraData.renderPostProcessing = originalPost;
                cameraData.volumeLayerMask = originalMask;
            }
        }

        internal void Dispose()
        {
            if (disposed) return;
            Restore();
            disposed = true;
            if (volume) volume.sharedProfile = null;
            if (holder) Object.Destroy(holder);
            if (profile)
            {
                foreach (var component in profile.components)
                    if (component) Object.Destroy(component);
                profile.components.Clear();
                Object.Destroy(profile);
            }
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

        // VISUAL10: only these two foliage material families change. The original
        // Arcade values are the exact control. Other palette copies stay untouched.
        private static readonly uint[] LeafBody = { 0x43894A, 0x438649, 0x397D45, 0x47864F };
        private static readonly uint[] LeafTip = { 0x72A94C, 0x689D50, 0x5D964F, 0x63985D };

        internal void ApplyFoliage(int index)
        {
            if (index < 0 || index >= LeafBody.Length) throw new System.ArgumentOutOfRangeException(nameof(index));
            foreach (var pair in copies)
            {
                string name = pair.Key.name;
                if (name != "Broadleaf" && name != "BroadleafTip") continue;
                Color color = Rgb((name == "Broadleaf" ? LeafBody : LeafTip)[index]);
                color.a = pair.Key.GetColor(BaseColor).a;
                pair.Value.SetColor(BaseColor, color);
                if (pair.Value.HasProperty(LegacyColor)) pair.Value.SetColor(LegacyColor, color);
            }
        }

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

    // Temporary, ground-only review. Reuses all source vertices/normals and preserves
    // the existing runway verge submesh. No asset edits, shader changes or new geometry.
    internal sealed class Phase01TerrainPreview
    {
        internal static readonly string[] Names =
        {
            "0 - Arcade control", "1 - Natural Green", "2 - Organic Landscape", "3 - Soft Terrain",
            "1 - Fresh", "2 - Lush", "3 - Rich",
            "0 - Lush Base", "1 - Lush Contrast S", "2 - Lush Contrast M", "3 - Lush Contrast L"
        };

        private static readonly string[] ExpectedSlots =
            { "Meadow", "MeadowLight", "MeadowDeep", "Verge", "Moss", "Hill" };
        // Shared by historical VISUAL04/2 and VISUAL05/0 for an exact control.
        private static readonly uint[] LushColors =
            { 0x709B58, 0x7FA665, 0x63904F, 0x83A36A, 0x57864B, 0x688E58 };
        private static readonly uint[][] GroundColors =
        {
            new uint[] { 0x768F5C, 0x819965, 0x698257, 0x849568, 0x607950, 0x6E825F },
            new uint[] { 0x768B5E, 0x829369, 0x697F57, 0x849568, 0x60754F, 0x718365 },
            new uint[] { 0x778B60, 0x809068, 0x6B8058, 0x7E9066, 0x637753, 0x718263 },
            // VISUAL04: original face assignments, progressively greener material colors.
            new uint[] { 0x72965F, 0x7EA069, 0x67895A, 0x819C6B, 0x5D8052, 0x6B8961 }, // Fresh
            LushColors, // Lush
            new uint[] { 0x668E55, 0x80A468, 0x567B49, 0x789A64, 0x4F7447, 0x64845A }, // Rich
            // VISUAL05: fixed Meadow; expand each slot's RGB luma distance from it
            // by 15/30/45% (half-strength Verge), scaling channels together to preserve hue.
            LushColors, // Exact Lush Base
            new uint[] { 0x709B58, 0x80A866, 0x628E4E, 0x84A46B, 0x558249, 0x678C57 }, // Subtle
            new uint[] { 0x709B58, 0x82AA67, 0x608C4D, 0x84A56B, 0x527F47, 0x658A56 }, // Medium
            new uint[] { 0x709B58, 0x83AC69, 0x5F8A4C, 0x85A66C, 0x507B45, 0x648955 }  // Punchy
        };
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private readonly Mesh original;
        private readonly Material[] arcadeMaterials;
        private readonly Material[] mutedMaterials;
        private readonly Mesh[] meshes = new Mesh[4];

        internal Phase01TerrainPreview(Scene scene)
        {
            MeshFilter found = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (candidate.gameObject.name != "Meadow and faceted terrain") continue;
                if (found) throw new System.InvalidOperationException("Ambiguous terrain mesh.");
                found = candidate;
            }
            if (!found) throw new System.InvalidOperationException("Missing terrain mesh.");
            filter = found;
            renderer = filter.GetComponent<MeshRenderer>();
            original = filter.sharedMesh;
            if (!renderer || !original || !original.isReadable || original.subMeshCount != ExpectedSlots.Length)
                throw new System.InvalidOperationException("Terrain mesh must be readable with six material slots.");
            arcadeMaterials = renderer.sharedMaterials;
            if (arcadeMaterials.Length != ExpectedSlots.Length)
                throw new System.InvalidOperationException("Unexpected terrain material count.");
            for (int i = 0; i < ExpectedSlots.Length; i++)
            {
                var mat = arcadeMaterials[i];
                if (!mat || !mat.HasProperty(BaseColor) || mat.name != ExpectedSlots[i] + " (VISUAL02)" ||
                    original.GetTopology(i) != MeshTopology.Triangles)
                    throw new System.InvalidOperationException("Unexpected terrain material/topology at slot " + i);
            }
            mutedMaterials = new Material[ExpectedSlots.Length];
            try
            {
                for (int i = 0; i < mutedMaterials.Length; i++)
                    mutedMaterials[i] = new Material(arcadeMaterials[i])
                    { name = ExpectedSlots[i] + " (VISUAL03)", hideFlags = HideFlags.HideAndDontSave };
            }
            catch
            {
                foreach (var material in mutedMaterials) if (material) Object.Destroy(material);
                throw;
            }
        }

        internal void Apply(int index)
        {
            if (index < 1 || index > GroundColors.Length) throw new System.ArgumentOutOfRangeException(nameof(index));
            for (int i = 0; i < mutedMaterials.Length; i++)
            {
                uint rgb = GroundColors[index - 1][i];
                Color color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                color.a = arcadeMaterials[i].GetColor(BaseColor).a;
                mutedMaterials[i].SetColor(BaseColor, color);
                if (mutedMaterials[i].HasProperty(LegacyColor)) mutedMaterials[i].SetColor(LegacyColor, color);
            }
            bool redistribute = index == 2 || index == 3;
            if (redistribute && !meshes[index]) meshes[index] = Build(index);
            filter.sharedMesh = redistribute ? meshes[index] : original;
            renderer.sharedMaterials = mutedMaterials;
        }

        private Mesh Build(int index)
        {
            Vector3[] vertices = original.vertices;
            var groups = new List<int>[ExpectedSlots.Length];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
            int triangleCount = 0;
            for (int slot = 0; slot < groups.Length; slot++)
            {
                int[] triangles = original.GetTriangles(slot);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    Vector3 center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                    Vector3 normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).normalized;
                    float slope = 1f - Mathf.Abs(normal.y);
                    int target = slot == 3 ? 3 : index == 2 ? Organic(center, slope) : Soft(center, slope);
                    groups[target].Add(a);
                    groups[target].Add(b);
                    groups[target].Add(c);
                    triangleCount++;
                }
            }
            var mesh = Object.Instantiate(original);
            try
            {
                mesh.name = original.name + " (VISUAL03 " + index + ")";
                mesh.hideFlags = HideFlags.HideAndDontSave;
                for (int i = 0; i < groups.Length; i++) mesh.SetTriangles(groups[i], i, false);
                mesh.bounds = original.bounds;
                Debug.Log($"VISUAL03: redistributed {triangleCount} triangles, preserved {vertices.Length} vertices.");
                return mesh;
            }
            catch { Object.Destroy(mesh); throw; }
        }

        private static int Organic(Vector3 p, float slope)
        {
            // Low-frequency, spatially coherent zones sampled once per existing face.
            float warp = (Mathf.PerlinNoise(p.x * .008f + 41.7f, p.z * .008f + 17.2f) - .5f) * 32f;
            float zone = Mathf.PerlinNoise((p.x + warp) * .017f + 61.3f, (p.z - warp) * .017f + 29.8f);
            if (zone < .28f) return 4;
            if (zone < .43f) return 2;
            if (zone > .66f) return 1;
            if (p.y > 7f && slope > .045f) return 5;
            return 0;
        }

        private static int Soft(Vector3 p, float slope)
        {
            // Flat ground shares a single meadow tone; actual slope/elevation supplies contrast.
            if (slope < .018f && p.y < 5f) return 0;
            if (slope > .12f) return 4;
            if (slope > .055f) return 5;
            if (p.y > 8f) return 1;
            if (p.y > 4f && slope > .025f) return 2;
            return 0;
        }

        internal void Restore()
        {
            if (filter) filter.sharedMesh = original;
            if (renderer) renderer.sharedMaterials = arcadeMaterials;
        }

        internal void Dispose()
        {
            Restore();
            foreach (var mesh in meshes) if (mesh) Object.Destroy(mesh);
            foreach (var material in mutedMaterials) if (material) Object.Destroy(material);
        }
    }
}

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // TERRAIN_WARNING02: transient, editor-only visual experiment. The existing
    // TerrainCollisionWarning owns detection, caution audio and pulse timing.
    // Render the actual registered solid meshes again with a small surface mask;
    // do not make a proxy collider, a floating arc or a permanent material edit.
    public sealed class TerrainWarningProjectionReview : IDisposable
    {
        const string Sandbox = "Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string ShaderName = "Hidden/AirCombat/TerrainWarning02";
        static readonly string[] Names = { "Original arc", "A / Contour", "B / Tactical Mesh", "C / Hazard Scan",
            "D / Dashed", "E / Dotted", "F / Dash-dot", "Off / blind art test" };
        internal const int OffMode = 7;
        static readonly int CenterId = Shader.PropertyToID("_WarningCenter");
        static readonly int StyleId = Shader.PropertyToID("_WarningStyle");
        static readonly int StrengthId = Shader.PropertyToID("_WarningStrength");
        static readonly ProfilerMarker Marker = new ProfilerMarker("AirCombat.TerrainWarning02.ProjectSurface");
        public static int Mode { get; private set; } = 5;
        static int polledFrame = -1;

        struct Receiver
        {
            public RadarTerrainObstacle Rock;
            public MeshFilter Filter;
            public Renderer Renderer;
        }
        readonly List<Receiver> receivers = new List<Receiver>(32);
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        Material material;
        int revision = -1;
        Scene cachedScene;
        bool failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetReview() { Mode = 5; polledFrame = -1; }

        internal static bool IsReviewScene(Scene scene) => Application.isPlaying &&
            (scene.path == Sandbox || scene.path == "Assets/_Project/Scenes/Sandboxes/M01Massif01Sandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01Massif02Sandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01Massif02BSandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifLayout01Sandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast01Sandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02Sandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02BSandbox.unity" ||
             scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02CSandbox.unity" ||
             M01Massif02Review.IsEast02CTrial(scene.path) || M01Massif02Review.IsEast02DStudy(scene.path));

        // Also callable from the Unity CLI in Play Mode, without touching saved assets.
        public static void SetMode(int mode)
        {
            if (!IsReviewScene(SceneManager.GetActiveScene()))
                throw new InvalidOperationException("TERRAIN_WARNING02 requires the M01 mountain sandbox in Play Mode.");
            if (mode < 0 || mode >= Names.Length) throw new ArgumentOutOfRangeException(nameof(mode));
            Mode = mode;
            Debug.Log("TERRAIN_WARNING02: " + Names[Mode] + " (0 off, 1/2/3 line styles, Ctrl+F8 cycles all)");
        }

        internal static void PollMode()
        {
            if (polledFrame == Time.frameCount) return;
            polledFrame = Time.frameCount;
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null) return;
            bool lightDebug = SceneManager.GetActiveScene().path == M01MassifLightDebug01.ScenePath;
            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) SetMode(OffMode);
            else if (keyboard.numpad1Key.wasPressedThisFrame || !lightDebug && keyboard.digit1Key.wasPressedThisFrame) SetMode(4);
            else if (keyboard.numpad2Key.wasPressedThisFrame || !lightDebug && keyboard.digit2Key.wasPressedThisFrame) SetMode(5);
            else if (keyboard.numpad3Key.wasPressedThisFrame || !lightDebug && keyboard.digit3Key.wasPressedThisFrame) SetMode(6);
            else if (keyboard.f8Key.wasPressedThisFrame &&
                (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed))
                SetMode((Mode + 1) % Names.Length);
        }

        void Refresh(Scene scene)
        {
            if (revision == RadarTerrainObstacle.Revision && cachedScene == scene) return;
            receivers.Clear();
            foreach (var rock in RadarTerrainObstacle.Active)
            {
                if (!rock || rock.gameObject.scene != scene) continue;
                // Match RadarTerrainObstacle.ReadGeometry's MeshFilter sources.
                foreach (var filter in rock.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer = filter.GetComponent<Renderer>();
                    if (filter.sharedMesh && renderer)
                        receivers.Add(new Receiver { Rock = rock, Filter = filter, Renderer = renderer });
                }
            }
            revision = RadarTerrainObstacle.Revision;
            cachedScene = scene;
        }

        internal bool Draw(Scene scene, Camera camera, Vector3 player, float clearance, float pulse, float urgency)
        {
            using (Marker.Auto())
            {
                if (failed || Mode == 0 || Mode == OffMode || !IsReviewScene(scene) || !camera || !camera.enabled) return false;
                try
                {
                    if (!material)
                    {
                        var shader = Shader.Find(ShaderName);
                        if (!shader || !shader.isSupported)
                            throw new InvalidOperationException("TerrainWarning02 shader missing or unsupported.");
                        material = new Material(shader) { name = "TERRAIN_WARNING02 review", hideFlags = HideFlags.HideAndDontSave };
                    }
                    Refresh(scene);
                    // Same center-distance threshold as the original caution. The
                    // shader intersects this disk with the real altitude section.
                    // Match RadarTerrainObstacle.Slice's +.001 plane convention.
                    properties.SetVector(CenterId, new Vector4(player.x, player.y + .001f, player.z, clearance));
                    properties.SetFloat(StyleId, Mode);
                    properties.SetFloat(StrengthId, pulse * Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(.5f, 1f, urgency)));
                    var origin = new Vector2(player.x, player.z);
                    bool submitted = false;
                    foreach (var item in receivers)
                    {
                        var rock = item.Rock; var filter = item.Filter; var renderer = item.Renderer;
                        if (!rock || !filter || !renderer || !rock.isActiveAndEnabled || !renderer.enabled ||
                            renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy ||
                            (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                            !rock.IsNear(origin, clearance, player.y)) continue;
                        var mesh = filter.sharedMesh;
                        if (!mesh) continue;
                        var rp = new RenderParams(material)
                        {
                            camera = camera,
                            layer = renderer.gameObject.layer,
                            worldBounds = renderer.bounds,
                            matProps = properties,
                            shadowCastingMode = ShadowCastingMode.Off,
                            receiveShadows = false,
                            lightProbeUsage = LightProbeUsage.Off,
                            reflectionProbeUsage = ReflectionProbeUsage.Off,
                            motionVectorMode = MotionVectorGenerationMode.ForceNoMotion
                        };
                        // RenderMesh submits for this frame/camera only. The original
                        // terrain depth rejects hidden/occluded surfaces. All source
                        // submeshes share one warning material, not their art UVs.
                        for (int sub = 0; sub < mesh.subMeshCount; sub++)
                        {
                            Graphics.RenderMesh(in rp, mesh, sub, filter.transform.localToWorldMatrix);
                            submitted = true;
                        }
                    }
                    return submitted;
                }
                catch (Exception ex)
                {
                    failed = true;
                    Debug.LogWarning("TERRAIN_WARNING02: projection disabled; original arc retained. " + ex);
                    return false;
                }
            }
        }

        public void Dispose()
        {
            if (material) Object.Destroy(material);
            material = null;
            receivers.Clear();
        }
    }
}
#endif

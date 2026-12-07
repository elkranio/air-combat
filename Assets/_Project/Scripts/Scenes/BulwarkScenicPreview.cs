using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Time-sampled art review: no targets, projectiles, collision or combat state.
    [DisallowMultipleComponent]
    public sealed class BulwarkScenicPreview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform model, turret, pitch, barrels;
        private const float Duration = 5f;
        private float time, viewYaw = 145f;
        private bool paused, gameScale, initialized;
        private Quaternion restTurret, restPitch;
        private LineRenderer glow, core;
        private Material glowPaint, corePaint;

        public void Configure(Camera camera, Transform subject, Transform yawPart,
            Transform pitchPart, Transform barrelPart)
        {
            view = camera; model = subject; turret = yawPart; pitch = pitchPart; barrels = barrelPart;
            Frame();
        }

        private void Start()
        {
            var mesh = barrels ? barrels.GetComponent<MeshFilter>() : null;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!view || !model || !turret || !pitch || !mesh || !mesh.sharedMesh || !shader)
            {
                Debug.LogError("C04b: missing scenic review references or unlit shader.", this);
                enabled = false;
                return;
            }
            restTurret = turret.localRotation;
            restPitch = pitch.localRotation;
            // Graphic accents anchored to the visible art, not simulated rounds.
            var bounds = mesh.sharedMesh.bounds;
            var anchor = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + .08f);
            glowPaint = Paint(shader, new Color(1f, .55f, .08f));
            corePaint = Paint(shader, new Color(1f, .95f, .68f));
            glow = Stroke("Scenic flash / amber", glowPaint, anchor, 3f, 1.15f);
            core = Stroke("Scenic flash / core", corePaint, anchor, 2.2f, .42f);
            initialized = true;
            Frame(); Sample(0f);
        }

        private static Material Paint(Shader shader, Color color)
        {
            var material = new Material(shader) { name = "C04b / temporary flash paint" };
            material.SetColor("_BaseColor", color);
            return material;
        }

        private LineRenderer Stroke(string label, Material paint, Vector3 anchor, float length, float width)
        {
            var obj = new GameObject(label, typeof(LineRenderer));
            obj.transform.SetParent(barrels, false);
            var line = obj.GetComponent<LineRenderer>();
            line.sharedMaterial = paint;
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, anchor);
            line.SetPosition(1, anchor + Vector3.forward * length);
            line.startWidth = width;
            line.endWidth = width * .12f;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        private void Sample(float at)
        {
            // Authored angles and flash windows, independent of any outside actor.
            float turn = Ease((at - .25f) / .95f);
            float sweep = Ease((at - 2.1f) / .7f);
            float settle = Ease((at - 4.1f) / .75f);
            float yaw = Mathf.Lerp(-38f, 28f, sweep) * turn * (1f - settle);
            float lift = Mathf.Lerp(-22f, -10f, sweep) * turn * (1f - settle);
            turret.localRotation = restTurret * Quaternion.Euler(0f, yaw, 0f);
            pitch.localRotation = restPitch * Quaternion.Euler(lift, 0f, 0f);
            float cue = at < 2.1f ? at - 1.3f : at - 2.95f;
            bool flash = cue >= 0f && cue < .8f && Mathf.Repeat(cue, .18f) < .085f;
            glow.enabled = core.enabled = flash;
        }

        private void Update()
        {
            if (!initialized) return;
            var keys = Keyboard.current;
            bool replay = false;
            if (Application.isFocused && keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
                if (keys.f7Key.wasPressedThisFrame) viewYaw = Mathf.Repeat(viewYaw + 45f, 360f);
                if (keys.rKey.wasPressedThisFrame || keys.f12Key.wasPressedThisFrame)
                { time = 0f; paused = false; replay = true; }
                if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
                if (keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed)
                {
                    paused = true;
                    time += (keys.rightArrowKey.isPressed ? 1f : -1f) * Time.unscaledDeltaTime;
                }
            }
            if (!paused && !replay) time += Time.unscaledDeltaTime;
            time = Mathf.Clamp(time, 0f, Duration);
            Frame(); Sample(time);
        }

        private void Frame()
        {
            if (!view || !model) return;
            model.localRotation = Quaternion.Euler(0f, viewYaw, 0f);
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            view.transform.SetPositionAndRotation(new Vector3(0f, 6f, 0f) - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(19f, 23f / Mathf.Max(.2f, view.aspect));
        }

        private void OnGUI()
        {
            if (!initialized) return;
            GUI.Box(new Rect(12f, 12f, 500f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 480f, 22f), "BULWARK / C04b — SCENIC MOTION REVIEW");
            GUI.Label(new Rect(22f, 40f, 480f, 22f), $"F6 {(gameScale ? "GAME" : "CLOSE")} | F7 TURN | F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 480f, 22f), $"SPACE PAUSE | ARROWS SCRUB | {time:F2} / {Duration:F1} s");
        }

        private void OnDisable()
        {
            if (!initialized) return;
            if (turret) turret.localRotation = restTurret;
            if (pitch) pitch.localRotation = restPitch;
            if (glow) glow.enabled = false;
            if (core) core.enabled = false;
        }

        private void OnDestroy()
        {
            if (glow) Destroy(glow.gameObject);
            if (core) Destroy(core.gameObject);
            if (glowPaint) Destroy(glowPaint);
            if (corePaint) Destroy(corePaint);
        }
    }
}

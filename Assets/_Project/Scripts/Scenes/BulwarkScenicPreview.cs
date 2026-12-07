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
        [SerializeField] private bool externalClock;
        private const float Duration = 5f;
        private float time, viewYaw = 145f;
        private bool paused, gameScale, initialized;
        private bool showStrokes = true;
        private const float StrokeCueStart = 1.3f, StrokeCueEnd = 3.75f;
        private const float StrokeBeat = .105f, StrokeLife = .58f;
        private const float StoryBeat = .047f, StoryLife = 1.28f;
        private static readonly Vector2[] StoryBursts = { new Vector2(.04f, .92f), new Vector2(1.20f, 2.10f),
            new Vector2(2.25f, 3.22f), new Vector2(3.38f, 3.97f) };
        private LineRenderer[] strokes = System.Array.Empty<LineRenderer>();
        private Vector3 strokeAnchor;
        private Quaternion restTurret, restPitch;
        private LineRenderer glow, core;
        private Material glowPaint, corePaint;

        public void Configure(Camera camera, Transform subject, Transform yawPart,
            Transform pitchPart, Transform barrelPart)
        {
            view = camera; model = subject; turret = yawPart; pitch = pitchPart; barrels = barrelPart;
            Frame();
        }

        public void UseExternalClock() => externalClock = true;

        public void SampleReview(float at, bool wide, float angle)
        {
            if (!externalClock || !initialized) return;
            time = Mathf.Clamp(at, 0f, Duration);
            gameScale = wide;
            viewYaw = angle;
            Frame(); Sample(time);
        }

        // The combined storyboard has its own camera and a denser decorative
        // stroke pattern. The standalone review retains its original poses/cadence.
        public void SampleStoryboard(float sinceReveal)
        {
            if (!externalClock || !initialized) return;
            StoryAngles(sinceReveal, out float yaw, out float lift);
            float flashAge = float.PositiveInfinity;
            var bank = Matrix4x4.TRS(model.localPosition, model.localRotation, model.localScale);
            int count = 0;
            foreach (var burst in StoryBursts)
            for (int beat = 0; beat * StoryBeat < burst.y - burst.x; beat++)
            {
                float cue = burst.x + beat * StoryBeat;
                float age = sinceReveal - cue;
                if (age < 0f || age >= StoryLife) continue;
                flashAge = Mathf.Min(flashAge, age);
                var line = strokes[count++];
                StoryAngles(cue, out float cueYaw, out float cueLift);
                var pose = bank * StrokePose(cueYaw, cueLift);
                float width = 1f - Ease(Mathf.InverseLerp(.91f, StoryLife, age));
                float front = 2.6f + age * (145f + beat % 3 * 5f);
                float back = Mathf.Max(0f, front - (4.8f + beat % 4 * 1.35f));
                var lane = new Vector3((beat % 5 - 2) * (.35f + .62f * age), (beat % 2) * 1.2f * age, 0f);
                line.enabled = true;
                line.SetPosition(0, pose.MultiplyPoint3x4(strokeAnchor + lane + Vector3.forward * back));
                line.SetPosition(1, pose.MultiplyPoint3x4(strokeAnchor + lane + Vector3.forward * front));
                line.startWidth = .24f * width;
                line.endWidth = (beat % 4 == 0 ? .80f : .54f) * width;
                line.sharedMaterial = beat % 4 == 0 ? glowPaint : corePaint;
            }
            for (int i = count; i < strokes.Length; i++) strokes[i].enabled = false;
            float spark = 1f - Mathf.Clamp01(flashAge / .030f);
            turret.localRotation = restTurret * Quaternion.Euler(0f, yaw, 0f);
            pitch.localRotation = restPitch * Quaternion.Euler(lift + spark * 2.6f, 0f, 0f);
            glow.enabled = core.enabled = spark > 0f;
            if (spark > 0f)
            {
                glow.SetPosition(1, strokeAnchor + Vector3.forward * (2.1f + 4f * spark));
                core.SetPosition(1, strokeAnchor + Vector3.forward * (1.7f + 3f * spark));
                glow.startWidth = 1.55f + 1.8f * spark;
                core.startWidth = .65f + .8f * spark;
            }
        }

        private static void StoryAngles(float at, out float yaw, out float lift)
        {
            float engage = Ease((at + .28f) / .27f);
            float sweep = Mathf.Sin(at * 2.10f + .15f);
            float flutter = Mathf.Sin(at * 4.7f);
            yaw = Mathf.Lerp(-7f, -1.5f + 3.1f * sweep + .65f * flutter, engage);
            lift = Mathf.Lerp(-4f, -6.4f + 1.65f * flutter, engage);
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
            strokeAnchor = anchor;
            // Sequence strokes live beside the prop so an already visible dash
            // can fade naturally when the art swaps to the wreck.
            strokes = new LineRenderer[externalClock ? Mathf.CeilToInt(StoryLife / StoryBeat) + StoryBursts.Length : 16];
            for (int i = 0; i < strokes.Length; i++)
                strokes[i] = Stroke("Scenic light dash " + i, corePaint, Vector3.zero, 1f, .35f,
                    externalClock ? model.parent : model);
            initialized = true;
            if (!externalClock) Frame();
            Sample(0f);
        }

        private static Material Paint(Shader shader, Color color)
        {
            var material = new Material(shader) { name = "C04b / temporary flash paint" };
            material.SetColor("_BaseColor", color);
            return material;
        }

        private LineRenderer Stroke(string label, Material paint, Vector3 anchor, float length, float width, Transform parent = null)
        {
            var obj = new GameObject(label, typeof(LineRenderer));
            obj.transform.SetParent(parent ? parent : barrels, false);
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

        private static void ScenicAngles(float at, out float yaw, out float lift)
        {
            // Authored angles, independent of any outside actor.
            float turn = Ease((at - .25f) / .95f);
            float sweep = Ease((at - 2.1f) / .7f);
            float settle = Ease((at - 4.1f) / .75f);
            yaw = Mathf.Lerp(-38f, 28f, sweep) * turn * (1f - settle);
            lift = Mathf.Lerp(-22f, -10f, sweep) * turn * (1f - settle);
        }

        private void Sample(float at)
        {
            ScenicAngles(at, out float yaw, out float lift);
            turret.localRotation = restTurret * Quaternion.Euler(0f, yaw, 0f);
            pitch.localRotation = restPitch * Quaternion.Euler(lift, 0f, 0f);
            float cue = showStrokes ? at - StrokeCueStart : (at < 2.1f ? at - 1.3f : at - 2.95f);
            float window = showStrokes ? StrokeCueEnd - StrokeCueStart : .8f;
            bool flash = cue >= 0f && cue < window && Mathf.Repeat(cue, showStrokes ? StrokeBeat : .18f) < .085f;
            glow.enabled = core.enabled = flash;
            SampleStrokes(at);
        }

        // Pure motion graphics. Each dash is a sampled display pose, not a
        // projectile. Retain the authored visual angle for its beat so the
        // older dashes do not bend with the currently rotating decoration.
        private void SampleStrokes(float at)
        {
            int newest = Mathf.FloorToInt((at - StrokeCueStart) / StrokeBeat);
            for (int i = 0; i < strokes.Length; i++)
            {
                var line = strokes[i];
                int beat = newest - i;
                float cue = StrokeCueStart + beat * StrokeBeat;
                float u = (at - cue) / StrokeLife;
                bool visible = showStrokes && beat >= 0 && cue < StrokeCueEnd && u >= 0f && u < 1f;
                line.enabled = visible;
                if (!visible) continue;
                ScenicAngles(cue, out float yaw, out float lift);
                var pose = StrokePose(yaw, lift);
                // Streak dimensions and color are purely screen-readability tuning.
                float size = 4.5f + (beat % 3) * 1.125f;
                float front = 2f + 64f * u;
                float back = Mathf.Max(0f, front - size);
                var offset = new Vector3((beat % 3 - 1) * .32f, 0f, 0f);
                line.SetPosition(0, pose.MultiplyPoint3x4(strokeAnchor + offset + Vector3.forward * back));
                line.SetPosition(1, pose.MultiplyPoint3x4(strokeAnchor + offset + Vector3.forward * front));
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.6f, 1f, u));
                line.startWidth = .16f * fade;
                line.endWidth = .40f * fade;
                line.sharedMaterial = beat % 3 == 0 ? glowPaint : corePaint;
            }
        }

        private Matrix4x4 StrokePose(float yaw, float lift) =>
            Matrix4x4.TRS(turret.localPosition, restTurret * Quaternion.Euler(0f, yaw, 0f), turret.localScale)
            * Matrix4x4.TRS(pitch.localPosition, restPitch * Quaternion.Euler(lift, 0f, 0f), pitch.localScale)
            * Matrix4x4.TRS(barrels.localPosition, barrels.localRotation, barrels.localScale);

        private void Update()
        {
            if (externalClock || !initialized) return;
            var keys = Keyboard.current;
            bool replay = false;
            if (Application.isFocused && keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
                if (keys.f8Key.wasPressedThisFrame) showStrokes = !showStrokes;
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
            view.transform.SetPositionAndRotation(model.position + new Vector3(0f, 6f, 0f) - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : (showStrokes
                ? Mathf.Max(31f, 43f / Mathf.Max(.2f, view.aspect))
                : Mathf.Max(19f, 23f / Mathf.Max(.2f, view.aspect)));
        }

        private void OnGUI()
        {
            if (externalClock || !initialized) return;
            GUI.Box(new Rect(12f, 12f, 500f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 480f, 22f), showStrokes ? "BULWARK / C04c.2 — LIGHT STROKES" : "BULWARK / C04b — SCENIC MOTION REVIEW");
            GUI.Label(new Rect(22f, 40f, 480f, 22f), $"F6 {(gameScale ? "GAME" : "CLOSE")} | F7 TURN | F8 FX | F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 480f, 22f), $"SPACE PAUSE | ARROWS SCRUB | {time:F2} / {Duration:F1} s");
        }

        private void OnDisable()
        {
            if (!initialized) return;
            if (turret) turret.localRotation = restTurret;
            if (pitch) pitch.localRotation = restPitch;
            if (glow) glow.enabled = false;
            if (core) core.enabled = false;
            foreach (var line in strokes) if (line) line.enabled = false;
        }

        private void OnDestroy()
        {
            if (glow) Destroy(glow.gameObject);
            if (core) Destroy(core.gameObject);
            foreach (var line in strokes) if (line) Destroy(line.gameObject);
            if (glowPaint) Destroy(glowPaint);
            if (corePaint) Destroy(corePaint);
        }
    }
}

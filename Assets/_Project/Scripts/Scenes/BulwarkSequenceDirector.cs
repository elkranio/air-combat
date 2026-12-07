using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Fixed fictional storyboard. The air cues and the final art swap are sampled
    // from a review clock; they do not depend on contact, weapon or target queries.
    [DisallowMultipleComponent]
    public sealed class BulwarkSequenceDirector : MonoBehaviour
    {
        [SerializeField] private DC03SeparationPreview reveal;
        [SerializeField] private BulwarkScenicPreview motion;
        [SerializeField] private Transform clean, suppressed, accentsRoot;
        [SerializeField] private Transform[] accents, flashes;
        [SerializeField] private Renderer backdrop;
        private const float RevealAt = .52f, Duration = 4.1f, FinalBeat = 2.48f;
        private static readonly float[] Beats = { 1.13f, 1.68f, FinalBeat };
        private static readonly Vector3 FireCenter = new Vector3(1.7f, 4.6f, .8f);
        private float time, viewTurn;
        private bool paused, wide, initialized;
        private BulwarkSequenceEffects effects;

        public void Configure(DC03SeparationPreview first, BulwarkScenicPreview second,
            Transform intact, Transform wreck, Transform graphicStage,
            Transform[] graphicAccents, Transform[] graphicFlashes)
        {
            reveal = first; motion = second; clean = intact; suppressed = wreck;
            accentsRoot = graphicStage; accents = graphicAccents; flashes = graphicFlashes;
            reveal.UseExternalClock(); motion.UseExternalClock();
        }

        private void Start()
        {
            if (!reveal || !reveal.ReviewCamera || !motion || !clean || !suppressed || !accentsRoot ||
                accents == null || flashes == null || accents.Length != 3 || flashes.Length != 3)
            {
                Debug.LogError("C04c.3: missing storyboard references.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < 3; i++)
                if (!accents[i] || !flashes[i])
                {
                    Debug.LogError("C04c.3: missing graphic cue reference.", this);
                    enabled = false;
                    return;
                }
            var paint = Shader.Find("Universal Render Pipeline/Unlit");
            if (!paint)
            {
                Debug.LogError("C04c.3: missing unlit shader.", this);
                enabled = false;
                return;
            }
            // These authored placeholders remain available to the saved stage.
            foreach (var flash in flashes) flash.gameObject.SetActive(false);
            clean.localRotation = suppressed.localRotation;
            if (backdrop)
            {
                // Keep the reused water surface steady when sampling the shot.
                var properties = new MaterialPropertyBlock();
                backdrop.GetPropertyBlock(properties);
                properties.SetFloat("_FlowSpeed", 0f);
                properties.SetFloat("_CrestStrength", 0f);
                backdrop.SetPropertyBlock(properties);
            }
            effects = new BulwarkSequenceEffects(transform, paint);
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            var keys = Keyboard.current;
            bool replay = false;
            if (Application.isFocused && keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) wide = !wide;
                if (keys.f7Key.wasPressedThisFrame) viewTurn = Mathf.Repeat(viewTurn + 45f, 360f);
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
            Sample(time);
        }

        private static Vector3 ExteriorPose(float at) => new Vector3(-2f, 19.5f, 96f - 38f * at);

        private static Vector3 DisplayPose(int index, float at)
        {
            float age = Mathf.Max(0f, at - RevealAt);
            float u = age / (Beats[index] - RevealAt);
            float breakaway = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f * index, .56f + .11f * index, age));
            Vector3 start = ExteriorPose(RevealAt) + Vector3.forward * ((index - 1) * 5.5f);
            float x = start.x + (index == 0 ? -8f : index == 1 ? 7f : 2f) * breakaway;
            float y = Mathf.LerpUnclamped(start.y, index == 0 ? 17f : index == 1 ? 12f : 5f, u * u);
            float z = start.z - age * (index == 2 ? 40f : 48f) + (index == 2 ? 0f : index == 1 ? 4f : -2f) * breakaway;
            return new Vector3(x, y, z);
        }

        private void Sample(float at)
        {
            float release = at - RevealAt;
            float impact = at - FinalBeat;
            bool final = impact >= 0f;
            Vector3 exterior = ExteriorPose(at);
            reveal.SampleExterior(release, transform.TransformPoint(exterior), transform.rotation * Quaternion.Euler(0f, 180f, 0f));
            clean.gameObject.SetActive(!final);
            suppressed.gameObject.SetActive(final);
            accentsRoot.gameObject.SetActive(true);
            motion.SampleStoryboard(at);
            effects.SetVisible(true);
            effects.SampleWake(0, exterior + Vector3.forward * 10f, Vector3.back, release < 0f ? 1f : 0f);
            effects.SampleBurst(0, ExteriorPose(RevealAt), release, 3.8f);
            for (int i = 0; i < 3; i++)
            {
                float age = at - Beats[i];
                Vector3 position = DisplayPose(i, at);
                Vector3 direction = (DisplayPose(i, at + .024f) - DisplayPose(i, at - .024f)).normalized;
                bool visible = release >= 0f && age < (i == 2 ? .045f : .155f);
                accents[i].gameObject.SetActive(visible);
                if (visible)
                {
                    float tumble = Mathf.Max(0f, age);
                    accents[i].localPosition = position + Vector3.down * (tumble * tumble * 115f);
                    accents[i].localRotation = Quaternion.LookRotation(direction) *
                        Quaternion.Euler(tumble * 330f, 0f, tumble * 580f + Mathf.Sin(release * 6f + i) * 7f);
                }
                float wake = visible && age < 0f ? .8f + .18f * Mathf.Sin(at * 48f + i * 2f) : 0f;
                effects.SampleWake(i + 1, position - direction * 2.2f, direction, wake);
                effects.SampleBurst(i + 1, i == 2 ? FireCenter : DisplayPose(i, Beats[i]), age,
                    i == 2 ? 9f : i == 0 ? 4.5f : 5.4f);
            }
            effects.SampleAftermath(FireCenter, impact);

            Camera view = reveal.ReviewCamera;
            Quaternion rotation = Quaternion.Euler(48f, -84f + viewTurn, 0f);
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, 3.08f, at));
            Vector3 center = transform.TransformPoint(new Vector3(-5f, 9.5f, Mathf.Lerp(43f, 25f, settle)));
            center += rotation * new Vector3(Impulse(release, .45f) + Impulse(impact, 1.45f),
                Impulse(release - .018f, .38f) - Impulse(impact - .014f, .8f), 0f);
            view.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = Mathf.Max(wide ? 48f : Mathf.Lerp(35.5f, 31.5f, settle),
                (wide ? 76f : Mathf.Lerp(63f, 56f, settle)) / Mathf.Max(.2f, view.aspect));
        }

        private static float Impulse(float age, float amplitude) =>
            age >= 0f && age < .32f ? Mathf.Sin(age * 56f) * Mathf.Exp(-age * 15f) * amplitude : 0f;

        private void OnGUI()
        {
            if (!initialized) return;
            GUI.Label(new Rect(14f, Screen.height - 30f, 640f, 24f),
                $"Space  Pause   ·   ←/→  Scrub   ·   R / F12  Replay   ·   F6  Scale   ·   F7  View   ·   {time:F2}s");
        }

        private void OnEnable()
        {
            if (!initialized) return;
            reveal.enabled = motion.enabled = true;
        }

        private void OnDisable()
        {
            if (!initialized) return;
            effects.SetVisible(false);
            if (reveal) reveal.enabled = false;
            if (motion) motion.enabled = false;
            if (accentsRoot) accentsRoot.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            effects?.Dispose();
        }
    }
}

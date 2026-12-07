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
        private const float Cut = 6.5f;
        private const float Duration = 12.5f;
        private const float FinalBeat = 4.35f;
        private static readonly float[] Beats = { 2.3f, 3.3f, FinalBeat };
        private float time, viewTurn;
        private bool paused, gameScale, initialized;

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
            if (!reveal || !motion || !clean || !suppressed || !accentsRoot ||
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
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            var keys = Keyboard.current;
            bool replay = false;
            if (Application.isFocused && keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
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

        // Separate stage-local composition, not a continuation of simulated flight.
        // These are artist keyframes for the second shot only.
        private static Vector3 DisplayPose(int index, float at)
        {
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(at / FinalBeat));
            float slot = index - 1;
            return Vector3.Lerp(new Vector3(8f + slot * 9f, 24f + index * 3f, 48f + index * 7f),
                new Vector3(2f + slot * 7f, 15f + index * 2f, 24f + index * 6f), u);
        }

        private void Sample(float at)
        {
            bool second = at >= Cut;
            if (!second)
            {
                clean.gameObject.SetActive(false);
                suppressed.gameObject.SetActive(false);
                accentsRoot.gameObject.SetActive(false);
                reveal.SampleReview(at, gameScale, 35f + viewTurn);
                return;
            }

            float local = at - Cut;
            bool final = local >= FinalBeat;
            clean.gameObject.SetActive(!final);
            suppressed.gameObject.SetActive(final);
            accentsRoot.gameObject.SetActive(true);
            motion.SampleReview(local, gameScale, 145f + viewTurn);
            suppressed.rotation = clean.rotation;
            accentsRoot.localRotation = Quaternion.Euler(0f, 145f + viewTurn, 0f);
            for (int i = 0; i < 3; i++)
            {
                var pose = DisplayPose(i, local);
                accents[i].localPosition = pose;
                accents[i].gameObject.SetActive(local < Beats[i]);
                // The first two cues are air graphics. The last is a separate
                // editorial transition to the already accepted suppressed art.
                float age = local - Beats[i];
                bool flash = age >= 0f && age < .32f;
                flashes[i].gameObject.SetActive(flash);
                flashes[i].localPosition = i == 2 ? new Vector3(0f, 5f, 0f) : DisplayPose(i, Beats[i]);
                if (flash)
                {
                    float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .32f));
                    flashes[i].localScale = Vector3.one * Mathf.Max(.1f, 1f + 3f * pulse);
                }
            }
        }

        private void OnGUI()
        {
            if (!initialized) return;
            float local = time - Cut;
            string shot = time < Cut ? "01 / REVEAL" : local < FinalBeat ? "02 / COASTAL SHOT" : "03 / AFTERMATH";
            int cues = 0;
            if (local >= 0f) foreach (float beat in Beats) if (local >= beat) cues++;
            GUI.Box(new Rect(12f, 12f, 510f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 490f, 22f), $"C04c.3 / {shot} | CUES {cues}/3");
            GUI.Label(new Rect(22f, 40f, 490f, 22f), $"F6 {(gameScale ? "GAME" : "CLOSE")} | F7 TURN | F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 490f, 22f), $"SPACE PAUSE | ARROWS SCRUB | {time:F2} / {Duration:F1} s");
        }
    }
}

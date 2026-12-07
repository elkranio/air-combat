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
        private const float RevealAt = .8f;
        private const float Duration = 4.7f;
        private const float FinalBeat = 3f;
        private static readonly float[] Beats = { 1.8f, 2.3f, FinalBeat };
        private float time, viewTurn;
        private bool paused, gameScale = true, initialized;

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

        // A stage-space motion-graphics composition. All poses and cue times are
        // authored independently of the strokes; no contacts or aim queries.
        private static Vector3 DisplayPose(int index, float at)
        {
            float u = Mathf.Clamp01((at - RevealAt) / (FinalBeat - RevealAt));
            float x = Mathf.Sin(u * Mathf.PI) * (index - 1) * 2.2f;
            float y = Mathf.Lerp(26f, 5f, u);
            float z = Mathf.Lerp(87f, -11f, u) + index * 5.5f;
            return new Vector3(x, y, z);
        }

        private void Sample(float at)
        {
            bool opened = at >= RevealAt;
            bool final = at >= FinalBeat;
            var exterior = new Vector3(0f, 26f, opened
                ? Mathf.Lerp(90f, 65f, Mathf.Clamp01((at - RevealAt) / .85f))
                : Mathf.Lerp(126f, 90f, at / RevealAt));
            reveal.SampleExterior(opened ? (at - RevealAt) / .85f : -1f,
                transform.TransformPoint(exterior), transform.rotation * Quaternion.Euler(0f, 180f, 0f));

            clean.gameObject.SetActive(!final);
            suppressed.gameObject.SetActive(final);
            clean.localRotation = Quaternion.identity;
            suppressed.localRotation = clean.localRotation;
            accentsRoot.gameObject.SetActive(true);
            accentsRoot.localRotation = Quaternion.identity;
            motion.SampleStoryboard(at + .35f);
            for (int i = 0; i < 3; i++)
            {
                accents[i].localPosition = DisplayPose(i, at);
                accents[i].localRotation = Quaternion.Euler(0f, 180f, 0f);
                accents[i].gameObject.SetActive(opened && at < Beats[i]);
                float age = at - Beats[i];
                bool flash = age >= 0f && age < .32f;
                flashes[i].gameObject.SetActive(flash);
                flashes[i].localPosition = DisplayPose(i, Beats[i]);
                float pulse = flash ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .32f)) : 0f;
                flashes[i].localScale = Vector3.one * (1f + 3f * pulse);
            }

            // One uninterrupted composition, with F7 rotating only the camera.
            Camera view = reveal.ReviewCamera;
            Quaternion rotation = Quaternion.Euler(50f, 35f + viewTurn, 0f);
            Vector3 center = transform.TransformPoint(new Vector3(0f, 12f, 58f));
            view.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = Mathf.Max(gameScale ? 80f : 52f, 76f / Mathf.Max(.2f, view.aspect));
        }

        private void OnGUI()
        {
            if (!initialized) return;
            string shot = time < RevealAt ? "01 / APPROACH" : time < FinalBeat ? "02 / REVEAL AND CUES" : "03 / AFTERMATH";
            int cues = 0;
            foreach (float beat in Beats) if (time >= beat) cues++;
            GUI.Box(new Rect(12f, 12f, 510f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 490f, 22f), $"C04c.3 / {shot} | CUES {cues}/3");
            GUI.Label(new Rect(22f, 40f, 490f, 22f), $"F6 {(gameScale ? "GAME" : "FULL")} | F7 TURN | F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 490f, 22f), $"SPACE PAUSE | ARROWS SCRUB | {time:F2} / {Duration:F1} s");
        }
    }
}

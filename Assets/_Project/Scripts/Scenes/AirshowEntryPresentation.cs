using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // M05's approach and start cues read the aircraft pose. The course alone starts the clock.
    internal sealed class AirshowEntryPresentation : IDisposable
    {
        private const float EntryPreviewDistance = 115f;
        private const float FirstChevronDistance = 128f, ChevronSpacing = 22f;
        private const float GoDuration = .72f;
        private readonly Transform start;
        private readonly GameObject root, markers;
        private readonly Material material;
        private readonly LineRenderer gate;
        private readonly LineRenderer[] chevrons = new LineRenderer[6];
        private readonly AudioSource speaker;
        private readonly AudioClip chime;
        private GUIStyle goLabel;
        private float goUntil;

        internal float Reveal { get; private set; }

        internal AirshowEntryPresentation(Transform owner, Transform start, float halfWidth)
        {
            this.start = start;
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader) throw new InvalidOperationException("M05 approach cue shader is missing.");

            root = new GameObject("M05 / approach presentation", typeof(AudioSource));
            root.transform.SetParent(owner, false);
            speaker = root.GetComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0f;
            speaker.volume = .27f;
            chime = MakeGoChime();

            markers = new GameObject("M05 / approach chevrons");
            markers.transform.SetParent(root.transform, false);
            material = new Material(shader) { name = "M05 / approach cues" };
            Vector3 p = start.position, f = start.forward, r = start.right;
            gate = MakeLine("Entrance", .75f, p - r * halfWidth, p + r * halfWidth);
            for (int i = 0; i < chevrons.Length; i++)
            {
                Vector3 center = p - f * (FirstChevronDistance - i * ChevronSpacing);
                Vector3 tail = center - f * 2f, wing = r * 5.2f;
                chevrons[i] = MakeLine("Inbound chevron", .58f, tail - wing, center + f * 3.6f, tail + wing);
            }
            Reset();
        }

        internal void UpdateApproach(Vector3 position, Vector3 heading, float dt)
        {
            Vector3 fromStart = position - start.position;
            float along = Vector3.Dot(fromStart, start.forward);
            float side = Mathf.Abs(Vector3.Dot(fromStart, start.right));
            bool inbound = along < 0f && Vector3.Dot(heading, start.forward) > .12f;
            float target = inbound
                ? Mathf.InverseLerp(EntryPreviewDistance, 19f, -along) * (1f - Mathf.InverseLerp(22f, 62f, side))
                : 0f;
            Reveal = Mathf.MoveTowards(Reveal, target, dt / (target > Reveal ? .52f : .32f));

            bool showMarkers = along < 0f;
            if (markers.activeSelf != showMarkers) markers.SetActive(showMarkers);
            if (!showMarkers) return;
            for (int i = 0; i < chevrons.Length; i++)
            {
                float ahead = -FirstChevronDistance + i * ChevronSpacing - along;
                float near = 1f - Mathf.Clamp01(Mathf.Abs(ahead) / 105f);
                float alpha = Mathf.Lerp(.25f, .52f, near) * Mathf.InverseLerp(-15f, 5f, ahead);
                SetInk(chevrons[i], new Color(.40f, .87f, 1f, alpha));
            }
            SetInk(gate, new Color(1f, .78f, .34f, Mathf.Lerp(.12f, .78f, Reveal)));
        }

        internal void BeginShow()
        {
            markers.SetActive(false);
            goUntil = Time.time + GoDuration;
            speaker.PlayOneShot(chime);
        }

        internal void UpdateShow(float dt) => Reveal = Mathf.MoveTowards(Reveal, 1f, dt / .52f);

        internal void DrawGo()
        {
            float remaining = goUntil - Time.time;
            if (remaining <= 0f) return;
            float opacity = Mathf.Clamp01(remaining / .28f);
            if (goLabel == null) goLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            goLabel.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * .058f, 28f, 52f));
            var rect = new Rect((Screen.width - 136f) * .5f, Screen.height * .16f, 136f, goLabel.fontSize * 1.24f);
            goLabel.normal.textColor = new Color(.035f, .12f, .15f, opacity);
            GUI.Label(new Rect(rect.x, rect.y + 2f, rect.width, rect.height), "GO", goLabel);
            goLabel.normal.textColor = new Color(.64f, 1f, .98f, opacity);
            GUI.Label(rect, "GO", goLabel);
        }

        internal void Reset()
        {
            Reveal = 0f;
            goUntil = 0f;
            if (markers) markers.SetActive(false);
            if (speaker) speaker.Stop();
        }

        private LineRenderer MakeLine(string name, float width, params Vector3[] points)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(markers.transform, false);
            var line = obj.GetComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static void SetInk(LineRenderer line, Color ink) => line.startColor = line.endColor = ink;

        private static AudioClip MakeGoChime()
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.RoundToInt(.26f * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                samples[i] = .42f * Note(t, 780f, .12f) + .55f * Note(t - .072f, 1170f, .18f);
            }
            var clip = AudioClip.Create("Airshow GO", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Note(float time, float frequency, float duration)
        {
            if (time < 0f || time >= duration) return 0f;
            float envelope = Mathf.SmoothStep(0f, 1f, time / .012f) *
                Mathf.SmoothStep(0f, 1f, (duration - time) / .064f);
            return Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope;
        }

        public void Dispose()
        {
            Reset();
            Object.Destroy(root);
            Object.Destroy(material);
            Object.Destroy(chime);
        }
    }
}

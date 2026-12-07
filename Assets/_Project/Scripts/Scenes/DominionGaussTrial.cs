using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Presentation and shot clock in GaussSandbox only. Flight remains external;
    // an encounter grants permission to start the fixed visual cue.
    internal sealed class DominionGaussTrial
    {
        private const float FirstCue = .6f;
        private const float Repeat = 4.5f;
        private const float CommittedSeconds = .25f;
        private const int SegmentCount = 12;
        private static readonly float[] Lengths = { 100f, 200f, 320f };
        private static readonly float[] Durations = { .45f, .55f, .8f };
        private static readonly string[] Names = { "LINE", "DASH", "CHANNEL", "ZIP GROW", "ZIP" };
        private readonly PlayerHitPoints actor;
        private readonly GaussWeapon weapon;
        private readonly Material trail;
        private readonly LineRenderer[] lines = new LineRenderer[SegmentCount];
        private int style = 3, length = 2, duration = 1;
        private float nextCue = FirstCue, cueStarted, cueDuration;
        private bool charging;

        public bool IsCharging => charging;
        internal int FiredCount => weapon.FiredCount;
        internal int HitCount => weapon.HitCount;

        // The visual cue and the arcade shot share the same root orientation.
        // Leave the final 250 ms of the cue committed, even on a long frame.
        internal float CueSteeringDelta(float at, float dt)
        {
            if (!charging) return 0f;
            return Mathf.Clamp(cueStarted + cueDuration - CommittedSeconds - (at - dt), 0f, dt);
        }
        public string Status => $"{(charging ? "CUE" : "WAIT")} {weapon.HitCount}/{weapon.FiredCount} E | {Names[style]} {Lengths[length]:F0}u {Durations[duration]:F2}s";

        public DominionGaussTrial(PlayerHitPoints target, GaussWeapon source)
        {
            actor = target;
            trail = new Material(source.TrialTrailMaterial) { name = "Dominion / trial tint" };
            trail.SetColor("_Tint", new Color(1f, .27f, .08f, 1f));
            weapon = actor.gameObject.AddComponent<GaussWeapon>();
            weapon.ConfigureTrialOpponent(source, trail);
            for (int i = 0; i < lines.Length; i++)
            {
                var node = new GameObject($"Dominion / cue segment {i:00}");
                node.transform.SetParent(actor.transform, false);
                var line = node.AddComponent<LineRenderer>();
                line.sharedMaterial = trail;
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                lines[i] = line;
            }
        }

        public void Tick(float at, Keyboard keys, bool allowStart)
        {
            if (keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) style = (style + 1) % Names.Length;
                if (keys.f7Key.wasPressedThisFrame) length = (length + 1) % Lengths.Length;
                if (keys.f8Key.wasPressedThisFrame) duration = (duration + 1) % Durations.Length;
            }
            if (!actor || !actor.IsAlive)
            {
                Hide();
                return;
            }
            // Release between individual arcade shots. The cue duration is
            // captured at its start so changing the comparison never skips a beat.
            weapon.TickTrigger(false, Time.time);
            if (!charging && allowStart && at >= nextCue)
            {
                charging = true;
                cueStarted = at;
                cueDuration = Durations[duration];
            }
            if (!charging) return;
            float progress = Mathf.Clamp01((at - cueStarted) / cueDuration);
            if (progress >= 1f)
            {
                Hide();
                weapon.TickTrigger(true, Time.time);
                weapon.TickTrigger(false, Time.time);
                charging = false;
                nextCue = at + Repeat;
                return;
            }
            Draw(progress, at);
        }

        private void Draw(float u, float at)
        {
            float visibleLength = Lengths[length] * Mathf.Lerp(.25f, 1f, Mathf.SmoothStep(0f, 1f, u));
            float alpha = Mathf.Lerp(.35f, .95f, u);
            float width = Mathf.Lerp(.45f, .9f, u);
            Vector3 start = Vector3.forward * 7f;
            Hide();
            if (style == 0)
            {
                Segment(0, start, start + Vector3.forward * visibleLength, width, alpha);
                return;
            }
            if (style == 3 || style == 4)
            {
                DrawZip(start, u, style == 3);
                return;
            }
            for (int i = 0; i < SegmentCount; i++)
            {
                float a = i / (float)SegmentCount;
                float b = (i + (style == 1 ? .43f : 1f)) / SegmentCount;
                Vector3 p = start + Vector3.forward * (visibleLength * a);
                Vector3 q = start + Vector3.forward * (visibleLength * b);
                if (style == 2)
                {
                    p.x += ChannelOffset(i, at);
                    q.x += ChannelOffset(i + 1, at);
                }
                Segment(i, p, q, style == 1 ? width * 1.5f : width, alpha);
            }
        }

        // Cosmetic A/B alternative to LINE. Two narrow parallel strokes
        // fade in at full display length, then converge into the original
        // single stroke. No changes to the cue clock or shot behavior.
        private void DrawZip(Vector3 start, float u, bool grow)
        {
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .82f, u));
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .22f, u));
            float width = Mathf.Lerp(.45f, .9f, u);
            float alpha = Mathf.Lerp(.35f, .95f, u) * fade;
            float merge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, .90f, u));
            // Subtle separation: at the standard game scale the gap is
            // only a few pixels. Each half retains half the line width.
            float separation = Mathf.Lerp(1.05f, width * .25f, close);
            // The new visual comparison grows rapidly from the near end, then
            // leaves the original convergence uninterrupted. ZIP is unchanged.
            float reach = grow ? Mathf.Lerp(.25f, 1f,
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .32f, u))) : 1f;
            Vector3 end = start + Vector3.forward * (Lengths[length] * reach);
            if (merge < 1f)
            {
                Vector3 side = Vector3.right * separation;
                Segment(0, start - side, end - side, width * .5f, alpha * (1f - merge));
                Segment(1, start + side, end + side, width * .5f, alpha * (1f - merge));
            }
            if (merge > 0f)
                Segment(2, start, end, width, alpha * merge);
        }

        private static float ChannelOffset(int i, float at) => i == 0 || i == SegmentCount
            ? 0f : Mathf.Sin(i * 2.73f + at * 23f) * .85f;

        private void Segment(int i, Vector3 start, Vector3 end, float width, float alpha)
        {
            var line = lines[i];
            line.widthMultiplier = width;
            line.startColor = new Color(1f, .8f, .6f, alpha * .7f);
            line.endColor = new Color(1f, .9f, .8f, alpha);
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.enabled = true;
        }

        private void Hide()
        {
            foreach (var line in lines)
                if (line) line.enabled = false;
        }

        public void CancelCue()
        {
            charging = false;
            Hide();
            if (weapon) weapon.CeaseFire(Time.time);
        }

        public void Reset()
        {
            CancelCue();
            nextCue = FirstCue;
            if (weapon) weapon.ResetForTrial(Time.time);
        }

        public void Dispose()
        {
            Hide();
            if (trail) Object.Destroy(trail);
        }
    }
}

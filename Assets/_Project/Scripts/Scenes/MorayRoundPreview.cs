using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // SUB07: eased, authored arcade presentation only. Fixed demonstration poses;
    // no target, gameplay flight, hit detection or damage.
    internal sealed class MorayRoundPreview
    {
        private const float TurnStart = .78f;
        private const float RiseSeconds = 1.05f;
        private const float AlignSeconds = .45f;
        private const float IgnitionSeconds = .36f;
        private const float PreviewSeconds = 2.35f;
        private const float AlignOffset = 3f;
        private const float IgnitionOffset = 27f;
        private const float FlightPlane = 78f;
        private const float VisualCenter = 1.5f;
        private readonly Transform prop;
        private readonly Vector3 loadedPosition;
        private readonly Quaternion loadedRotation;
        private readonly TrailRenderer trail;
        private readonly LineRenderer ejectSmoke, noseJet, tailJet, exhaust, glow;
        private readonly Material trailMaterial;
        private bool departed, powered;
        private Vector3 origin, direction;

        internal MorayRoundPreview(Transform model)
        {
            prop = model;
            loadedPosition = prop.localPosition;
            loadedRotation = prop.localRotation;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader)
            {
                trailMaterial = new Material(shader) { name = "Moray / preview FX" };
                if (trailMaterial.HasProperty("_BaseColor"))
                    trailMaterial.SetColor("_BaseColor", Color.white);
                trail = prop.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.time = .42f;
                trail.minVertexDistance = .20f;
                trail.startWidth = .55f;
                trail.endWidth = .08f;
                trail.startColor = new Color(.95f, .95f, .89f, .95f);
                trail.endColor = new Color(.76f, .78f, .75f, 0f);
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.autodestruct = false;
                ejectSmoke = MakeLine("Ejection puff");
                noseJet = MakeLine("Nose flash");
                tailJet = MakeLine("Tail flash");
                exhaust = MakeLine("Main exhaust");
                glow = MakeLine("Exhaust glow");
            }
            Reset();
        }

        private LineRenderer MakeLine(string label)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(prop, false);
            var line = obj.AddComponent<LineRenderer>();
            line.sharedMaterial = trailMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private static void Draw(LineRenderer line, Vector3 a, Vector3 b, float width, Color color)
        {
            if (!line) return;
            line.enabled = true;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startWidth = line.endWidth = width;
            line.startColor = new Color(color.r, color.g, color.b, color.a * .4f);
            line.endColor = color;
        }

        private void HideLines()
        {
            if (ejectSmoke) ejectSmoke.enabled = false;
            if (noseJet) noseJet.enabled = false;
            if (tailJet) tailJet.enabled = false;
            if (exhaust) exhaust.enabled = false;
            if (glow) glow.enabled = false;
        }

        internal void Reset()
        {
            if (!prop) return;
            if (trail) { trail.emitting = false; trail.Clear(); }
            HideLines();
            departed = powered = false;
            prop.localPosition = loadedPosition;
            prop.localRotation = loadedRotation;
            prop.gameObject.SetActive(true);
        }

        internal void Sample(float age)
        {
            if (!prop) return;
            if (!departed)
            {
                departed = true;
                origin = prop.position + Vector3.up * VisualCenter;
                direction = Vector3.ProjectOnPlane(prop.parent.forward, Vector3.up).normalized;
                if (direction.sqrMagnitude < .01f) direction = Vector3.forward;
            }
            if (age >= PreviewSeconds)
            {
                if (trail) { trail.emitting = false; trail.Clear(); }
                HideLines();
                prop.gameObject.SetActive(false);
                return;
            }
            HideLines();
            // One continuous authored lift curve, with zero slope at both ends.
            // The pose turns before the lift settles, with a brief visual hang.
            Vector3 top = new Vector3(origin.x, FlightPlane, origin.z);
            float u = Mathf.Clamp01(age / RiseSeconds);
            float rise = u * u * u * (u * (u * 6f - 15f) + 10f);
            Vector3 center = Vector3.Lerp(origin, top, rise);
            Vector3 heading = Vector3.up;
            float alignEnd = TurnStart + AlignSeconds;
            if (age >= TurnStart && age < alignEnd)
            {
                float t = Mathf.Clamp01((age - TurnStart) / AlignSeconds);
                float blend = Mathf.SmoothStep(0f, 1f, t);
                center += direction * (AlignOffset * blend);
                heading = Vector3.Slerp(Vector3.up, direction, blend);
                Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
                Vector3 tangent = Vector3.Cross(side, heading).normalized;
                float pulse = .65f + .35f * Mathf.Abs(Mathf.Sin(age * 65f));
                Color hot = new Color(1f, .77f, .35f, .9f);
                Vector3 front = center + heading * 1.2f, rear = center - heading * 1.2f;
                Draw(noseJet, front - tangent * .35f, front - tangent * (2.5f * pulse), .65f, hot);
                Draw(tailJet, rear + tangent * .35f, rear + tangent * (2.5f * pulse), .65f, hot);
            }
            else if (age >= alignEnd)
            {
                // Ease into the horizontal screen-space departure. The last
                // segment continues at the end slope of the authored ease-in.
                float t = Mathf.Clamp01((age - alignEnd) / IgnitionSeconds);
                float exitAge = Mathf.Max(0f, age - alignEnd - IgnitionSeconds);
                float offset = AlignOffset + IgnitionOffset * t * t +
                    exitAge * (2f * IgnitionOffset / IgnitionSeconds);
                center = top + direction * offset;
                heading = direction;
                Vector3 nozzle = center - heading * VisualCenter;
                float plume = Mathf.Lerp(12f, 6f, t);
                Draw(glow, nozzle - heading * plume, nozzle, 2.2f, new Color(1f, .43f, .10f, .50f));
                Draw(exhaust, nozzle - heading * plume, nozzle, .9f, new Color(1f, .91f, .55f, 1f));
            }
            prop.SetPositionAndRotation(center - heading * VisualCenter, Quaternion.FromToRotation(Vector3.up, heading));
            if (age < .64f)
            {
                float t = Mathf.Clamp01(age / .64f);
                Vector3 p = origin - Vector3.up * VisualCenter + Vector3.up * (3f + 1.5f * t);
                Draw(ejectSmoke, p - Vector3.right * (1f + 2f * t), p + Vector3.right * (1f + 2f * t),
                    Mathf.Lerp(2f, 5f, t), new Color(.65f, .64f, .59f, .55f * (1f - t)));
            }
            if (!powered && age >= alignEnd)
            {
                powered = true;
                if (trail) { trail.Clear(); trail.emitting = true; }
            }
        }

        internal void Dispose()
        {
            if (trailMaterial) Object.Destroy(trailMaterial);
        }
    }
}

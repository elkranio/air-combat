using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // SUB10: isolated game tuning; not linked to any existing PVO asset.
    [Serializable]
    public sealed class MoraySandboxRoundTuning
    {
        [Min(1f)] public float cruiseSpeed = 240f;
        [Min(1f)] public float range = 310f;
        [Range(0f, 90f)] public float correctionRate = 25f;
        [Range(0f, 90f)] public float correctionBudget = 20f;
        [Min(1)] public int damage = 3;
    }

    // Owned and ticked only by MoraySandboxEncounter. The initial pose is
    // SUB07's authored visual animation; subsequent motion is the existing
    // arcade steering and hit-receiver pattern, with independent game values.
    internal sealed class MoraySandboxRound
    {
        private const float TurnStart = .78f, RiseSeconds = 1.05f;
        private const float AlignSeconds = .45f, IgnitionSeconds = .36f;
        private const float AlignEnd = TurnStart + AlignSeconds;
        private const float AlignOffset = 3f, VisualCenter = 1.5f;
        private readonly Transform prop, owner;
        private readonly PlayerHitPoints target;
        private readonly float speed, correctionRate;
        private readonly int damage;
        private readonly Action onHit;
        private readonly Action<Vector3> onImpact;
        private readonly Vector3 origin, top;
        private readonly TrailRenderer trail;
        private readonly LineRenderer ejectSmoke, noseJet, tailJet, exhaust, glow;
        private readonly Material trailMaterial;
        private Vector3 center, aim, heading = Vector3.up;
        private float age, flightAge, remaining, correctionRemaining, steering;
        private bool powered, disposed;

        internal MoraySandboxRound(Transform model, Transform shooter, PlayerHitPoints player,
            MoraySandboxRoundTuning settings, Action hit, Action<Vector3> impact)
        {
            prop = model; owner = shooter; target = player; onHit = hit; onImpact = impact;
            speed = Mathf.Max(1f, settings.cruiseSpeed);
            remaining = Mathf.Max(1f, settings.range);
            correctionRate = Mathf.Max(0f, settings.correctionRate);
            correctionRemaining = Mathf.Max(0f, settings.correctionBudget);
            damage = Mathf.Max(1, settings.damage);
            origin = center = prop.position + Vector3.up * VisualCenter;
            top = new Vector3(origin.x, Mathf.Max(origin.y, player.transform.position.y), origin.z);
            aim = Vector3.ProjectOnPlane(shooter.forward, Vector3.up).normalized;
            if (aim.sqrMagnitude < .01f) aim = Vector3.forward;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader)
            {
                trailMaterial = new Material(shader) { name = "Moray / live arcade FX" };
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
            if (trail) { trail.emitting = false; trail.Clear(); }
            HideLines();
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

        // M05 may remove a successfully returned aircraft without killing it.
        internal bool HasActiveTarget => target && target.IsAlive && target.isActiveAndEnabled;

        internal bool Tick(float dt)
        {
            if (disposed || !prop || !target || !target.IsAlive) return false;
            HideLines();
            if (!powered)
            {
                float slice = Mathf.Min(dt, Mathf.Max(0f, AlignEnd - age));
                age += slice; dt -= slice;
                SampleRise();
                if (age >= AlignEnd - .000001f)
                {
                    age = AlignEnd;
                    // Finish the final pose exactly on the game flight plane.
                    SampleRise();
                    powered = true;
                    if (trail) { trail.Clear(); trail.emitting = true; }
                }
            }
            if (powered && dt > .000001f)
            {
                float before = flightAge;
                flightAge += dt;
                float a = Mathf.Min(before, IgnitionSeconds);
                float b = Mathf.Min(flightAge, IgnitionSeconds);
                float travel = speed * (.5f * (b*b - a*a) / IgnitionSeconds +
                    Mathf.Max(0f, flightAge - IgnitionSeconds) - Mathf.Max(0f, before - IgnitionSeconds));
                if (!Advance(travel, dt)) return false;
                DrawPowered();
            }
            return true;
        }

        private void SampleRise()
        {
            float u = Mathf.Clamp01(age / RiseSeconds);
            float rise = u*u*u*(u*(u*6f-15f)+10f);
            center = Vector3.Lerp(origin, top, rise);
            heading = Vector3.up;
            if (age >= TurnStart)
            {
                Vector3 delta = target.transform.position - center; delta.y = 0f;
                if (delta.sqrMagnitude > .0001f) aim = delta.normalized;
                float t = Mathf.Clamp01((age - TurnStart) / AlignSeconds);
                float blend = Mathf.SmoothStep(0f, 1f, t);
                center += aim * (AlignOffset * blend);
                heading = Vector3.Slerp(Vector3.up, aim, blend).normalized;
                Vector3 tangent = Vector3.Cross(Vector3.Cross(Vector3.up, aim).normalized, heading).normalized;
                DrawJets(tangent, .65f + .35f * Mathf.Abs(Mathf.Sin(age * 65f)));
            }
            Pose();
            if (age < .64f)
            {
                float t = Mathf.Clamp01(age / .64f);
                Vector3 p = origin - Vector3.up * VisualCenter + Vector3.up * (3f + 1.5f*t);
                Draw(ejectSmoke, p-Vector3.right*(1f+2f*t), p+Vector3.right*(1f+2f*t),
                    Mathf.Lerp(2f,5f,t), new Color(.65f,.64f,.59f,.55f*(1f-t)));
            }
        }

        private bool Advance(float distance, float dt)
        {
            // Barracuda's finite arcade correction allowance, per Moray round.
            steering = 0f;
            Vector3 delta = target.transform.position - center; delta.y = 0f;
            if (delta.sqrMagnitude > .0001f && correctionRate > 0f && correctionRemaining > .001f)
            {
                float error = Vector3.SignedAngle(heading, delta, Vector3.up);
                float limit = Mathf.Min(correctionRemaining, correctionRate*dt);
                float turn = Mathf.Clamp(error, -limit, limit);
                heading = (Quaternion.AngleAxis(turn, Vector3.up)*heading).normalized;
                correctionRemaining = Mathf.Max(0f, correctionRemaining-Mathf.Abs(turn));
                steering = turn / (correctionRate*dt);
            }
            float step = Mathf.Min(remaining, distance);
            if (step <= .000001f) return remaining > .001f;
            // Swept Unity game collision, matching the existing receiver contract.
            float nearest = float.PositiveInfinity; RaycastHit closest = default;
            foreach (var hit in Physics.RaycastAll(center, heading, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider || hit.collider.gameObject.scene != prop.gameObject.scene || hit.distance >= nearest ||
                    (owner && hit.collider.transform.IsChildOf(owner))) continue;
                nearest = hit.distance; closest = hit;
            }
            if (RadarTerrainObstacle.TryProjectileHit(prop.gameObject.scene, center, center+heading*step,
                out float rockAt, out Vector3 rockPoint) && rockAt*step <= nearest)
            { onImpact?.Invoke(rockPoint); return false; }
            if (!float.IsPositiveInfinity(nearest))
            {
                var receiver = closest.collider.GetComponentInParent<AirDamageableTarget>();
                if (receiver && receiver.isActiveAndEnabled && receiver.IsAlive && receiver.ApplyDamage(closest.point, damage))
                    onHit?.Invoke();
                onImpact?.Invoke(closest.point);
                return false;
            }
            center += heading*step;
            remaining -= step;
            Pose();
            if (remaining > .001f) return true;
            onImpact?.Invoke(center);
            return false;
        }

        private void Pose() => prop.SetPositionAndRotation(center-heading*VisualCenter,
            Quaternion.FromToRotation(Vector3.up,heading));

        private void DrawJets(Vector3 tangent, float strength)
        {
            Color hot = new Color(1f,.77f,.35f,.9f);
            Vector3 front = center+heading*1.2f, rear = center-heading*1.2f;
            float length = .35f + 2.15f*Mathf.Clamp01(strength);
            Draw(noseJet,front-tangent*.35f,front-tangent*length,.65f,hot);
            Draw(tailJet,rear+tangent*.35f,rear+tangent*length,.65f,hot);
        }

        private void DrawPowered()
        {
            HideLines();
            if (Mathf.Abs(steering) > .02f)
                DrawJets(Vector3.Cross(Vector3.up,heading).normalized*Mathf.Sign(steering),Mathf.Abs(steering));
            Vector3 nozzle = center-heading*VisualCenter;
            float plume = Mathf.Lerp(12f,6f,Mathf.Clamp01(flightAge/IgnitionSeconds));
            Draw(glow,nozzle-heading*plume,nozzle,2.2f,new Color(1f,.43f,.10f,.50f));
            Draw(exhaust,nozzle-heading*plume,nozzle,.9f,new Color(1f,.91f,.55f,1f));
        }

        internal void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (prop) { prop.gameObject.SetActive(false); UnityEngine.Object.Destroy(prop.gameObject); }
            if (trailMaterial) UnityEngine.Object.Destroy(trailMaterial);
        }
    }
}
